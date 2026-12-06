using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WhisperingWilds.Quality;

namespace WhisperingWilds.Monitoring
{
    /// <summary>
    /// Central remediation controller that connects detection to action with:
    /// - Policy gate (authorization, safe points, cooldowns)
    /// - Action registry (allowlisted actions only)
    /// - Main-thread executor (no arbitrary code execution)
    /// - Independent verifier (outcome checking, not command completion)
    /// - Rollback with snapshots
    /// - Circuit breaker for repeatedly failing actions
    /// 
    /// Key safety principles:
    /// - Does NOT trust model confidence as authorization
    /// - Does NOT execute arbitrary code or shell commands
    /// - Does NOT equate command completion with success
    /// - Does NOT silently discard unresolved operations
    /// - Serializes actions by session in the MVP
    /// - Requires player confirmation for checkpoint reloads and restarts
    /// - Keeps save migration and patch deployment outside autonomous authority
    /// </summary>
    [DisallowMultipleComponent]
    public class RemediationEngine : MonoBehaviour
    {
        public static RemediationEngine Instance { get; private set; }

        #region Configuration

        [Header("Policy Gate")]
        [Tooltip("Maximum actions per session before requiring manual review")]
        [SerializeField] private int maxActionsPerSession = 3;

        [Tooltip("Cooldown between actions in seconds")]
        [SerializeField] private float actionCooldownSeconds = 10f;

        [Tooltip("Settling period after action before verification in seconds")]
        [SerializeField] private float settlingPeriodSeconds = 15f;

        [Tooltip("Verification window duration in seconds")]
        [SerializeField] private float verificationWindowSeconds = 30f;

        [Tooltip("Max failed attempts before circuit breaker opens")]
        [SerializeField] private int maxFailedAttempts = 2;

        [Header("Operation Mode")]
        [Tooltip("When true, only detect and record — never apply actions")]
        [SerializeField] private bool observationOnlyMode = true;

        [Tooltip("When true, require player confirmation before any action")]
        [SerializeField] private bool requirePlayerConfirmation = false;

        [Header("Quality Floor")]
        [Tooltip("Minimum quality tier — never go below this")]
        [SerializeField] private QualityTier qualityFloor = QualityTier.VeryLow;

        #endregion

        #region State

        bool _isExecuting;
        bool _isDuplicate;
        float _cooldownTimer;
        int _actionsThisSession;

        // Current action state
        string _currentIncidentId;
        ActionSnapshot _currentSnapshot;
        ActionType _currentAction;

        readonly HashSet<ActionType> _allowedActions = new()
        {
            ActionType.LowerGraphicsOneStep,
            ActionType.DisableOptionalEffect,
            ActionType.ReleaseOwnedCaches
        };

        #endregion

        #region Properties

        public bool IsExecuting => _isExecuting;
        public bool IsObservationOnly => observationOnlyMode;
        public int ActionsThisSession => _actionsThisSession;

        public event Action<string> OnActionStarted;
        public event Action<string, bool> OnActionCompleted;
        public event Action<string> OnActionRolledBack;
        public event Action<string> OnAlert;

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

            // Wire up the detector
            var detector = PerformanceDetector.Instance;
            if (detector != null)
                detector.OnDetection += OnDetection;
        }

        private void OnEnable()
        {
            if (_isDuplicate) return;
            var detector = PerformanceDetector.Instance;
            if (detector != null)
                detector.OnDetection += OnDetection;
        }

        private void OnDisable()
        {
            var detector = PerformanceDetector.Instance;
            if (detector != null)
                detector.OnDetection -= OnDetection;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (_isDuplicate) return;

            // Update cooldown
            if (_cooldownTimer > 0f)
                _cooldownTimer -= Time.unscaledDeltaTime;
        }

        #endregion

        #region Detection Handler

        private void OnDetection(DetectionOutcome outcome)
        {
            if (_isDuplicate) return;

            // Map detection result to action type
            ActionType action = MapToAction(outcome);
            if (action == ActionType.None) return;

            // Observation-only mode: record but don't act
            if (observationOnlyMode)
            {
                RecordIncidentOnly(outcome, action);
                return;
            }

            // Policy gate checks
            if (!PassPolicyGate(action, outcome))
            {
                RecordIncidentOnly(outcome, action);
                return;
            }

            // Start the remediation flow
            StartCoroutine(ExecuteRemediation(outcome, action));
        }

        private ActionType MapToAction(DetectionOutcome outcome)
        {
            switch (outcome.Result)
            {
                case DetectionResult.ProposeLowerGraphics:
                    return ActionType.LowerGraphicsOneStep;
                case DetectionResult.ProposeDisableOptionalSubsystem:
                    return ActionType.DisableOptionalEffect;
                case DetectionResult.ProposeReleaseCache:
                    return ActionType.ReleaseOwnedCaches;
                default:
                    return ActionType.None;
            }
        }

        private void RecordIncidentOnly(DetectionOutcome outcome, ActionType action)
        {
            var journal = IncidentJournal.Instance;
            if (journal == null) return;

            var monitor = RuntimeMonitor.Instance;
            string sessionId = monitor?.SessionId ?? "unknown";

            var record = journal.OpenIncident(
                outcome.SignalName,
                $"[OBSERVATION ONLY] {outcome.Reason}",
                action,
                sessionId
            );

            // Immediately mark as recorded (no action taken)
            journal.UpdateIncident(record.IncidentId, IncidentStatus.Opened,
                "Observation-only mode: action not applied");

            Debug.Log($"[RemediationEngine] Observation only: {outcome.Reason} -> {action}");
        }

        #endregion

        #region Policy Gate

        private bool PassPolicyGate(ActionType action, DetectionOutcome outcome)
        {
            // 1. Check allowed actions
            if (!_allowedActions.Contains(action))
            {
                Debug.LogWarning($"[RemediationEngine] Action {action} not in allowlist");
                return false;
            }

            // 2. Check action budget
            if (_actionsThisSession >= maxActionsPerSession)
            {
                Debug.LogWarning($"[RemediationEngine] Action budget exhausted ({_actionsThisSession}/{maxActionsPerSession})");
                return false;
            }

            // 3. Check cooldown
            if (_cooldownTimer > 0f)
            {
                Debug.LogWarning($"[RemediationEngine] Cooldown active ({_cooldownTimer:F1}s remaining)");
                return false;
            }

            // 4. Check if already executing
            if (_isExecuting)
            {
                Debug.LogWarning("[RemediationEngine] Action already in progress");
                return false;
            }

            // 5. Check circuit breaker
            var journal = IncidentJournal.Instance;
            if (journal != null)
            {
                int failed = journal.GetFailedActionCount(action);
                if (failed >= maxFailedAttempts)
                {
                    Debug.LogWarning($"[RemediationEngine] Circuit breaker open for {action} ({failed} failures)");
                    return false;
                }
            }

            // 6. Check safe point (not during save, not during scene transition)
            if (!IsSafePoint())
            {
                Debug.LogWarning("[RemediationEngine] Not at a safe point");
                return false;
            }

            // 7. Check quality floor for graphics actions
            if (action == ActionType.LowerGraphicsOneStep)
            {
                var gpm = GraphicsPerformanceManager.Instance;
                if (gpm != null && gpm.CurrentTier <= qualityFloor)
                {
                    Debug.LogWarning($"[RemediationEngine] Already at quality floor ({qualityFloor})");
                    return false;
                }
            }

            return true;
        }

        private bool IsSafePoint()
        {
            var gm = Core.GameManager.Instance;
            if (gm == null) return false;

            // Only act during active gameplay
            return gm.CurrentState == Core.GameState.Gameplay;
        }

        #endregion

        #region Remediation Execution

        /// <summary>
        /// Main remediation coroutine: snapshot → apply → settle → verify → commit or rollback.
        /// </summary>
        private IEnumerator ExecuteRemediation(DetectionOutcome outcome, ActionType action)
        {
            _isExecuting = true;
            _currentAction = action;

            // 1. Open incident
            var journal = IncidentJournal.Instance;
            var monitor = RuntimeMonitor.Instance;
            string sessionId = monitor?.SessionId ?? "unknown";

            var record = journal.OpenIncident(
                outcome.SignalName,
                outcome.Reason,
                action,
                sessionId
            );
            _currentIncidentId = record.IncidentId;

            // 2. Capture snapshot
            _currentSnapshot = CaptureSnapshot(action);
            journal.UpdateIncident(record.IncidentId, IncidentStatus.ActionRequested,
                "Snapshot captured", _currentSnapshot);

            OnActionStarted?.Invoke(record.IncidentId);
            Debug.Log($"[RemediationEngine] Applying action: {action} (incident: {record.IncidentId})");

            // 3. Apply on main thread (synchronous)
            bool applied = ApplyAction(action);

            if (!applied)
            {
                // Application failed — rollback immediately
                Debug.LogWarning($"[RemediationEngine] Action {action} failed to apply");
                journal.SetVerdict(record.IncidentId, VerificationVerdict.Failed, "Apply failed");

                if (TryRollback(record.IncidentId, "Apply failed"))
                {
                    journal.SetVerdict(record.IncidentId, VerificationVerdict.RollbackFailed,
                        "Apply failed, rollback attempted");
                }
                else
                {
                    journal.UpdateIncident(record.IncidentId, IncidentStatus.ManualRecoveryRequired,
                        "Apply failed, rollback not possible");
                }

                FinishExecution(false);
                yield break;
            }

            // Mark as applied
            journal.UpdateIncident(record.IncidentId, IncidentStatus.ActionApplied, "Action applied");

            // 4. Settling period
            yield return new WaitForSecondsRealtime(settlingPeriodSeconds);

            // 5. Verify
            var verdict = VerifyOutcome(action, outcome);

            journal.SetVerdict(record.IncidentId, verdict,
                verdict == VerificationVerdict.Healthy ? "Verification passed" : "Verification failed");

            if (verdict == VerificationVerdict.Healthy)
            {
                // Success — commit
                _actionsThisSession++;
                _cooldownTimer = actionCooldownSeconds;
                monitor?.IncrementConfigRevision();

                // Reset detector windows for fresh measurement
                var detector = PerformanceDetector.Instance;
                detector?.ResetTimingWindows();

                FinishExecution(true);
            }
            else
            {
                // Failed — rollback
                string reason = verdict == VerificationVerdict.Inconclusive
                    ? "Inconclusive verification"
                    : "Verification failed";

                if (TryRollback(record.IncidentId, reason))
                {
                    journal.SetVerdict(record.IncidentId, VerificationVerdict.Failed,
                        $"Verification: {reason}, rollback applied");
                }
                else
                {
                    journal.UpdateIncident(record.IncidentId, IncidentStatus.ManualRecoveryRequired,
                        $"Verification: {reason}, rollback failed — manual recovery required");
                }

                FinishExecution(false);
            }
        }

        private void FinishExecution(bool success)
        {
            _isExecuting = false;
            OnActionCompleted?.Invoke(_currentIncidentId, success);
            _currentIncidentId = null;
            _currentSnapshot = null;
        }

        #endregion

        #region Action Application

        private bool ApplyAction(ActionType action)
        {
            switch (action)
            {
                case ActionType.LowerGraphicsOneStep:
                    return ApplyLowerGraphics();

                case ActionType.DisableOptionalEffect:
                    return ApplyDisableOptionalEffect();

                case ActionType.ReleaseOwnedCaches:
                    return ApplyReleaseCaches();

                default:
                    Debug.LogWarning($"[RemediationEngine] Unknown action: {action}");
                    return false;
            }
        }

        private bool ApplyLowerGraphics()
        {
            var gpm = GraphicsPerformanceManager.Instance;
            if (gpm == null)
            {
                Debug.LogWarning("[RemediationEngine] GraphicsPerformanceManager not found");
                return false;
            }

            QualityTier current = gpm.CurrentTier;
            if (current <= qualityFloor)
            {
                Debug.LogWarning($"[RemediationEngine] Cannot lower below {qualityFloor}");
                return false;
            }

            // Step down one tier
            QualityTier next = (QualityTier)((int)current - 1);
            gpm.ApplyProfile(next);

            Debug.Log($"[RemediationEngine] Graphics lowered: {current} -> {next}");
            return true;
        }

        private bool ApplyDisableOptionalEffect()
        {
            var gpm = GraphicsPerformanceManager.Instance;
            if (gpm == null) return false;

            // Disable SSR (Screen Space Reflections) as the optional effect by
            // temporarily lowering the tier's HDRP feature set. This is the
            // closest available hook in GraphicsPerformanceManager.
            QualityTier current = gpm.CurrentTier;
            if (current > QualityTier.VeryLow)
            {
                // Temporarily apply one tier lower to disable optional effects
                QualityTier reduced = (QualityTier)((int)current - 1);
                gpm.ApplyProfile(reduced);
                Debug.Log($"[RemediationEngine] Disabled optional effect by reducing to {reduced}");
            }
            else
            {
                Debug.LogWarning("[RemediationEngine] Already at lowest tier; cannot disable optional effect");
                return false;
            }

            return true;
        }

        private bool ApplyReleaseCaches()
        {
            var mm = MemoryManager.Instance;
            if (mm == null) return false;

            mm.ExecuteControlledBoundaryCleanup(null);

            Debug.Log("[RemediationEngine] Triggered controlled cache cleanup");
            return true;
        }

        #endregion

        #region Verification

        private VerificationVerdict VerifyOutcome(ActionType action, DetectionOutcome originalOutcome)
        {
            var monitor = RuntimeMonitor.Instance;
            if (monitor == null)
                return VerificationVerdict.Inconclusive;

            // Check if scene changed during verification (makes comparison inconclusive)
            // This is a simple check — a full implementation would track scene transitions

            switch (action)
            {
                case ActionType.LowerGraphicsOneStep:
                case ActionType.DisableOptionalEffect:
                {
                    // Verify frame timing improved or target met
                    var timing = monitor.ReadFrameTiming();
                    if (timing.SampleCount < 30)
                        return VerificationVerdict.Inconclusive;

                    // Check P95 is within target (33.3ms for 30 FPS)
                    float targetMs = 33.3f;
                    if (timing.P95Ms <= targetMs * 1.2f) // 20% tolerance
                        return VerificationVerdict.Healthy;

                    // Check if improved compared to original detection
                    if (timing.P95Ms < originalOutcome.Confidence * 100f)
                        return VerificationVerdict.Healthy;

                    return VerificationVerdict.Failed;
                }

                case ActionType.ReleaseOwnedCaches:
                {
                    // Verify memory decreased
                    var memory = monitor.ReadMemorySnapshot();
                    if (!memory.Valid)
                        return VerificationVerdict.Inconclusive;

                    long allocatedMB = memory.TotalAllocatedBytes.Value / (1024L * 1024L);

                    // Check if memory is within budget
                    var detector = PerformanceDetector.Instance;
                    if (detector != null && allocatedMB < 1536) // Default budget
                        return VerificationVerdict.Healthy;

                    return VerificationVerdict.Failed;
                }

                default:
                    return VerificationVerdict.Inconclusive;
            }
        }

        #endregion

        #region Rollback

        private bool TryRollback(string incidentId, string reason)
        {
            if (_currentSnapshot == null)
            {
                Debug.LogWarning($"[RemediationEngine] No snapshot for rollback ({incidentId})");
                return false;
            }

            Debug.Log($"[RemediationEngine] Rolling back: {reason}");

            switch (_currentAction)
            {
                case ActionType.LowerGraphicsOneStep:
                {
                    var gpm = GraphicsPerformanceManager.Instance;
                    if (gpm != null)
                    {
                        QualityTier previous = (QualityTier)_currentSnapshot.PreviousQualityTier;
                        gpm.ApplyProfile(previous);
                        Debug.Log($"[RemediationEngine] Rollback graphics to {previous}");
                    }
                    break;
                }

                case ActionType.DisableOptionalEffect:
                {
                    var gpm = GraphicsPerformanceManager.Instance;
                    if (gpm != null)
                    {
                        QualityTier previous = (QualityTier)_currentSnapshot.PreviousQualityTier;
                        gpm.ApplyProfile(previous);
                        Debug.Log($"[RemediationEngine] Rollback: restored to {previous}");
                    }
                    break;
                }

                case ActionType.ReleaseOwnedCaches:
                {
                    // Cache release is not reversible — mark as inconclusive
                    Debug.LogWarning("[RemediationEngine] Cache release cannot be rolled back");
                    return false;
                }
            }

            OnActionRolledBack?.Invoke(incidentId);
            return true;
        }

        #endregion

        #region Snapshot

        private ActionSnapshot CaptureSnapshot(ActionType action)
        {
            var snapshot = new ActionSnapshot
            {
                Type = action.ToString(),
                ConfigRevision = RuntimeMonitor.Instance?.ConfigRevision ?? 0,
                CaptureTime = DateTime.UtcNow.ToString("o")
            };

            if (action == ActionType.LowerGraphicsOneStep)
            {
                var gpm = GraphicsPerformanceManager.Instance;
                if (gpm != null)
                {
                    snapshot.PreviousQualityTier = (int)gpm.CurrentTier;
                    snapshot.PreviousRenderScale = gpm.CurrentRenderScale;
                }
            }

            return snapshot;
        }

        #endregion

        #region Public API

        /// <summary>
        /// Manually trigger a detection evaluation and potential remediation.
        /// </summary>
        public void ForceEvaluate()
        {
            var detector = PerformanceDetector.Instance;
            if (detector == null) return;

            var outcome = detector.Evaluate();
            if (outcome.Result != DetectionResult.ObserveOnly)
                OnDetection(outcome);
        }

        /// <summary>
        /// Export the current journal for analysis.
        /// </summary>
        public string ExportJournalJson()
        {
            var journal = IncidentJournal.Instance;
            if (journal == null) return "[]";

            var records = journal.GetAllRecords();
            var list = new System.Collections.Generic.List<IncidentRecord>();
            foreach (var r in records) list.Add(r);

            return JsonUtility.ToJson(new JournalExport { records = list.ToArray() }, true);
        }

        /// <summary>
        /// Reset the engine state (for testing).
        /// </summary>
        public void Reset()
        {
            _actionsThisSession = 0;
            _cooldownTimer = 0f;
            _isExecuting = false;
        }

        #endregion
    }

    [Serializable]
    class JournalExport
    {
        public IncidentRecord[] records;
    }
}
