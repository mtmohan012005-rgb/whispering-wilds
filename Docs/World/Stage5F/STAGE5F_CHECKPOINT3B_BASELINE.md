# Stage 5F Checkpoint 3B — Performance Baseline Report

**Date:** `2026-12-21`
**Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, `D3D11 SM5`)
**Branch:** `stage5f-javadi-hills`
**Starting Commit:** `f716f5ac20de14449c2c8261c69b61efeb53f0a8` (`Complete Stage 5F Javadi Hills forest and PCG foundation`)
**Map:** `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills`

---

## 1. Test Hardware, Resolution & Settings

- **Hardware:** Acer One Z14-55N (`Intel Core i3-N305`, `Intel UHD Graphics`, `7,931.4 MB` / `7.75 GiB` RAM)
- **Resolution & RHI:** `1280 × 720`, `D3D11 SM5`
- **PIE Benchmark Configuration (`WorldData/Scripts/bench_javadi_c3b.ps1`):**
  - `Slate.bAllowThrottling 0`, `t.MaxFPS 0`, `r.ScreenPercentage 100`
  - `wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=128000`
  - `40` continuous frames per zone, fresh unpinned Unreal Editor boot (`PID 15140`, zero `wpb.pin_actors` called beforehand)
  - Background load at launch: `RobloxPlayerBeta` closed; `chrome` (`12` processes, `292.5 MB` WS); `782.1 MB` free RAM after map load (`2,793.6 MB` free prior to UE launch)
- **Active Engine Scalability CVars:** `r.VolumetricCloud=1`, `r.SkyAtmosphere=1`, `r.DynamicGlobalIlluminationMethod=0`, `r.ReflectionMethod=2`, `r.ShadowQuality=0`, `r.Shadow.Virtual.Enable=0`, `r.Shadow.DistanceScale=0.6`, `r.Shadow.CSM.MaxCascades=1`, `r.AntiAliasingMethod=2`, `r.ViewDistanceScale=0.4`, `r.MaterialQualityLevel=0`, `r.VolumetricFog=0`, `r.AmbientOcclusionLevels=0`, `r.BloomQuality=4`, `foliage.CullDistanceScale=1.0`.

---

## 2. Clean Unpinned Baseline Results (`WorldData/Derived/stage5f_c3b_baseline.json`)

| Zone | Camera `(X, Y, Z)` cm | Target `(X, Y, Z)` cm | FPS | Avg (ms) | Min / Max (ms) | PCG Inst | ISM (Shadow) | Working Set (MB) |
| --- | --- | --- | ---: | ---: | --- | ---: | --- | ---: |
| `SandalwoodWest` | `(-532202, -86012, 70645)` | `(-528002, -81812, 69343)` | `17.62` | `56.76` | `30.41 / 88.03` | `11,300` | `6 (2)` | `1,641.7` |
| `BambooBeemaValley` | `(83102, -635033, 67352)` | `(87302, -630833, 66408)` | `17.03` | `58.73` | `37.54 / 79.95` | `11,544` | `5 (2)` | `1,740.9` |
| `AgricultureJamunamarathur` | `(389054, -305805, 76185)` | `(393254, -301605, 75142)` | `23.40` | `42.73` | `16.69 / 108.67` | `13,144` | `4 (3)` | `1,768.2` |
| `KomutteriRiverbank` | `(293058, -550226, 70948)` | `(297258, -546026, 70695)` | `16.97` | `58.94` | `48.16 / 81.04` | `14,757` | `5 (1)` | `1,774.4` |
| `EastEscarpmentRocky` | `(822198, 331667, 73989)` | `(826398, 335867, 78026)` | `20.05` | `49.87` | `21.32 / 72.33` | `8,010` | `3 (0)` | `1,781.4` |
| **5-Zone Mean / Peak** | — | — | **`19.01`** | **`53.41`** | **`16.69 / 108.67`** | `11,751` avg | — | **`1,741.3` avg / `1,781.4` peak** |

---

## 3. Comparison vs. Prior Checkpoint 3 Benchmark (`17.66 FPS`)

- **Previous Checkpoint 3 run (`stage5f_c3_performance_benchmark.json`):** `17.66 FPS` mean (`57.22 ms`, `peak = 1,842.5 MB`, `30` frames/zone, `155` editor actors remained pinned in memory from `verify_javadi_pcg_persistence.main()`).
- **Fresh C3B baseline:** **`19.01 FPS` mean (`53.41 ms`, `peak = 1,781.4 MB`, `40` frames/zone, unpinned fresh boot)**.
- **Delta explained:** `+1.35 FPS` (`-3.81 ms`) and `-61.1 MB` peak RAM stems from removing the prior pinned-actor overhead and starting with `2.79 GiB` free system RAM prior to launch.
- **Immediate diagnostic clue:** Even `EastEscarpmentRocky` — with **zero trees and zero shadow-casting ISM components (`sh=0`)** and only `8,010` rocks/scrub — ran at just `20.05 FPS` (`49.87 ms`), indicating a **scene-wide GPU stall unrelated to foliage shadows or dense forest overdraw**.
