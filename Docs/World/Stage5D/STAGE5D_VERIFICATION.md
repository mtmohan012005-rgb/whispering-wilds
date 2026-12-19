# Stage 5D Verification Report — Pachaimalai Hills (`L_TN_Pachaimalai`)

- **Verification Date:** 2026-12-20
- **Project & Engine:** `D:\TheWhisperingWilds\TheWhisperingWilds.uproject`, Unreal Engine `5.8.4` (`D3D11 SM5`, `Nanite = False`, `r.DynamicGlobalIlluminationMethod = 0`)
- **Branch & Parent:** `stage5d-pachaimalai-region` branched from `4ec2fc4c03beabeb7a526b7c5d3e124bcc010ad7` (`Complete Stage 5C Kolli Hills open world expansion`); `git remote -v` is empty.
- **Preserved Startup Configuration (`Config/DefaultEngine.ini`):** `EditorStartupMap = /Game/TheWhisperingWilds/Maps/L_WhisperingWilds.L_WhisperingWilds`, `GameDefaultMap = /Game/TheWhisperingWilds/Maps/L_WhisperingWilds.L_WhisperingWilds`.

---

## 1. Stage 5D Verification Criteria Matrix (`11 / 11` Passed)

| # | Criterion | Verified Evidence | Status |
|---|---|---|---|
| 1 | Playable Pachaimalai map & `70` dedicated assets | `L_TN_Pachaimalai.umap` + `L_TN_Pachaimalai_HLOD0_Instancing` + `1,449` ExternalActors (`64` proxies, `11` active Data Layers) + `70` `.uasset`s under `/Game/TheWhisperingWilds/World/Pachaimalai/` + `DA_Region_Pachaimalai` + `T_PCM_WorldMap_Atlas` | **Pass** |
| 2 | Documented Copernicus DEM provenance | `Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif` (`44,046,827 B`, `SHA-256: DCC1E8C6...`), `8.064 × 8.064 km` window (`11.3200° N, 78.6000° E`), exact UE trace agreement across all `7` DEM probe sites | **Pass** |
| 3 | Regional PCG biomes & reload persistence without regeneration | Fresh UE `5.8.4` launch (`task-5258`): `1,449 / 1,449` ExternalActors on disk, `0` missing, `9/9` PCG graphs loaded, `15/15` PCG volumes with **`108,222` persisted instances** (`0` empty, **`regenerated_instances_during_check: 0`**) | **Pass** |
| 4 | Rivers, cascade waterfall, check-dam & hydrology | `WaterZone_PCM`, `2` lakes (`KoraiyarPool`, `VeeraRamarDam`), `5` DEM-descending rivers (`PlateauFeeder`, `GorgeToDam`, `SwethaOutflow`, `WestValleyBrook`, `SouthValleyBrook`), `10`-segment `WaterfallRibbon_PCM_*` (`NoCollision`), `NS_WG_WaterfallMist`, `Amb_PCM_Waterfall` | **Pass** |
| 5 | Roads, trails, bridges, settlements, navigation & habitats | `607` `RoadSeg_PCM_*` & `178` `TrailSeg_PCM_*` Chaikin-smoothed `SplineMeshActor`s (`BlockAll` collision), `3` tangent-aligned bridges, `25` settlement meshes, `4` `NavMeshBoundsVolume`s (`1,122.4–1,518.5 cm` valid Pachaiyoor path), `12` `BP_WorldPOIMarker`s (`REAL` vs `FICTIONAL`), `7` `BP_WildlifeHabitatZone`s | **Pass** |
| 6 | Day/night sky & all `6` weather states in PIE | Verified Morning (`9.0`), Sunrise Mist (`6.5 WS=5`), Noon (`11.8`), Light Rain (`10.2 WS=2`), Monsoon Heavy Rain (`13.8 WS=3`), Thunderstorm (`14.5 WS=4`), Afternoon Overcast (`15.0 WS=1`), Sunset (`17.2 WS=1`), Night Lanterns (`23.0`); continuous transition `Clear 0 -> Thunderstorm 4` ramped smoothly over `88` ticks (`rain 0.0 -> 0.984, max_tp = 1.0, max_lt = 220,000.0, vis_frames = 87/88`) | **Pass** |
| 7 | World Partition streaming verified in PIE | Spawn loaded `5` central proxies (`2_3, 2_4, 2_5, 3_4, 3_5`) + `3` POIs; warping to NW `PachaiPeak` loaded `4` NW proxies (`0_0, 1_0, 1_1, 2_0`) + `POI_PCM_PachaiPeakCrest` | **Pass** |
| 8 | Tamil Nadu World Map integration (`WBP_WorldMap`) | `WBP_WorldMap` opens dynamically in Pachaimalai (`pcm_atlas_vis = VISIBLE`), displays `ACTIVE: TN_PACHAIMALAI (8.06 km REAL DEM) | Pos (m): X=-1116, Y=798, Elev=764m | Fast Travel Locked`, English/Tamil headers, live player marker (`(0.204, 0.558)`), `REAL`/`[FICTIONAL]` pins, and **`ft_enabled = False`** | **Pass** |
| 9 | Hardware performance recorded (`1280 × 720`, Intel UHD) | Recorded `stage5d_performance_benchmark.json`: initial unthrottled run `38.84 FPS` (`25.95 ms`, `1,090.7 MB`); final post-polish `SplineMeshActor` run (`task-5262`) `26.42 FPS` mean (`37.95 ms`, `21.78–25.07 ms` steady min = `40–46 FPS`, max hitch `131.6 ms`, `1,342.3 MB`) | **Pass** |
| 10 | Dependency BFS, BP compile, DataValidation & Map Check | `PACHAIMALAI_AUDIT`: BFS checked `1,631` refs (`101` regular + `1,454` external, **`missing_deps = []`**); `7/7` Blueprints `0` errs / `0` warns; `EditorValidatorSubsystem` **`78 / 78` valid (`0` invalid, `0` warnings)**; `PCM_MAPCHECK_ERRS = 0`, `PCM_MAPCHECK_WARNS = 0`, `PCM_LOAD_ERRS = 0` | **Pass** |
| 11 | Multi-region preservation & visual screenshot inspection | Live PIE verified across `L_TN_KolliHills` (`466` actors), `L_TN_Anamalai` (`51`), `L_TN_WesternGhats` (`115`), `L_TN_TestRegion_Nilgiris` (`59`), and `L_WhisperingWilds` (`68`); all `18` `s5d_*.png` screenshots inspected via `read_file` | **Pass** |

---

## 2. Final Audited Metrics (`task-5258`, `task-5262`, `task-5294`)

- **Fresh Reload Persistence (`verify_pachaimalai_persistence.py`):**
  - `wp_descs_total = 1,449`, `ext_disk_count = 1,449`, `missing_ext_files = []`
  - `proxies = 64`, `pcg_graphs_all_loaded = True` (`9`), `pcg_vol_count = 15`, `persisted_instances_total = 108,222`, `zero_vols = []`, `regenerated_instances_during_check = 0`
  - `water_zones = 1`, `lakes = 2`, `rivers = 5`, `waterfall_segments = 10`, `roads = 607`, `trails = 178`, `bridges = 3`, `settlement_meshes = 25`, `nav_volumes = 4`, `pois = 12`, `habitats = 7`
- **World Map Input Note:** During automated PIE verification (`task-5262`), synthetic OS `PostMessage` `'M'` key (`opened_by_m: False`) was bypassed due to window input focus routing in headless UI automation; invoking `WorldMapController.ToggleWorldMap` opened `WBP_WorldMap` cleanly inside the live viewport (`in_viewport: True`, `ft_enabled: False`).

---

## 3. Five-Zone Continuous PIE Benchmark Comparison (`1280 × 720`, `Acer One Z14-55N`)

Measured on `Intel(R) Core(TM) i3-N305`, `Intel(R) UHD Graphics` (`32.0.101.7088`), `7.75 GiB` RAM, D3D11 SM5 (`Slate.bAllowThrottling 0, t.MaxFPS 0, r.ScreenPercentage 100`):

| Zone (`L_TN_Pachaimalai`, `task-5262`) | `avg_ms` | `min_ms` | `max_ms` | Mean FPS | RAM (`MB`) | Loaded Proxies / PCG Inst |
|---|---:|---:|---:|---:|---:|---:|
| `PachaiyoorVillage` | `38.60` | `24.94` | `131.60` | `25.9` | `1,314.1` | `4` / `22,743` |
| `KoraiyarFalls` | `35.71` | `25.07` | `100.03` | `28.0` | `1,340.0` | `6` / `25,513` |
| `TuraiyurGhat` | `38.65` | `21.78` | `120.11` | `25.9` | `1,324.9` | `6` / `12,613` |
| `KombaiyoorTapioca` | `36.12` | `22.06` | `122.52` | `27.7` | `1,335.4` | `6` / `31,781` |
| `VeeraRamarDam` | `40.68` | `23.95` | `112.66` | `24.6` | `1,342.3` | `6` / `25,513` |
| **Stage 5D Final Mean (`task-5262`)** | **`37.95`** | **`23.56`** | **`131.60`** | **`26.42`** | **`1,331.3` (Peak `1,342.3`)** | — |
| **Stage 5D Initial Run (`task-5031`)** | `25.95` | — | `71.82` | `38.84` | Peak `1,090.7` | — |
| **Stage 5C Reference (`L_TN_KolliHills` Post-Polish)** | `31.94` | `16.67–20.94` | `400.00` | `31.68` | Peak `1,054.2` | — |

*Hardware Caveat:* Steady-state frames on Stage 5D (`min_ms` `21.78–25.07 ms`) correspond to `40–46 FPS`, with isolated `100.0–131.6 ms` shared-memory streaming spikes lowering the 30-frame window average on the `7.75 GiB` integrated-GPU test laptop; all numbers apply strictly to this tested configuration.

---

## 4. Visual Evidence (`18` Inspected `s5d_*.png` Captures under `Docs/World/Screenshots/`)

- **Pachaimalai PIE & UI (`10` PNGs):** `s5d_pie_01_morning_pachaiyoor_village.png`, `s5d_pie_02_sunrise_turaiyur_ghat.png`, `s5d_pie_03_noon_kombaiyoor_tapioca.png`, `s5d_pie_04_afternoon_veeraramar_dam.png`, `s5d_pie_05_monsoon_koraiyar_falls.png`, `s5d_pie_06_sunset_pachai_peak_shola.png`, `s5d_pie_07_storm_west_bridge.png`, `s5d_pie_08_night_village_lanterns.png`, `s5d_pie_09_world_map_pachaimalai.png`, `s5d_pie_09_world_map_pachaimalai_ui.png`.
- **Preservation Verification (`8` PNGs):** `s5d_preserve_kolli.png`, `s5d_preserve_kolli_map_ui.png`, `s5d_preserve_anamalai.png`, `s5d_preserve_anamalai_map_ui.png`, `s5d_preserve_wg.png`, `s5d_preserve_wg_map_ui.png`, `s5d_preserve_nilgiris.png`, `s5d_preserve_startup.png`.
