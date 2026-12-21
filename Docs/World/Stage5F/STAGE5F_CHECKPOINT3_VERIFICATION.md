# Stage 5F Checkpoint 3 — Overall Verification Report

**Date:** `2026-12-21`
**Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, `D3D11 SM5`)
**Branch:** `stage5f-javadi-hills` (Parent commit: `d52e5286e4af82205b1aa82f826d99e305d17c8b`)
**Map:** `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills`
**Overall Status:** **PASSED FUNCTIONAL & PERSISTENCE QA (Performance Optimization Flagged for C4/C5: `17.66 FPS` vs `32 FPS` target on `4×` denser alpha-masked grove cores)**

---

## 1. Fresh-Reload Persistence & Integrity Gate (`verify_javadi_pcg_persistence.main()`)

After upgrading all `8` `PCG_JVD_*` graphs with coherent 2D Perlin spatial noise (`PCGSpatialNoiseSettings`), `ClumpFilter`, `SM_JVD_ExposedRoots_A`, widened height variance (`0.65..1.52`), and focused `1.25–1.45 km` core pockets (`upgrade_c3_natural_forest.py`), saving all `9` content packages (`0` validation errors) and all `16` dirty ExternalActors in `3` batches (`6` + `6` + `4`, `0` dirty remaining), closing cleanly (`LogExit: Exiting.`), and cold-relaunching directly into `L_TN_JavadiHills` (`PID 8036`):

| Verification Item | Expected | Observed | Result |
| --- | --- | --- | --- |
| Checkpoint 2 Terrain & WP | `138` base actors, `64` proxies, `64` HLOD, `11` DLs | Verified `PASSED` pre-C3 + intact post-C3 | PASS |
| ExternalActors / Objects Parity | `WP descs == on-disk .uasset` | `155` descriptors == `155` files (`118,356,959` B) + `5` ExternalObjects (`10,087` B) | PASS |
| New Javadi Meshes (`Nanite=False`) | `7` multi-LOD meshes | All `7` loaded (`5 × 3 LOD`, `2 × 2 LOD`, incl. `SM_JVD_ExposedRoots_A`) | PASS |
| PCG Graphs | `8` graphs, valid wired nodes | All `8` loaded, **`14` connected nodes / `14` output edges**, `spatial_noise = True`, `density_filters = 2`, `0` disconnected | PASS |
| PCG Volumes & Persistence | `16` volumes, `0` empty, `0` regen on reload | `16/16` non-empty, **`226,057` persisted instances** (`6,852` `SM_JVD_ExposedRoots_A`) | PASS |
| Spatial Clustering (`Sandalwood_West`) | Organic groves + sunlit clearings | `13×13` `100 m` grid: **`34` zero-tree clearings**, **`51` dense groves `≥ 100`/ha** (max `144`, stdev `51.8`, CV `0.86`) | PASS |
| Reusable Exclusion System | `PCGClearZone` wired & tested | Live `700 m × 700 m` `StaticMeshActor` Cube excluded `1,417` (`11,300 → 9,883 → 11,300`, `leftovers = []`) | PASS |
| Rocky Ridge Fix | No Stage 5E inverted rock slivers | `['SM_ANM_RiverBoulder_A', 'SM_JVD_BlueGraniteRock_A', 'SM_JVD_ScrubBush_A']` | PASS |
| Grounding (`270` samples) | No floating trees/buried meshes | `0` buried; `0` floating on Sandalwood/Bamboo/DryDecid/Agri; `SM_JVD_ExposedRoots_A` `-6.84..+4.44 cm` flush | PASS |
| `MPC_Environment` Wind | Shared WPO wind, no extra director | `M_WG_FoliageMasked` depends on `MPC_Environment`; live `0.15 → 0.85 → 0.15` verified | PASS |
| Forbidden C4+ Actors | None created yet | `0` road, river, waterfall, settlement, or wildlife actors created | PASS |
| `MAP CHECK` | `0` Errors, `0` Warnings | `Map check complete: 0 Error(s), 0 Warning(s), took 1,259.441ms` | PASS |
| Dirty Packages | `0` | `dirty_maps_after = 0`, `dirty_content_after = 0` | PASS |
| Startup Config Intact | `L_WhisperingWilds` | `EditorStartupMap` & `GameDefaultMap` unchanged in `Config/DefaultEngine.ini` | PASS |
| Visual Inspection (`19` PNGs) | Ground + elevated + roots verified | All `9` editor + `5` PIE + `4` elevated inward + `1` exposed roots close-up inspected (`23,317,412` B) | PASS |

---

## 2. Performance Benchmark Summary (Honest Gap Reported)

- Recorded `stage5f_c3_performance_benchmark.json` (`RobloxPlayerBeta` closed, light `chrome` `~206.5 MB`): **`17.66 FPS` mean (`57.22 ms`)**, `min_ms = 16.70 ms` (`~59.9 FPS` at `AgricultureJamunamarathur`), **`1,522.5 MB` avg / `1,842.5 MB` peak**.
- **Two transparent findings:**
  1. **Memory inflation artifact:** `verify_javadi_pcg_persistence.main()` left all `155` editor actors pinned before PIE began (`1,842.5 MB` peak declining to `1,326.6 MB` by zone 4); fresh-boot unpinned peak was `1,004.6 MB` (`-234.9 MB` vs Stage 5E's `1,239.5 MB`).
  2. **Frame-rate gap:** `17.66 FPS` is **below** the `32 FPS` target on Intel UHD when cameras stare straight into the `4×` denser alpha-masked Perlin2D grove cores. Checkpoint 4/5 should trim canopy shadow-casting distances / `LOD1+` shadow flags and optimize `M_WG_FoliageMasked` overdraw, then re-benchmark cleanly with actors unpinned.

---

## 3. Repository, Checkpoint 2 Safety Honesty & Disk Protection

- **Why no separate Checkpoint 2-only commit was fabricated:** Checkpoint 3 had already updated `L_TN_JavadiHills` (`138 → 155` ExternalActors) before the expanded prompt requested a C2 safety commit. Rather than running destructive `git reset --hard` / `git clean` or mislabeling a C3 working tree as C2, **all verified Checkpoint 1–3 files remain cleanly uncommitted** for user review.
- **Git State:** Branch `stage5f-javadi-hills`, parent `d52e5286 Complete Stage 5E Kalrayan Hills open world expansion`, no remote, no commit, no push.
- **Exact Verified Manifest Ready for Review (`286` intended paths):**
  - Modified tracked (`1`): `WorldData/Scripts/build_region_heightmap.py` (`git diff --check` exit `0`)
  - New Stage 5F untracked (`285`): all C1/C2/C3 maps, Data Layers, `155` ExternalActors, `5` ExternalObjects, `18` textures, `7` meshes, `10` MIs, `8` PCG graphs, `WorldData/` outputs & scripts, `Docs/World/Stage5F/*.md`, and `s5f_*.png` captures
  - Excluded (`5`): `WorldData/Scripts/__pycache__/*.pyc`
  - Preserved legacy untracked (`96`): `Content/Python/init_unreal.py`, `Docs/World/TAMILINADU_WORLD_DESIGN.md`, and `94` non-`s5f` PNGs — untouched
- **Git LFS Attributes (`git check-attr filter`):** Verified `filter: lfs` on `SM_JVD_ExposedRoots_A.uasset`, `PCG_JVD_Sandalwood.uasset`, `s5f_c3_elev_01_sandalwood_groves.png`, and `s5f_c3_roots_closeup.png`.
- **Drives:** `D:` (`exFAT`, `Healthy`) **`47,159,574,528` B (`43.92 GiB`) free**; `C:` (`NTFS`, `Healthy`) **`34,908,336,128` B (`32.51 GiB`) free**.
- **Stage 5F Checkpoint 3 Scripts:**
  - `WorldData/Scripts/build_stage5f_javadi_textures.py`
  - `WorldData/Scripts/build_stage5f_javadi_meshes.py`
  - `WorldData/Scripts/import_stage5f_javadi_assets.py`
  - `WorldData/Scripts/build_javadi_pcg.py`
  - `WorldData/Scripts/upgrade_c3_natural_forest.py`
  - `WorldData/Scripts/verify_javadi_pcg_persistence.py`
  - `WorldData/Scripts/bench_javadi_c3_pie.ps1`
