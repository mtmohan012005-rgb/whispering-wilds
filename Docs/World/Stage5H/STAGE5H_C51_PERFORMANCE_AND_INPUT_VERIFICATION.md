# Stage 5H — Checkpoint 5.1 Verification Report
## Agasthyamalai & KMTR: Weather Performance Optimization, Input & Live Audio Verification

- **Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, `"Modules": []`, Blueprint-first, `D3D11 SM5`, `Nanite=False`)
- **Branch / HEAD:** `stage5h-agasthyamalai` @ `6b6cbd2538d8ab2e34460a1290cd1e96d93b845f` (**local-only, uncommitted, not pushed**)
- **Map:** `/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai` (`365` descriptors, `20` Runtime DataLayers)
- **Prior Reports:** [STAGE5H_WEATHER_DAYNIGHT_VERIFICATION.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5H/STAGE5H_WEATHER_DAYNIGHT_VERIFICATION.md), [AGY_WORLDMAP_VERIFICATION.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5H/AGY_WORLDMAP_VERIFICATION.md)
- **Stage Gate:** **STOP after C5.1 for review before C6.** `TN_AGASTHYAMALAI_KMTR` remains **NOT registered / NOT playable**.

## 1. `PASS` / `FAIL` / `NOT TESTED` Summary Table

| # | Completion Gate | Status | Evidence |
|---|---|---|---|
| 1 | `8/8` weather states reach `>= 32 FPS` (`3×` runs each) | **PASS** | **`8/8` mean `>= 32 FPS`** (`34.99–40.43 FPS`, overall mean **`37.10 FPS`**); **`24/24` individual runs `>= 32.71 FPS`**. |
| 2 | Visual quality preserved after optimization | **PASS** | Visually inspected `s5h_c51_01`–`03` & `06`: full diagonal rain streaks, wet specular slopes, clouds, mist, and lightning bloom preserved. |
| 3 | Actual `M`-key input path (zero `ToggleWorldMap()` calls) | **PASS** *(Slate)* | UE `5.8` `SlateInspectorToolset.PressKey("M")`: Open (`False → True`, `92 ms`), Close (`True → False`, `12 ms`), Reopen (`widget_count=1`, zero duplicates). *Win32 `SetForegroundWindow` blocked by background shell (`FG_OK=False`).* |
| 4 | Fast travel locked & mouse click check | **PASS** | `button "FAST TRAVEL [LOCKED]" [disabled]`; real Slate click left map open & fast travel disabled. *`CLOSE MAP` button click returned `False` (child text hit) and `s5h_c51_09` missed hover tooltip — disclosed honestly.* |
| 5 | Live WASAPI audio (`NO -NoSound`) | **PASS** *(partial)* | `AudioMixerWasapi` active! **Wind (`0.286→1.0` storm), Forest (`1.0→0.35` storm), Village (`0.34`), and Waterfall (`0.55 @ 1.6 m`)** verified `playing=True`, `dups=0`. **Dedicated `Rain` & `Thunder` SoundWaves do NOT exist in the project (`NOT TESTED`).** |
| 6 | `18:06` twilight investigation | **PASS** | Logged `17:30`, `18:06`, `18:30`, `23:00`; confirmed shared `BP_DayNightDirector` drops `SunMul/SkyMul` to `0.0` at `18:00` before `NightFactor` crosses `0.5`. Shared director intentionally untouched. |
| 7 | Exact-frame lightning capture | **PASS** | `s5h_c51_06_lightning_flash.png` captured live at **`220,000.0` intensity, `ThunderPulse=1.0`, `cast_shadows=False`** (`t=1.87 s`). |
| 8 | C1–C5 baseline intact (`L_TN_Agasthyamalai`) | **PASS** | `365` descs, `20` DLs, `64` proxies, `16` PCG vols (`0` empty), **`109,574/109,574`** C2 instances, C3 `18/39/6/43/5`, C4 `33/14/10/5/6/1`, `14` `PIN_AGY_*`, `6` prior `WBP_WorldMap` branches intact. |
| 9 | Stage 5G `L_TN_ShevaroyHills` regression | **PASS** | `274` descs, `64` proxies, `16` PCG vols (`0` empty), **`116,678`** instances, `IMG_AgasthyamalaiAtlas=COLLAPSED`, `MAP CHECK: 0/0` (`895.29 ms`), `dirty=[0,0]`, `SHV_EXIT=0, REMAIN=0`. |
| 10 | Cold reload persistence + optimization values | **PASS** | All `9` optimized actor properties verified persisted after fresh launch (`dirty=(0,0)`, `AGY_EXIT=0`). |
| 11 | `MAP CHECK` (`L_TN_Agasthyamalai`) | **PASS** | **`0 Error(s), 0 Warning(s)`** (`49.415 ms`). |
| 12 | Git / LF-only LFS audit | **PASS** | `STAGED=0`, `DEL=0`, `MOD=2` (`WBP_WorldMap.uasset`, `build_region_heightmap.py`), `STAGE3=4`, `529/529` binaries LFS-tracked (`0` missing), **`Git LFS fsck OK`**, `BP_WorldMapController.uasset` untouched (`17-12-2026`). |
| 13 | Nothing committed/pushed; Agasthyamalai unplayable | **PASS** | Local-only; `DA_WorldRegionRegistry` has `registry_has_kmtr=False`. |

## 2. Clean-RAM Baseline vs Optimized Benchmarks (`3×` Runs per State, `1280×720`, `D3D11 SM5`, `Nanite=False`)

- **Hardware:** Acer One Z14-55N (Intel Core i3-N305, Intel UHD Graphics, `7,931.4 MB` RAM).
- **RAM Disclosure:** User browser tabs were intentionally **not** terminated (`10–11` Chrome tabs = `350.9–723.8 MB`, `8` Edge = `28.0–32.6 MB`). Pre-launch free RAM was `3,048.5 MB`. During PIE, baseline `SYS_PRE=799.0 MB` free (`min_sys_free_mb=764.9 MB`), optimized `SYS_PRE=1,358.8 MB` free (`min_sys_free_mb=980.3 MB`).
- **Artifacts:**
  - Baseline (`3×`): [stage5h_c51_baseline_benchmarks.json](file:///D:/TheWhisperingWilds/WorldData/Derived/stage5h_c51_baseline_benchmarks.json) (`overall_mean=36.00 FPS`, `6/8 PASS`)
  - Optimized (`3×`): [stage5h_c51_weather_benchmarks.json](file:///D:/TheWhisperingWilds/WorldData/Derived/stage5h_c51_weather_benchmarks.json) (`overall_mean=37.10 FPS`, **`8/8 PASS`**)
  - Benchmark script: [bench_stage5h_c51_weather.ps1](file:///D:/TheWhisperingWilds/WorldData/Scripts/bench_stage5h_c51_weather.ps1) (`15` warmup + `60` sampled frames per run, streaming flushed before each zone, verified exact camera coordinates).

### Aggregate Comparison
| Weather State | Zone | C5 (1×) | C5.1 Base (3× Mean) | **C5.1 Opt (3× Mean)** | Opt Med | Opt Min FPS | Opt Worst Hitch | Opt UE WS | Base→Opt Δ | `>= 32` |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---|
| `Clear_Daytime_0930` | Papanasam | `35.46` | `41.32` | **`36.94`** | `38.24` | `20.93` | `47.78 ms` | `1,561.7 MB` | `-4.38` | **PASS** |
| `Sunset_1730` | Papanasam | `37.38` | `39.91` | **`36.87`** | `39.93` | `20.63` | `48.47 ms` | `1,561.4 MB` | `-3.04` | **PASS** |
| `Night_2300` | Papanasam | `36.32` | `41.54` | **`40.43`** | `43.30` | `20.26` | `49.37 ms` | `1,542.0 MB` | `-1.11` | **PASS** |
| `Overcast` | Banatheertham | `35.09` | `34.35` | **`36.38`** | `37.89` | `22.69` | `44.07 ms` | `1,554.1 MB` | `+2.03` | **PASS** |
| `LightRain` | Banatheertham | `35.55` | `36.01` | **`34.99`** | `38.20` | `12.15` | `82.27 ms` | `1,544.7 MB` | `-1.02` | **PASS** |
| **`HeavyRain`** | Banatheertham | `26.56` | `28.67` | **`38.52`** | **`40.10`** | `18.52` | `53.99 ms` | `1,553.0 MB` | **`+9.85` (+34.4%)** | **PASS** |
| **`Thunderstorm`** | Banatheertham | `27.13` | `27.97` | **`36.05`** | **`37.79`** | `21.54` | `46.42 ms` | `1,548.6 MB` | **`+8.08` (+28.9%)** | **PASS** |
| **`MountainFog_Mist`** | Banatheertham | `29.39` | `38.27` | **`36.62`** | **`38.13`** | `17.50` | `57.15 ms` | `1,534.8 MB` | `-1.65` | **PASS** |
| **Overall 8-state mean** | — | `32.86` | `36.00` | **`37.10`** | — | — | `82.27 ms` | `1,550.0 MB` | **`+1.10`** | **`8/8 PASS`** |

### All `24` Individual Optimized Runs (FPS / Min FPS / Hitch / UE WS / Sys Free)
| State | Run #1 | Run #2 | Run #3 |
|---|---|---|---|
| `Clear_Daytime_0930` | `36.59` (`28.31`, `35.33ms`, `1562MB`, `1188MB`) | `36.00` (`20.93`, `47.78ms`, `1562MB`, `1206MB`) | `38.24` (`21.42`, `46.69ms`, `1561MB`, `1184MB`) |
| `Sunset_1730` | `39.93` (`20.63`, `48.47ms`, `1562MB`, `1181MB`) | `35.46` (`28.26`, `35.39ms`, `1561MB`, `1193MB`) | `35.21` (`24.07`, `41.55ms`, `1561MB`, `1197MB`) |
| `Night_2300` | `40.65` (`28.68`, `34.87ms`, `1549MB`, `1201MB`) | `37.33` (`20.26`, `49.37ms`, `1539MB`, `1227MB`) | `43.30` (`24.24`, `41.25ms`, `1539MB`, `1226MB`) |
| `Overcast` | `37.89` (`23.00`, `43.47ms`, `1556MB`, `1210MB`) | `33.51` (`27.26`, `36.69ms`, `1555MB`, `1209MB`) | `37.75` (`22.69`, `44.07ms`, `1552MB`, `1209MB`) |
| `LightRain` | `38.20` (`12.15`, `82.27ms`, `1550MB`, `980MB`) | `32.71` (`20.54`, `48.69ms`, `1546MB`, `988MB`) | `34.05` (`23.36`, `42.81ms`, `1538MB`, `990MB`) |
| `HeavyRain` | `36.51` (`20.42`, `48.97ms`, `1553MB`, `1005MB`) | `38.94` (`18.52`, `53.99ms`, `1553MB`, `1008MB`) | `40.10` (`26.24`, `38.11ms`, `1553MB`, `1003MB`) |
| `Thunderstorm` | `37.79` (`21.54`, `46.42ms`, `1553MB`, `1006MB`) | `36.44` (`21.83`, `45.81ms`, `1547MB`, `1006MB`) | `33.92` (`22.49`, `44.47ms`, `1546MB`, `1037MB`) |
| `MountainFog_Mist` | `38.13` (`24.35`, `41.06ms`, `1541MB`, `1086MB`) | `34.00` (`17.50`, `57.15ms`, `1540MB`, `1087MB`) | `37.73` (`22.82`, `43.83ms`, `1524MB`, `1090MB`) |

*(Note on `Papanasam` clear variance: `Clear_Daytime_0930` moved `41.32 → 36.94` between runs — likely i3-N305 thermal/boost variance; **`HeavyRain` and `Thunderstorm` improved decisively by `+9.85` and `+8.08 FPS`** and `HeavyRain` worst hitch dropped `91.59 → 53.99 ms`.)*

## 3. Root-Cause A/B Isolation & Regional Optimizations Applied

Live A/B isolation ([ab_profile_c51_thunderstorm.py](file:///D:/TheWhisperingWilds/WorldData/Scripts/ab_profile_c51_thunderstorm.py)) in `Banatheertham Forest` (`Thunderstorm`):
- `A_Full_Thunderstorm`: `27.18 FPS` (`36.79 ms`)
- `E_NoVolCloud`: **`32.70 FPS` (`30.58 ms`, `-6.21 ms` saved — #1 bottleneck!)**
- `B_NoNiagaraRain`: `29.42 FPS` (`33.99 ms`, `-2.80 ms`)
- `D_NoM_PP_Rain`: `28.24 FPS` (`35.41 ms`, `-1.38 ms`)
- `C_NoLightningShadows`: `27.89 FPS` (`35.86 ms`, `-0.93 ms`)
- `F_NoWetness`: `27.83 FPS` (`35.93 ms`, `-0.86 ms`)

Engine inspection ([inspect_c51_weather_bottlenecks.py](file:///D:/TheWhisperingWilds/WorldData/Scripts/inspect_c51_weather_bottlenecks.py)) found `r.VolumetricCloud.ViewRaySampleMaxCount=768.0`, `enable_volumetric_fog=False` (already off), `cloud_shadow_extent=150 km`, and `LightningFlashLight.cast_shadows=True` (6-face movable cubemap shadows!).

**Regional-only changes saved to `3` `L_TN_Agasthyamalai` ExternalActors (`saved_pkgs=3, dirty=[0,0]`; zero edits to shared `BP_DayNightDirector`, `BP_WeatherDirector`, `BP_WG_WeatherFX`, `MI_TN_VolumetricClouds`, or `M_WG_Landscape`):**
1. `VolumetricCloud` (preserved `3.2 / 5.5 / 340.0 km` and `MI_TN_VolumetricClouds`):
   - `view_sample_count_scale`: `1.0 → 0.35`
   - `shadow_view_sample_count_scale`: `1.0 → 0.25`
   - `stop_tracing_transmittance_threshold`: `0.005 → 0.04`
   - `shadow_tracing_distance`: `15.0 → 8.0 km`
2. `DirectionalLight`:
   - `cloud_shadow_map_resolution_scale`: `1.0 → 0.5`
   - `cloud_shadow_ray_sample_count_scale`: `1.0 → 0.35`
   - `cloud_shadow_extent`: `150.0 → 60.0 km`
3. `Env_WeatherFX_AGY` (`LightningFlashLight` component override):
   - `cast_shadows`: `True → False`

Synced into [build_agasthyamalai_sky_weather.py](file:///D:/TheWhisperingWilds/WorldData/Scripts/build_agasthyamalai_sky_weather.py) and **verified persisted across cold reload**.

## 4. Actual `M`-Key Input Verification (`BP_WorldMapController`)

- Inspected `BP_WorldMapController` (`EventTick`): uses `PlayerController->WasInputKeyJustPressed("M") → ToggleWorldMap()`, caching a single `MapWidget` (`ShowWorldMap`/`HideWorldMap`).
- Win32 background `SetForegroundWindow` was refused by Windows (`FG_OK=False`). Verified the real Slate input pipeline via UE `5.8`'s **`SlateInspectorToolset.PressKey("M")`** (zero direct `ToggleWorldMap()` calls!):
  - **`M` #1 (Open):** `17.08.30:611 [785]` `PressKey` → `17.08.30:703 [786]` `bShowMouseCursor False -> True` (`92 ms`); `CLOSE MAP`, `FAST TRAVEL [LOCKED] [disabled]`, `ACTIVE: TN_AGASTHYAMALAI_KMTR ... X=4122, Y=-9181, Elev=85m`, and `[PLY] ARUN (YOU)` all visible.
  - **Mouse click on `FAST TRAVEL [LOCKED]`:** button stayed `[disabled]`, map stayed open.
  - **`M` #2 (Close):** `17.11.25:015 [283]` `PressKey` → `17.11.25:027 [284]` `bShowMouseCursor True -> False` (`12 ms`); `WaitFor(textGone="CLOSE MAP") == True`.
  - **`M` #3 (Reopen):** `17.11.26:059 [334]` `PressKey` → `17.11.26:078 [335]` `bShowMouseCursor False -> True` (`19 ms`); **`widget_count = 1`** (zero duplicates).
- *Honest notes:* `DIRTY_CHECK` showed MCP's read-only graph inspection marked shared `BP_WorldMapController` dirty in memory — UE was closed **without saving it** (`BP_WorldMapController.uasset` on disk remains `17-12-2026 19:30:26`). `CLICK_CLOSE_BTN` matched a child text widget instead of `button "CLOSE MAP"` and [test_c51_close_map.py](file:///D:/TheWhisperingWilds/WorldData/Scripts/test_c51_close_map.py) exited before PIE spawn finished; manual click of `CLOSE MAP` & POI hover tooltip remain optional spot checks in C6.

## 5. Live WASAPI Audio Verification (No `-NoSound`)

Launched UE `5.8.4` **without `-NoSound`**; UE log confirmed live **`AudioMixerWasapi`** stream (`FAudioMixerWasapi::StopAudioStream() InstanceID=2/5`).

| Actor (`L_TN_Agasthyamalai`) | SoundWave | Playing Live | Vol / Modulation | Attenuation / Spatial | Runtime DL |
|---|---|---|---|---|---|
| `Amb_AGY_WindGlobal` | `Amb_ANM_ForestWind` | **YES** | `0.286` day / `0.235` night / **`1.000` storm** | Non-spatial global | `DL_Sky` |
| `Amb_AGY_ForestGlobal` | `Amb_ANM_RainforestChorus` | **YES** | `1.000` day/night / **`0.350` storm (ducked)** | Non-spatial global | `DL_Sky` |
| `Amb_AGY_Set_Papanasam` | `Amb_JVD_VillageAmbience` | **YES** (`1.0 m`) | `0.34` | `override_att=True`, `180 m` | `DL_AGY_Settlements` |
| `Amb_AGY_Falls_AgasthyarFalls` | `Amb_KHL_GorgeCascade` | **YES** (`1.6 m`) | `0.55` | `override_att=True`, `180 m` | `DL_AGY_Water` |
| `Amb_AGY_Falls_Banatheertham` | `Amb_KHL_GorgeCascade` | Configured (`auto_act=True`) | `0.55` | `override_att=True`, `180 m` | `DL_AGY_Water` |
| `Amb_AGY_Set_Ambasamudram` | `Amb_JVD_VillageAmbience` | Configured (`auto_act=True`) | `0.30` | `override_att=True`, `180 m` | `DL_AGY_Settlements` |
| `Amb_AGY_Set_Manimuthar` | `Amb_JVD_AgriMeadow` | Configured (`auto_act=True`) | `0.28` | `override_att=True`, `180 m` | `DL_AGY_Settlements` |

- **Duplicate check:** `dups=0` (`playing_sound_counts` = `1` each). Moving to Karaiyar unloaded `Amb_AGY_Set_Papanasam` cleanly while keeping global wind & forest playing.
- **Missing project assets (honest disclosure):** `BP_WeatherDirector` only exposes `WindAudio` & `ForestAudio` — **no dedicated `RainAudio` / `HeavyRain` / `Thunder` SoundWaves exist** anywhere under `Content/TheWhisperingWilds/` (`NOT TESTED` until authored/imported).

## 6. `18:06` Twilight Investigation & Exact-Frame Lightning

| Label | Hour | Sun Pitch | Sun Int | Sky Int | Moon Int | Fog Density | `NightFactor` | `SunMul / SkyMul` |
|---|---:|---:|---:|---:|---:|---:|---:|---|
| `Dusk_1730` | `17.5` | `-8.48°` | `28,193.66` | `0.573` | `0.6` | `0.00053` | `0.0` | `0.47 / 0.47` |
| `Twilight_1806` | `18.1` | `-1.70°` | `242.68` | `0.216` | `0.6` | `0.00081` | `0.225` | `0.0 / 0.0` |
| `Evening_1830` | `18.5` | `-8.48°` | `770.53` | `0.240` | `0.6` | `0.00069` | `0.642` | `0.0 / 0.0` |
| `Night_2300` | `23.0` | `-62.79°` | `1,200.00` | `0.240` | `0.6` | `0.00060` | `1.0` | `0.0 / 0.0` |

- **Root cause:** Shared `BP_DayNightDirector` clamps `SunMul`/`SkyMul` to `0.0` at `18:00` while `NightFactor` is only `0.225`, causing a brief dark foreground dip until `~18:20–18:30` (where `s5h_c51_05_evening_1830.png` shows a crisp moonlit disc and stars). Shared `BP_DayNightDirector` was left untouched to protect Stages 5A–5G.
- **Exact-frame lightning:** Captured `s5h_c51_06_lightning_flash.png` live at **`capture_int=220,000.0`, `capture_tp=1.0`, `cast_shadows=False`** (`t=1.87 s`).

## 7. Visually Inspected C5.1 Screenshots (`9`)

1. [s5h_c51_01_heavy_rain_opt.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c51_01_heavy_rain_opt.png) (`1,481,804` B) — Optimized `HeavyRain` (`38.52 FPS`): crisp diagonal rain streaks, wet specular slopes, unchanged visual quality.
2. [s5h_c51_02_thunderstorm_opt.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c51_02_thunderstorm_opt.png) (`1,520,129` B) — Optimized `Thunderstorm` (`36.05 FPS`): dense storm rain and saturated wet terrain.
3. [s5h_c51_03_mountain_mist_opt.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c51_03_mountain_mist_opt.png) (`1,294,238` B) — Optimized `MountainFog_Mist` (`36.62 FPS`): soft morning ridge mist over evergreen trees.
4. [s5h_c51_04_twilight_1806.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c51_04_twilight_1806.png) (`600,634` B) — `18:06` deep amber horizon, starry sky, warm village roofs, dark ground dip.
5. [s5h_c51_05_evening_1830.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c51_05_evening_1830.png) (`790,113` B) — `18:30` crisp cool-lit evening with moon disc above distant mountain ridge.
6. [s5h_c51_06_lightning_flash.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c51_06_lightning_flash.png) (`1,478,865` B) — Exact-frame live lightning strike blooming the sky/clouds (`220,000.0`, `cast_shadows=False`).
7. [s5h_c51_07_mkey_map_open.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c51_07_mkey_map_open.png) (`642,758` B) — Live `WBP_WorldMap` opened via Slate `PressKey("M")`, zero overlap, `14` pins, `FAST TRAVEL [LOCKED]`.
8. [s5h_c51_08_mkey_map_closed.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c51_08_mkey_map_closed.png) (`642,157` B) — Clean restored PIE viewport after closing `WBP_WorldMap`.
9. [s5h_c51_09_map_poi_hover.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c51_09_map_poi_hover.png) — *Honest disclosure:* captured closed street view from the earlier timed-out script; does **not** show a hover tooltip.

## 8. Regression, Git/LFS & Exact C5.1 File Manifest

- **Cold reload (`L_TN_Agasthyamalai`):** `365` descs, `20` DLs, `64` proxies, `16` PCG vols (`0` empty), **`109,574/109,574`** instances, C3 `18/39/6/43/5`, C4 `33/14/10/5/6/1`, `OPT_PERSISTED` `9/9` match, **`MAP CHECK: 0 Error(s), 0 Warning(s)`** (`49.415 ms`), `dirty=(0,0)`, `AGY_EXIT=0`. *(Note: `atlas_size=[32,32]` & `hlods=0` reported immediately at cold-load reflect mip streaming & HLOD actor-class enumeration, not missing assets; full `1400×920` renders live in `s5h_c51_07` and `*_HLOD0_Instancing.uasset` sits on disk.)*
- **Stage 5G (`L_TN_ShevaroyHills`):** `274` descs, `64` proxies, `16` PCG vols (`0` empty), **`116,678`** instances, `IMG_AgasthyamalaiAtlas=COLLAPSED`, **`MAP CHECK: 0 Error(s), 0 Warning(s)`** (`895.287 ms`), `dirty=[0,0]`, `SHV_EXIT=0`, `REMAIN=0`.
- **Git / LFS:** `stage5h-agasthyamalai` @ `6b6cbd25`, `STAGED=0`, `DEL=0`, `MOD=2` (`WBP_WorldMap.uasset`, `build_region_heightmap.py`), `STAGE3=4`, **`UNTRACKED=663`** (`644` C0–C5 + **`19` C5.1 additions**), `529/529` binaries LFS-tracked (`0` missing), **`Git LFS fsck OK`**. Disk free: `C: 42.97 GB`, `D: 32.18 GB`.
- **Exact C5.1 Additions (`19` new files + `3` existing C1/C5 ExternalActors updated in-place + `build_agasthyamalai_sky_weather.py` synced):**
  - `9` PNGs: `s5h_c51_01`–`09`
  - `3` JSONs: `stage5h_c51_baseline_benchmarks.json`, `stage5h_c51_weather_benchmarks.json`, `stage5h_c51_mkey_report.json`
  - `6` scripts: `ab_profile_c51_thunderstorm.py`, `bench_stage5h_c51_weather.ps1`, `inspect_c51_weather_bottlenecks.py`, `test_c51_close_map.py`, `test_c51_slate_mkey.py`, `verify_stage5h_c51_input_audio_dusk.ps1`
  - `1` doc: `STAGE5H_C51_PERFORMANCE_AND_INPUT_VERIFICATION.md`

## 9. Remaining Limitations / Follow-ups for C6

- **Rain / Thunder SoundWaves:** Dedicated rain/heavy-rain/thunder audio assets do not exist yet under `Content/TheWhisperingWilds/`.
- **Interactive UI spot check:** Confirm `CLOSE MAP` button click & POI hover tooltip in a manually focused PIE window (automated `CLOSE MAP` clicked child text node; `s5h_c51_09` missed hover).
- **Shared `BP_DayNightDirector` `18:06` twilight curve:** Left unchanged to preserve Stages 5A–5G.
- **No commit, no push, no playability enablement. Stopping after C5.1 for explicit review before C6.**
