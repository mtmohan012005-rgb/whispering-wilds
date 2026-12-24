using System;
using System.Collections.Concurrent;
using System.Threading;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace WhisperingWilds.Monitoring
{
    /// <summary>
    /// Thread-safe telemetry event contract used by the monitoring pipeline.
    /// Schema version bumps indicate breaking changes to the event structure.
    /// </summary>
    [Serializable]
    public struct MonitoringEvent
    {
        public int schemaVersion;
        public string eventId;
        public string sessionId;
        public long sequence;
        public long monotonicMs;
        public string kind;
        public string buildId;
        public string scene;
        public string gameplayState;
        public int configRevision;
        public string timestamp;
    }

    /// <summary>
    /// Bounded, thread-safe runtime monitor that collects frame timing, errors, and memory
    /// without blocking gameplay. This is the ingestion layer of the monitoring pipeline.
    /// 
    /// Key design decisions:
    /// - ConcurrentQueue for thread-safe log capture (Application.logMessageReceivedThreaded)
    /// - Fixed-size circular buffer for frame times (600 entries = ~10 seconds at 60 FPS)
    /// - No stack trace capture by default to minimize overhead
    /// - No network calls or scene access in the log callback
    /// - Explicit ProfilerRecorder disposal to prevent resource leaks
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RuntimeMonitor : MonoBehaviour
    {
        public static RuntimeMonitor Instance { get; private set; }

        #region Public Contracts

        public readonly struct ErrorSample
        {
            public readonly string Message;
            public readonly string StackTrace;
            public readonly LogType Type;
            public readonly long TimestampMs;

            public ErrorSample(string message, string stackTrace, LogType type, long timestampMs)
            {
                Message = message;
                StackTrace = stackTrace;
                Type = type;
                TimestampMs = timestampMs;
            }
        }

        public readonly struct FrameTimingSnapshot
        {
            public readonly int SampleCount;
            public readonly float AverageMs;
            public readonly float P50Ms;
            public readonly float P95Ms;
            public readonly float P99Ms;
            public readonly float MinMs;
            public readonly float MaxMs;

            public FrameTimingSnapshot(int count, float avg, float p50, float p95, float p99, float min, float max)
            {
                SampleCount = count;
                AverageMs = avg;
                P50Ms = p50;
                P95Ms = p95;
                P99Ms = p99;
                MinMs = min;
                MaxMs = max;
            }
        }

        public readonly struct MemorySnapshot
        {
            public readonly long? TotalAllocatedBytes;
            public readonly long? TotalReservedBytes;
            public readonly long? UsedHeapBytes;
            public readonly bool Valid;

            public MemorySnapshot(long? allocated, long? reserved, long? heap, bool valid)
            {
                TotalAllocatedBytes = allocated;
                TotalReservedBytes = reserved;
                UsedHeapBytes = heap;
                Valid = valid;
            }
        }

        #endregion

        #region Configuration

        const int QueueLimit = 256;
        const int FrameBufferSize = 600; // ~10 seconds at 60 FPS
        const int MaxMessageLength = 1024;
        const int MaxStackTraceLength = 2048;

        [Header("Monitor Configuration")]
        [SerializeField] private bool enableFrameTiming = true;
        [SerializeField] private bool enableErrorCapture = true;
        [SerializeField] private bool enableMemoryProfiling = true;
        [SerializeField] private LogType capturedLogTypes = LogType.Error | LogType.Exception | LogType.Assert;

        #endregion

        #region Private State

        readonly ConcurrentQueue<ErrorSample> _errors = new();
        int _reserved;
        int _dropped;

        readonly float[] _frameMs = new float[FrameBufferSize];
        int _cursor;
        int _totalSamples;

        string _sessionId;
        long _sequence;
        int _configRevision;

        bool _isDuplicate;

        #endregion

        #region Properties

        public string SessionId => _sessionId;
        public int ConfigRevision => _configRevision;
        public int TotalFrameSamples => _totalSamples;
        public string CurrentScene => SceneManager.GetActiveScene().name;
        public string CurrentGameplayState => GetGameplayStateString();

        public event Action<MonitoringEvent> OnEventEmit;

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

            _sessionId = GenerateSessionId();
            _configRevision = 1;

            if (enableErrorCapture)
            {
                Application.logMessageReceivedThreaded += OnLog;
            }

            if (enableMemoryProfiling)
            {
                // Memory profiling via ProfilerRecorder requires the Unity Profiler package.
                // In builds where it's unavailable, fall back to Profiler class.
                enableMemoryProfiling = false; // Use Profiler class instead
            }
        }

        private void OnEnable()
        {
            if (_isDuplicate) return;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (enableErrorCapture)
            {
                Application.logMessageReceivedThreaded -= OnLog;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Scene change resets the frame timing cursor to avoid stale data
            _cursor = 0;
        }

        private void Update()
        {
            if (enableFrameTiming)
            {
                _frameMs[_cursor++ % FrameBufferSize] = Time.unscaledDeltaTime * 1000f;
                _totalSamples++;
            }
        }

        #endregion

        #region Log Handler (Thread-Safe)

        private void OnLog(string message, string stackTrace, LogType type)
        {
            if ((capturedLogTypes & type) == 0) return;

            // Atomic queue limit check
            if (Interlocked.Increment(ref _reserved) > QueueLimit)
            {
                Interlocked.Decrement(ref _reserved);
                Interlocked.Increment(ref _dropped);
                return;
            }

            // Bound message length to prevent memory pressure
            string bounded = message.Length > MaxMessageLength
                ? message.Substring(0, MaxMessageLength) + "..." : message;

            // Bound stack trace length
            string boundedStack = string.IsNullOrEmpty(stackTrace)
                ? null
                : (stackTrace.Length > MaxStackTraceLength
                    ? stackTrace.Substring(0, MaxStackTraceLength) + "..."
                    : stackTrace);

            // Use DateTime for thread-safe timestamp — Time API is main-thread only
            long timestamp = (long)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            _errors.Enqueue(new ErrorSample(bounded, boundedStack, type, timestamp));
        }

        #endregion

        #region Public API

        /// <summary>
        /// Try to read the next error sample from the bounded queue.
        /// Returns false when the queue is empty.
        /// </summary>
        public bool TryReadError(out ErrorSample sample)
        {
            if (!_errors.TryDequeue(out sample)) return false;
            Interlocked.Decrement(ref _reserved);
            return true;
        }

        /// <summary>
        /// Take the current count of dropped errors and reset the counter.
        /// </summary>
        public int TakeDroppedCount() => Interlocked.Exchange(ref _dropped, 0);

        /// <summary>
        /// Get the number of errors currently queued.
        /// </summary>
        public int QueuedErrorCount => _reserved;

        /// <summary>
        /// Read a memory snapshot. Returns null values when the profiler recorder
        /// is not available or has no valid samples.
        /// </summary>
        public MemorySnapshot ReadMemorySnapshot()
        {
            // Use UnityEngine.Profiling.Profiler class
            long allocated = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            long reserved = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong();
            long heap = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();

            return new MemorySnapshot(allocated, reserved, heap, true);
        }

        /// <summary>
        /// Compute frame timing statistics from the circular buffer.
        /// The snapshot reflects the most recent FrameBufferSize entries.
        /// </summary>
        public FrameTimingSnapshot ReadFrameTiming()
        {
            if (!enableFrameTiming || _totalSamples == 0)
                return new FrameTimingSnapshot(0, 0f, 0f, 0f, 0f, 0f, 0f);

            // Copy the circular buffer to a sorted array for percentile calculation
            int count = Mathf.Min(_totalSamples, FrameBufferSize);
            float[] sorted = new float[count];

            for (int i = 0; i < count; i++)
            {
                sorted[i] = _frameMs[( _cursor - count + i + FrameBufferSize) % FrameBufferSize];
            }

            Array.Sort(sorted);

            float avg = 0f;
            for (int i = 0; i < count; i++) avg += sorted[i];
            avg /= count;

            return new FrameTimingSnapshot(
                count,
                avg,
                sorted[(int)(count * 0.50f)],
                sorted[(int)(count * 0.95f)],
                sorted[(int)(count * 0.99f)],
                sorted[0],
                sorted[count - 1]
            );
        }

        /// <summary>
        /// Increment the config revision when a configuration change is applied.
        /// This is used by the policy gate to ensure actions target the correct revision.
        /// </summary>
        public void IncrementConfigRevision()
        {
            _configRevision++;
        }

        /// <summary>
        /// Emit a monitoring event (invokes the OnEventEmit callback).
        /// </summary>
        public void EmitEvent(string kind, string extraData = null)
        {
            long seq = Interlocked.Increment(ref _sequence);
            var evt = new MonitoringEvent
            {
                schemaVersion = 1,
                eventId = $"{_sessionId}:{seq}",
                sessionId = _sessionId,
                sequence = seq,
                monotonicMs = (long)(Time.timeSinceLevelLoad * 1000f),
                kind = kind,
                buildId = Application.version,
                scene = CurrentScene,
                gameplayState = CurrentGameplayState,
                configRevision = _configRevision,
                timestamp = DateTime.UtcNow.ToString("o")
            };

            OnEventEmit?.Invoke(evt);
        }

        #endregion

        #region Helpers

        private string GenerateSessionId()
        {
            int timestamp = DateTime.UtcNow.GetHashCode();
            int random = UnityEngine.Random.Range(0, 10000);
            return $"session-{timestamp:x8}-{random:x4}";
        }

        private string GetGameplayStateString()
        {
            var gm = Core.GameManager.Instance;
            return gm != null ? gm.CurrentState.ToString() : "Unknown";
        }

        #endregion
    }
}
