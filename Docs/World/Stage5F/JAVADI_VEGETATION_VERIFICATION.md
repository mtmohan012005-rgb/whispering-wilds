# Stage 5F Checkpoint 3 — Vegetation Quality, Wind & Performance Verification

---

## 1. Grounding, Collision & Exclusion QA

### Terrain Grounding Audit (`270` Sampled Instances Across `5` Volumes + `SM_JVD_ExposedRoots_A`)
Vertical `line_trace_single` (`TRACE_TYPE_QUERY1`) ignoring the owning `PCGVolume` (post-upgrade `14`-node `PCGSpatialNoise` build):

| Volume | Sampled | `min_dz` (cm) | `max_dz` (cm) | Floating (`> 15 cm`) | Buried (`< -45 cm`) |
| --- | ---: | ---: | ---: | ---: | ---: |
| `PCG_JVD_Sandalwood_West` | `48` | `-13.31` | `+2.44` | `0` | `0` |
| `PCG_JVD_Bamboo_BeemaValley` | `50` | `-12.22` | `+13.52` | `0` | `0` |
| `PCG_JVD_DryDecid_East` | `61` | `-19.07` | `+6.00` | `0` | `0` |
| `PCG_JVD_Agri_Jamunamarathur` | `48` | `-15.39` | `+8.56` | `0` | `0` |
| `PCG_JVD_Rock_EastEscarpment` | `39` | `-40.09` | `+16.30` | `2` *(cliff boulders `z_min = -101.8 cm`, `~85 cm` embedded)* | `0` |
| `SM_JVD_ExposedRoots_A` (dedicated) | `24` | `-6.84` | `+4.44` | `0` | `0` |

### Visual Richness & Defect Fixes Applied & Verified Before Final Save
1. **`SM_JVD_BlueGraniteRock_A` inverted normals:** Fixed triangle winding to outward CCW `(a,b,d),(a,d,c)`, rebuilt & reimported — solid mossy-topped bluish-grey granite confirmed in `s5f_c3_04`, `s5f_c3_pie_05`, and `s5f_c3_elev_04`.
2. **Foliage specular blowout:** Raised `RoughnessVal` (`0.72–0.76`) and restrained `SubsurfaceMul` (`0.16–0.20`) on all `4` `MI_JVD_*` foliage instances; lowered sun (`intensity = 8.0`, `pitch = -34°`).
3. **Understory midground pop:** Raised cull distances on scrub, grass, fern, reed, millet, fallen logs, and exposed roots (`85–175 m`).
4. **Stage 5E rock slivers in `PCG_JVD_RockyRidges`:** Swapped `SM_KAL_CharnockiteRock_A` → `SM_ANM_RiverBoulder_A` inside `PCG_JVD_RockyRidges` (preserving Stage 5E intact) — confirmed `['SM_ANM_RiverBoulder_A', 'SM_JVD_BlueGraniteRock_A', 'SM_JVD_ScrubBush_A']`.
5. **Tamarind & BlueGranite texture polish:** Connected bipinnate fronds on `T_JVD_TamarindLeaf_RGBA` and softened `T_JVD_BlueGranite_Albedo` fracture pattern prior to import.
6. **Organic Perlin2D groves + sunlit clearings + exposed roots (`upgrade_c3_natural_forest.py`):** Replaced uniform per-point thinning with coherent `PCGSpatialNoiseSettings` (`PERLIN2D`, `154–222 m` wavelength, `contrast=1.65`) + `ClumpFilter` (`0.43–0.49..1.0`), added **`SM_JVD_ExposedRoots_A`** (`6,852` instances across `9` woodland/riparian volumes, `s5f_c3_roots_closeup.png`), widened tree height variance (`scale_z 0.65..1.52`), and focused volumes to `1.25–1.45 km` core pockets (`13×13` `100 m` grid on `Sandalwood_West`: **`34` zero-tree clearings**, **`51` dense groves `≥ 100`/ha**, max `144`, stdev `51.8`, CV `0.86`).

---

## 2. Environmental Wind Verification (`MPC_Environment`)

- **`M_WG_FoliageMasked` shader check:** Verified `MP_WORLD_POSITION_OFFSET` connected to `MaterialExpressionAppendVector` with AssetRegistry dependency on `/Game/TheWhisperingWilds/World/Environment/MPC_Environment` (`WindStrength`, `WindSpeed`, `Wetness`, etc.).
- **Shared foliage participation:** `MI_JVD_SandalwoodLeaf` (`7.5 cm`), `MI_JVD_TamarindLeaf` (`6.2 cm`), `MI_JVD_BambooLeaf` (`12.5 cm`), `MI_JVD_ScrubFoliage` (`8.0 cm`), plus reused `MI_WG_GrassCard`, `MI_WG_FernFrond`, `MI_KAL_DecidLeaf`, etc., all share `M_WG_FoliageMasked`.
- **Live PIE parameter test:** `WindStrength` transitioned cleanly `0.15 → 0.85 → 0.15` (`MPC_WIND_TEST={'initial': 0.15, 'gust': 0.85, 'restored': 0.15}`). No duplicate global weather director was created.

---

## 3. Five-Zone Intel UHD PIE Performance Benchmark (`1280 × 720`, D3D11 SM5)

**Hardware:** Acer One Z14-55N (`Intel Core i3-N305`, `Intel UHD Graphics`, `7.75 GiB` / `7,931.4 MB` RAM)
**Benchmark Script & Data:** `WorldData/Scripts/bench_javadi_c3_pie.ps1` → `WorldData/Derived/stage5f_c3_performance_benchmark.json`
**Methodology:** Same as Stage 5E (`Slate.bAllowThrottling 0`, `t.MaxFPS 0`, `r.ScreenPercentage 100`, `wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=128000`, `30` continuous frames per zone).

> **Honest Hardware & Target Notes:** `RobloxPlayerBeta` was **closed** during this run (only light background `chrome` totaling `~206.5 MB`, `761.4 MB` free RAM at snapshot time). However, `verify_javadi_pcg_persistence.main()` had left all `155` editor actors **pinned** before PIE started, elevating initial working set to **`1,842.5 MB`** (declining to **`1,326.6 MB`** by `KomutteriRiverbank`; prior fresh-boot unpinned run peaked at **`1,004.6 MB`**). On the **`4×` denser alpha-masked Perlin2D grove cores**, mean FPS was **`17.66 FPS` (`57.22 ms`)**, **below the `32 FPS` target** (though `AgricultureJamunamarathur` hit `min_ms = 16.70 ms`, `~59.9 FPS`). Recommended optimization pass for Checkpoint 4/5: reduce shadow-casting end distance / `LOD1+` canopy shadow flags, lower `M_WG_FoliageMasked` card overdraw in dense groves, and unpin editor actors before benchmarking.

| Zone | Mean (ms) | Min / Max (ms) | Mean FPS | Working Set (MB) | Loaded Actors / Proxies | Streamed PCG Instances |
| --- | ---: | --- | ---: | ---: | --- | ---: |
| `SandalwoodWest` | `59.68` | `33.64 / 113.00` | `16.8` | `1,842.5` | `35 / 1` | `11,300` |
| `BambooBeemaValley` | `63.47` | `26.93 / 119.66` | `15.8` | `1,513.2` | `37 / 2` | `11,544` |
| `AgricultureJamunamarathur` | `48.64` | `16.70 / 117.19` | `20.6` | `1,569.9` | `41 / 4` | `13,144` |
| `KomutteriRiverbank` | `60.21` | `36.36 / 98.64` | `16.6` | `1,326.6` | `37 / 2` | `14,757` |
| `EastEscarpmentRocky` | `54.12` | `30.68 / 121.98` | `18.5` | `1,360.5` | `37 / 2` | `8,010` |
| **Stage 5F C3 (Post-Upgrade, Pinned)** | **`57.22`** | **`16.70 / 121.98`** | **`17.66`** | **`1,522.5` avg / `1,842.5` peak** | **`37.4 / 2.2`** | **`11,751` avg** |
| **Stage 5F C3 (Pre-Upgrade, Roblox Contended)** | `76.53` | `25.59 / 304.01` | `14.14` | `876.8` avg / `1,004.6` peak | `38.2 / 2.6` | `11,733` avg |
| **Stage 5E Baseline (Clean)** | `27.27` | `18.54 / 91.00` | `36.78` | `1,163.2` avg / `1,239.5` peak | `171 / 1.6` | `17,081` avg |

---

## 4. Inspected Screenshots (`Docs/World/Screenshots/s5f_c3_*.png`, `19` Total, `23,317,412` B)

- **Editor Biome Captures (`9`):** `s5f_c3_01_sandalwood_west.png` (`875,743` B), `s5f_c3_02_bamboo_beema_valley.png` (`999,425` B), `s5f_c3_03_dry_deciduous_east.png` (`896,442` B), `s5f_c3_04_scrub_cheyyar_se.png` (`846,372` B), `s5f_c3_05_grassland_swhighpoint.png` (`1,160,739` B), `s5f_c3_06_riverbank_komutteri.png` (`882,195` B), `s5f_c3_07_agriculture_jamuna.png` (`914,972` B), `s5f_c3_08_rocky_ridges_escarp.png` (`1,138,650` B), `s5f_c3_09_sandalwood_ground_close.png` (`875,495` B).
- **Post-Upgrade Clean PIE Dense-Grove Captures (`5`, `1280×720`):** `s5f_c3_pie_01_sandalwood.png` (`1,556,133` B), `s5f_c3_pie_02_bamboo.png` (`1,431,092` B), `s5f_c3_pie_03_agriculture.png` (`1,658,973` B), `s5f_c3_pie_04_komutteri.png` (`1,519,625` B), `s5f_c3_pie_05_rocky_ridge.png` (`1,312,951` B).
- **Post-Upgrade Elevated Grove/Clearing & Roots Close-Up (`5`, `1280×720`):** `s5f_c3_elev_01_sandalwood_groves.png` (`1,370,432` B), `s5f_c3_elev_02_dry_deciduous_canopy.png` (`1,345,646` B), `s5f_c3_elev_03_bamboo_valley.png` (`1,346,873` B), `s5f_c3_elev_04_rocky_escarpment.png` (`1,643,711` B), `s5f_c3_roots_closeup.png` (`1,541,943` B).
