# Stage 5B Verification Report — Anamalai Open World Expansion

- **Date:** 2026-12-18
- **Engine & Target:** Unreal Engine `5.8.4` (`"Modules": []`, Blueprint-first, Windows PC `D3D11 SM5`, `r.DynamicGlobalIlluminationMethod = 0`, `r.Nanite.ProjectEnabled = False`, `r.Nanite.Foliage = False`)
- **Active Branch & Ancestry:** `stage5b-anamalai-region` branched from Stage 5A commit `f46404f40c4c41e7b2ab0425f4859c4e83eb42bf` (local repository only; no Git remote configured; no push to GitHub; Unity repository untouched)
- **Playable Expansion Map:** `/Game/TheWhisperingWilds/Maps/L_TN_Anamalai` (`8.064 km × 8.064 km`, `65.03 km²`)
- **Tested Hardware Baseline:** `Acer Acer One Z14-55N`, `Intel(R) Core(TM) i3-N305` (`8` cores / `8` threads), `Intel(R) UHD Graphics` (Driver `32.0.101.7088`), `7.75 GiB` physical RAM, `1280 × 720` viewport (`Slate.bAllowThrottling 0`, `t.MaxFPS 0`, `r.ScreenPercentage 100`)

---

## 1. Stage 5B Verification Matrix

| # | Criterion | Verification Method & Observed Evidence | Status |
|---|---|---|---|
| 1 | Playable Anamalai region exists | Created `/Game/TheWhisperingWilds/Maps/L_TN_Anamalai` (`2,306` World Partition actors: `64` `LandscapeStreamingProxy`, `64` `WorldPartitionHLOD`, `11` Runtime Data Layers all loaded, `12` `BP_WorldPOIMarker`, `7` `BP_WildlifeHabitatZone`, `4` `NavMeshBoundsVolume`, `13` `PCGVolume`s, `6` `45,000`-intensity lanterns, `PlayerStart` at Valparai plaza `(26800.0, 6800.0, 111884.8)`). | **PASS** |
| 2 | Geographic terrain provenance documented | Derived from Copernicus DEM GLO-30 `Copernicus_DSM_COG_10_N10_00_E076_00_DEM.tif` (`45,925,574 B`, `SHA-256: CE4FD32BBC9A7E6BE9048FFE45AAB042DE9A857D4C15FBB2BD2FE3741FC7D683`, `EPSG:4326`, EGM2008 datum, `733.33–1,650.32 m`, `2017 × 2017` @ `4.0 m/quad`). | **PASS** |
| 3 | Region-specific vegetation & environment work | `56` Anamalai-specific assets under `/Game/TheWhisperingWilds/World/Anamalai/` (`23` textures incl. `T_Anamalai_HeightPacked`, `15` materials incl. `94`-expression `M_ANM_Landscape` with `45%` valley moss & `>= 0.66` wet roughness floor + `14` MaterialInstances, `8` multi-LOD meshes, `3` audio waves, `7` `PCG_ANM_*` graphs) plus `/Game/TheWhisperingWilds/UI/T_ANM_WorldMap_Atlas`; all `13` `PCGVolume`s populated totaling `122,147` ISM instances (`0` empty volumes). | **PASS** |
| 4 | Water, waterfalls, roads & navigation work | `WaterBodyLake_ANM_Sholayar` (`920 m × 720 m` static mesh @ `99811.9 cm`) & `WaterBodyLake_ANM_GorgePool` (`@ 76937.7 cm`), `4` downslope `WaterBodyRiver` splines, `10`-segment `WaterfallRibbon` cascade + dual `NS_WG_WaterfallMist` Niagara emitters, `1,212` `<= 24 m` road/trail `SplineMeshActor` segments across `6` routes (`NoCollision` `PCGClearZone`s), and valid `NavMesh_ANM_ValparaiHub` pathing (`len_cm = 1862.2`). | **PASS** |
| 5 | World Partition streaming works | Default PIE spawn loads `6` local proxies (`LandscapeStreamingProxy_3_3_0..5_4_0`); jumping to Topslip streams in `4` northern/eastern deciduous proxies (`5_1_0`, `5_2_0`, `6_1_0`, `6_2_0`) and `POI_ANM_TopslipCamp`. | **PASS** |
| 6 | Dynamic sky & weather transitions work | Verified Sunrise (`6.6h`), Morning (`9.2h`), Noon (`12.2h`), Monsoon (`13.5h`), Storm (`14.5h`), Sunset (`17.8h`), Night (`23.0h` stars + `45,000` lanterns) in live PIE; `0 -> 4` thunderstorm monitor across `110` ticks reached `max_rain = 0.984`, `max_tp = 1.0`, `max_lt = 220000.0`, `vis_frames = 110 / 110`. | **PASS** |
| 7 | Anamalai appears on Tamil Nadu world map | `DA_Region_Anamalai` registered in `DA_WorldRegionRegistry`; `WBP_WorldMap` renders the Anamalai `8.06 km` DEM atlas (`[+] ANAMALAI 10.33N (PLAYABLE)` highlighted), bilingual English/Tamil headers, live `[PLY] ARUN (YOU)` tracking (`X=298, Y=42, Elev=1131 m`), and disabled `BTN_FastTravelLocked` (`IsEnabled = False`). | **PASS** |
| 8 | Stage 5A, Stage 4 & startup remain intact | `DefaultEngine.ini` untouched (`EditorStartupMap` & `GameDefaultMap` = `L_WhisperingWilds`); live PIE preservation checks passed on `L_TN_WesternGhats` (`115` actors + WG atlas switching verified), `L_TN_TestRegion_Nilgiris` (`59` actors), and `L_WhisperingWilds` (`68` actors); `96` Stage 5A excluded paths untouched. | **PASS** |
| 9 | No broken references, errors, or missing LFS | `2,452`-node recursive BFS AssetRegistry audit (`80` content deps + `2,311` OFPA ExternalActors/ExternalObjects verified on disk) found `0` missing dependencies (`missing = []`); all `7` shared/UI Blueprints compile with `0` errors / `0` warnings; `L_TN_Anamalai` `MAP CHECK` logged `ANM_MAPCHECK_ERRS = 0`, `ANM_MAPCHECK_WARNS = 0`, `ANM_LOAD_ERRS = 0`. | **PASS** |
| 10 | Screenshots & benchmark docs complete | Inspected `9` PIE screenshots (`s5b_pie_01..08` + `08_ui`), `4` preservation screenshots (`s5b_preserve_*`), and wrote `WorldData/Derived/stage5b_performance_benchmark.json` + all `5` docs under `Docs/World/Stage5B/`. | **PASS** |

---

## 2. Live PIE Core, Sky, Weather & World Map Telemetry

### 2.1 Core Spawn, Audio, & Navigation Check (`ANM_PIE_CORE`)
- **Default Proxies Loaded at Valparai Spawn (`6`):** `LandscapeStreamingProxy_3_3_0`, `LandscapeStreamingProxy_3_4_0`, `LandscapeStreamingProxy_4_3_0`, `LandscapeStreamingProxy_4_4_0`, `LandscapeStreamingProxy_5_3_0`, `LandscapeStreamingProxy_5_4_0`.
- **Loaded Living World Actors in Initial Cell:** `1` POI (`POI_ANM_ValparaiStation`), `2` wildlife habitat zones (`habs_loaded = 2`).
- **Active Ambient Audio Beds:** `Amb_ANM_WindGlobal = True`, `Amb_ANM_RainforestGlobal = True`, `Amb_ANM_ValparaiRiverSound = True`.
- **Synchronous NavMesh Path Test (`NavMesh_ANM_ValparaiHub`):** `ps = True`, `pe = True`, `valid = True`, `len_cm = 1862.2`.
- **Topslip Streaming Delta (`STREAM_DELTA_ANM`):** Teleporting to Topslip unloaded Valparai and streamed in `4` proxies (`LandscapeStreamingProxy_5_1_0`, `5_2_0`, `6_1_0`, `6_2_0`) plus `POI_ANM_TopslipCamp`.

### 2.2 Day/Night, Weather States & `ANM_WEATHER_INTERP`
| Capture Shot | `Hour` | `ws` | `rain_mpc` / `wet_mpc` | `night_mpc` | Visual Verification Summary (from inspected PNGs) |
|---|---:|---:|---:|---:|---|
| [s5b_pie_01_morning_valparai_station.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5b_pie_01_morning_valparai_station.png) | `9.2` | `0` (Clear) | `0.0 / 0.1` | `0.0` | Evergreen canopy, palms, ferns, logs, stilt timber cabins & watchtower grounded on lush olive-moss soil. |
| [s5b_pie_02_sunrise_sholayar_reservoir.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5b_pie_02_sunrise_sholayar_reservoir.png) | `6.6` | `5` (Mist) | `0.05 / 0.25` | `0.0` | Full `920 m × 720 m` turquoise `WaterBodyLake_ANM_Sholayar` water surface with warm sunrise grazing shoreline islands (`0` floating foliage). |
| [s5b_pie_03_monsoon_sholayar_waterfall.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5b_pie_03_monsoon_sholayar_waterfall.png) | `13.5` | `3` (Heavy Rain) | `0.9 / 0.9` | `0.0` | Multi-segment cascade ribbon falling into turquoise `WaterBodyLake_ANM_GorgePool` flanked by boulders, rain streaks visible across frame. |
| [s5b_pie_04_noon_topslip_deciduous.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5b_pie_04_noon_topslip_deciduous.png) | `12.2` | `0` (Clear) | `0.0 / 0.05` | `0.0` | Moist deciduous trees, bamboo clumps, undergrowth ferns, Topslip stilt huts, watchtower, signpost & forest road ribbon. |
| [s5b_pie_05_sunset_grasshills_peak.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5b_pie_05_sunset_grasshills_peak.png) | `17.8` | `1` (Cloudy) | `0.0 / 0.05` | `0.0` | Low golden sunset over high Grass Hills shola-grassland slopes, gneiss rocks, watchtower & signpost seated cleanly at summit shoulder. |
| [s5b_pie_06_storm_valley_bridge.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5b_pie_06_storm_valley_bridge.png) | `14.5` | `4` (Thunderstorm) | `1.0 / 1.0` | `0.0` | Timber bridge connecting road spans above valley floor with dark storm rain streaks and winding `ValparaiRiver` in distance. |
| [s5b_pie_07_night_valparai_lanterns.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5b_pie_07_night_valparai_lanterns.png) | `23.0` | `0` (Clear Night) | `0.0 / 0.0` | `1.0` | Starfield night sky (`M_SkyStars`), deep blue moonlight & warm pools from `45,000`-intensity settlement lanterns under cabins/tower. |
| [s5b_pie_08_world_map_anamalai_ui.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5b_pie_08_world_map_anamalai_ui.png) | `11.5` | `0` (Clear) | `0.0 / 0.1` | `0.0` | `WBP_WorldMap` automatically renders Anamalai atlas (`X=298, Y=42, Elev=1131 m`), `[+] ANAMALAI 10.33N (PLAYABLE)`, & `FAST TRAVEL [LOCKED]` disabled (`IsEnabled = False`). |

- **Telemetry Timing Note:** When `rain_vis` was polled immediately synchronously inside `set_sky_weather`, `BP_WG_WeatherFX` updated `RainSheetComp` on the subsequent engine tick; during continuous `ANM_WEATHER_INTERP` monitoring (`110` ticks), `rain` ramped smoothly from `0.0` (`t0` `vis=false`) to `0.984`, `ThunderPulse` hit `1.0`, `LightningFlashLight` peaked at `220,000.0`, and `RainSheetComp` stayed visible on `110 / 110` frames.

---

## 3. Performance Benchmark Comparison: Stage 5B (`L_TN_Anamalai`) vs. Stage 5A (`L_TN_WesternGhats`)

Both suites were captured in live PIE at `1280 × 720` (`Slate.bAllowThrottling 0`, `t.MaxFPS 0`, `r.ScreenPercentage 100`) on **`Acer One Z14-55N` (`Intel Core i3-N305`, `Intel UHD Graphics`, `7.75 GiB` RAM)** and persisted in [stage5b_performance_benchmark.json](file:///D:/TheWhisperingWilds/WorldData/Derived/stage5b_performance_benchmark.json). These figures apply specifically to this integrated-GPU hardware baseline and are not claimed as universal frame rates across discrete-GPU configurations.

| Stage & Region Zone | Avg Frame (ms) | Min / Max (ms) | Avg FPS | Process RAM (MB) | Proxies | PCG Instances |
|---|---:|---:|---:|---:|---:|---:|
| Stage 5A — `OotyHub` | `23.62` | `16.67 / 85.93` | `42.3` | `1,342.8` | `16` | `20,958` |
| Stage 5A — `PykaraMudumalai` | `26.12` | `16.67 / 107.19` | `38.3` | `1,404.5` | `2` | `0` |
| Stage 5A — `AvalancheHamlet` | `33.02` | `21.36 / 102.07` | `30.3` | `1,458.6` | `6` | `21,515` |
| Stage 5A — `CoonoorTea` | `25.95` | `16.67 / 68.26` | `38.5` | `1,866.0` | `9` | `46,311` |
| Stage 5A — `CoonoorFalls` | `37.73` | `16.67 / 125.68` | `26.5` | `1,425.0` | `1` | `11,688` |
| **Stage 5A Mean / Peak** | **`29.29`** | **Max hitch `125.68`** | **`35.18`** | **`1,499.4` mean / `1,866.0` peak** | `1–16` | — |
| Stage 5B — `ValparaiHub` | `27.32` | `19.02 / 115.58` | `36.6` | `752.0` | `6` | `25,203` |
| Stage 5B — `SholayarWaterfall` | `35.46` | `17.22 / 75.67` | `28.2` | `744.8` | `2` | `15,580` |
| Stage 5B — `TopslipDeciduous` | `27.53` | `16.67 / 72.85` | `36.3` | `834.7` | `4` | `18,462` |
| Stage 5B — `GrassHillsPeak` | `27.96` | `20.79 / 107.05` | `35.8` | `853.7` | `4` | `11,422` |
| Stage 5B — `ValleyEstate` | `25.32` | `16.67 / 80.31` | `39.5` | `1,160.5` | `6` | `16,342` |
| **Stage 5B Mean / Peak** | **`28.72`** | **Max hitch `115.58`** | **`35.28`** | **`869.1` mean / `1,160.5` peak** | `2–6` | — |

- **Observed Efficiency Gains:**
  - **Peak Process Memory:** Dropped **`37.8%`** (`1,160.5 MB` peak in Stage 5B vs `1,866.0 MB` in Stage 5A; mean RAM down **`42.0%`** from `1,499.4 MB` to `869.1 MB`) via explicit per-entry PCG culling (`65–125 m` undergrowth/grass, `160–280 m` bamboo, `240–420 m` canopy), compact `1,008 m` tile streaming (`2–6` loaded proxies vs up to `16`), and bounded `512/1024 px` biome textures.
  - **Waterfall & Forest Settlement Throughput:** `SholayarWaterfall` sustained **`28.2 FPS` (`35.46 ms`, max hitch `75.67 ms`)** with `15,580` PCG instances vs `CoonoorFalls` at `26.5 FPS` (`37.73 ms`, max hitch `125.68 ms`, `11,688` PCG instances); `ValparaiHub` (`452` hub actors + `25,203` rainforest instances) sustained **`36.6 FPS` (`27.32 ms`)** vs `AvalancheHamlet`'s `30.3 FPS` (`33.02 ms`, `21,515` PCG instances).

---

## 4. Asset Dependency, Map Check & Stage 4/5A Preservation Audit

- **Asset Reference Audit (`L_TN_Anamalai` + `56` `/Game/TheWhisperingWilds/World/Anamalai` assets + `DA_Region_Anamalai` + `DA_WorldRegionRegistry` + `WBP_WorldMap` + `BP_WorldMapController`):**
  - Recursive BFS across AssetRegistry soft & hard dependencies (`2,452` visited `/Game/` packages: `61` roots, `80` content dependencies, `2,311` One-File-Per-Actor `__ExternalActors__` / `__ExternalObjects__` dependencies verified on disk) reported **`0` missing assets (`missing = []`, `2,311 / 2,311` external actor packages present on disk)**. *(Note: single-hop `EditorAssetLibrary.does_asset_exist()` inside `final_audit_stage5b.ps1` returns `False` for hidden OFPA `__External*__` paths by design, while confirming `0` non-external missing references; disk validation confirmed all `2,311` OFPA files exist.)*
- **Blueprint & Level Health:**
  - All `7` compiled Blueprints/Widgets (`BP_DayNightDirector`, `BP_WeatherDirector`, `BP_WG_WeatherFX`, `BP_WorldPOIMarker`, `BP_WildlifeHabitatZone`, `BP_WorldMapController`, `WBP_WorldMap`) reported **`0` compile errors and `0` warnings**.
  - `L_TN_Anamalai` `MAP CHECK`: **`ANM_MAPCHECK_ERRS = 0`**, **`ANM_MAPCHECK_WARNS = 0`**, **`ANM_LOAD_ERRS = 0`**.
- **Stage 5A, Stage 4 & Opening Cinematic Preservation:**
  - `Config/DefaultEngine.ini` keeps `EditorStartupMap` & `GameDefaultMap` = `/Game/TheWhisperingWilds/Maps/L_WhisperingWilds.L_WhisperingWilds` (`r.DynamicGlobalIlluminationMethod = 0`, `r.Nanite.ProjectEnabled = False`).
  - `L_TN_WesternGhats` (`PRESERVE_wg = 115` actors in PIE) verified visually ([s5b_preserve_wg.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5b_preserve_wg.png)) including automatic `WBP_WorldMap` switching back to the `20.16 km` Western Ghats atlas ([s5b_preserve_wg_map_ui.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5b_preserve_wg_map_ui.png)).
  - `L_TN_TestRegion_Nilgiris` (`PRESERVE_nilgiris = 59` actors in PIE) verified visually ([s5b_preserve_nilgiris.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5b_preserve_nilgiris.png)).
  - `L_WhisperingWilds` (`PRESERVE_startup = 68` actors in PIE) verified visually ([s5b_preserve_startup.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5b_preserve_startup.png)).
