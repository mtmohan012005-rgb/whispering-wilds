using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhisperingWilds.Monitoring
{
    /// <summary>
    /// Detection result indicating what symptom was found and the recommended action.
    /// </summary>
    public enum DetectionResult
    {
        /// <summary>No actionable symptom detected; continue observing.</summary>
        ObserveOnly,

        /// <summary>Insufficient evidence to make a decision.</summary>
        InsufficientEvidence,

        /// <summary>Sustained slow frames with GPU bottleneck evidence; propose graphics downgrade.</summary>
        ProposeLowerGraphics,

        /// <summary>Repeated error from an optional subsystem with a tested fallback.</summary>
        ProposeDisableOptionalSubsystem,

        /// <summary>Memory pressure detected; propose cache release.</summary>
        ProposeReleaseCache,

        /// <summary>Record the incident and alert; no automated action.</summary>
        RecordAndAlert
    }

    /// <summary>
    /// Structured detection outcome with evidence and recommended action.
    /// </summary>
    [Serializable]
    public struct DetectionOutcome
    {
        public DetectionResult Result;
        public string Reason;
        public string SignalName;
        public float Confidence; // 0-1, not used as authorization
        public string RecommendedAction;
        public long MonotonicMs;
    }

    /// <summary>
    /// Rolling window of frame timing data for sustained symptom detection.
    /// Each window represents a contiguous period of active gameplay.
    /// </summary>
    [Serializable]
    public class TimingWindow
    {
        public long StartMs;
        public long EndMs;
        public int SampleCount;
        public float P95Ms;
        public float P99Ms;
        public float AverageMs;
        public string Scene;
        public string GameplayState;
    }

    /// <summary>
    /// Error fingerprint tracker for detecting error storms.
    /// </summary>
    [Serializable]
    public class ErrorFingerprint
    {
        public string Fingerprint;
        public int Occurrences;
        public long FirstSeenMs;
        public long LastSeenMs;
        public string Subsystem;
        public string SampleMessage;
    }

    /// <summary>
    /// Deterministic detection engine that classifies sustained, actionable symptoms
    /// from telemetry data. It does NOT treat one slow frame as a root cause.
    /// 
    /// Detection rules are calibrated against the 30 FPS target (33.3ms frame budget).
    /// Thresholds are proposed starting values to be tuned against standalone benchmarks.
    /// </summary>
    [DisallowMultipleComponent]
    public class PerformanceDetector : MonoBehaviour
    {
        public static PerformanceDetector Instance { get; private set; }

        #region Detection Thresholds

        [Header("Frame Timing Detection")]
        [Tooltip("P95 frame time threshold in ms for sustained slow rendering (30 FPS target = 33.3ms budget)")]
        [SerializeField] private float slowFrameThresholdMs = 40f;

        [Tooltip("Number of consecutive 10-second windows exceeding threshold before triggering")]
        [SerializeField] private int consecutiveWindowCount = 3;

        [Tooltip("Minimum valid samples per window to consider it valid")]
        [SerializeField] private int minSamplesPerWindow = 60;

        [Header("Error Storm Detection")]
        [Tooltip("Occurrences per second threshold for error storm detection")]
        [SerializeField] private float errorStormRatePerSecond = 10f;

        [Tooltip("Duration in seconds the error storm must persist")]
        [SerializeField] private float errorStormDurationSeconds = 5f;

        [Header("Memory Detection")]
        [Tooltip("Memory budget in MB for pressure detection (per tier)")]
        [SerializeField] private int memoryBudgetMB = 1536;

        [Tooltip("Sustained rise percentage over budget before triggering")]
        [Range(5f, 30f)] [SerializeField] private float memoryRisePercent = 15f;

        [Header("Heartbeat Detection")]
        [Tooltip("Seconds of no main-thread progress before missing heartbeat detection")]
        [SerializeField] private float heartbeatTimeoutSeconds = 30f;

        [Header("Shadow Mode")]
        [Tooltip("When true, only record detections without proposing actions")]
        [SerializeField] private bool shadowMode = false;

        #endregion

        #region State

        readonly List<TimingWindow> _timingWindows = new(10);
        readonly Dictionary<string, ErrorFingerprint> _errorFingerprints = new();
        float _windowTimer;
        const float WindowDurationSeconds = 10f;

        long _lastHeartbeatMs;
        bool _isDuplicate;

        #endregion

        #region Properties

        public int ConsecutiveSlowWindows => _timingWindows.Count;
        public int ActiveErrorFingerprints => _errorFingerprints.Count;
        public bool IsShadowMode => shadowMode;

        public event Action<DetectionOutcome> OnDetection;

        #endregion

        #region Lifecycle

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                _isDuplicate = true;
                Destroy(this);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            _lastHeartbeatMs = (long)(Time.timeSinceLevelLoad * 1000f);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (_isDuplicate) return;

            // Update heartbeat
            _lastHeartbeatMs = (long)(Time.timeSinceLevelLoad * 1000f);

            // Accumulate timing windows
            if (IsActivePlayState())
            {
                _windowTimer += Time.unscaledDeltaTime;
                if (_windowTimer >= WindowDurationSeconds)
                {
                    FlushTimingWindow();
                    _windowTimer = 0f;
                }
            }
            else
            {
                // Reset window timer during non-play states
                _windowTimer = 0f;
            }
        }

        public void Heartbeat()
        {
            _lastHeartbeatMs = (long)(Time.timeSinceLevelLoad * 1000f);
        }

        #endregion

        #region Core Detection

        /// <summary>
        /// Run the detection pipeline and return the current detection outcome.
        /// This is the main entry point called by the RemediationEngine.
        /// </summary>
        public DetectionOutcome Evaluate()
        {
            long now = (long)(Time.timeSinceLevelLoad * 1000f);

            // 1. Check gameplay state guard
            if (!IsActivePlayState())
                return MakeOutcome(DetectionResult.ObserveOnly, "Non-play state", "state_guard");

            // 2. Check sustained slow frames
            var slowResult = CheckSlowRendering();
            if (slowResult.Result != DetectionResult.ObserveOnly)
                return slowResult;

            // 3. Check error storms
            var errorResult = CheckErrorStorms();
            if (errorResult.Result != DetectionResult.ObserveOnly)
                return errorResult;

            // 4. Check memory pressure
            var memoryResult = CheckMemoryPressure();
            if (memoryResult.Result != DetectionResult.ObserveOnly)
                return memoryResult;

            // 5. Check missing heartbeat
            var heartbeatResult = CheckHeartbeat();
            if (heartbeatResult.Result != DetectionResult.ObserveOnly)
                return heartbeatResult;

            return MakeOutcome(DetectionResult.ObserveOnly, "No actionable symptom", "baseline", now);
        }

        private DetectionOutcome CheckSlowRendering()
        {
            // Need at least consecutiveWindowCount windows to evaluate
            if (_timingWindows.Count < consecutiveWindowCount)
                return MakeOutcome(DetectionResult.InsufficientEvidence,
                    $"Need {consecutiveWindowCount} windows, have {_timingWindows.Count}",
                    "slow_frames_insufficient");

            // Check the most recent consecutiveWindowCount windows
            int checkCount = Mathf.Min(consecutiveWindowCount, _timingWindows.Count);
            int slowCount = 0;

            for (int i = _timingWindows.Count - checkCount; i < _timingWindows.Count; i++)
            {
                var window = _timingWindows[i];
                if (window.SampleCount >= minSamplesPerWindow && window.P95Ms > slowFrameThresholdMs)
                    slowCount++;
            }

            if (slowCount >= consecutiveWindowCount)
            {
                float confidence = Mathf.Clamp01(slowCount / (float)checkCount);
                return MakeOutcome(DetectionResult.ProposeLowerGraphics,
                    $"{slowCount}/{checkCount} windows exceed {slowFrameThresholdMs}ms P95",
                    "slow_rendering", confidence);
            }

            return MakeOutcome(DetectionResult.ObserveOnly, "Frame timing within budget", "slow_frames_ok");
        }

        private DetectionOutcome CheckErrorStorms()
        {
            long now = (long)(Time.timeSinceLevelLoad * 1000f);

            foreach (var kvp in _errorFingerprints)
            {
                var fp = kvp.Value;
                long durationMs = now - fp.FirstSeenMs;
                float durationSeconds = durationMs / 1000f;

                if (durationSeconds < errorStormDurationSeconds) continue;

                float rate = fp.Occurrences / durationSeconds;
                if (rate >= errorStormRatePerSecond)
                {
                    return MakeOutcome(DetectionResult.RecordAndAlert,
                        $"Error storm: {fp.Fingerprint} at {rate:F1}/s for {durationSeconds:F0}s",
                        "error_storm", 0.9f);
                }
            }

            return MakeOutcome(DetectionResult.ObserveOnly, "No error storms", "error_storm_ok");
        }

        private DetectionOutcome CheckMemoryPressure()
        {
            var monitor = RuntimeMonitor.Instance;
            if (monitor == null)
                return MakeOutcome(DetectionResult.InsufficientEvidence, "No monitor", "memory_no_monitor");

            var snapshot = monitor.ReadMemorySnapshot();
            if (!snapshot.Valid)
                return MakeOutcome(DetectionResult.InsufficientEvidence, "Invalid memory data", "memory_invalid");

            long allocatedMB = snapshot.TotalAllocatedBytes.Value / (1024L * 1024L);
            long budgetMB = memoryBudgetMB;

            float overBudgetPercent = ((float)allocatedMB / budgetMB - 1f) * 100f;

            if (overBudgetPercent > memoryRisePercent)
            {
                return MakeOutcome(DetectionResult.ProposeReleaseCache,
                    $"Memory {allocatedMB}MB exceeds {budgetMB}MB budget by {overBudgetPercent:F1}%",
                    "memory_pressure", Mathf.Clamp01(overBudgetPercent / 50f));
            }

            return MakeOutcome(DetectionResult.ObserveOnly, "Memory within budget", "memory_ok");
        }

        private DetectionOutcome CheckHeartbeat()
        {
            long now = (long)(Time.timeSinceLevelLoad * 1000f);
            long elapsed = now - _lastHeartbeatMs;
            float seconds = elapsed / 1000f;

            if (seconds > heartbeatTimeoutSeconds)
            {
                return MakeOutcome(DetectionResult.RecordAndAlert,
                    $"No heartbeat for {seconds:F0}s",
                    "missing_heartbeat", 0.95f);
            }

            return MakeOutcome(DetectionResult.ObserveOnly, "Heartbeat active", "heartbeat_ok");
        }

        #endregion

        #region Error Tracking

        /// <summary>
        /// Record an error sample for fingerprint tracking.
        /// Call this from the error processing pipeline.
        /// </summary>
        public void RecordError(string message, string subsystem = "unknown")
        {
            string fp = ComputeFingerprint(message);
            long now = (long)(Time.timeSinceLevelLoad * 1000f);

            if (_errorFingerprints.TryGetValue(fp, out var existing))
            {
                existing.Occurrences++;
                existing.LastSeenMs = now;
                _errorFingerprints[fp] = existing;
            }
            else
            {
                _errorFingerprints[fp] = new ErrorFingerprint
                {
                    Fingerprint = fp,
                    Occurrences = 1,
                    FirstSeenMs = now,
                    LastSeenMs = now,
                    Subsystem = subsystem,
                    SampleMessage = message.Length > 200 ? message.Substring(0, 200) : message
                };
            }

            // Prune old fingerprints (older than 60 seconds)
            PruneOldFingerprints(now, 60000);
        }

        /// <summary>
        /// Clear all error fingerprints (e.g., after scene transition).
        /// </summary>
        public void ClearErrorFingerprints()
        {
            _errorFingerprints.Clear();
        }

        private void PruneOldFingerprints(long now, long maxAgeMs)
        {
            var toRemove = new List<string>();
            foreach (var kvp in _errorFingerprints)
            {
                if (now - kvp.Value.LastSeenMs > maxAgeMs)
                    toRemove.Add(kvp.Key);
            }

            foreach (var key in toRemove)
                _errorFingerprints.Remove(key);
        }

        #endregion

        #region Timing Window Management

        private void FlushTimingWindow()
        {
            var monitor = RuntimeMonitor.Instance;
            if (monitor == null) return;

            var timing = monitor.ReadFrameTiming();
            if (timing.SampleCount < 10) return; // Skip very short windows

            var window = new TimingWindow
            {
                StartMs = (long)(Time.timeSinceLevelLoad * 1000f) - (long)(WindowDurationSeconds * 1000f),
                EndMs = (long)(Time.timeSinceLevelLoad * 1000f),
                SampleCount = timing.SampleCount,
                P95Ms = timing.P95Ms,
                P99Ms = timing.P99Ms,
                AverageMs = timing.AverageMs,
                Scene = monitor.CurrentScene,
                GameplayState = monitor.CurrentGameplayState
            };

            _timingWindows.Add(window);

            // Keep only the last 10 windows
            while (_timingWindows.Count > 10)
                _timingWindows.RemoveAt(0);

            // Fire detection event
            var outcome = Evaluate();
            if (outcome.Result != DetectionResult.ObserveOnly && !shadowMode)
                OnDetection?.Invoke(outcome);
        }

        /// <summary>
        /// Reset all timing windows (e.g., after a remediation action).
        /// </summary>
        public void ResetTimingWindows()
        {
            _timingWindows.Clear();
            _windowTimer = 0f;
        }

        #endregion

        #region Helpers

        private DetectionOutcome MakeOutcome(DetectionResult result, string reason, string signal, float confidence = 0f, long? monotonicMs = null)
        {
            string action = null;
            switch (result)
            {
                case DetectionResult.ProposeLowerGraphics:
                    action = "lower_graphics_one_step";
                    break;
                case DetectionResult.ProposeDisableOptionalSubsystem:
                    action = "disable_optional_subsystem";
                    break;
                case DetectionResult.ProposeReleaseCache:
                    action = "release_owned_caches";
                    break;
                case DetectionResult.RecordAndAlert:
                    action = "record_and_alert";
                    break;
            }

            // Shadow mode overrides all proposals to observe-only
            if (shadowMode && (result == DetectionResult.ProposeLowerGraphics ||
                               result == DetectionResult.ProposeDisableOptionalSubsystem ||
                               result == DetectionResult.ProposeReleaseCache))
            {
                result = DetectionResult.RecordAndAlert;
                action = "shadow_mode_record_only";
                reason = $"[SHADOW] {reason}";
            }

            return new DetectionOutcome
            {
                Result = result,
                Reason = reason,
                SignalName = signal,
                Confidence = confidence,
                RecommendedAction = action,
                MonotonicMs = monotonicMs ?? (long)(Time.timeSinceLevelLoad * 1000f)
            };
        }

        private string ComputeFingerprint(string message)
        {
            // Simple fingerprint: first 80 chars, normalized
            string truncated = message.Length > 80 ? message.Substring(0, 80) : message;
            return truncated.GetHashCode().ToString("x8");
        }

        private bool IsActivePlayState()
        {
            var gm = Core.GameManager.Instance;
            if (gm == null) return false;

            // Only detect during active gameplay, not during loading, paused, or menus
            return gm.CurrentState == Core.GameState.Gameplay;
        }

        #endregion
    }
}
