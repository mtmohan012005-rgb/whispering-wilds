using System;
using System.Collections;
using Process = System.Diagnostics.Process;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using WhisperingWilds.Core;
using WhisperingWilds.Quality;
using WhisperingWilds.World;

namespace WhisperingWilds.Profiling
{
    [Serializable]
    public struct BenchmarkResult
    {
        public string sceneName;
        public string qualityPreset;
        public float durationSeconds;
        public float requestedDurationSeconds;
        public float warmupSeconds;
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
        public string gpuTimingStatus;
        public string gpuTimingSource;
        public bool cpuTimingAvailable;
        public string cpuTimingSource;
        public bool cpuRenderThreadTimingAvailable;
        public float averageCPURenderThreadFrameTimeMS;
        public long peakAllocatedMemoryMB;
        public long peakProcessWorkingSetMB;
        public long peakPrivateMemoryMB;
        public long peakPagefileMemoryMB;
        public bool processMemoryAvailable;
        public int processMemorySamples;
        public string processMemorySource;
        public string processMemoryLastError;
        public long currentWorkingSetMB;
        public long currentPrivateMemoryMB;
        public long currentPagedMemoryMB;
        public int processId;
        public string processName;
        public long unityTotalReservedMemoryMB;
        public long peakUnityTotalReservedMemoryMB;
        public float sceneLoadTimeSeconds;
        public int totalFramesSampled;
        public string timestamp;
        // Actual display / render-target configuration measured in this process.
        public int screenWidth;
        public int screenHeight;
        public int nativeScreenWidth;
        public int nativeScreenHeight;
        public int renderedWidth;
        public int renderedHeight;
        public float renderScale;
        public float renderScaleX;
        public float renderScaleY;
        public float requestedRenderScale;
        public int requestedScreenWidth;
        public int requestedScreenHeight;
        public bool benchmarkResolutionApplied;
        public bool controlledBenchmark;
        public bool dynamicResolutionSuspended;
        public bool uncappedDiagnostic;
        public bool fullGameplayBenchmark;
        public int targetFrameRate;
        public int vSyncCount;
        public bool fullScreen;
        public string fullScreenMode;
        public string qualityTier;
        // Standalone build metadata (populated when running outside the Editor)
        public string platform;
        public string graphicsDeviceName;
        public string graphicsDeviceVersion;
        public int graphicsMemoryMB;
        public int systemMemoryMB;
        public string cpuType;
        public int processorCount;
        // Unity GPU memory capacity, when measurable; current GPU usage is intentionally not fabricated.
        public int gpuMemoryTotalMB;
        public bool gpuMemoryUsageAvailable;
        public string gpuMemorySource;
        public bool sceneLoadTimeMeasured;
        public string sceneLoadTimeStatus;
        public string sceneLoadTimeSource;
        public string sceneLoadRegionId;
        public bool fullGameplaySceneLoadTiming;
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

        public float SceneLoadTimeSeconds => sceneLoadTimeMeasured ? lastSceneLoadTimeSeconds : 0f;
        public bool SceneLoadTimeMeasured => sceneLoadTimeMeasured;
        public string SceneLoadTimeStatus => sceneLoadTimeMeasured ? "measured" : "unsupported";
        public string SceneLoadTimeSource => sceneLoadTimeMeasured ? "regional-transition-start-end" : "unsupported";
        public string SceneLoadRegionId => sceneLoadRegionId;

        public event Action<BenchmarkResult> OnBenchmarkCompleted;

        private List<float> frameTimes = new List<float>(3600);
        private readonly List<double> cpuFrameTimes = new List<double>(3600);
        private readonly List<double> gpuFrameTimes = new List<double>(3600);
        private readonly List<double> cpuRenderThreadFrameTimes = new List<double>(3600);
        private readonly FrameTiming[] frameTimingBuffer = new FrameTiming[1];
        private const float HitchFrameTimeThresholdMS = 50f;
        private float lastSceneLoadTimeSeconds;
        private float sceneLoadStartedAtRealtime;
        private bool sceneLoadTimeMeasured;
        private bool sceneLoadStarted;
        private bool regionalTransitionActive;
        private string sceneLoadRegionId = string.Empty;

        private struct ProcessMemorySnapshot
        {
            public bool available;
            public long workingSetMB;
            public long peakWorkingSetMB;
            public long privateMemoryMB;
            public long pagedMemoryMB;
            public long peakPagedMemoryMB;
            public string source;
            public string error;
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        private struct NativeProcessMemoryCounters
        {
            public uint cb;
            public uint PageFaultCount;
            public UIntPtr PeakWorkingSetSize;
            public UIntPtr WorkingSetSize;
            public UIntPtr QuotaPeakPagedPoolUsage;
            public UIntPtr QuotaPagedPoolUsage;
            public UIntPtr QuotaPeakNonPagedPoolUsage;
            public UIntPtr QuotaNonPagedPoolUsage;
            public UIntPtr PagefileUsage;
            public UIntPtr PeakPagefileUsage;
            public UIntPtr PrivateUsage;
        }

        [DllImport("psapi.dll", EntryPoint = "GetProcessMemoryInfo", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetProcessMemoryInfo(IntPtr process, out NativeProcessMemoryCounters counters, uint size);
#endif

        /// <summary>
        /// Reads OS process memory for the current process. Prefer PSAPI because Unity
        /// Mono does not consistently populate System.Diagnostics.Process memory fields.
        /// Peak working set/pagefile values are Windows-reported; peak private bytes are
        /// additionally tracked as the maximum of our samples by the caller.
        /// </summary>
        private static bool TryReadWindowsProcessMemory(out ProcessMemorySnapshot snapshot)
        {
            snapshot = new ProcessMemorySnapshot { source = "unsupported", error = string.Empty };

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            try
            {
                NativeProcessMemoryCounters counters = new NativeProcessMemoryCounters();
                uint size = (uint)Marshal.SizeOf(typeof(NativeProcessMemoryCounters));
                counters.cb = size;
                // GetCurrentProcess returns the pseudo-handle (HANDLE)-1 for the calling process.
                if (GetProcessMemoryInfo(new IntPtr(-1), out counters, size))
                {
                    snapshot.workingSetMB = ToMB(counters.WorkingSetSize);
                    snapshot.peakWorkingSetMB = ToMB(counters.PeakWorkingSetSize);
                    snapshot.privateMemoryMB = ToMB(counters.PrivateUsage);
                    snapshot.pagedMemoryMB = ToMB(counters.PagefileUsage);
                    snapshot.peakPagedMemoryMB = ToMB(counters.PeakPagefileUsage);
                    snapshot.available = snapshot.workingSetMB > 0 || snapshot.peakWorkingSetMB > 0 || snapshot.privateMemoryMB > 0;
                    if (snapshot.available)
                    {
                        snapshot.source = "Windows PSAPI GetProcessMemoryInfo; PROCESS_MEMORY_COUNTERS_EX";
                        return true;
                    }
                    snapshot.error = "PSAPI succeeded but returned no nonzero memory counters.";
                }
                else
                {
                    snapshot.error = "PSAPI GetProcessMemoryInfo failed with Win32 error " + Marshal.GetLastWin32Error() + ".";
                }
            }
            catch (Exception ex)
            {
                snapshot.error = "PSAPI exception " + ex.GetType().Name + ": " + ex.Message;
            }

            // Cross-runtime fallback for Windows Mono versions with partial PSAPI support.
            try
            {
                Process currentProcess = Process.GetCurrentProcess();
                currentProcess.Refresh();
                snapshot.workingSetMB = ToMB(currentProcess.WorkingSet64);
                snapshot.peakWorkingSetMB = ToMB(currentProcess.PeakWorkingSet64);
                snapshot.privateMemoryMB = ToMB(currentProcess.PrivateMemorySize64);
                snapshot.pagedMemoryMB = ToMB(currentProcess.PagedMemorySize64);
                snapshot.peakPagedMemoryMB = ToMB(currentProcess.PeakPagedMemorySize64);
                snapshot.available = snapshot.workingSetMB > 0 || snapshot.peakWorkingSetMB > 0 || snapshot.privateMemoryMB > 0;
                if (snapshot.available)
                {
                    snapshot.source = "System.Diagnostics.Process.Refresh fallback; Windows OS counters";
                    snapshot.error = string.Empty;
                    return true;
                }
                if (string.IsNullOrEmpty(snapshot.error)) snapshot.error = "No nonzero OS process-memory counters returned.";
            }
            catch (Exception ex)
            {
                snapshot.error += " Process fallback exception " + ex.GetType().Name + ": " + ex.Message;
            }

            snapshot.available = false;
            snapshot.source = "unsupported";
            return false;
#else
            snapshot.error = "Windows process-memory sampling is only available on Windows standalone/editor.";
            return false;
#endif
        }

        private static long ToMB(long bytes) => bytes > 0 ? bytes / (1024L * 1024L) : 0L;
        private static long ToMB(ulong bytes) => (long)(bytes / (1024UL * 1024UL));
        private static long ToMB(UIntPtr bytes) => ToMB(bytes.ToUInt64());

        // Standalone build command-line state
        private static string s_requestedSceneFilter;
        private static string s_customReportPath;
        private static bool s_standaloneAutoStart;
        private static QualityTier s_benchmarkQualityTier = QualityTier.Low;
        private static int s_benchmarkScreenWidth = 1280;
        private static int s_benchmarkScreenHeight = 720;
        private static bool s_benchmarkFullscreen;
        private static bool s_benchmarkUncapped;
        private static bool s_benchmarkFullGameplay;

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
            //   --benchmark-screen-width N  : controlled benchmark width (default 1280)
            //   --benchmark-screen-height N : controlled benchmark height (default 720)
            //   --benchmark-fullscreen      : use fullscreen instead of windowed benchmark mode
            //   --benchmark-uncapped        : diagnostic only; disable VSync and frame cap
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
                        quality = Mathf.Clamp(quality, 0, 5);
                        s_benchmarkQualityTier = (QualityTier)quality;
                        PlayerPrefs.SetInt("WW_QualityTier", quality);
                        PlayerPrefs.Save();
                        Debug.Log($"[PerformanceBenchmarkManager] CLI: quality tier set to {quality}");
                    }
                }
                else if (arg == "--benchmark-out")
                {
                    s_customReportPath = args[i + 1];
                    Debug.Log($"[PerformanceBenchmarkManager] CLI: custom report path set to '{s_customReportPath}'");
                }
                else if (arg == "--benchmark-screen-width")
                {
                    if (int.TryParse(args[i + 1], out int width) && width > 0) s_benchmarkScreenWidth = width;
                }
                else if (arg == "--benchmark-screen-height")
                {
                    if (int.TryParse(args[i + 1], out int height) && height > 0) s_benchmarkScreenHeight = height;
                }
                else if (arg == "--benchmark-fullscreen")
                {
                    s_benchmarkFullscreen = true;
                }
                else if (arg == "--benchmark-uncapped")
                {
                    s_benchmarkUncapped = true;
                }
                else if (arg == "--benchmark-full-gameplay")
                {
                    s_benchmarkFullGameplay = true;
                }
            }

            // `--benchmark-fullscreen` is a flag, not a value-bearing option; check it separately.
            foreach (string arg in args)
            {
                if (arg.Equals("--benchmark-fullscreen", StringComparison.OrdinalIgnoreCase)) s_benchmarkFullscreen = true;
                if (arg.Equals("--benchmark-uncapped", StringComparison.OrdinalIgnoreCase)) s_benchmarkUncapped = true;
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
            SubscribeToRegionalSceneManager();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            UnsubscribeFromRegionalSceneManager();
        }

        private void SubscribeToRegionalSceneManager()
        {
            RegionalSceneManager regional = RegionalSceneManager.Instance;
            if (regional == null) return;
            regional.OnRegionLoadStarted -= OnRegionLoadStarted;
            regional.OnRegionLoadCompleted -= OnRegionLoadCompleted;
            regional.OnRegionLoadFailed -= OnRegionLoadFailed;
            regional.OnRegionLoadStarted += OnRegionLoadStarted;
            regional.OnRegionLoadCompleted += OnRegionLoadCompleted;
            regional.OnRegionLoadFailed += OnRegionLoadFailed;
        }

        private void UnsubscribeFromRegionalSceneManager()
        {
            RegionalSceneManager regional = RegionalSceneManager.Instance;
            if (regional == null) return;
            regional.OnRegionLoadStarted -= OnRegionLoadStarted;
            regional.OnRegionLoadCompleted -= OnRegionLoadCompleted;
            regional.OnRegionLoadFailed -= OnRegionLoadFailed;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            bool isBenchmarkScene = scene.name.StartsWith("WW_Benchmark_");
            SubscribeToRegionalSceneManager();

            // Inner Unity sceneLoaded callbacks NEVER complete a regional transition; only
            // RegionalSceneManager.OnRegionLoadCompleted/OnRegionLoadFailed do. When a regional
            // transition owns the pending start, leave sceneLoadStarted untouched for OnRegionLoadCompleted.
            if (!regionalTransitionActive && sceneLoadStarted && !s_benchmarkFullGameplay)
            {
                // Controlled non-regional scene timing (e.g. WW_Benchmark_*); a valid start is required.
                float now = Time.realtimeSinceStartup;
                bool validPair = now >= sceneLoadStartedAtRealtime;
                lastSceneLoadTimeSeconds = validPair ? now - sceneLoadStartedAtRealtime : 0f;
                sceneLoadTimeMeasured = validPair;
                sceneLoadStarted = false;
                sceneLoadStartedAtRealtime = 0f;
            }

            // Safety guard: if a non-benchmark scene loads while we're benchmarking, abort immediately.
            if (IsBenchmarking && !isBenchmarkScene && !s_benchmarkFullGameplay)
            {
                StopAllCoroutines();
                IsBenchmarking = false;
                Debug.LogWarning($"[PerformanceBenchmarkManager] Benchmark aborted - non-benchmark scene loaded: {scene.name}");
            }
        }

        private void OnRegionLoadStarted(string regionId)
        {
            // Every transition has a fresh, independent pair; never reuse original 00_Boot time.
            sceneLoadStartedAtRealtime = Time.realtimeSinceStartup;
            sceneLoadStarted = true;
            regionalTransitionActive = true;
            sceneLoadTimeMeasured = false;
            lastSceneLoadTimeSeconds = 0f;
            sceneLoadRegionId = regionId ?? string.Empty;
        }

        private void OnRegionLoadCompleted(string regionId)
        {
            float now = Time.realtimeSinceStartup;
            // Valid pair requires BOTH a matched start AND an active regional transition; otherwise unsupported.
            bool validPair = regionalTransitionActive && sceneLoadStarted && now >= sceneLoadStartedAtRealtime;
            lastSceneLoadTimeSeconds = validPair ? now - sceneLoadStartedAtRealtime : 0f;
            sceneLoadTimeMeasured = validPair;
            sceneLoadStarted = false;
            regionalTransitionActive = false;
            sceneLoadStartedAtRealtime = 0f;
            sceneLoadRegionId = regionId ?? sceneLoadRegionId;
        }

        private void OnRegionLoadFailed(string regionId, string error)
        {
            lastSceneLoadTimeSeconds = 0f;
            sceneLoadTimeMeasured = false;
            sceneLoadStarted = false;
            regionalTransitionActive = false;
            sceneLoadStartedAtRealtime = 0f;
            sceneLoadRegionId = regionId ?? string.Empty;
        }

        private void Start()
        {
            SubscribeToRegionalSceneManager();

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
                sceneLoadStarted = true;
                sceneLoadTimeMeasured = false;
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

        private void ApplyControlledBenchmarkSettings()
        {
            // Apply after all scene Start methods have run so display preferences cannot override the controlled test.
            PlayerPrefs.SetInt("WW_QualityTier", (int)s_benchmarkQualityTier);
            PlayerPrefs.Save();
            if (GraphicsPerformanceManager.Instance != null)
            {
                GraphicsPerformanceManager.Instance.ApplyProfile(s_benchmarkQualityTier);
                GraphicsPerformanceManager.Instance.SetUserRenderScale(QualityPresetManager.GetPreset(s_benchmarkQualityTier).renderScale);
            }

            Screen.SetResolution(s_benchmarkScreenWidth, s_benchmarkScreenHeight,
                s_benchmarkFullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed, 0);

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = s_benchmarkUncapped
                ? -1
                : QualityPresetManager.GetPreset(s_benchmarkQualityTier).targetFrameRate;
        }

        private IEnumerator RunBenchmarkRoutine()
        {
            IsBenchmarking = true;
            bool controlledBenchmark = s_standaloneAutoStart || s_benchmarkFullGameplay;
            if (controlledBenchmark)
            {
                ApplyControlledBenchmarkSettings();
                // Resolution and HDRP setup are applied at the next frame; warmup follows before sampling.
                yield return null;
                ApplyControlledBenchmarkSettings();
            }
            frameTimes.Clear();
            cpuFrameTimes.Clear();
            gpuFrameTimes.Clear();
            cpuRenderThreadFrameTimes.Clear();

            // Warm up 1 second
            yield return new WaitForSecondsRealtime(1.0f);

            float elapsed = 0f;
            long peakMemory = 0;
            long peakProcessWorkingSetMB = 0;
            long peakPrivateMemoryMB = 0;
            long peakPagefileMemoryMB = 0;
            long peakUnityTotalReservedMemoryMB = 0;
            int hitchCount = 0;
            int processMemorySamples = 0;
            bool processMemoryAvailable = false;
            long currentWorkingSetMB = 0;
            long currentPrivateMemoryMB = 0;
            long currentPagedMemoryMB = 0;
            string processMemorySource = "unsupported";
            string processMemoryLastError = string.Empty;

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
                long currentReservedMB = Profiler.GetTotalReservedMemoryLong() / (1024 * 1024);
                if (currentReservedMB > peakUnityTotalReservedMemoryMB) peakUnityTotalReservedMemoryMB = currentReservedMB;

                if (TryReadWindowsProcessMemory(out ProcessMemorySnapshot processMemory))
                {
                    processMemoryAvailable = true;
                    processMemorySamples++;
                    processMemorySource = processMemory.source;
                    processMemoryLastError = string.Empty;
                    peakProcessWorkingSetMB = Math.Max(peakProcessWorkingSetMB, Math.Max(processMemory.workingSetMB, processMemory.peakWorkingSetMB));
                    peakPrivateMemoryMB = Math.Max(peakPrivateMemoryMB, processMemory.privateMemoryMB);
                    peakPagefileMemoryMB = Math.Max(peakPagefileMemoryMB, processMemory.peakPagedMemoryMB);
                    currentWorkingSetMB = processMemory.workingSetMB;
                    currentPrivateMemoryMB = processMemory.privateMemoryMB;
                    currentPagedMemoryMB = processMemory.pagedMemoryMB;
                }
                else
                {
                    processMemoryLastError = processMemory.error;
                }

                yield return null;
            }

            IsBenchmarking = false;

            long reservedAtEndMB = Profiler.GetTotalReservedMemoryLong() / (1024 * 1024);
            peakUnityTotalReservedMemoryMB = Math.Max(peakUnityTotalReservedMemoryMB, reservedAtEndMB);
            if (TryReadWindowsProcessMemory(out ProcessMemorySnapshot finalProcessMemory))
            {
                processMemoryAvailable = true;
                processMemorySamples++;
                processMemorySource = finalProcessMemory.source;
                processMemoryLastError = string.Empty;
                peakProcessWorkingSetMB = Math.Max(peakProcessWorkingSetMB, Math.Max(finalProcessMemory.workingSetMB, finalProcessMemory.peakWorkingSetMB));
                peakPrivateMemoryMB = Math.Max(peakPrivateMemoryMB, finalProcessMemory.privateMemoryMB);
                peakPagefileMemoryMB = Math.Max(peakPagefileMemoryMB, finalProcessMemory.peakPagedMemoryMB);
                currentWorkingSetMB = finalProcessMemory.workingSetMB;
                currentPrivateMemoryMB = finalProcessMemory.privateMemoryMB;
                currentPagedMemoryMB = finalProcessMemory.pagedMemoryMB;
            }
            else
            {
                processMemoryLastError = finalProcessMemory.error;
            }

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
            bool cpuTimingAvailable = cpuFrameTimes.Count > 0;
            bool cpuRenderThreadTimingAvailable = cpuRenderThreadFrameTimes.Count > 0;
            string gpuTimingStatus = gpuTimingAvailable ? "available" : "unsupported";
            string cpuTimingSource = cpuTimingAvailable ? "Unity.FrameTimingManager.cpuFrameTime" : "wall-frame-time fallback; CPU time unsupported";

            Camera benchmarkCamera = Camera.main;
            int renderedWidth = benchmarkCamera != null ? benchmarkCamera.scaledPixelWidth : Screen.width;
            int renderedHeight = benchmarkCamera != null ? benchmarkCamera.scaledPixelHeight : Screen.height;
            int fullWidth = benchmarkCamera != null ? benchmarkCamera.pixelWidth : Screen.width;
            int fullHeight = benchmarkCamera != null ? benchmarkCamera.pixelHeight : Screen.height;
            float renderScaleX = fullWidth > 0 ? renderedWidth / (float)fullWidth : 1f;
            float renderScaleY = fullHeight > 0 ? renderedHeight / (float)fullHeight : 1f;
            float requestedRenderScale = GraphicsPerformanceManager.Instance != null
                ? GraphicsPerformanceManager.Instance.CurrentRenderScale
                : 1f;
            bool benchmarkResolutionApplied = !controlledBenchmark
                || (Screen.width == s_benchmarkScreenWidth && Screen.height == s_benchmarkScreenHeight);

            Process currentProcess = Process.GetCurrentProcess();
            currentProcess.Refresh();

            BenchmarkResult result = new BenchmarkResult
            {
                sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                qualityPreset = QualitySettings.names[QualitySettings.GetQualityLevel()],
                durationSeconds = elapsed,
                requestedDurationSeconds = benchmarkDurationSeconds,
                warmupSeconds = 1.0f,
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
                gpuTimingStatus = gpuTimingStatus,
                gpuTimingSource = gpuTimingAvailable ? "Unity.FrameTimingManager.gpuFrameTime" : "unsupported",
                cpuTimingAvailable = cpuTimingAvailable,
                cpuTimingSource = cpuTimingSource,
                cpuRenderThreadTimingAvailable = cpuRenderThreadTimingAvailable,
                averageCPURenderThreadFrameTimeMS = averageCPURenderThreadFrameTimeMS,
                peakAllocatedMemoryMB = peakMemory,
                peakProcessWorkingSetMB = peakProcessWorkingSetMB,
                peakPrivateMemoryMB = peakPrivateMemoryMB,
                peakPagefileMemoryMB = peakPagefileMemoryMB,
                processMemoryAvailable = processMemoryAvailable,
                processMemorySamples = processMemorySamples,
                processMemorySource = processMemoryAvailable ? processMemorySource : "unsupported",
                processMemoryLastError = processMemoryLastError,
                currentWorkingSetMB = currentWorkingSetMB,
                currentPrivateMemoryMB = currentPrivateMemoryMB,
                currentPagedMemoryMB = currentPagedMemoryMB,
                processId = currentProcess.Id,
                processName = currentProcess.ProcessName,
                unityTotalReservedMemoryMB = reservedAtEndMB,
                peakUnityTotalReservedMemoryMB = peakUnityTotalReservedMemoryMB,
                sceneLoadTimeSeconds = sceneLoadTimeMeasured ? lastSceneLoadTimeSeconds : 0f,
                sceneLoadTimeMeasured = sceneLoadTimeMeasured,
                sceneLoadTimeStatus = sceneLoadTimeMeasured ? "measured" : "unsupported",
                sceneLoadTimeSource = sceneLoadTimeMeasured
                    ? (s_benchmarkFullGameplay
                        ? "RegionalSceneManager.OnRegionLoadStarted -> OnRegionLoadCompleted for this transition; includes save/additive load/spawn/unload/cleanup"
                        : "SceneManager sceneLoadStartedAtRealtime -> sceneLoaded for this scene")
                    : "unsupported: valid per-transition start/end pair missing",
                sceneLoadRegionId = sceneLoadRegionId,
                fullGameplaySceneLoadTiming = s_benchmarkFullGameplay,
                totalFramesSampled = frameTimes.Count,
                timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss UTC"),
                // Actual display / render-target configuration measured in this process.
                screenWidth = Screen.width,
                screenHeight = Screen.height,
                nativeScreenWidth = Screen.currentResolution.width,
                nativeScreenHeight = Screen.currentResolution.height,
                renderedWidth = renderedWidth,
                renderedHeight = renderedHeight,
                renderScale = renderScaleX,
                renderScaleX = renderScaleX,
                renderScaleY = renderScaleY,
                requestedRenderScale = requestedRenderScale,
                requestedScreenWidth = controlledBenchmark ? s_benchmarkScreenWidth : Screen.width,
                requestedScreenHeight = controlledBenchmark ? s_benchmarkScreenHeight : Screen.height,
                benchmarkResolutionApplied = benchmarkResolutionApplied,
                controlledBenchmark = controlledBenchmark,
                dynamicResolutionSuspended = GraphicsPerformanceManager.Instance != null && GraphicsPerformanceManager.Instance.UserRenderScaleOverride.HasValue,
                uncappedDiagnostic = s_benchmarkUncapped,
                fullGameplayBenchmark = s_benchmarkFullGameplay,
                targetFrameRate = Application.targetFrameRate,
                vSyncCount = QualitySettings.vSyncCount,
                fullScreen = Screen.fullScreen,
                fullScreenMode = Screen.fullScreenMode.ToString(),
                qualityTier = GraphicsPerformanceManager.Instance != null ? GraphicsPerformanceManager.Instance.CurrentTier.ToString() : QualitySettings.names[QualitySettings.GetQualityLevel()],
                // Hardware metadata for standalone builds
                platform = Application.platform.ToString(),
                graphicsDeviceName = SystemInfo.graphicsDeviceName,
                graphicsDeviceVersion = SystemInfo.graphicsDeviceVersion,
                graphicsMemoryMB = SystemInfo.graphicsMemorySize,
                systemMemoryMB = SystemInfo.systemMemorySize,
                cpuType = SystemInfo.processorType,
                processorCount = SystemInfo.processorCount,
                // Unity GPU memory capacity, when measurable; current GPU usage is intentionally not fabricated.
                gpuMemoryTotalMB = SystemInfo.graphicsMemorySize,
                gpuMemoryUsageAvailable = false,
                gpuMemorySource = "Unity SystemInfo.graphicsMemorySize capacity only; GPU usage unsupported"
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
