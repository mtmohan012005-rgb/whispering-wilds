using System;
using System.Collections;
using Process = System.Diagnostics.Process;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using WhisperingWilds.Core;

namespace WhisperingWilds.Profiling
{
    [Serializable]
    public struct BenchmarkResult
    {
        public string sceneName;
        public string qualityPreset;
        public float durationSeconds;
        public float averageFPS;
        public float minFPS;
        public float maxFPS;
        public float onePercentLowFPS;
        public float averageFrameTimeMS;
        public float p95FrameTimeMS;
        public float p99FrameTimeMS;
        public int hitchCount;
        public float hitchFrameTimeThresholdMS;
        public float averageCPUFrameTimeMS;
        public float averageGPUFrameTimeMS;
        public bool gpuTimingAvailable;
        public float averageCPURenderThreadFrameTimeMS;
        public long peakAllocatedMemoryMB;
        public long peakProcessWorkingSetMB;
        public long unityTotalReservedMemoryMB;
        public float sceneLoadTimeSeconds;
        public int totalFramesSampled;
        public string timestamp;
        // Standalone build metadata (populated when running outside the Editor)
        public string platform;
        public string graphicsDeviceName;
        public string graphicsDeviceVersion;
        public int graphicsMemoryMB;
        public int systemMemoryMB;
        public string cpuType;
        public int processorCount;
    }

    /// <summary>
    /// Automated performance benchmarking engine measuring frame consistency,
    /// 1% low pacing, and heap allocations across stress regions for QA reports.
    /// </summary>
    [DisallowMultipleComponent]
    public class PerformanceBenchmarkManager : MonoBehaviour
    {
        public static PerformanceBenchmarkManager Instance { get; private set; }

        [Header("Benchmark Parameters")]
        [SerializeField] private float benchmarkDurationSeconds = 15.0f;
        [SerializeField] private bool autoStartOnLoad = false;

        /// <summary>Whether this benchmark manager auto-starts on scene load. Only true in WW_Benchmark_* scenes when set explicitly.</summary>
        public bool AutoStartOnLoad
        {
            get => autoStartOnLoad;
            set => autoStartOnLoad = value;
        }

        public bool IsBenchmarking { get; private set; } = false;
        public BenchmarkResult LastResult { get; private set; }

        public event Action<BenchmarkResult> OnBenchmarkCompleted;

        private List<float> frameTimes = new List<float>(3600);
        private readonly List<double> cpuFrameTimes = new List<double>(3600);
        private readonly List<double> gpuFrameTimes = new List<double>(3600);
        private readonly List<double> cpuRenderThreadFrameTimes = new List<double>(3600);
        private readonly FrameTiming[] frameTimingBuffer = new FrameTiming[1];
        private const float HitchFrameTimeThresholdMS = 50f;
        private float lastSceneLoadTimeSeconds;
        private float sceneLoadStartedAtRealtime;

        // Standalone build command-line state
        private static string s_requestedSceneFilter;
        private static string s_customReportPath;
        private static bool s_standaloneAutoStart;

        // Auto-quit state (triggered by -quitAfterBenchmark flag)
        private bool quitAfterBenchmark;
        private bool isQuitting;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // Destroy only the duplicate component. Destroy(gameObject) here would take
                // every sibling manager on the shared '--- MANAGERS ---' object with it.
                Destroy(this);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // STEP 26 §21: QA-only duration override. Environment-variable gated so retail
            // players always run the authored scene duration. Ignored below 5s to prevent
            // accidental stubbed runs.
            string durationArg = System.Environment.GetEnvironmentVariable("WW_BENCHMARK_SECONDS");
            if (!string.IsNullOrEmpty(durationArg)
                && float.TryParse(durationArg, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float parsedDuration)
                && parsedDuration >= 5f)
            {
                benchmarkDurationSeconds = parsedDuration;
            }

            // Parse standalone build command-line arguments for automated benchmarking.
            // Supported flags:
            //   --benchmark [sceneName]   : auto-start benchmark when the matching scene loads
            //   --benchmark-duration N    : override benchmark duration in seconds (min 5)
            //   --benchmark-quality N     : override quality tier (0=VeryLow, 1=Low, 2=Medium, 3=High, 4=Ultra)
            //   --benchmark-out [path]    : custom output path for PERFORMANCE_TELEMETRY.json
            ParseCommandLineArgs();

            // Read the optional -quitAfterBenchmark flag separately.
            ReadQuitArgument();
        }

        /// <summary>
        /// Parses command-line arguments for standalone build benchmark automation.
        /// Call once during Awake to populate static state before any scene loads.
        /// </summary>
        private void ParseCommandLineArgs()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                string arg = args[i].ToLowerInvariant();

                if (arg == "--benchmark")
                {
                    s_requestedSceneFilter = args[i + 1];
                    s_standaloneAutoStart = true;
                    Debug.Log($"[PerformanceBenchmarkManager] CLI: benchmark scene filter set to '{s_requestedSceneFilter}'");
                }
                else if (arg == "--benchmark-duration")
                {
                    if (float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float dur) && dur >= 5f)
                    {
                        benchmarkDurationSeconds = dur;
                        Debug.Log($"[PerformanceBenchmarkManager] CLI: benchmark duration set to {dur}s");
                    }
                }
                else if (arg == "--benchmark-quality")
                {
                    if (int.TryParse(args[i + 1], out int quality))
                    {
                        PlayerPrefs.SetInt("WW_QualityTier", Mathf.Clamp(quality, 0, 5));
                        PlayerPrefs.Save();
                        Debug.Log($"[PerformanceBenchmarkManager] CLI: quality tier set to {quality}");
                    }
                }
                else if (arg == "--benchmark-out")
                {
                    s_customReportPath = args[i + 1];
                    Debug.Log($"[PerformanceBenchmarkManager] CLI: custom report path set to '{s_customReportPath}'");
                }
            }
        }

        /// <summary>
        /// Returns true if the current active scene matches the --benchmark CLI filter.
        /// </summary>
        private bool ShouldBenchmarkCurrentScene()
        {
            if (!s_standaloneAutoStart) return false;
            string currentScene = SceneManager.GetActiveScene().name;

            if (string.IsNullOrEmpty(s_requestedSceneFilter))
                return currentScene.StartsWith("WW_Benchmark_");

            // Support both exact match and partial match (e.g. "Chennai" matches "WW_Benchmark_Chennai")
            return currentScene == s_requestedSceneFilter
                || currentScene.Contains(s_requestedSceneFilter);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            lastSceneLoadTimeSeconds = Time.realtimeSinceStartup - sceneLoadStartedAtRealtime;

            // Safety guard: if a non-benchmark scene loads while we're benchmarking, abort immediately.
            bool isBenchmarkScene = scene.name.StartsWith("WW_Benchmark_");
            if (IsBenchmarking && !isBenchmarkScene)
            {
                StopAllCoroutines();
                IsBenchmarking = false;
                Debug.LogWarning($"[PerformanceBenchmarkManager] Benchmark aborted - non-benchmark scene loaded: {scene.name}");
            }
        }

        private void Start()
        {
            // autoStartOnLoad is intentionally NOT checked here.
            // Benchmark scenes use BenchmarkSceneBootstrapper with BenchmarkSessionFlag.
            // This prevents accidental benchmark runs during normal gameplay.
            if (autoStartOnLoad)
            {
                Debug.LogWarning("[PerformanceBenchmarkManager] autoStartOnLoad is TRUE - this should only be set in dedicated benchmark sessions, not in production scenes.");
                StartBenchmark();
                return;
            }

            // Standalone build: if --benchmark CLI flag was passed, load the benchmark scene.
            if (s_standaloneAutoStart && !string.IsNullOrEmpty(s_requestedSceneFilter))
            {
                string targetScene = "WW_Benchmark_" + s_requestedSceneFilter;
                Debug.Log($"[PerformanceBenchmarkManager] Standalone auto-start: loading benchmark scene '{targetScene}'...");
                sceneLoadStartedAtRealtime = Time.realtimeSinceStartup;
                BenchmarkSessionFlag.Activate();
                UnityEngine.SceneManagement.SceneManager.LoadScene(targetScene);
                return;
            }

            // Standalone build: auto-start if --benchmark CLI flag matches the current scene.
            if (ShouldBenchmarkCurrentScene())
            {
                Debug.Log("[PerformanceBenchmarkManager] Standalone auto-start: scene matches --benchmark filter. Starting benchmark...");
                StartBenchmark();
            }
        }

        public void StartBenchmark()
        {
            if (IsBenchmarking) return;
            StartCoroutine(RunBenchmarkRoutine());
        }

        private IEnumerator RunBenchmarkRoutine()
        {
            IsBenchmarking = true;
            frameTimes.Clear();
            cpuFrameTimes.Clear();
            gpuFrameTimes.Clear();
            cpuRenderThreadFrameTimes.Clear();

            // Warm up 1 second
            yield return new WaitForSecondsRealtime(1.0f);

            float elapsed = 0f;
            long peakMemory = 0;
            long peakProcessWorkingSetMB = 0;
            int hitchCount = 0;

            while (elapsed < benchmarkDurationSeconds)
            {
                float dt = Time.unscaledDeltaTime;
                float frameTimeMS = dt * 1000f;
                frameTimes.Add(dt);
                elapsed += dt;
                if (frameTimeMS >= HitchFrameTimeThresholdMS) hitchCount++;

                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, frameTimingBuffer) > 0)
                {
                    FrameTiming timing = frameTimingBuffer[0];
                    if (timing.cpuFrameTime > 0f) cpuFrameTimes.Add(timing.cpuFrameTime);
                    if (timing.gpuFrameTime > 0f) gpuFrameTimes.Add(timing.gpuFrameTime);
                    if (timing.cpuRenderThreadFrameTime > 0f) cpuRenderThreadFrameTimes.Add(timing.cpuRenderThreadFrameTime);
                }

                long currentMem = Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
                if (currentMem > peakMemory) peakMemory = currentMem;

                Process currentProcess = Process.GetCurrentProcess();
                long currentWorkingSetMB = currentProcess.WorkingSet64 / (1024 * 1024);
                if (currentWorkingSetMB > peakProcessWorkingSetMB) peakProcessWorkingSetMB = currentWorkingSetMB;

                yield return null;
            }

            IsBenchmarking = false;

            // Calculate metrics
            float sumDt = 0f;
            float maxDt = float.MinValue;
            float minDt = float.MaxValue;

            for (int i = 0; i < frameTimes.Count; i++)
            {
                float dt = frameTimes[i];
                sumDt += dt;
                if (dt > maxDt) maxDt = dt;
                if (dt < minDt) minDt = dt;
            }

            float avgDt = sumDt / frameTimes.Count;
            float avgFps = 1.0f / avgDt;
            float minFps = 1.0f / maxDt;
            float maxFps = 1.0f / minDt;

            // 1% Low + frame-time percentiles calculation
            List<float> sortedTimes = new List<float>(frameTimes);
            List<float> sortedFrameTimesMS = new List<float>(frameTimes.Count);
            for (int i = 0; i < frameTimes.Count; i++) sortedFrameTimesMS.Add(frameTimes[i] * 1000f);
            sortedTimes.Sort();
            sortedFrameTimesMS.Sort();

            int lastIndex = sortedTimes.Count - 1;
            int onePercentIndex = Mathf.Clamp(Mathf.RoundToInt(sortedTimes.Count * 0.99f), 0, lastIndex);
            int p95Index = Mathf.Clamp(Mathf.RoundToInt(sortedFrameTimesMS.Count * 0.95f), 0, lastIndex);
            int p99Index = Mathf.Clamp(Mathf.RoundToInt(sortedFrameTimesMS.Count * 0.99f), 0, lastIndex);
            float onePercentLowFps = 1.0f / sortedTimes[onePercentIndex];
            float p95FrameTimeMS = sortedFrameTimesMS[p95Index];
            float p99FrameTimeMS = sortedFrameTimesMS[p99Index];

            float averageCPUFrameTimeMS = cpuFrameTimes.Count > 0 ? (float)cpuFrameTimes.Average() : avgDt * 1000f;
            float averageGPUFrameTimeMS = gpuFrameTimes.Count > 0 ? (float)gpuFrameTimes.Average() : 0f;
            float averageCPURenderThreadFrameTimeMS = cpuRenderThreadFrameTimes.Count > 0 ? (float)cpuRenderThreadFrameTimes.Average() : 0f;
            bool gpuTimingAvailable = gpuFrameTimes.Count > 0 && gpuFrameTimes.Max() > 0f;

            BenchmarkResult result = new BenchmarkResult
            {
                sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                qualityPreset = QualitySettings.names[QualitySettings.GetQualityLevel()],
                durationSeconds = benchmarkDurationSeconds,
                averageFPS = avgFps,
                minFPS = minFps,
                maxFPS = maxFps,
                onePercentLowFPS = onePercentLowFps,
                averageFrameTimeMS = avgDt * 1000f,
                p95FrameTimeMS = p95FrameTimeMS,
                p99FrameTimeMS = p99FrameTimeMS,
                hitchCount = hitchCount,
                hitchFrameTimeThresholdMS = HitchFrameTimeThresholdMS,
                averageCPUFrameTimeMS = averageCPUFrameTimeMS,
                averageGPUFrameTimeMS = averageGPUFrameTimeMS,
                gpuTimingAvailable = gpuTimingAvailable,
                averageCPURenderThreadFrameTimeMS = averageCPURenderThreadFrameTimeMS,
                peakAllocatedMemoryMB = peakMemory,
                peakProcessWorkingSetMB = peakProcessWorkingSetMB,
                unityTotalReservedMemoryMB = Profiler.GetTotalReservedMemoryLong() / (1024 * 1024),
                sceneLoadTimeSeconds = lastSceneLoadTimeSeconds,
                totalFramesSampled = frameTimes.Count,
                timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss UTC"),
                // Hardware metadata for standalone builds
                platform = Application.platform.ToString(),
                graphicsDeviceName = SystemInfo.graphicsDeviceName,
                graphicsDeviceVersion = SystemInfo.graphicsDeviceVersion,
                graphicsMemoryMB = SystemInfo.graphicsMemorySize,
                systemMemoryMB = SystemInfo.systemMemorySize,
                cpuType = SystemInfo.processorType,
                processorCount = SystemInfo.processorCount
            };

            LastResult = result;
            WriteBenchmarkReport(result);
            OnBenchmarkCompleted?.Invoke(result);

            Debug.Log($"<color=#00FF99><b>[Benchmark Complete]</b></color> Scene: {result.sceneName} | Avg FPS: {result.averageFPS:F1} | 1% Low: {result.onePercentLowFPS:F1} | FrameTime: {result.averageFrameTimeMS:F2}ms | Peak RAM: {result.peakAllocatedMemoryMB} MB");

            // If -quitAfterBenchmark was passed, close the application after a brief delay
            // to allow pending file writes and logs to flush.
            QuitAfterBenchmark();
        }

        /// <summary>
        /// Reads the -quitAfterBenchmark command-line flag.
        /// Call once during Awake.
        /// </summary>
        private void ReadQuitArgument()
        {
            foreach (string arg in System.Environment.GetCommandLineArgs())
            {
                if (arg.Equals("-quitAfterBenchmark", StringComparison.OrdinalIgnoreCase))
                {
                    quitAfterBenchmark = true;
                    Debug.Log("[PerformanceBenchmarkManager] CLI: -quitAfterBenchmark detected. Application will close after benchmark.");
                    break;
                }
            }
        }

        /// <summary>
        /// Triggers the delayed quit coroutine after benchmark results have been saved.
        /// Call immediately after WriteBenchmarkReport() succeeds.
        /// </summary>
        private void QuitAfterBenchmark()
        {
            if (quitAfterBenchmark && !isQuitting)
            {
                StartCoroutine(QuitAfterSave());
            }
        }

        private IEnumerator QuitAfterSave()
        {
            isQuitting = true;

            // Give pending file writes and logs time to complete.
            yield return new WaitForSecondsRealtime(1f);

            Debug.Log("[Benchmark] Benchmark complete. Closing application.");

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit(0);
#endif
        }

        private void WriteBenchmarkReport(BenchmarkResult result)
        {
            try
            {
                // Prefer custom CLI path, then persistent data path (standalone-safe),
                // and fall back to SaveSystem directory as a last resort.
                string path;
                if (!string.IsNullOrEmpty(s_customReportPath))
                {
                    path = s_customReportPath;
                }
                else
                {
                    // Application.persistentDataPath is always writable on standalone builds
                    // and avoids permission issues that SaveSystem.SaveDirectory may encounter.
                    string persistentDir = Application.persistentDataPath;
                    if (!Directory.Exists(persistentDir))
                        Directory.CreateDirectory(persistentDir);

                    // Append timestamp to filename so repeated runs never overwrite each other.
                    // Format: PERFORMANCE_TELEMETRY_2026-11-07_06-59-00.json
                    string timestampSuffix = DateTime.UtcNow.ToString("yyyy-MM-dd_HH-mm-ss");
                    path = Path.Combine(persistentDir, $"PERFORMANCE_TELEMETRY_{timestampSuffix}.json");
                }

                // Ensure parent directory exists for custom paths
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string json = JsonUtility.ToJson(result, true);
                File.WriteAllText(path, json);
                Debug.Log($"[Benchmark] Report written to {path}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Benchmark] Could not export JSON log: {ex.Message}");
            }
        }
    }
}
