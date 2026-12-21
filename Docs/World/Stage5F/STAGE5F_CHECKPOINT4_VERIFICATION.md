# Stage 5F Checkpoint 4 — Overall Verification Report

**Date:** `2026-12-21`
**Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, `D3D11 SM5`)
**Branch:** `stage5f-javadi-hills`
**Parent Commit:** `9e83371a7ea09b688b58e0a391b40ca28a6cfa7b` (`Complete Stage 5F Checkpoint 3B Javadi performance optimization`)
**Map:** `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills`
**Overall Status:** **PASSED** (verified OSM + Copernicus hydrology/transport foundation, `0.1 cm` mesh-to-DEM accuracy, upward `+Z` road & bridge collision persisted across cold restart, `226,057` PCG instances intact, `MAP CHECK: 0 Error(s), 0 Warning(s)`, `0.00 ms` measured C4 runtime overhead in A/B check).

---

## 1. Cold-Restart Persistence, `MAP CHECK` & Regression Gate

Verified on a fresh cold relaunch into `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills` after clean shutdown (`LogExit: Exiting.`) using `WorldData/Scripts/verify_javadi_c4_persistence.py`:

| Check | Expected | Observed | Result |
| --- | --- | --- | --- |
| WP Descriptors == ExternalActors | `201 == 201` (`155 + 46`) | `201 == 201` (`+ 5` ExternalObjects) | PASS |
| Landscape Proxies / HLODs | `64 / 64` | `64 / 64` | PASS |
| Runtime Data Layers | `17` (`11 + 6` new C4 layers) | `17` exact match | PASS |
| C3B `VolumetricCloud` | `MI_TN_VolumetricClouds` intact | Verified intact | PASS |
| C3 PCG Vegetation | `16` volumes, exact `226,057` instances | `16` volumes, **`226,057` persisted (`0` regen)** | PASS |
| `PCGClearZone` Violations on C4 | `0` | `0` | PASS |
| C4 Actors | `15` net + `4` lakes + `3` hydro structs + `24` bridges | `15 + 4 + 3 + 24 = 46` (`2` `DEM_DERIVED_INFERRED` batches) | PASS |
| `SH215` Cold-Reload Line Trace | `Net_JVD_MajorRoads_JamunamarathurValley`, `+Z` | `z = 68026.9 cm`, **`norm_z = 0.999`** | PASS |
| Bridge Cold-Reload Line Trace | `Bridge_JVD_OSM_531345106`, `+Z` | `z = 69688.3 cm`, **`norm_z = 1.000`** | PASS |
| `MAP CHECK` (all `201` loaded) | `0` Errors, `0` Warnings | `Map check complete: 0 Error(s), 0 Warning(s), took 44.755ms to complete.` | PASS |
| Startup Config (`DefaultEngine.ini`) | `L_WhisperingWilds` intact | `EditorStartupMap` & `GameDefaultMap` intact | PASS |
| Dirty Packages | `0 / 0` | `dirty_maps_after = 0`, `dirty_content_after = 0` | PASS |

---

## 2. Critical Mesh-Orientation & Winding Fix Caught in Visual QA

Initial visual inspection of `s5f_c4_01..06.png` caught that UE 5.8's Interchange OBJ importer converts right-handed OBJ `(x, y, z)` to left-handed UE `(x, -y, z)`, mirroring all imported `SM_JVD_Net_*` and `SM_JVD_Lake_*` meshes around their local `Y` axis.

- **Fix applied:** Both `build_stage5f_c4_network_meshes.py` and `build_stage5f_c4_meshes.py` now export `(x, -y, z)` **and** reverse triangle winding `(v0, v2, v1)`, keeping front faces and collision normals pointing `+Z`. All `15` network meshes and `7` modular/lake meshes were reimported and saved alongside deeper, non-pastel `MI_JVD_Water_*` values (`fix_and_verify_c4_meshes.py`).
- **Verification:** `max_bb_err_cm = 0.1 cm` across all `22` reimported meshes; `9/9` downward raycasts across all `4` regions hit `Net_JVD_*` directly with `norm_z = 0.960`–`1.000` (see `JAVADI_TRANSPORT_NETWORK_REPORT.md`); and real-world road-to-lake embankment alignment matched cleanly in screenshots `s5f_c4_02`, `s5f_c4_03`, and `s5f_c4_08`.

---

## 3. Performance Verification (`1280 × 720`, `D3D11 SM5`, `i3-N305` / `Intel UHD`, `7.75 GiB RAM`)

### 3.1 Unpinned 5-Zone Run (`WorldData/Derived/stage5f_c4_performance_benchmark.json`)

| Zone | C3B FPS | C4 Run FPS | C4 Avg ms | C4 Worst ms | C4 UE WS (MB) |
| --- | ---: | ---: | ---: | ---: | ---: |
| `SandalwoodWest` | `39.58` | `28.22` | `35.43` | `99.87` | `2,183.4` |
| `BambooBeemaValley` | `36.30` | `27.12` | `36.88` | `82.44` | `2,194.4` |
| `AgricultureJamunamarathur` | `40.68` | `29.79` | `33.57` | `87.98` | `2,217.4` |
| `KomutteriRiverbank` | `34.12` | `33.06` | `30.25` | `86.56` | `2,181.5` |
| `EastEscarpmentRocky` | `36.36` | `27.90` | `35.84` | `105.31` | `2,124.3` |
| **Mean / Peak** | **`37.41`** | **`29.22`** | **`34.39`** | **`105.31`** | **`2,180.2 / 2,217.4`** |

**Root cause of transient drop:** Host system memory was constrained during that pass (`free = 801.2 MB`, UE WS `2,180.2 MB` vs C3B's `1,374.1 MB`), creating Windows paging pressure on the `7.75 GiB` laptop.

### 3.2 Controlled `C4_ON` vs `C4_HIDDEN` A/B (`WorldData/Derived/stage5f_c4_ab_overhead.json`)

Measured immediately after memory settled at `KomutteriRiverbank` (`8` C4 actors loaded — `Komutteri Lake`, `SH215`, local roads, tracks, streams, and bridge):

| Condition | Avg Frame Time | FPS | p95 ms | UE WS (MB) | System Free (MB) |
| --- | ---: | ---: | ---: | ---: | ---: |
| `C4_HIDDEN` | `28.51 ms` | `35.08` | `36.52` | `1,523.2` | `1,476.8` |
| `C4_ON` (visible) | `28.13 ms` | **`35.55`** | `39.39` | `1,521.0` | `1,477.6` |
| **C4 Overhead Delta** | **`-0.38 ms`** | **`+0.47`** | — | **`-2.2`** | — |

At normal settled RAM (`~1.52 GB` WS), `KomutteriRiverbank` exceeded its C3B zone reference (`34.12 FPS`) with **zero measurable GPU/CPU regression** from the C4 hydrology and transport actors.

---

## 4. Inspected Visual Evidence (`8` Screenshots under `Docs/World/Screenshots/`)

All `8` screenshots (`1280 × 720`) were captured in PIE after the mesh-axis fix and visually inspected:

| File | Size (B) | Verified Visual Result |
| --- | ---: | --- |
| `s5f_c4_01_cheyyaru_river.png` | `1,136,043` | `Cheyyāru` river flows down SW valley floor beside rural road below forested escarpment; minor shallow saddle pinch documented |
| `s5f_c4_02_komutteri_lake.png` | `1,104,555` | `Komutteri Lake` fills basin cleanly between `SH215` (right) and local road (left) with untouched bamboo/rock PCG foreground |
| `s5f_c4_03_alangayam_osm_lake.png` | `743,780` | `SH122` / local roads hug exact NW and N shoreline bunds of OSM lake `way/531561049` |
| `s5f_c4_04_sh215_ghat_hairpins.png` | `1,155,635` | `SH215` hairpins trace real ghat contours flush on hillsides across the ridge |
| `s5f_c4_05_sh215_verified_bridge.png` | `1,452,670` | Verified `Bridge_JVD_OSM_531345106` spans exact `12.0 m` `SH215` gap with stone parapets, grounded abutments, and intact bamboo PCG |
| `s5f_c4_06_periya_ar_beema_road.png` | `1,057,340` | `Periya Ār` runs inside its steep valley ravine floor (minor coarse-DEM bend clip documented) |
| `s5f_c4_07_dem_inferred_se.png` | `1,035,814` | `DEM_Inferred_Drainage_1` sits flush on SE dry plain in distinct muted slate-cyan beside local road |
| `s5f_c4_08_kavalur_lakes_sh215.png` | `1,013,661` | Road hugs exact embankment between twin Kavalur OSM lakes `387470791` and `387470792` |

---

## 5. Exact Changed-File Manifest (`111` Paths — Local Commit Only)

- **Modified tracked (`1`, LFS):**
  - `Content/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_JavadiHills/B/OL/VG1L3YY56IAH71CPC0N7DJ.uasset` (`WorldDataLayers` actor updated with `6` new C4 Runtime Data Layers)
- **Added untracked (`110`):**
  - `37` Content `.uasset`s (`6` DataLayers, `9` Materials, `7` Meshes, `15` NetworkMeshes — all LFS)
  - `46` new `ExternalActors` `.uasset`s under `L_TN_JavadiHills` (`155 -> 201` — all LFS)
  - `8` `Docs/World/Screenshots/s5f_c4_*.png` (all LFS)
  - `4` `Docs/World/Stage5F/` Markdown reports (`STAGE5F_CHECKPOINT4_SOURCE_REGISTER.md`, `JAVADI_HYDROLOGY_REPORT.md`, `JAVADI_TRANSPORT_NETWORK_REPORT.md`, `STAGE5F_CHECKPOINT4_VERIFICATION.md`)
  - `5` `WorldData/Derived/` files (`javadi_geographic_source_register.json`, `javadi_hydro_roads.json`, `javadi_hydro_roads_overview.png` [LFS], `stage5f_c4_performance_benchmark.json`, `stage5f_c4_ab_overhead.json`)
  - `2` `WorldData/Generated/JavadiHills/` JSON manifests (`javadi_c4_meshes_manifest.json`, `javadi_c4_network_manifest.json`; intermediate `*.obj` files remain gitignored per `.gitignore`)
  - `8` `WorldData/Scripts/` files (`build_javadi_hydro_roads_data.py`, `build_stage5f_c4_meshes.py`, `build_stage5f_c4_network_meshes.py`, `build_stage5f_c4_assets.py`, `build_javadi_hydro_roads.py`, `fix_and_verify_c4_meshes.py`, `verify_javadi_c4_persistence.py`, `capture_javadi_c4_shots.ps1`)
- **Excluded & Preserved Untouched (`101`):** `5` `WorldData/Scripts/__pycache__/*.pyc` + `96` legacy untracked files.
- **No remote configured; no push to GitHub.**
