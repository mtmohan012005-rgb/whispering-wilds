# M8.3 Performance Measurement and Bottleneck Investigation

**Status:** technical M8.3 candidate verified; performance acceptance **PENDING**  
**Date:** 2026-12-04 UTC  
**Branch:** `feature/m8.3-performance-measurement`  
**Source commit:** `94061136fab2a87d38e6ed660ed304eff09bd318` (`9406113`)  
**Candidate:** `Builds/M8.3PerformanceWindows/TheWhisperingWilds.exe`  
**Milestone after M8.3:** M9 remains **ON HOLD**. M8 human full-campaign, visual, and audible acceptance remains **PENDING**.

## 1. Executive conclusion

### Technical improvement

M8.3 fixes **measurement correctness**, not gameplay performance:

- Corrected the Windows standalone preprocessor symbol from `UNITY_STANDALONE_WINDOWS` to Unity's actual `UNITY_STANDALONE_WIN`.
- Replaced the nonportable `K32GetProcessMemoryInfo` path with Windows PSAPI `GetProcessMemoryInfo`, a correctly laid-out `PROCESS_MEMORY_COUNTERS_EX`, current-process pseudo-handle `-1`, and a `System.Diagnostics.Process.Refresh` fallback.
- `peakProcessWorkingSetMB=0` is no longer emitted on the verified Windows target. `peakProcessWorkingSetMB` uses Windows `PeakWorkingSetSize`, also tracks the measured samples, and `processMemoryAvailable`, `processMemorySamples`, `processMemorySource`, and `processMemoryLastError` make failure visible.
- Added `peakPrivateMemoryMB` (**maximum sampled** `PrivateUsage`, not a claimed Windows OS peak-private counter), `peakPagefileMemoryMB` (`PeakPagefileUsage`), `currentWorkingSetMB`, `currentPrivateMemoryMB`, `currentPagedMemoryMB`, `peakUnityTotalReservedMemoryMB`, and process ID/name.
- Added actual screen/native/rendered dimensions, `renderScaleX/Y`, requested render scale, actual Unity quality tier, frame cap, VSync, window mode, controlled-benchmark state, and `dynamicResolutionSuspended`.
- Added actual duration, requested duration, one-second warmup, and scene-load measurement provenance.
- Added `cpuTimingAvailable`, `cpuTimingSource`, `cpuRenderThreadTimingAvailable`, `gpuTimingAvailable`, `gpuTimingStatus`, and `gpuTimingSource`. CPU/GPU unavailable values are not silently reported as measured zero; no GPU time is fabricated.
- Added explicit `gpuMemoryUsageAvailable=false`; `gpuMemoryTotalMB` is Unity-reported capacity, not measured GPU memory usage.
- Controlled standalone benchmarks now apply **1280×720 Low**, `PlayerPrefs.WW_QualityTier=1`, no VSync, actual render scale 1.0, Direct3D 11, the existing Low 30 FPS cap, and suspend dynamic resolution only inside benchmark scenes. Normal gameplay adaptation is unchanged.
- Existing `--benchmark-quality` behavior for other tiers remains available; M8.3 evidence uses Low.
- Added a separate `--benchmark-uncapped` diagnostic (`Application.targetFrameRate=-1`, VSync off). **Uncapped results are not normal gameplay claims.**

### Actual performance improvement

**No actual FPS, frame-pacing, GPU, memory, or scene-load performance improvement is claimed.** No gameplay or rendering optimization was made. The only verified improvement is reliable measurement. Small baseline/after deltas in either direction are run-to-run noise unless repeated controlled evidence shows otherwise.

## 2. Controlled measurement protocol

Evidence is in `artifacts/m8.3/`:

- Capped Low: `baseline/`, `after/`
- Uncapped diagnostic: `baseline-uncapped/`, `after-uncapped/`
- Source-built QA baseline and rebuilt after QA binaries; no performance source changes between baseline and after.
- Separate M8.3 production candidate: `Builds/M8.3PerformanceWindows/`
- Standalone logs/reports: `standalone_smoke_qa.txt`, `standalone_smoke_candidate.txt`

Each controlled cell is one scene-process invocation on the same i3-N305 machine. Identical conditions include:

| Condition | Value |
|---|---|
| Unity | `6000.6.3f1`, Windows x64, Direct3D 11 (`force-d3d11`) |
| Quality | `Low`, `WW_QualityTier=1`, `renderScale=1.0`, requested scale 1.0 |
| Resolution | screen **1280×720**, rendered **1280×720**, `scaledPixelWidth/Height` **1280×720**, `renderScaleX=renderScaleY=1.0`; native display **1366×768** |
| Window | `Windowed`, not fullscreen; separate `--benchmark-fullscreen` exists but was not used |
| VSync | `vSyncCount=0` |
| Capped normal run | existing Low `Application.targetFrameRate=30`; no added cap |
| Uncapped diagnostic only | `Application.targetFrameRate=-1`, `uncappedDiagnostic=true`, no frame cap; VSync remains off |
| Dynamic resolution | suspended only in controlled benchmark scenes; actual scale recorded |
| Warmup | 1.0 second real-time before sampling |
| Duration | requested 15 seconds; measured ~15.00–15.02 seconds; exact values in JSON |
| Scene state | fixed authored benchmark scenes, same order; no scene regeneration; no gameplay feature changes |
| Scene order | Chennai → Pichavaram → Thanjavur/Delta → Nilgiris |
| Save/profile | isolated QA `WW_SAVE_DIR`; no production save/auth/Firebase; no multiplayer connection for these four scenes |
| Idle | five seconds between processes; identical baseline/after ordering |
| Thermal | no thermal control; no reliable sensor; **identical thermal state is not proven** |

`WW_Benchmark_Delta` is the existing `WW_Benchmark_Delta.unity` benchmark scene; its output label is **Thanjavur** in this report. It is not a claim that only Thanjavur geometry was measured or that all Thanjavur gameplay was covered.

### Metric definitions

- **Average FPS:** `1 / arithmetic_mean(unscaled frame duration)`.
- **1% low:** reciprocal of the frame duration at the **99th-percentile slow end**, using the implementation's sorted `RoundToInt(count × 0.99)` index. It is not a synthetic FPS and not the same field as P99 frame time.
- **P95/P99:** frame-time percentiles in milliseconds from sorted samples, using `RoundToInt(count × p)` clamped to the valid index. Raw samples are not retained in JSON; full outputs retain all reported values.
- **CPU:** `averageCPUFrameTimeMS` from Unity `FrameTimingManager.cpuFrameTime`. If unavailable, numeric output uses wall-frame fallback **and** `cpuTimingAvailable=false`, `cpuTimingSource="wall-frame-time fallback; CPU time unsupported"`; it is not called measured CPU time. Process CPU utilization is not fabricated.
- **Render thread:** `averageCPURenderThreadFrameTimeMS` from `FrameTimingManager.cpuRenderThreadFrameTime`; `cpuRenderThreadTimingAvailable` must be checked.
- **GPU:** `averageGPUFrameTimeMS` from `FrameTimingManager.gpuFrameTime` in visible standalone Direct3D 11; `gpuTimingAvailable` must be checked. `averageGPUFrameTimeMS=0` with `gpuTimingAvailable=false` means unsupported, not zero GPU cost.
- **RAM:** Unity `Profiler.GetTotalAllocatedMemoryLong`, `Profiler.GetTotalReservedMemoryLong`, and OS process working-set/private/paged measurements. Peaks have distinct sources below.
- **Hitches:** frame duration `>=50 ms`; `hitchFrameTimeThresholdMS=50`.
- **Scene load:** `SceneManager.sceneLoaded - sceneLoadStartedAtRealtime`, `sceneLoadTimeMeasured`, and source. This is callback load time, **not** a complete load-to-first-stable-gameplay or GPU-streaming metric.
- **Actual rendered resolution:** `Camera.scaledPixelWidth/Height`, with full target `Camera.pixelWidth/Height` and `Screen.width/height`, scaled/full scale X/Y. `requestedRenderScale` is separate from actual `renderScale`.

## 3. Controlled capped Low results (1280×720, no VSync, 30 FPS cap)

Values are rounded for readability; source JSON has full precision. `ΔFPS = after - baseline`; a positive delta is not automatically an improvement. CPU/GPU values are average milliseconds per frame. RAM is peak **process working set MB** in the measured sample. Load is scene-callback seconds. `H` = hitch count. `Frames` = total sampled.

| Scene | Avg FPS B → A | ΔFPS | 1% low B → A | P95 ms B → A | P99 ms B → A | CPU ms B → A | GPU ms B → A | RAM MB B → A | Load B → A | H B → A | Frames A |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Chennai | 29.991 → 29.982 | -0.009 | 29.802 → 27.766 | 33.386 → 33.563 | 33.554 → 36.015 | 33.324 → 33.408 | 21.880 → 24.266 | 1,188 → 1,283 | 3.308 → 2.572 | 0 → 0 | 450 |
| Pichavaram | 29.905 → 29.986 | +0.081 | 26.654 → 28.894 | 33.712 → 33.566 | 37.517 → 34.609 | 33.396 → 33.357 | 23.427 → 24.917 | 1,280 → 1,299 | 3.242 → 2.160 | 0 → 0 | 450 |
| Thanjavur/Delta | 29.922 → 29.955 | +0.034 | 28.009 → 28.330 | 33.662 → 33.544 | 35.703 → 35.299 | 33.417 → 33.383 | 24.504 → 22.061 | 1,282 → 1,287 | 2.323 → 2.054 | 0 → 0 | 450 |
| Nilgiris | 29.386 → 29.991 | +0.605 | 25.573 → 28.514 | 34.849 → 33.547 | 39.104 → 35.071 | 34.029 → 33.370 | 25.085 → 23.947 | 1,286 → 1,291 | 2.318 → 2.083 | 2 → 0 | 450 |

### Capped interpretation

- Normal frame time is approximately `33.3 ms`, consistent with the existing **30 FPS Low cap**, not proof of a 60 FPS or uncapped capability.
- Average FPS deltas range from **-0.009 to +0.605 FPS**; 1%-low and percentile deltas are mixed. No gameplay/rendering change supports a causal improvement claim.
- CPU remains approximately `33.3–34.0 ms` in capped runs because scheduling/frame duration is capped; it is not a pure CPU-busy measurement. GPU is available but is **below CPU in these samples**. This does not identify a particular rendering stage as the bottleneck.
- Capped hitch counts are `0 → 0` for Chennai/Pichavaram/Thanjavur and `2 → 0` for Nilgiris. A single after run does not establish hitch improvement.
- Scene-load callback time is separately measured; no after improvement is claimed across all four scenes. Chennai/Pichavaram/Thanjavur/Nilgiris after loads are `2.572/2.160/2.054/2.083 s`; baselines are `3.308/3.242/2.323/2.318 s`. These differences are not proof of a scene-load optimization.
- `peakAllocatedMemoryMB` and `peakUnityTotalReservedMemoryMB` differ by scene/run; no memory regression or improvement is claimed. Detailed values remain in raw JSON.

## 4. Separate uncapped diagnostic only

Same authored scene, resolution, Low settings, warmup, duration, ordering, isolated profile, and no VSync; only frame cap changes to `-1`. **Not a normal gameplay configuration or performance-acceptance run.** `dynamicResolutionSuspended=true` prevents dynamic scale changes from confounding diagnostic comparison; no feature is disabled.

| Scene | Avg FPS B → A | ΔFPS | 1% low B → A | P95 ms B → A | P99 ms B → A | CPU ms B → A | GPU ms B → A | H B → A | Cap B → A |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Chennai | 70.650 → 63.591 | -7.059 | 36.120 → 35.572 | 21.061 → 21.023 | 27.685 → 28.112 | 14.225 → 15.721 | 12.086 → 12.735 | 0 → 2 | -1 → -1 |
| Pichavaram | 73.914 → 64.781 | -9.133 | 44.011 → 41.511 | 19.191 → 21.187 | 22.721 → 24.090 | 13.589 → 15.491 | 11.797 → 12.289 | 0 → 0 | -1 → -1 |
| Thanjavur/Delta | 75.144 → 69.933 | -5.211 | 40.242 → 44.597 | 17.230 → 20.026 | 24.850 → 22.423 | 13.341 → 14.308 | 12.059 → 11.949 | 0 → 0 | -1 → -1 |
| Nilgiris | 74.123 → 70.744 | -3.379 | 43.453 → 40.050 | 18.774 → 20.114 | 23.014 → 24.969 | 13.543 → 14.182 | 11.731 → 12.092 | 0 → 0 | -1 → -1 |

### Uncapped interpretation and bottleneck analysis

- Uncapped average FPS is about **70–75 FPS baseline** and **63.6–70.7 FPS after**, while normal Low remains capped at 30. These runs show headroom in this benchmark configuration; they are **not** a claim of improved normal gameplay.
- The after-uncapped diagnostic is slower in average FPS in all four samples. No optimization was made, thermal conditions are unproven, and this single pair is insufficient to identify a regression; it does prove that an actual performance improvement is **not established**.
- With no cap, measured CPU frame time is about `13.3–15.7 ms` and Unity GPU time about `11.7–12.7 ms`; render-thread time is separately recorded. CPU and GPU are close, with mixed ordering by scene/run. No single measured bottleneck justifies a source change.
- Uncapped P95/P99/hitch results are not uniformly zero and do not erase the capped Nilgiris observations.
- No reliable per-subsystem CPU attribution is available from these `FrameTimingManager` outputs. In particular, no claim is made that NPC society, wildlife, weather, audio, farming, occupations, or multiplayer is proven fastest/slowest.
- The 30 FPS cap is the clear reason capped output sits near 33.3 ms, but actual **hardware headroom** cannot be inferred from capped FPS alone; use the separate diagnostic.
- No GPU-memory usage, thermal throttling, CPU frequency curve, OS-wide CPU contention, render-pass timing, draw-call timing, shader cost, audio-thread timing, network RTT/jitter, or multiplayer bandwidth claim is supported by this evidence.

## 5. Memory evidence and semantics

| Metric | Source | Meaning |
|---|---|---|
| `peakAllocatedMemoryMB` | Unity `Profiler.GetTotalAllocatedMemoryLong` per frame | peak Unity allocated memory in measured run |
| `peakUnityTotalReservedMemoryMB` | Unity `Profiler.GetTotalReservedMemoryLong` per frame + end | peak Unity reserved memory in measured run |
| `unityTotalReservedMemoryMB` | Unity profiler at end | end reserved memory |
| `peakProcessWorkingSetMB` | Windows PSAPI `PeakWorkingSetSize`, max with measured samples + final sample | **nonzero on verified target**; OS process peak working set |
| `currentWorkingSetMB` | PSAPI `WorkingSetSize` final sample | final measured process working set |
| `peakPrivateMemoryMB` | PSAPI `PrivateUsage`, max across samples + final | **sampled maximum**, not a fabricated OS `PeakPrivateUsage` |
| `peakPagefileMemoryMB` | PSAPI `PeakPagefileUsage`, max + final | OS peak pagefile usage where supported |
| `currentPrivateMemoryMB` | PSAPI `PrivateUsage` final | final private bytes |
| `currentPagedMemoryMB` | PSAPI `PagefileUsage` final | final paged usage |
| `processMemoryAvailable` | actual API success/nonzero counter | required before interpreting process-memory zeros; verified `true` |
| `processMemorySamples` | successful reads | verified nonzero |
| `processMemorySource` | actual source | `Windows PSAPI GetProcessMemoryInfo; PROCESS_MEMORY_COUNTERS_EX`, fallback named if used |
| `processMemoryLastError` | API/fallback error | empty on success; failure remains explicit |
| `systemMemoryMB` | Unity `SystemInfo.systemMemorySize` | **7,931 MB reported** on this 8 GB machine; physical CIM query separately returned **8,316,633,088 bytes** |
| `gpuMemoryTotalMB` | Unity `SystemInfo.graphicsMemorySize` | capacity estimate, **not GPU usage**; `gpuMemoryUsageAvailable=false` |

On Windows x64, `UIntPtr` fields and `Marshal.SizeOf(PROCESS_MEMORY_COUNTERS_EX)` are used with `Pack=8`. `peakProcessWorkingSetMB` is integer MB truncation. The `PROCESS_MEMORY_COUNTERS_EX.PrivateUsage` field is read, but Windows does not expose a corresponding `PeakPrivateUsage` in this structure; M8.3 samples it rather than claiming an OS peak. All 16 controlled raw reports have `processMemoryAvailable=true`, nonzero `peakProcessWorkingSetMB`, 1280×720 screen/rendered output, Low, actual scale 1.0, and no invalid process-memory zeros. `gpuTimingAvailable=true` in these visible Direct3D 11 runs; no GPU-memory usage or thermal values are claimed.

The invalid earlier `-batchmode` run with `peakProcessWorkingSetMB=0` and `gpuTimingAvailable=false` was **not** used as M8.3 performance evidence. The original zero-telemetry bug and its wrong platform define are documented here rather than silently rewriting history.

## 6. Subsystem inspection and feature preservation

No NPC, society, occupation, farming, wildlife, weather, audio, rendering, save, or multiplayer feature was disabled to improve measurements. No targeted subsystem optimization was made because no measured bottleneck justified it.

| Subsystem | Inspection | Verification |
|---|---|---|
| NPC society | `NPCSocietyManager`, `NPCPerformanceTierManager`, schedule/weather hooks, bounded wallets/stock, occupation and transaction paths read; no society changes | Unity society tests; Node Phase 6 society multiplayer; autonomous campaign |
| Occupations/farming | occupation scheduling, production, market, farming/production paths read; no occupation/farming changes | Unity farming/artisan/livestock/fishing tests; Phase 6; campaign |
| Wildlife | `WildlifeManager`, ecology/navigation/population/pooling read; no wildlife changes; `maxVisibleWildlifeBudget`, logical populations, and fallbacks unchanged | Unity wildlife tests; smoke; campaign |
| Weather | `WorldTimeSystem`, `WeatherSystem`, `TimeAndWeatherManager`, climate/farming moisture paths read; no weather changes; controlled benchmark only prevents weather nondeterminism from confounding timing | Unity weather tests; world-sync; smoke; campaign |
| Audio | `AudioManager`, mixer routing, pooling, regional soundscape, wildlife/NPC voice hooks read; no audio changes | Unity audio/Phase 7 tests; smoke; human audible inspection still pending |
| Multiplayer | `RealtimeManager`, Socket.IO transport, authoritative world, NPC sync, trade/social paths read; no multiplayer changes; no performance claim | two-client sync; Phase 5/6; NPC society sync; Node 17-suite; human live two-client acceptance still pending |
| Scene loading | `SceneManager.sceneLoaded`, benchmark loading read; no streaming changes | `sceneLoadTimeSeconds` + measured flag; known `no streaming cells`; no full streaming benchmark |
| Save/auth/Firebase | not modified | isolated QA; cloud disabled/unconfigured; no production writes; no claim of live Firebase testing |

**Multiplayer performance:** no controlled `Low` 1280×720 two-client multiplayer benchmark, network latency/jitter, bandwidth, server CPU/memory, or scaling measurement was collected. The four performance scenes are single-player benchmark scenes. Passing multiplayer regressions is **not** multiplayer performance acceptance. `no streaming cells` and wildlife NavMesh fallback warnings remain known limitations, not hidden.

## 7. Verification on final source and candidate

- Unity `6000.6.3f1` compilation: **PASS**
- EditMode: **299/299 PASS**
- PlayMode: **50/50 PASS**
- `npm test`: **17/17 suites PASS** (existing cloud cases may report `SKIPPED` when Firebase is unconfigured; no production Firebase test claim)
- `npm run validate`: **PASS** (`verify-game`, `verify-production`, `validate-data`; data errors/warnings `0/0`)
- `npm run verify-game`: **16/16 PASS**
- `npm run verify-production`: **PASS**
- Autonomous gameplay regression `verify-autonomous-campaign`: **62/62 PASS**, **9 stages**, full synthetic save/restart round trip
- `test-multiplayer-sync`: **PASS**, including two-client movement/chat, host migration, room cleanup
- Phase 5 co-op world sync, Phase 6 NPC society, P2P trading/stalls, room lifecycle, NPC society, and wildlife/weather/audio regressions: **PASS**
- QA standalone `-smokeTest`: **20 passed / 0 failed / 0 skipped / 0 errors**, `ALL STEPS PASSED`
- Final M8.3 candidate `-smokeTest`: **20 passed / 0 failed / 0 skipped / 0 errors**, `ALL STEPS PASSED`
- Windows standalone production build: **PASS**, **12 scenes**, Unity `6000.6.3f1`, `StandaloneWindows64`, `builtCommit=94061136fab2a87d38e6ed660ed304eff09bd318`
- Candidate smoke uses null graphics in its separate smoke-only invocation; performance evidence uses visible Direct3D 11 and is separate. Smoke-time `no streaming cells`, NavMesh fallback, dynamic-scale, and runtime-audit warnings are not hidden. The smoke verdict is **not** human visual/audible acceptance.
- Protected `Builds/M8.1.2AcceptanceWindows/` and `Builds/M8.2PerformanceWindows/` remain present; no command wrote to them. No history reset/forced push, duplicate project, repeated backup, scene regeneration, or production data modification was used.

## 8. Candidate payload and SHA-256

Candidate root: `Builds/M8.3PerformanceWindows/`

- `TheWhisperingWilds.exe`
- `BUILD_REPORT.json`
- `TheWhisperingWilds_Data/`
- `UnityPlayer.dll`
- `MonoBleedingEdge/`
- `PAYLOAD_SHA256.json`
- 12 production gameplay scenes; no benchmark scene is represented as a campaign destination
- `PAYLOAD_SHA256.json` generated after build/smoke and verified with a **separate independent recheck**

`BUILD_REPORT.totalSizeBytes=144304158`. Unity total excludes `BUILD_REPORT.json`, whose actual length is `483` bytes. With all files and before adding self-manifest, `payloadBytes=144304641`. The generated self-manifest is then added and is the only excluded self-referential file.

**Independent verification result:**

```text
INDEPENDENT RECHECK PASS: 210 payload files; all lengths and SHA-256 hashes match;
total payload 144304641 bytes; self-manifest excluded
VERIFIED fileCount=210 payloadBytes=144304641 unityBuildTotalSizeBytes=144304158
buildReportLengthBytes=483 sceneCount=12 builtCommit=94061136fab2a87d38e6ed660ed304eff09bd318
```

Every listed file has relative path, byte length, and lowercase SHA-256. `UnityPlayer.dll`, `TheWhisperingWilds_Data`, `MonoBleedingEdge`, `TheWhisperingWilds.exe`, and `BUILD_REPORT.json` exist. No unexpected payload file was present at recheck. `PAYLOAD_SHA256.json` cannot contain its own stable hash; that self-manifest limitation is explicit, not an omission in verified payload entries. No ZIP-level hash is claimed. `BUILD_REPORT.builtCommit` names the source commit; this report and candidate verification artifacts are evidence added outside the payload, not hidden payload changes. `builtCommit` is **not** a claim that the entire dirty working tree equals that Git commit; see below.

## 9. Source-control state and preservation

- Only `unity/Assets/_Project/Scripts/Profiling/PerformanceBenchmarkManager.cs` is committed in source commit `9406113`.
- Unity generated/rewritten assets and **many unrelated pre-existing dirty changes** remain untouched and uncommitted. The working tree is not clean.
- `BUILD_REPORT.builtCommit` records checked-out `HEAD`; it does not certify that unrelated pre-existing working-tree modifications are absent. Build inputs include the current working tree. No unrelated file is staged in my M8.3 commit.
- Existing player saves, QA saves, authentication data, Firebase configuration/data, Git history, protected builds, and generated scene sources are preserved. Isolated QA saves are outside the repository/production profile.
- No M9 work was started.

## 10. Unsupported measurements and known defects

**Unsupported / not measured**

- No reliable CPU temperature, GPU temperature, power, clock, throttling, fan, ambient temperature, or thermal-history measurement. Windows `root\wmi` `MSAcpi_ThermalZoneTemperature` returned **access denied**. Identical thermal state is **not proven**.
- No GPU memory usage, VRAM peak, shared-memory split, GPU utilization, or GPU power. Unity capacity estimate and `gpuMemoryTotalMB` are not usage.
- No Windows OS peak-private-bytes counter; `peakPrivateMemoryMB` is explicitly a sampled maximum. `peakPagefileMemoryMB` and `peakProcessWorkingSetMB` are OS-reported where available.
- No per-system CPU/GPU attribution for NPC society, wildlife, weather, audio, farming, occupations, or multiplayer; no Unity Profiler `.data` capture; no draw-call/triangle/shader/pass breakdown in M8.3 output.
- No measured full-gameplay multiplayer performance, live two-client visual acceptance, network RTT/jitter, packet loss, server resource usage, or room-scale stress. Passing functional tests is not performance measurement.
- No full production-gameplay profiling across campaign, streaming, save/load, human interaction, audio-only evaluation, or all scene states. Controlled benchmarks are not full campaign evidence.
- No reliable `sceneLoadTimeSeconds` unless `sceneLoadTimeMeasured=true`; callback time is not load-to-stable-gameplay or texture-streaming completion.
- No GPU time in earlier `-batchmode` diagnostics; explicit `unsupported`. Visible M8.3 controlled runs have Unity GPU time; no platform-independent GPU guarantee.
- No human performance/visual/audible acceptance.

**Known existing defects retained**

- `WorldStreamingManager`: **no streaming cells**, including Chennai/Pichavaram in candidate smoke; no cell streaming performance claim.
- `WildlifeNavigationController`: no baked NavMesh within 4 m at some spawn; static fallback remains active. No wildlife feature is removed.
- Separate runtime-audit output can report untested/failed checks while standalone smoke reports 20/20; the separate outputs are not conflated. Existing **two EventSystems**, human voice/audio provenance, visual QA, and M8 acceptance blockers remain as previously recorded where not superseded by this evidence.
- `StandaloneSmokeTest` uses isolated saves but has pre-existing `PlayerPrefs` behavior; no production `PlayerPrefs` acceptance claim is added.
- No human full-campaign, owner visual, audible, accessibility, multiplayer acceptance, or M8 signoff.

## 11. Acceptance separation

| Category | M8.3 result |
|---|---|
| **Technical implementation** | **PASS:** source compiles; tests; standalone; controlled 720p Low; reliable process telemetry; honest unsupported fields; candidate build; complete payload SHA-256 |
| **Actual performance improvement** | **NONE ESTABLISHED:** no gameplay/rendering optimization; mixed noisy deltas; no causal FPS, P95/P99, hitch, GPU, memory, or scene-load improvement |
| **Hardware-limited conclusion** | i3-N305 + UHD + 8 GB actual machine; 720p Low cap30 is intentional; uncapped diagnostic shows separate headroom in test scenes; no thermal or GPU-memory proof; target acceptance thresholds are not invented |
| **Unsupported measurement** | GPU memory usage, thermal, per-subsystem CPU/GPU, OS peak private, live multiplayer performance, full-gameplay streaming/profiler capture, human acceptance |
| **M8.3 performance acceptance** | **PENDING**; no invented acceptance |
| **M8 overall acceptance** | **PENDING human full-campaign/visual/audible inspection and remaining known-defect decisions** |
| **M9** | **ON HOLD** |
