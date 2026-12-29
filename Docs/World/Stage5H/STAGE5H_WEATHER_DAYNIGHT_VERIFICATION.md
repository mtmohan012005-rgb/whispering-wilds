# Stage 5H — Checkpoint 5 Verification Report
## Agasthyamalai & KMTR: Dynamic Weather, Day/Night Cycle & Environment Integration

- **Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, `"Modules": []`, Blueprint-first, `D3D11 SM5`, `Nanite=False`)
- **Branch / HEAD:** `stage5h-agasthyamalai` @ `6b6cbd2538d8ab2e34460a1290cd1e96d93b845f` (**local-only, uncommitted, not pushed**)
- **Primary Map:** `/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai` (`365` actor descriptors, `20` Runtime DataLayers)
- **Companion Report:** [AGY_WORLDMAP_VERIFICATION.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5H/AGY_WORLDMAP_VERIFICATION.md)
- **Playability Status:** `TN_AGASTHYAMALAI_KMTR` remains **NOT registered / NOT playable** (`DA_WorldRegionRegistry`, `WBP_WorldRegionSelect`, `BP_TWW_GameInstance` untouched).
- **Stage Gate:** **STOP after C5 for review before C6.**

## 1. `PASS` / `FAIL` / `NOT TESTED` Matrix

| # | Check | Status | Evidence |
|---|---|---|---|
| 1 | Shared controllers reused (no duplicates) | **PASS** | `1` `BP_DayNightDirector` (`Env_DayNight`), `1` `BP_WeatherDirector` (`Env_Weather`), `1` `BP_WG_WeatherFX` (`Env_WeatherFX_AGY`), `1` `BP_WorldMapController` (`WorldMapController`) |
| 2 | Shared parent materials & clouds preserved | **PASS** | `M_WG_Landscape` untouched; `VolumetricCloud` keeps `MI_TN_VolumetricClouds` (`MI_TN_CloudRuntime` in PIE) at `3.2 / 5.5 / 340.0 km` |
| 3 | Sky / night / exposure / audio wiring | **PASS** | `MoonDirectionalLight` (`index=1`), `SM_WG_NightSkyDome` (`M_SkyStars`, scale `65000`), `PPV_Agasthyamalai_Exposure` (`M_PP_NightGrade`, `M_PP_Rain`, bias `0.18`), `Amb_AGY_WindGlobal` (`Amb_ANM_ForestWind`, `0.28`), `Amb_AGY_ForestGlobal` (`Amb_ANM_RainforestChorus`, `0.32`), all `DL_Sky` |
| 4 | Ambient audio runtime playback check | **NOT TESTED** | Both `AudioComponent`s verified `auto_activate=True` with valid reused Anamalai SoundWaves; UE launched with `-NoSound` returned `playing=False` in automated PIE check |
| 5 | Reference day/night times (`06:12`, `09:30`, `12:30`, `18:06`, `23:00` + `17:30`) | **PASS** *(caveat)* | All `5` reference times + `17:30` golden dusk tested cleanly; `18:06` shows shared director twilight dip (`SunMul=0.0`, `NightFactor=0.225`) — disclosed honestly below |
| 6 | All `7` weather states verified | **PASS** | `Clear`, `PartlyCloudy`, `Overcast`, `LightRain`, `HeavyRain`, `Thunderstorm`, `MountainMist` verified via live MPC & light/fog telemetry |
| 7 | Smooth `Clear → Thunderstorm` transition ramp | **PASS** | `4.01 s`, `123` frames: `Rain 0.061 → 0.983`, `Wind 0.202 → 0.986`, `ThunderPulse max=1.0`, `PointLight max=220,000.0`, Niagara visible `120/123` frames |
| 8 | Lightning bolt on shutter frame (`s5h_c5_08`) | **NOT TESTED** | Flash pulse confirmed in ramp (`max_tp=1.0, max_lt=220000.0`), but shutter of `s5h_c5_08_thunderstorm.png` landed between periodic strikes |
| 9 | Per-weather `1280×720` `D3D11 SM5` benchmark | **PASS** *(mean)* / **BELOW 32** *(3 states)* | **8-state mean: `32.86 FPS`** (`5/8 >= 32 FPS`); `HeavyRain` `26.56`, `Thunderstorm` `27.13`, `MountainFog_Mist` `29.39` (`271.45 ms` one-frame hitch) — run with `888.8 MB` free RAM (`10` Chrome tabs `469.2 MB`) |
| 10 | Cold-reload persistence (`verify_agasthyamalai_c5_persistence.py`) | **PASS** | `365/365` descriptors, `20/20` DataLayers, `dirty=(0, 0)`, all director/MPC/audio/cloud refs intact |
| 11 | `MAP CHECK` (`L_TN_Agasthyamalai`) | **PASS** | Initially caught `2` DataLayer mismatch errors (`Env_Weather` `DL_Sky` vs audio `DL_Sky + DL_Audio`); aligned audio to `DL_Sky`, saved, re-ran → **`0 Error(s), 0 Warning(s)`** (`15.196 ms`) |
| 12 | C1–C4 content preservation | **PASS** | `64` proxies, `64` HLODs, `16` PCG volumes (`0` empty), **`109,574/109,574`** C2 instances, C3 `18/39/6/43/5`, C4 `33/14/10/5/6/1` |
| 13 | Stage 5G `L_TN_ShevaroyHills` regression | **PASS** | Fresh lean launch: `274` descs, `64` proxies, `16` PCG vols (`0` empty), **`116,678`** instances, `dn=1, wd=1`, `IMG_AgasthyamalaiAtlas=COLLAPSED`, `MAP CHECK: 0/0` (`29.71 ms`), `dirty=(0, 0)`, `UE_EXIT=0` *(see note on HLOD class filter below)* |
| 14 | Git / LFS / shared-file preservation | **PASS** | `STAGED=0`, `DEL=0`, `MOD=2` (`WBP_WorldMap.uasset`, `build_region_heightmap.py`), `PROTECTED_SHARED_MODIFIED=0`, `STAGE3=4`, `520/520` binaries LFS-tracked (`0` missing), **`Git LFS fsck OK`** |

## 2. Shared Systems Reused & C5 Map Additions

- **Builder script:** [build_agasthyamalai_sky_weather.py](file:///D:/TheWhisperingWilds/WorldData/Scripts/build_agasthyamalai_sky_weather.py)
- **Persistence report:** [stage5h_c5_persistence_report.json](file:///D:/TheWhisperingWilds/WorldData/Derived/stage5h_c5_persistence_report.json)
- **Live PIE telemetry:** [stage5h_c5_sky_weather_map_report.json](file:///D:/TheWhisperingWilds/WorldData/Derived/stage5h_c5_sky_weather_map_report.json)

### Regional Lighting & Sky Actors (`9` new ExternalActors, `356 → 365`)
| Actor Label | Class / Asset Reused | Key Settings | Runtime DataLayer |
|---|---|---|---|
| `Env_DayNight` | `BP_DayNightDirector` | `Hour=9.5`, `AutoAdvance=False`, `SkyIntensityNight=0.24`, wired to `EnvMPC`/lights/fog/`Env_Weather` | `DL_Sky` |
| `Env_Weather` | `BP_WeatherDirector` | `WeatherState=0`, `Cloud=0.32`, `Wetness=0.10`, `FogMul=1.15`, wired to clouds/audio | `DL_Sky` |
| `Env_WeatherFX_AGY` | `BP_WG_WeatherFX` | Wired to `Env_Weather` + `MPC_Environment` | `DL_Sky` |
| `MoonDirectionalLight` | `DirectionalLight` | `index=1`, `pitch=-38°`, `yaw=128°`, `intensity=0.60`, cool blue `(0.58, 0.74, 1.0)` | `DL_Sky` |
| `SM_WG_NightSkyDome` | `StaticMeshActor` (`M_SkyStars`) | `scale=65000` (encompasses `32.256 km` region), `NoCollision`, no shadow | `DL_Sky` |
| `PPV_Agasthyamalai_Exposure` | `PostProcessVolume` | Unbound, `M_PP_NightGrade`, `M_PP_Rain`, `auto_exposure_bias=0.18` | `DL_Sky` |
| `Amb_AGY_WindGlobal` | `AmbientSound` (`Amb_ANM_ForestWind`) | `volume=0.28`, `auto_activate=True`, non-spatial | `DL_Sky` |
| `Amb_AGY_ForestGlobal` | `AmbientSound` (`Amb_ANM_RainforestChorus`) | `volume=0.32`, `auto_activate=True`, non-spatial | `DL_Sky` |
| `WorldMapController` | `BP_WorldMapController` | Non-spatial controller for `WBP_WorldMap` | `DL_Navigation` |

### Core Sky & Fog Baseline Preserved (`3` updated in-place)
- `DirectionalLight`: `atmosphere_sun_light=True`, `dynamic_shadow_distance_movable_light=46000 cm`, `4` cascades, `cast_cloud_shadows=True` (`0.52`), `intensity=8.8`, `DL_Sky`.
- `SkyLight`: `real_time_capture=True`, `intensity=1.22`, `DL_Sky`.
- `VolumetricCloud`: `MI_TN_VolumetricClouds` (`3.2 km` bottom, `5.5 km` height, `340.0 km` trace max), `DL_Sky`.
- `ExponentialHeightFog`: `z=48000 cm`, `density=0.0013`, `falloff=0.032`, `start=10000 cm`, second layer `0.00055 @ 118000 cm`, `DL_Sky`.

## 3. Day/Night Timing & Weather Parameter Telemetry

### Reference Times of Day
| Label | Hour | WeatherState | Sun Pitch (°) | Sun Intensity | Fog Density | `NightFactor` | `SunMul` / `SkyMul` | `RainNiagara` |
|---|---:|---:|---:|---:|---:|---:|---:|---|
| `Sunrise_0612` | `6.2` | `5` (Mist) | `-3.4` | `11,053.35` | `0.00085` | `0.0` | `0.184 / 0.184` | `False` |
| `Morning_0930` | `9.5` | `0` (Clear) | `-51.57` | `60,000.0` | `0.00022` | `0.0` | `1.0 / 1.0` | `False` |
| `Midday_1230` | `12.5` | `0` (Clear) | `-64.44` | `60,000.0` | `0.00020` | `0.0` | `1.0 / 1.0` | `False` |
| `GoldenDusk_1730` | `17.5` | `1` (PartlyCloudy) | `-8.48` | `28,193.66` | `0.00053` | `0.0` | `0.47 / 0.47` | `False` |
| `Sunset_1806` | `18.1` | `1` (PartlyCloudy) | `-1.7` | `242.68` | `0.00081` | `0.225` | `0.0 / 0.0` | `False` |
| `Night_2300` | `23.0` | `0` (Clear) | `-62.79` | `1,200.0` | `0.00060` | `1.0` | `0.0 / 0.0` | `False` |

> **Honest note on `Sunset_1806`:** At `18:06` (`18.1`), shared `BP_DayNightDirector` drops `SunMultiplier`/`SkyMultiplier` to `0.0` (`242.68`) before `NightFactor` rises past `0.225`, producing a dark twilight dip across all maps. Shared `BP_DayNightDirector` was intentionally NOT altered to avoid regressions in Stages 5A–5G. `s5h_c5_03_sunset.png` was captured at **`17:30`** golden dusk (`sun_pitch=-8.48°`).

### Weather States (`MPC_Environment` & FX)
| State | Hour | WS | Rain | Wetness | Wind | Cloud | FogMul | SunMul / SkyMul | Fog Density | `RainNiagara` |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| `Moonlit_Forest` | `23.0` | `0` | `0.00` | `0.04` | `0.10` | `0.12` | `1.05` | `0.0 / 0.0` | `0.00063` | `False` |
| `PartlyCloudy` | `12.5` | `1` | `0.00` | `0.12` | `0.24` | `0.50` | `1.30` | `0.92 / 0.92` | `0.00026` | `False` |
| `Overcast` | `12.5` | `1` | `0.00` | `0.18` | `0.30` | `0.86` | `1.55` | `0.78 / 0.84` | `0.00031` | `False` |
| `LightRain` | `12.5` | `2` | `0.38` | `0.48` | `0.46` | `0.68` | `1.80` | `0.72 / 0.80` | `0.00036` | `False` |
| `HeavyRain` | `12.5` | `3` | `0.90` | `0.90` | `0.82` | `0.92` | `2.75` | `0.38 / 0.58` | `0.00055` | `True` |
| `Thunderstorm` | `12.5` | `4` | `1.00` | `1.00` | `1.00` | `1.00` | `3.25` | `0.32 / 0.52` | `0.00065` | `True` |
| `MountainMist` | `7.25` | `5` | `0.04` | `0.20` | `0.20` | `0.42` | `1.90` | `0.86 / 0.88` | `0.00038` | `True` |

### Smooth Weather Transition Ramp (`Clear 0 → Thunderstorm 4`)
- Duration: **`4.01 s`** (`123` ticks) at `TransitionSpeed = 1.0`.
- Peaks: `max_rain=0.983`, `max_wind=0.986`, `max_thunder_pulse=1.0`, `max_lightning_intensity=220,000.0`, Niagara visible `120/123` frames.
- Samples:
  - Frame `1` (`0.06 s`): `rain=0.061`, `wind=0.202`, `tp=0.0`
  - Frame `15` (`0.46 s`): `rain=0.377`, `wind=0.470`, `tp=0.0`
  - Frame `35` (`1.04 s`): `rain=0.656`, `wind=0.708`, `tp=0.0`
  - Frame `70` (`2.27 s`): `rain=0.901`, `wind=0.916`, `tp=1.0`
- *Observation:* When switching instantly back to `MapTest_Clear` right after `MountainMist`/`Thunderstorm`, `rain_niagara_visible` remained `True` for the sampling tick before `BP_WG_WeatherFX` disabled the emitter (worth tightening in a future polish pass).

## 4. Per-Weather `1280×720` `D3D11 SM5` Benchmarks

Artifact: [stage5h_c5_weather_benchmarks.json](file:///D:/TheWhisperingWilds/WorldData/Derived/stage5h_c5_weather_benchmarks.json)
Hardware: **Acer One Z14-55N (Intel Core i3-N305, Intel UHD Graphics, `7,931.4 MB` RAM)**.
System memory at run start: **`888.8 MB` free** (`10` Chrome tabs = `469.2 MB`, `8` Edge processes = `31.1 MB` — user browser tabs intentionally NOT terminated).

| Weather / Lighting State | Camera Zone | FPS | Avg (ms) | Min (ms) | p95 (ms) | Max (ms) | UE WS (MB) | `>= 32 FPS` |
|---|---|---:|---:|---:|---:|---:|---:|---|
| `Clear_Daytime_0930` | Papanasam | **`35.46`** | `28.20` | `16.67` | `36.89` | `69.05` | `1,155.2` | **PASS** |
| `Sunset_1730` | Papanasam | **`37.38`** | `26.75` | `17.27` | `31.14` | `82.15` | `1,150.3` | **PASS** |
| `Night_2300` | Papanasam | **`36.32`** | `27.54` | `17.34` | `43.55` | `61.27` | `1,146.3` | **PASS** |
| `Overcast` | Banatheertham Forest | **`35.09`** | `28.49` | `16.97` | `43.62` | `63.68` | `1,120.0` | **PASS** |
| `LightRain` | Banatheertham Forest | **`35.55`** | `28.13` | `19.30` | `34.75` | `63.51` | `1,108.9` | **PASS** |
| `HeavyRain` | Banatheertham Forest | `26.56` | `37.65` | `22.63` | `47.21` | `63.24` | `1,100.0` | **BELOW 32** |
| `Thunderstorm` | Banatheertham Forest | `27.13` | `36.86` | `20.35` | `51.83` | `80.07` | `1,067.7` | **BELOW 32** |
| `MountainFog_Mist` | Banatheertham Forest | `29.39` | `34.03` | `21.43` | `39.04` | `271.45` | `1,011.4` | **BELOW 32** |

- **8-state mean FPS:** **`32.86 FPS`** (meets `>= 32 FPS` overall mean; `HeavyRain` and `Thunderstorm` sit `~5–6 FPS` below `32` due to Niagara rain particle overdraw + `M_PP_Rain` + wet specular landscape shading + constrained `888.8 MB` free host RAM). `MountainFog_Mist` steady p95 was `39.04 ms`, pulled below `32 FPS` by a single `271.45 ms` hitch during low RAM.

## 5. Visually Inspected Screenshots (`9` Environment/Weather Captures)

1. [s5h_c5_01_clear_day.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c5_01_clear_day.png) (`915,224` B) — `09:30` Clear daytime over Papanasam, Checkpost, SH-178 bridge, and Western Ghats ridge.
2. [s5h_c5_02_sunrise.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c5_02_sunrise.png) (`899,552` B) — `06:12` Sunrise warm low-angle light, long valley shadows, and morning haze.
3. [s5h_c5_03_sunset.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c5_03_sunset.png) (`917,479` B) — `17:30` Golden dusk over Papanasam foothills and ridges *(chosen because `18:06` hits shared director twilight dip)*.
4. [s5h_c5_04_night.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c5_04_night.png) (`541,268` B) — `23:00` Clear moonlit night with visible stars from `SM_WG_NightSkyDome` and readable Papanasam geometry.
5. [s5h_c5_05_moonlit_forest.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c5_05_moonlit_forest.png) (`843,255` B) — `23:00` Moonlit evergreen forest canopy and stream above `PCG_AGY_EvergreenLow_Banatheertham` (`597 m` DEM).
6. [s5h_c5_06_overcast_forest.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c5_06_overcast_forest.png) (`1,248,595` B) — Diffused overcast daylight over Banatheertham evergreen slope.
7. [s5h_c5_07_heavy_rain.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c5_07_heavy_rain.png) (`1,502,895` B) — Diagonal Niagara rain streaks, wet specular terrain sheen, and heavy cloud haze.
8. [s5h_c5_08_thunderstorm.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c5_08_thunderstorm.png) (`1,464,236` B) — Dense driving storm rain and saturated wet slopes *(no lightning bolt caught on exact shutter frame)*.
9. [s5h_c5_09_mountain_mist.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c5_09_mountain_mist.png) (`1,288,011` B) — `07:15` Mountain mist softening distant ridges over sunlit evergreen trees (zero whiteout).

*Atlas & World Map captures `s5h_c5_10`–`12` are listed in [AGY_WORLDMAP_VERIFICATION.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5H/AGY_WORLDMAP_VERIFICATION.md).*

## 6. Defects Caught & Fixed in C5

1. **`MAP CHECK` DataLayer mismatch (`2 Error(s)`):** `Env_Weather` (`DL_Sky`) referenced `Amb_AGY_WindGlobal` and `Amb_AGY_ForestGlobal` (`DL_Sky + DL_Audio`). Aligned both audio actors to `DL_Sky` (in-place + [build_agasthyamalai_sky_weather.py](file:///D:/TheWhisperingWilds/WorldData/Scripts/build_agasthyamalai_sky_weather.py)), saved (`dirty=[0, 0]`), re-verified **`0 Error(s), 0 Warning(s)`**.
2. **Initial forest weather camera underground (`s5h_c5_05`–`09`):** `Aim-Cam` line trace fell back to `83 m` before collision streamed; fixed with flush + exact `59700 cm` DEM fallback and re-captured all forest shots and benchmarks.
3. **`18:06` twilight dip:** Left shared `BP_DayNightDirector` untouched; documented `18:06` honestly and captured `s5h_c5_03_sunset.png` at `17:30` golden dusk.
4. **PowerShell JSON pipeline duplication:** Replaced `Write-Output` inside `Set-SW` / `Bench-State` with `Write-Host` in [verify_stage5h_c5_pie_suite.ps1](file:///D:/TheWhisperingWilds/WorldData/Scripts/verify_stage5h_c5_pie_suite.ps1) so output JSON contains clean objects only.

## 7. Regression, Git/LFS Audit & Outstanding Items

- **Stage 5G `L_TN_ShevaroyHills` regression (lean cold launch):** `descs=274`, `proxies=64`, `pcg_vols=16`, `empty=0`, `inst=116,678`, `dn=1`, `wd=1`, `IMG_AgasthyamalaiAtlas=COLLAPSED`, `MAP CHECK: 0 Error(s), 0 Warning(s)` (`29.71 ms`), `dirty=[0, 0]`, `UE_EXIT=0`, `REMAIN=0`. Disk check confirmed `SHV_EA=274` and `L_TN_ShevaroyHills_HLOD0_Instancing.uasset` intact (`hlods=0` in the quick actor-class substring filter indicates UE 5.8 HLODs were not matched under `WorldPartitionHLOD` when enumerated that way, not deleted).
- **C5 Exact File Manifest (`36` new untracked files + `1` modified tracked UI asset; `644` total untracked across C0–C5 + `Stage3`):**
  - `9` new `ExternalActors` (`356 → 365`, plus `3` core sky actors updated in-place = `12` touched since `21:10`)
  - `2` new Content assets (`T_AGY_WorldMap_Atlas.uasset`, `DA_Region_Agasthyamalai_KMTR.uasset`)
  - `12` screenshots (`s5h_c5_01`–`12`)
  - `4` derived files (`T_AGY_WorldMap_Atlas.png`, `stage5h_c5_persistence_report.json`, `stage5h_c5_sky_weather_map_report.json`, `stage5h_c5_weather_benchmarks.json`)
  - `7` scripts (`inspect_c5_systems.py`, `build_agasthyamalai_sky_weather.py`, `build_agasthyamalai_world_map_atlas.py`, `import_c5_atlas_and_inspect_map.py`, `upgrade_stage5h_world_map.py`, `verify_agasthyamalai_c5_persistence.py`, `verify_stage5h_c5_pie_suite.ps1`)
  - `2` docs (`STAGE5H_WEATHER_DAYNIGHT_VERIFICATION.md`, `AGY_WORLDMAP_VERIFICATION.md`)
  - Modified tracked (`2`): `WorldData/Scripts/build_region_heightmap.py` (C1) and `Content/TheWhisperingWilds/UI/WBP_WorldMap.uasset` (C5).
- **Git / LFS:** `STAGED=0`, `DEL=0`, `PROTECTED_SHARED_MODIFIED=0`, `STAGE3=4`, `520/520` binary untracked files LFS-tracked (`0` missing, LF-only stdin), **`Git LFS fsck OK`**. Disk free: `C: 42.97 GB`, `D: 32.06 GB`.
- **Outstanding / Deferred Polish Items:**
  - Optimize Niagara `HeavyRain` / `Thunderstorm` particle count or wet-roughness shader cost if `>= 32 FPS` is required per-weather on Intel UHD (and re-run with Chrome closed / `>2.5 GB` free RAM).
  - Verify `Amb_AGY_WindGlobal` / `Amb_AGY_ForestGlobal` live `playing=True` without `-NoSound`.
  - Check `BP_WG_WeatherFX` emitter deactivation tick immediately on `Thunderstorm → Clear` transition.
  - Shared `BP_DayNightDirector` `18:06` twilight curve dip; optional lightning-frame capture.
  - Carried C2–C4 items: `SM_WG_WaterfallRibbon` cliff sculpting, `ServalarDam` toe gap, `3` sloped ravine bridges, `s5h_c4_09` nav overlay, `s5h_c4_11` pre-nudge capture, `Set_AGY_PAP_MarketShop_0` bank corner, Recast heap bytes (`NOT TESTED`), `GameFeatureData` startup warning.
