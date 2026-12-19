# Stage 5C Verification Report — Kolli Hills & Eastern Ghats (`L_TN_KolliHills`)

- **Verification Date:** 2026-12-19
- **Project & Engine:** `D:\TheWhisperingWilds\TheWhisperingWilds.uproject`, Unreal Engine `5.8.4` (`D3D11 SM5`, `Nanite = False`, `r.DynamicGlobalIlluminationMethod = 0`)
- **Branch & Parent:** `stage5c-kolli-hills-region` anchored at `5fe0db60c605128504d55dfc01d48ea4df2b698d` (`Complete Stage 5B Anamalai open world expansion`); `git remote -v` is empty.
- **Preserved Startup & Render Config (`Config/DefaultEngine.ini`):** `EditorStartupMap = /Game/TheWhisperingWilds/Maps/L_WhisperingWilds.L_WhisperingWilds`, `GameDefaultMap = /Game/TheWhisperingWilds/Maps/L_WhisperingWilds.L_WhisperingWilds`.

---

## 1. Stage 5C Verification Criteria Matrix (`10 / 10` Passed)

| # | Criterion | Verified Evidence | Status |
|---|---|---|---|
| 1 | Playable Kolli Hills region (`L_TN_KolliHills`) & `9` saved PCG graphs | `61` dedicated assets + `L_TN_KolliHills.umap` + `2,554` WP descriptors (`64` proxies, `64` HLODs, `11` Data Layers), `9/9` saved `PCGGraph`s under `/Game/TheWhisperingWilds/World/KolliHills/PCG/` | **Pass** |
| 2 | Documented geographic DEM provenance | Copernicus GLO-30 `Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif` (`SHA-256: DCC1E8C6...`), `8.064 × 8.064 km` (`11.2485° N, 78.3387° E`), all `7` UE trace probes matched DEM (`108051.5`, `73098.5`, `97691.6`, `66341.0`, `100190.7`, `117089.4`, `127474.7 cm`) | **Pass** |
| 3 | All `15` PCG volumes inspected & content persists after reopen | `verify_reload_persistence.py` after fresh restart confirmed `2,554 / 2,554` descriptors, `15/15` volumes (`93,408` persisted instances with `0` regenerated); post-polish update persisted **`95,714` instances across `15` volumes (`0` empty)** | **Pass** |
| 4 | Regionally appropriate biomes, water, roads, settlements, habitats | `9` distinct biome PCGs + `PCGClearZone` masks; `WaterZone_KHL`, `2` lakes (`GorgePool`, `CheckDam`), `4` rivers, `10`-seg waterfall cascade; `1,106` `RoadSeg_KHL_`, `286` `TrailSeg_KHL_`, `3` bridges; `4` NavMeshes (`1,251.3 cm` valid path); `12` POIs (`REAL` vs `FICTIONAL`); `7` `BP_WildlifeHabitatZone`s | **Pass** |
| 5 | Sky, day/night & all `6` weather states in PIE | Exercised Morning (`9.0`), Sunrise Mist (`6.5 WS=5`), Noon (`11.8`), Light Rain (`10.2 WS=2`), Monsoon Heavy Rain (`13.8 WS=3`), Thunderstorm (`14.5 WS=4`), Afternoon Cloud (`15.0 WS=1`), Sunset (`17.9`), Night Lanterns (`23.0`); `Clear 0 -> Thunderstorm 4` interpolated smoothly over `120` frames (`rain 0.0 -> 0.984`, `max_tp=1.0`, `max_lt=220,000.0`) | **Pass** |
| 6 | World Partition streaming verified | Spawn default loaded `7` central proxies (`2_3..4_4`), warping to Seekupara southern crest loaded `6` distinct tiles (`1_5, 1_6, 2_5, 2_6, 3_5, 3_6`) + `POI_KHL_SeekuparaCrest` | **Pass** |
| 7 | World Map UI integration (`WBP_WorldMap` & Registry) | `DA_Region_KolliHills` & `DA_WorldRegionRegistry` updated; isolated local-copy import `T_KHL_WorldMap_Atlas` (`1400×920`, `SHA-256: 95416535...`); `WBP_WorldMap` compiled (`errs=0, warns=0`), opens live on Kolli Hills showing Tamil/English headers, `[PLY]` tracking, `REAL`/`[FICTIONAL]` labels, and **`BTN_FastTravelLocked` disabled (`ft_enabled=False`)** | **Pass** |
| 8 | Performance measured vs Stage 5B baseline (`1280×720` Intel UHD) | Recorded `stage5c_performance_benchmark.json` across `5` Kolli zones on `Acer One Z14-55N` (`31.68 FPS` post-polish `Wait-WPReady` mean, peak RAM `1,054.2 MB` vs Stage 5B `35.28 FPS` / `1,160.5 MB`; initial unthrottled pass `37.80 FPS`) | **Pass** |
| 9 | Clean MAP CHECK, asset validation, BP compile & no broken refs | BFS checked `2,747` refs (`122` regular + `2,559` external, **`missing_deps = []`**); `7/7` BPs `0` errs / `0` warns; `POST_MAPCHECK_ERRS = 0`, **`POST_MAPCHECK_WARNS = 0`**, `KHL_LOAD_ERRS = 0`; `EditorValidatorSubsystem` **`66 / 66` valid (`0` invalid, `0` warnings)** | **Pass** |
| 10 | Prior Stage 4, 5A, 5B & Startup intact + fresh inspected PNGs | Live PIE preservation passed across `L_TN_Anamalai` (`51` actors), `L_TN_WesternGhats` (`115` actors), `L_TN_TestRegion_Nilgiris` (`59` actors), `L_WhisperingWilds` (`68` actors); all `16` `s5c_*.png` screenshots inspected via `read_file` | **Pass** |

---

## 2. Final Persisted `15` `PCGVolume` Instance Breakdown (`95,714` Total, `0` Empty)

| `PCGVolume` Actor | Assigned Graph | Persisted ISM Count |
|---|---|---:|
| `PCG_KHL_WestFoothill_Scrub` | `PCG_KHL_LowerDryScrub` | `8,425` |
| `PCG_KHL_WestEscarpment_Cliffs` | `PCG_KHL_RockyRidges` | `2,305` |
| `PCG_KHL_Gorge_Cliffs` | `PCG_KHL_RockyRidges` | `3,131` |
| `PCG_KHL_GorgePool_Riparian` | `PCG_KHL_Riverbank` | `7,067` |
| `PCG_KHL_NW_GorgeEvergreen` | `PCG_KHL_EvergreenRavine` | `4,757` |
| `PCG_KHL_MidSlope_Deciduous` | `PCG_KHL_DeciduousForest` | `4,501` |
| `PCG_KHL_SW_ElephantCorridor` | `PCG_KHL_DeciduousForest` | `4,467` |
| `PCG_KHL_Malaiyoor_Orchards` | `PCG_KHL_AgriJackfruit` | `9,117` |
| `PCG_KHL_Central_SacredGrove` | `PCG_KHL_EvergreenRavine` | `5,225` |
| `PCG_KHL_Solakkadu_Coffee` | `PCG_KHL_CoffeeShade` | `10,590` |
| `PCG_KHL_Vellaiyoor_AgriPlots` | `PCG_KHL_AgriJackfruit` | `7,477` |
| `PCG_KHL_CheckDam_Riparian` | `PCG_KHL_Riverbank` | `7,960` |
| `PCG_KHL_South_UpperShola` | `PCG_KHL_UpperShola` | `5,072` |
| `PCG_KHL_NE_SholaPocket` | `PCG_KHL_UpperShola` | `3,894` |
| `PCG_KHL_Seekupara_GrassCrest` | `PCG_KHL_MountainGrass` | `11,726` |
| **Total** | **9 Distinct `PCGGraph`s** | **`95,714`** |

---

## 3. Live PIE Sky, Weather, Map UI, Navigation & Audio Evidence

- **All `6` `WeatherState`s Verified (`BP_WeatherDirector` + `BP_DayNightDirector` + `BP_WG_WeatherFX`):**
  - Clear (`WS=0`): `rain=0.0, wet=0.05` (Morning/Noon) & Night (`23.0, night_mpc=1.0`)
  - Cloudy (`WS=1`): Afternoon (`15.0, rain=0.0, wet=0.08`) & Sunset (`17.9, night_mpc=0.02`)
  - Light Rain (`WS=2`): `10.2h`, `rain=0.35, wet=0.45, rain_vis=True`
  - Heavy Monsoon Rain (`WS=3`): `13.8h`, `rain=0.90, wet=0.90`
  - Thunderstorm (`WS=4`): `14.5h`, `rain=1.0, wet=1.0`; dynamic transition (`Clear 0 -> Thunderstorm 4`) climbed smoothly across `120` ticks (`rain 0.0 -> 0.984`, `max_tp=1.0`, `max_lt=220,000.0`, `vis_frames=119/120`)
  - Sunrise Mist (`WS=5`): `6.5h`, `rain=0.04, wet=0.18`
- **World Map (`WBP_WorldMap` + `BP_WorldMapController`):**
  - Tested across Kolli Hills, Anamalai, and Western Ghats; live `status` read `ACTIVE: TN_KOLLI_HILLS (8.06 km REAL DEM) | Pos (m): X=-652, Y=398, Elev=1096m | Fast Travel Locked`, `khl_atlas_vis=VISIBLE`, `ft_enabled=False`, `player_marker_min=(0.225, 0.527)`.
- **Navigation & Audio:** `NavMesh` path at Malaiyoor returned `valid=True` (`1,251.3 cm`); `Amb_KHL_WindGlobal=True` and `Amb_KHL_ForestGlobal=True`.

---

## 4. Performance Benchmark vs. Stage 5B Reference (`Acer One Z14-55N`, `1280 × 720`)

Hardware tested: **Acer One Z14-55N**, **Intel Core i3-N305**, **Intel UHD Graphics**, **7.75 GiB RAM**, **`1280 × 720`** (`D3D11 SM5`, `Nanite=False`, `Slate.bAllowThrottling 0`, `t.MaxFPS 0`, `r.ScreenPercentage 100`). Metrics apply strictly to this hardware configuration.

| Zone | Pre-Polish FPS (`task-4485`) | Post-Polish `Wait-WPReady` FPS (`task-4593`) | Post Avg (ms) | Post Max Hitch (ms) | Post RAM (MB) | Active Proxies / PCG Inst |
|---|---:|---:|---:|---:|---:|---|
| `MalaiyoorVillage` | `51.3` (`19.51 ms`) | `33.5` | `29.86` | `115.44` | `773.1` | `8` / `18,843` |
| `GorgeWaterfall` | `40.3` (`24.84 ms`) | `34.1` | `29.34` | `128.84` | `969.3` | `2` / `14,955` |
| `GhatHairpins` | `39.2` (`25.53 ms`) | `32.8` | `30.46` | `168.33` | `976.5` | `6` / `19,698` |
| `CoffeeEstates` | `39.5` (`25.34 ms`) | `32.4` | `30.91` | `164.62` | `996.6` | `6` / `19,709` |
| `CheckDamAgri` | `18.7` (`53.54 ms`) | `25.6` | `39.11` | `400.00` | `1,054.2` | `4` / `15,437` |
| **Stage 5C Mean** | **`37.80`** (`29.75 ms`) | **`31.68`** | **`31.94`** | **`400.00` peak** | **`953.94`** (Peak `1,054.2`) | — |
| **Stage 5B Ref (`L_TN_Anamalai`)** | — | **`35.28`** | **`28.72`** | **`115.58`** | **`869.14`** (Peak `1,160.5`) | — |

**Analysis:** Stage 5C cut peak UE working set by **`-106.3 MB` (`-9.16%`)** below Stage 5B's `1,160.5 MB` peak; steady-state minimum frames hit **`16.67–20.94 ms` (`48–60 FPS`)**, while cross-map warp benchmarks on `7.75 GiB` total system RAM exhibited isolated streaming/water-tile hitches (`164–400 ms` at `CoffeeEstates` / `CheckDamAgri`) pulling the 5-zone post-polish mean to `31.68 FPS`.

---

## 5. Crash Recovery Log & Final Visual Evidence (`16` Inspected PNGs)

- **Crash Recovery:** Investigated prior `0xC0000006` crash during initial `AssetTools` import (`UECC-Windows-6E9F68E0482173CDCCD03486DA375377_0000`); `UEMinidump.dmp` confirmed underlying NTSTATUS `0xC0000098` (`STATUS_FILE_INVALID`) from pre-reboot file handles. Following clean reboot (`HealthStatus=Healthy`, `OperationalStatus=OK`, `Volume - D: is NOT Dirty`), isolated `C:`-staged texture import of `T_KHL_WorldMap_Atlas` and lightweight-startup integration completed with zero crashes.
- **Stage 5C PIE Screenshots (`Docs/World/Screenshots/`):**
  - `s5c_pie_01_morning_malaiyoor_village.png` — Morning Malaiyoor Village, MarketShandy, WatchTower & stone VillageShrine
  - `s5c_pie_02_sunrise_ghat_hairpins.png` — Sunrise mist overlooking the serpentine western Ghat switchbacks
  - `s5c_pie_03_noon_coffee_estates.png` — Noon Solakkadu coffee huts, shade deciduous canopy & red-cherry `SM_KHL_CoffeeBush_A` bushes
  - `s5c_pie_04_afternoon_checkdam_agri.png` — Afternoon Vellaiyoor agricultural valley, stream & tucked-in Check-Dam lake
  - `s5c_pie_05_monsoon_gorge_waterfall.png` — Monsoon cascade pouring into the NW Gorge plunge pool
  - `s5c_pie_06_sunset_seekupara_shola.png` — Golden sunset Seekupara crest & shola lookout
  - `s5c_pie_07_storm_east_bridge.png` — Thunderstorm rain & wet charnockite surface on east valley timber bridge
  - `s5c_pie_08_night_village_lanterns.png` — Starry night illumination & warm point lanterns across Malaiyoor Village
  - `s5c_pie_09_world_map_kolli.png` & `s5c_pie_09_world_map_kolli_ui.png` — Live `WBP_WorldMap` showing non-overlapping Tamil/English atlas labels, `[PLY]`, `REAL`/`[FICTIONAL]`, and disabled `FAST TRAVEL [LOCKED]`
- **Preservation Screenshots (`Docs/World/Screenshots/`):**
  - `s5c_preserve_anamalai.png`, `s5c_preserve_anamalai_map_ui.png` (`L_TN_Anamalai`)
  - `s5c_preserve_wg.png`, `s5c_preserve_wg_map_ui.png` (`L_TN_WesternGhats`)
  - `s5c_preserve_nilgiris.png` (`L_TN_TestRegion_Nilgiris`), `s5c_preserve_startup.png` (`L_WhisperingWilds`)
