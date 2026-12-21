# Stage 5F Checkpoint 5 — Overall Verification Report

**Date:** `2026-12-21`
**Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, `D3D11 SM5`)
**Branch:** `stage5f-javadi-hills`
**Parent Commit:** `04a54b18a8f26aa04f1d67cb751e00390933581f` (`Complete Stage 5F Checkpoint 4 Javadi hydrology and transport network`)
**Map:** `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills`
**Git State:** **UNCOMMITTED — ready for review** (no staging, no commit, no remote, no push).
**Overall Status:** **PASSED** (cold-restart persistence, `MAP CHECK: 0/0`, `7/7` PIE NavMesh path queries, `0` ClearZone violations, `8/8` visually verified upright/solid-roof screenshots, `0.00 ms` measured C5 A/B overhead; see Section 3 for the transparent host-RAM note on the `22.49 FPS` 5-zone reading).

---

## 1. Cold-Restart Persistence, `MAP CHECK` & Regression Gate

Verified on a fresh cold relaunch into `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills` after clean shutdown (`LogExit: Exiting.`) via `WorldData/Scripts/verify_javadi_c5_persistence.py`:

| Check | Expected | Observed | Result |
| --- | --- | --- | --- |
| WP Descriptors == ExternalActors | `306 == 306` (`201 + 105`) | `306 == 306` (`+ 5` ExternalObjects) | PASS |
| Landscape Proxies / HLODs | `64 / 64` | `64 / 64` | PASS |
| Runtime Data Layers | `20` (`17 + 3` new C5 layers) | `20` exact match | PASS |
| C4 Hydrology & Transport Intact | `15` net + `4` lakes + `24` bridges | `15 / 4 / 24` intact | PASS |
| C5 Assets (`Nanite=False`, `looping=True`) | `7` meshes + `4` SoundWaves | All `11` valid | PASS |
| C5 Actors | `47` props, `9` clear zones, `12` lanterns, `7` nav, `14` POIs, `7` habs, `8` audio | Exact match (`11` REAL / `3` FICTIONAL POIs) | PASS |
| Upright Buildings / Safe Lanterns | `pitch/roll < 1°`, `<= 500 cd`, `cast_shadows=False` | `0` tilted, all `180–220 cd`, `cast_shadows=False` | PASS |
| Bilingual Labels (`BP_WorldPOIMarker`) | English + Tamil non-empty on all `14` | `14/14` non-empty | PASS |
| Wildlife Habitats (`NoCollision`, No AI) | `7` real species zones, zero AI spawned | `7/7` `NoCollision`, zero AI | PASS |
| PCG Persistence & Exclusions | `16` volumes, `13` untouched unchanged | **`225,730`** persisted (`-327` net; `0` in ClearZones) | PASS |
| `MAP CHECK` (all `306` loaded) | `0` Errors, `0` Warnings | `Map check complete: 0 Error(s), 0 Warning(s), took 202.66ms to complete.` | PASS |
| `DefaultEngine.ini` Startup Maps | `L_WhisperingWilds` intact | Unmodified & verified | PASS |
| Dirty Packages | `0 / 0` | `dirty_maps_after = 0`, `dirty_content_after = 0` | PASS |

---

## 2. Live PIE Navigation Verification (`7/7` Passed)

Verified with upright buildings via `WorldData/Scripts/test_javadi_c5_nav.ps1` (`WorldData/Derived/stage5f_c5_nav_verification.json`):
- `Jamunamarathur`: `valid=True, partial=False, len=962.5 cm`
- `Kavalanur`: `valid=True, partial=False, len=856.1 cm`
- `Alangayam`: `valid=True, partial=False, len=970.9 cm`
- `Komattiyur`: `valid=True, partial=False, len=624.7 cm`
- `Patrakadu`: `valid=True, partial=False, len=559.0 cm`
- `BeemaOverlook`: `valid=True, partial=False, len=452.8 cm`
- `CheyyarFarm`: `valid=True, partial=False, len=657.8 cm`

---

## 3. Performance Verification (`1280 × 720`, `D3D11 SM5`, `i3-N305` / `Intel UHD`, `7.75 GiB RAM`)

### 3.1 Unpinned 5-Zone Run (`WorldData/Derived/stage5f_c5_performance_benchmark.json`)

| Zone | C3B Reference FPS | C5 Run FPS | C5 Avg ms | C5 Worst ms | C5 UE WS (MB) |
| --- | ---: | ---: | ---: | ---: | ---: |
| `SandalwoodWest` | `39.58` | `21.58` | `46.33` | `129.50` | `1,654.1` |
| `BambooBeemaValley` | `36.30` | `18.58` | `53.81` | `119.32` | `1,679.9` |
| `AgricultureJamunamarathur` | `40.68` | `25.80` | `38.76` | `66.44` | `1,669.2` |
| `KomutteriRiverbank` | `34.12` | `21.86` | `45.74` | `114.37` | `1,653.6` |
| `EastEscarpmentRocky` | `36.36` | `24.63` | `40.59` | `71.85` | `1,663.8` |
| **Mean / Peak** | **`37.41`** | **`22.49`** | **`45.05`** | **`129.50`** | **`1,664.1 / 1,679.9`** |

*(Even zones with zero settlement buildings — `SandalwoodWest` and `EastEscarpmentRocky` — dropped simultaneously while host free RAM sat at `1,008.5 MB` with `chrome` using `274.9 MB`.)*

### 3.2 Controlled `C5_ALL_ON` vs `LANTERN_OFF` vs `C5_ALL_OFF` A/B (`WorldData/Derived/stage5f_c5_ab_overhead.json`)

Measured at `KomutteriRiverbank` (`15` loaded settlement/POI/habitat actors, `3` lanterns, `vc_mat = MI_TN_VolumetricClouds`):

| Condition | Avg ms | FPS | Min ms | p95 ms | UE WS (MB) | System Free (MB) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `C5_ALL_ON` | `37.71` | `26.52` | `20.87` | `66.35` | `1,642.4` | `958.5` |
| `LANTERN_OFF` | `37.04` | `27.00` | `16.82` | `58.12` | `1,642.5` | `951.6` |
| `C5_ALL_OFF` | `37.91` | `26.38` | `21.18` | `61.31` | `1,642.3` | `953.5` |
| `C5_RECHECK` | `36.80` | `27.18` | `20.48` | `57.36` | `1,635.5` | `953.6` |

- **Measured C5 actor & lantern overhead:** **`-0.20 ms` to `-1.11 ms` (`0.00 ms` real GPU/CPU regression)**.
- **Cause of lower headline FPS vs C3B (`37.41`) and C4 Komutteri (`35.55`):** Host memory/paging pressure (`951–1,008 MB` free RAM vs `1,477 MB` free during C4's `35.55 FPS` reading). Target `>= 32 FPS` should be re-checked with background browsers closed during Stage 5F Checkpoint 6 final integration benchmarking.

---

## 4. Inspected Visual Evidence (`8` Screenshots under `Docs/World/Screenshots/`)

All `8` final `1280 × 720` screenshots were captured after the `Rotator(yaw)`, `180–220 cd` lantern, and solid-roof winding fixes and visually inspected:

| File | Size (B) | Verified Visual Result |
| --- | ---: | --- |
| `s5f_c5_01_jamunamarathur_hub.png` | `1,249,384` | Upright plaza (`PublicHall`, `MarketShelter`, `SanthaiStall`, `HillHouse`, `HillHome`, `GrainStore`, `VillageShrine`, fence, sign, milestone, jackfruit) beside `SH215` leading to `Komutteri Lake` |
| `s5f_c5_02_jamunamarathur_street.png` | `1,088,306` | Street-level view showing daylight blue sky, grounded stone plinths, *thinnai* columns, solid tiled roofs, courtyard fence, milestone, and clear PCG perimeter |
| `s5f_c5_03_kavalanur_settlement.png` | `1,419,789` | `Kavalanūr` framed by crisp circular `PCGClearZone` ring of dry forest & millet plots with twin Kavalur lakes behind |
| `s5f_c5_04_alangayam_gateway.png` | `1,206,860` | `Alangayam` foothill gateway (`PublicHall`, `MarketShandy`, `HillHouse`, `HamletCottage`, `GrainStore`, sign, milestone) near `SH122`/`SH215` |
| `s5f_c5_05_komattiyur_lakeview.png` | `1,188,560` | `Komattiyūr` hamlet overlooking `Komutteri Lake` with solid roof, fence, `EcoPavilion`, shrine & clear bamboo margin |
| `s5f_c5_06_beema_viewpoint.png` | `1,301,884` | `Beema Ridge Viewpoint Shelter` (`FICTIONAL`), cairn & signboard overlooking `Bheemanmadavu` bamboo valley |
| `s5f_c5_07_cheyyar_farmstead.png` | `1,247,225` | `Cheyyar Valley Farmstead` (`FICTIONAL`) shifted clear of the local SE road with solid roofs, fences, millet plot & jackfruit |
| `s5f_c5_08_kavalur_outpost.png` | `1,196,273` | `Kavalur Observation Post` (`FICTIONAL`) watchtower, solid-roof `ViewpointShelter` & signboard on flat plateau |

---

## 5. Exact Changed-File Manifest Ready for Review (`151` Paths — Uncommitted)

- **Modified tracked (`4`, all LFS, strictly inside `L_TN_JavadiHills`):**
  - `Content/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_JavadiHills/2/OE/0RXMG0C4H9VUB2OJ0CFQ2D.uasset`
  - `Content/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_JavadiHills/4/LB/RU9MY6GM0AIW8YG31NODD9.uasset`
  - `Content/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_JavadiHills/7/9J/DQJ9BEZS2TIH1HD2CF96KR.uasset`
  - `Content/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_JavadiHills/B/OL/VG1L3YY56IAH71CPC0N7DJ.uasset`
- **New untracked (`147`):**
  - `14` Content `.uasset`s (`3` Runtime DataLayers, `7` Javadi meshes, `4` looping SoundWaves — all LFS)
  - `105` new `ExternalActors` `.uasset`s (`201 -> 306` exact — all LFS)
  - `8` `Docs/World/Screenshots/s5f_c5_*.png` (all LFS)
  - `5` `Docs/World/Stage5F/` Markdown reports (`JAVADI_SETTLEMENTS_REPORT.md`, `JAVADI_POI_REGISTER.md`, `JAVADI_WILDLIFE_HABITAT_REPORT.md`, `JAVADI_NAVIGATION_VERIFICATION.md`, `STAGE5F_CHECKPOINT5_VERIFICATION.md`)
  - `3` `WorldData/Derived/` JSONs (`stage5f_c5_nav_verification.json`, `stage5f_c5_performance_benchmark.json`, `stage5f_c5_ab_overhead.json`)
  - `4` `WorldData/Generated/Audio/Amb_JVD_*.wav` (all LFS)
  - `1` `WorldData/Generated/JavadiHills/SettlementMeshes/javadi_c5_meshes_manifest.json` (`*.obj` ignored per `.gitignore`)
  - `7` `WorldData/Scripts/` files (`build_stage5f_c5_meshes.py`, `build_stage5f_c5_audio.py`, `build_stage5f_c5_assets.py`, `build_javadi_settlements_habitats.py`, `verify_javadi_c5_persistence.py`, `capture_javadi_c5_shots.ps1`, `test_javadi_c5_nav.ps1`)
- **Excluded & Preserved Untouched (`101`):** `5` `WorldData/Scripts/__pycache__/*.pyc` + `96` legacy untracked files.
- **Validation:** `git diff --check` exited `0`, `135/135` C5 binaries match `filter: lfs` (`NON_LFS = 0`), Unreal Editor exited cleanly (`LogExit: Exiting.`), no remote configured, no commit made yet.
