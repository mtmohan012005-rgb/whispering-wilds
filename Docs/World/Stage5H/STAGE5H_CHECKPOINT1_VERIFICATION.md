# Stage 5H Checkpoint 1 — Verification Report (`TN_AGASTHYAMALAI_KMTR`)

**Date:** `2026-12-28`
**Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, Blueprint-first, `D3D11 SM5`, `Nanite=False`)
**Branch:** `stage5h-agasthyamalai` *(local-only; NOT pushed)*
**Parent / Base `HEAD`:** `6b6cbd2538d8ab2e34460a1290cd1e96d93b845f` *(uncommitted — stopped for C1 review before C2)*
**Map:** `/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai`
**Overall Verdict:** **`PASS` (All C1 criteria passed; zero regressions; minor C2 material calibration note & pre-existing Asset Manager startup warning disclosed)**

---

## 1. Verification Summary Matrix

| # | Check | Status | Key Measured Evidence |
| --- | --- | :---: | --- |
| 1 | Pre-implementation Git & safety baseline | **PASS** | `stage5h-agasthyamalai` @ `6b6cbd25`; `0` tracked edits; `0` staged; `C0` (`2` docs) & `Stage3` (`4` docs) intact; `D:` `32.43 GB` free, `C:` `43.88 GB` free, RAM `2,190.7 MB` (`2,264.4 MB` at launch, `>= 2,048 MB` gate) |
| 2 | DEM source checksum & preservation | **PASS** | `Copernicus_DSM_COG_10_N08_00_E077_00_DEM.tif` (`38,110,725` B, SHA-256 `3A2B6EF731804315D6437EBADC051E3239DD8E62BF3D0674BC38C9FCB562463D`), untouched |
| 3 | Append `TN_AGASTHYAMALAI_KMTR` preset & preserve `8 km` preset | **PASS** | `git diff WorldData/Scripts/build_region_heightmap.py` shows `+13 / -0` lines only; all `8` prior presets untouched; all `4` `Agasthyamalai_8km_2017x2017_*` SHA-256 checksums `match=True` |
| 4 | Heightmap dimensions, lossless RGBA, metadata & edge check | **PASS** | `2017×2017` `I;16` (`uint16`), `LOSSLESS_MATCH=True`, `B_max=0`, `A_min=255`, `0` masked, `0` NaN, `0` tile seams |
| 5 | `MI_TN_Agasthyamalai_Landscape` & shared parent preservation | **PASS** | Parented to shared `M_WG_Landscape` (zero edits to master); `WaterLevelCm=8500.0`, `ForestElevCm=115000.0` |
| 6 | Landscape creation, scale, topology & `16` DEM probes | **PASS** | `32.256 km × 32.256 km`, `2017×2017` (`2016` quads, `16.00 m/quad`), `scale=(1600, 1600, 345.3557)`, `loc=(-1612800, -1612800, 93457.4)`, `64` proxies, `256` `LandscapeComponent`s, `16/16` probes **`max_err_cm = 2.86 cm`** |
| 7 | HLOD & Runtime Data Layer organization | **PASS** | `64` `WorldPartitionHLOD`, `default_hlod_layer=L_TN_Agasthyamalai_HLOD0_Instancing`, exact **`11` Runtime Data Layers** (`7` shared + `4` `DL_AGY_*`), `DL_Terrain=65`, `DL_Sky=6` |
| 8 | VolumetricCloud Day-1 configuration | **PASS** | `MI_TN_VolumetricClouds` (`3.2 km` bottom, `5.5 km` height, `340.0 km` trace distance) |
| 9 | Unreal `MAP CHECK` (`L_TN_Agasthyamalai`) | **PASS** | `Map check complete: 0 Error(s), 0 Warning(s), took 17.123ms to complete.` *(note: 2 pre-existing project-wide `GameFeatureData` Asset Manager startup errors logged unrelated to Stage 5H)* |
| 10 | Cold editor reload & zero dirty packages | **PASS** | `PID 8368` exited `0` (`dirty_remaining=0`); cold launch `PID 12320` directly into `L_TN_Agasthyamalai` passed `verify_agasthyamalai_persistence.py` (`138==138` ExternalActors, `5` ExternalObjects, `dirty_maps_after=0`, `dirty_content_after=0`) |
| 11 | Visual inspection (`8/8` `s5h_c1_*.png` screenshots) | **PASS** | All `8` full-world editor viewport captures (`817 KB – 1.02 MB`) inspected visually — zero tile seams or inverted axes *(initial PIE capture issue documented in §5)* |
| 12 | Stage 5G Shevaroy Hills regression check (read-only) | **PASS** | `L_TN_ShevaroyHills`: `274` descriptors, `1` Landscape, `64` proxies, `64` HLODs, `16/16` PCG volumes (`0` empty), **`116,678` instances**, `MAP CHECK: 0/0`, `dirty_maps=[]`, `dirty_content=[]` |
| 13 | Agasthyamalai kept unavailable in region selection | **PASS** | `find_package_referencers_for_asset('/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai')` returned `gi_or_ui_hit=False`; `EditorStartupMap` & `GameDefaultMap` remain `L_WhisperingWilds` |
| 14 | Git diff, LFS coverage & `git lfs fsck` | **PASS** | `git diff --check` exit `0`; **`161/161`** C1 binary assets covered by LFS (`NON_LFS=0`); `git lfs fsck --pointers` = **`Git LFS fsck OK`** (`exit 0`) |
| 15 | No GitHub push / No C2 PCG / No Unity / No C++ | **PASS** | `stage5h-agasthyamalai` absent on `origin`; `unreal-main` untouched at `6b6cbd25`; `0` PCG/vegetation/roads created; `0` Unity or C++ edits |
| 16 | Standalone streamed-PIE FPS benchmark | **NOT TESTED** | Out of scope for C1 (bare terrain foundation; scheduled for C2/C6 clean-RAM `1280×720` benchmark) |

---

## 2. Approved Heightmap Outputs & Technical Provenance

- **Preset:** `TN_AGASTHYAMALAI_KMTR` (`WorldData/Scripts/build_region_heightmap.py`)
- **Center / Bounds (`EPSG:4326`):** `8.6300° N, 77.3300° E` → `lon [77.18346125, 77.47653875] E`, `lat [8.48414293, 8.77585707] N`
- **Resampling / Datum:** Cubic (`rasterio` / UE bundled Python `3.11`), north-up, `AREA_OR_POINT=Point`, vertical `EGM2008` (`EPSG:3855` per Copernicus handbook; band tags empty). **DSM caveat:** includes canopy/structure tops (~`51 m` below cited `1,868 m` Agasthyakoodam pinnacle).
- **Elevation & Scale:** `min = 50.46 m`, `max = 1,818.68 m`, `relief = 1,768.22 m`, `mean = 657.57 m`, `p95 slope = 37.94°`, `max slope = 77.18°`, `quad_size_m = 16.0`, `actor_scale_xy = 1600.0`, `actor_scale_z = 345.3557`, `actor_location_z_m = 934.574 m`, `vertical_precision_m = 0.02698 m`.
- **Elevation Distribution:** `[0,200)`: `23.7%` · `[200,500)`: `22.9%` · `[500,900)`: `19.3%` · `[900,1200)`: `13.0%` · `[1200,1500)`: `18.1%` · `[1500,2000)`: `3.0%`.
- **Quadrants (`min / max / mean m`):** `NW`: `127.26 / 1,730.26 / 899.81` · `NE`: `50.46 / 681.76 / 147.13` · `SW`: `74.30 / 1,818.68 / 616.31` · `SE`: `94.20 / 1,796.91 / 966.98`.
- **Edge Seam Check (all 4 boundaries):** North `69.13–1,484.95 m` (`max_step=19.05`) · South `76.17–1,754.17 m` (`21.64`) · West `78.79–1,442.94 m` (`19.02`) · East `51.59–1,542.34 m` (`20.61`). Note: subtle N–S valley trough near `77.311° E` (`lat 8.49–8.55° N`) was cross-checked directly against the raw GeoTIFF (`757 -> 691 -> 888 m` at `8.55° N`) and confirmed to be a real deep gorge, not a tile seam.

| Derived File (`WorldData/Derived/`) | Size (B) | SHA-256 |
| --- | ---: | --- |
| `Agasthyamalai_KMTR_32km_2017x2017_height16.png` | `5,353,464` | `0C328CA7F5F74FE64AA6A1720125C519D68B6412CC8FF07328ABF12885A71D1E` |
| `Agasthyamalai_KMTR_32km_2017x2017_packed_rgba.png` | `6,198,822` | `0B5F0A11ADF2C7396FA7ABC9E0E33B1DDF5760D75C6AFDCD331FF82B024F824E` |
| `Agasthyamalai_KMTR_32km_2017x2017_hillshade.png` | `1,995,134` | `794C989F6276B9EFCEE8C7CE600425CA8E2A2F7C19C2DE1D09B907AF1ED95BCA` |
| `Agasthyamalai_KMTR_32km_2017x2017_metadata.json` | `3,277` | `15EDEA41AFA5AA1CCFD717E1B599075D9E6E2A1A36EFE927EE3F6F4CBD18640E` |

*Original `8 km` derived files (`Agasthyamalai_8km_2017x2017_*`) verified unchanged (`4/4` SHA-256 exact matches).*

---

## 3. Geographic Alignment Audit — Cold-Reload Line-Trace Probes (`16/16`, Max Error `2.86 cm`)

| Location | Access Note (Terrain Only in C1) | UE X (cm) | UE Y (cm) | Expected Z (cm) | Measured Z (cm) | Error (cm) |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| `Agasthyakoodam_Peak` | `[REAL / RESTRICTED]` | `-926,400.0` | `153,600.0` | `181,627.9` | `181,625.04` | `2.86` |
| `DEM_Max_Pixel` | `[DEM-INFERRED]` (~40 m from peak) | `-929,600.0` | `152,000.0` | `181,868.0` | `181,865.76` | `2.24` |
| `Thamirabarani_Source` | `[REAL / RESTRICTED]` | `-724,800.0` | `310,400.0` | `145,505.3` | `145,502.79` | `2.51` |
| `Banatheertham_Falls` | `[REAL / RESTRICTED]` | `-235,200.0` | `33,600.0` | `28,398.3` | `28,397.99` | `0.31` |
| `Servalar_Dam` | `[REAL / RESTRICTED]` | `-278,400.0` | `-664,000.0` | `24,424.0` | `24,423.97` | `0.03` |
| `Mundanthurai_Hub` | `[REAL]` (Regulated buffer) | `-147,200.0` | `-590,400.0` | `25,230.7` | `25,230.64` | `0.06` |
| `Papanasam_Town` | `[REAL]` (`PlayerStart` dry apron) | `403,200.0` | `-958,400.0` | `7,825.1` | `7,825.23` | `0.13` |
| `Agasthiyar_Falls` | `[REAL]` (Regulated) | `369,600.0` | `-817,600.0` | `11,213.9` | `11,213.80` | `0.10` |
| `Manimuthar_Dam` | `[REAL]` (Public foothill) | `916,800.0` | `-264,000.0` | `8,299.9` | `8,300.19` | `0.29` |
| `Manjolai_Estate` | `[REAL / RESTRICTED]` (Restoration) | `838,400.0` | `664,000.0` | `94,351.4` | `94,349.58` | `1.82` |
| `Kakkachi` | `[REAL / RESTRICTED]` (Restoration) | `596,800.0` | `832,000.0` | `126,135.4` | `126,133.74` | `1.66` |
| `Oothu` | `[REAL / RESTRICTED]` (Restoration) | `128,000.0` | `587,200.0` | `128,353.3` | `128,351.49` | `1.81` |
| `Kuthiraivetti` | `[REAL / RESTRICTED]` (Restoration) | `321,600.0` | `390,400.0` | `115,310.5` | `115,308.63` | `1.87` |
| `Upper_Kodayar_Dam` | `[REAL / RESTRICTED]` | `324,800.0` | `1,195,200.0` | `131,558.7` | `131,556.78` | `1.92` |
| `Sengaltheri` | `[REAL]` (`960 m` inside E edge) | `1,516,800.0` | `974,400.0` | `62,427.1` | `62,426.57` | `0.53` |
| `Ambasamudram_Edge` | `[REAL]` (`2.70 km` inside E edge) | `1,342,400.0` | `-896,000.0` | `6,689.2` | `6,689.43` | `0.23` |

*Runtime world bounds confirmed after cold reload: `(-1612800.0, -1612800.0, 5046.3)` to `(1612800.0, 1612800.0, 181865.8)` cm (`32.256 × 32.256 km`).*

---

## 4. Storage, Memory & Streaming Stability

| Metric | Value | Notes |
| --- | --- | --- |
| `L_TN_Agasthyamalai.umap` | `13,178 B` | Matches Stage 5G `L_TN_ShevaroyHills.umap` structure |
| `L_TN_Agasthyamalai_HLOD0_Instancing.uasset` | `1,651 B` | Default HLOD layer (`is_spatially_loaded=False`) |
| `Content/__ExternalActors__/.../L_TN_Agasthyamalai/` | `138` files, **`41.95 MB`** | Exact match with `get_actor_descs()` (`138`) |
| `Content/__ExternalObjects__/.../L_TN_Agasthyamalai/` | `5` files, `10,147 B` | World Partition objects |
| `D:` free space delta (C1 total impact) | `32.43 GB` → **`32.34 GB`** | Only **`~90 MB`** added on disk |
| `C:` free space (pagefile / scratch) | `43.88 GB` → `43.81 GB` | Healthy NTFS |
| Editor RAM (all `64` proxies pinned simultaneously) | `3,011.2 MB` WS (`460 MB` sys free) | Expected worst-case editor pin; post-exit free RAM **`3,780.5 MB`** |
| UE renderer / startup check | `D3D11 SM5`, `Nanite=False` | Both UE processes (`PID 8368`, `PID 12320`) exited cleanly with exit code `0` |

---

## 5. Visually Inspected Screenshots (`8/8`, `Docs/World/Screenshots/s5h_c1_*.png`)

Initial PIE capture showed 0–1 streamed proxies in distant shots because `wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=2600000` did not force-stream all 64 distant cells before the shot timer fired. All `8` screenshots were cleanly recaptured via the **pinned editor viewport** (`138/138` actors loaded, `dirty_m=0, dirty_c=0`) and inspected individually:

| File | Size (B) | Verified Visual Inspection Result |
| --- | ---: | --- |
| `s5h_c1_01_full_landscape.png` | `887,571` | Full `32.256 km` view across NE plains toward the towering Southern Western Ghats wall; Karaiyar & Manimuthar basins clearly visible; zero seams *(expected minor template skydome cutoff `KYDOME M / AT PART` in top-right corner at `4.4 km` altitude before C5 replaces with `SM_WG_NightSkyDome`)* |
| `s5h_c1_02_agasthyakoodam_crest.png` | `920,724` | Iconic pyramidal Agasthyakoodam peak crowned in green shola turf with dramatic cliff shoulders & deep ridges |
| `s5h_c1_03_karaiyar_banatheertham.png` | `1,000,143` | Carved flat Karaiyar reservoir basin tucked beneath the Agasthyakoodam skyline |
| `s5h_c1_04_servalar_mundanthurai.png` | `1,018,213` | Broad incised Servalar / Mundanthurai valley winding toward the western crest |
| `s5h_c1_05_papanasam_agasthiyar.png` | `874,984` | Flat Papanasam / Ambasamudram foothill apron climbing sharply into the ghats |
| `s5h_c1_06_manimuthar_manjolai.png` | `817,234` | Flat Manimuthar basin directly beneath the steep Manjolai escarpment wall |
| `s5h_c1_07_upper_kodayar_sengal.png` | `875,147` | Rugged southeastern Kalakkad / Sengaltheri ridges with green crest caps |
| `s5h_c1_08_material_blending.png` | `931,429` | Smooth multi-proxy elevation & slope blending with zero seams |

### Honest Findings Queued for C2 / C3 / C5
1. **`ForestElevCm = 115000.0` (`1,150 m`) on `M_WG_Landscape` (C2 Tuning):** Lower/mid slopes (`50–1,100 m`, incl. Papanasam, Manimuthar, Karaiyar) currently render warm brown loam while only high ridges (`>= 1,150 m`) render green turf. In **C2**, tune `ForestElevCm` down on `MI_TN_Agasthyamalai_Landscape` (`~20,000–35,000 cm`, zero edits to `M_WG_Landscape`) so evergreen greenness covers KMTR valleys naturally.
2. **Pre-existing `GameFeatureData` startup error:** Asset Manager logs `Asset manager settings do not include a rule for assets of type GameFeatureData` at startup (project-wide pre-existing issue, unaffected by Stage 5H).
3. **Unresolved OSM dam/waterfall coordinates (C3 Prerequisite):** Before placing C3 waterbodies, fetch the OSM ODbL extract to resolve Karaiyar Upper Dam vs. Papanasam Lower Dam, exact `Agasthiyar Falls` / `Banatheertham Falls` lips, and `Muthukuzhivayal` polygon.

---

## 6. Exact Git File Manifest (`stage5h-agasthyamalai`, Uncommitted)

- **Modified (`1`):**
  - `WorldData/Scripts/build_region_heightmap.py` (`+13 / -0` lines — appended `TN_AGASTHYAMALAI_KMTR` only)
- **Deleted (`0`):** None
- **Added — Stage 5H C1 (`167` incl. this report; `161/161` binaries LFS-tracked, `NON_LFS=0`):**
  - `Content/TheWhisperingWilds/Maps/L_TN_Agasthyamalai.umap`
  - `Content/TheWhisperingWilds/Maps/L_TN_Agasthyamalai_HLOD0_Instancing.uasset`
  - `Content/TheWhisperingWilds/World/Agasthyamalai/Materials/MI_TN_Agasthyamalai_Landscape.uasset`
  - `Content/TheWhisperingWilds/World/DataLayers/DL_AGY_{AgasthyakoodamCrest,KalakkadSengaltheri,ManimutharManjolai,PapanasamMundanthurai}.uasset` (`4`)
  - `Content/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_Agasthyamalai/**/*.uasset` (`138`)
  - `Content/__ExternalObjects__/TheWhisperingWilds/Maps/L_TN_Agasthyamalai/**/*.uasset` (`5`)
  - `Docs/World/Screenshots/s5h_c1_{01..08}_*.png` (`8`)
  - `WorldData/Derived/Agasthyamalai_KMTR_32km_2017x2017_{height16.png,packed_rgba.png,hillshade.png,metadata.json}` (`4`)
  - `WorldData/Scripts/{build_stage5h_agasthyamalai_shared_assets.py,build_agasthyamalai_terrain.py,verify_agasthyamalai_persistence.py,capture_agasthyamalai_c1_shots.ps1}` (`4`)
  - `Docs/World/Stage5H/STAGE5H_CHECKPOINT1_VERIFICATION.md` (`1`)
- **Preserved Untracked (Untouched):**
  - `Docs/World/Stage5H/STAGE5H_PREFLIGHT_AUDIT.md`, `Docs/World/Stage5H/STAGE5H_IMPLEMENTATION_PLAN.md` (`2` C0 docs)
  - `Docs/Development/Stage3/*.md` (`4` pre-existing Stage 3 files)
- **Excluded Python Caches:** `0`
