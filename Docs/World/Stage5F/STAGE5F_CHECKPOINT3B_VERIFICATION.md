# Stage 5F Checkpoint 3B — Overall Verification Report

**Date:** `2026-12-21`
**Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, `D3D11 SM5`)
**Branch:** `stage5f-javadi-hills`
**Starting Commit:** `f716f5ac20de14449c2c8261c69b61efeb53f0a8` (`Complete Stage 5F Javadi Hills forest and PCG foundation`)
**Map:** `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills`
**Overall Status:** **PASSED (`37.41 FPS` mean — beats `32.0 FPS` target and Stage 5E Kalrayan's `36.78 FPS` with zero forest/density reduction and zero shared-asset modifications)**

---

## 1. Headline Performance Summary (`1280 × 720`, `D3D11 SM5`, `i3-N305` / `Intel UHD`)

| Metric | Prior C3 (Pinned) | Fresh C3B Baseline | **C3B Opt #1 (`MI_TN_VolumetricClouds`)** | Change vs. C3B Baseline |
| --- | ---: | ---: | ---: | ---: |
| 5-Zone Mean FPS | `17.66` | `19.01` | **`37.41`** | **`+18.40 FPS` (`+96.8%` / `1.97×`)** |
| 5-Zone Mean Frame Time | `57.22 ms` | `53.41 ms` | **`26.84 ms`** | **`-26.57 ms` (`-49.7%`)** |
| Worst Frame Hitch | `121.98 ms` | `108.67 ms` | **`92.95 ms`** | **`-15.72 ms`** |
| Mean / Peak RAM (WS) | `1,522.5 / 1,842.5 MB` | `1,741.3 / 1,781.4 MB` | **`1,374.1 / 1,498.1 MB`** | **`-367.2 / -283.3 MB`** |
| Slowest Zone | `15.80 FPS` (`Bamboo`) | `16.97 FPS` (`Komutteri`) | **`34.12 FPS` (`Komutteri`)** | Every zone `> 32 FPS` target |

- **Root cause isolated by profiling (`stage5f_c3b_ab_profiling.json`):** Unoptimized default `VolumetricCloud` (`m_SimpleVolumetricCloud_Inst`, `layer_height = 10.0 km`, `ViewRaySampleMaxCount = 768`, `EmptySpaceSkipping = 0`) consumed **`~33.7 ms/frame` (`60.1%` of the frame)**.
- **Post-Opt1 unmasked forest cost (`stage5f_c3b_post_opt1_ab.json`):** All `11,300` visible PCG instances at dense `SandalwoodWest` (`NO_STATICMESH`) cost **`< 1.6 ms` total**.

---

## 2. Cold-Restart Persistence, `MAP CHECK` & Regression Gate

Verified on a fresh cold relaunch (`PID 5616`) into `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills` after clean shutdown (`LogExit: Exiting.`):

| Check | Expected | Observed | Result |
| --- | --- | --- | --- |
| `VolumetricCloud` Persistence | `MI_TN_VolumetricClouds`, `3.2 / 5.5 / 340.0 km` | `MI_TN_VolumetricClouds`, `bottom=3.2`, `height=5.5`, `tracing_start=340.0`, `tracing_max=50.0` | PASS |
| WP Descriptors / ExternalActors | `155 == 155` | `155` descriptors == `155` files + `5` ExternalObjects | PASS |
| Landscape Proxies / HLOD / DLs | `64 / 64 / 11` | `64 / 64 / 11` | PASS |
| Javadi Meshes (`Nanite = False`) | `7` multi-LOD meshes | All `7` loaded (`5 × 3 LOD`, `2 × 2 LOD`) | PASS |
| PCG Graphs | `8` graphs, `14` nodes | All `8` loaded (`14` nodes, `14` edges, `spatial_noise=True`, `density_filters=2`, `PCGClearZone`) | PASS |
| PCG Volumes & Forest Content | `16` volumes, `226,057` instances | `16/16` non-empty, **`226,057` persisted instances (`0` regen)** | PASS |
| Rocky Ridge Fix | No Stage 5E inverted rock | `['SM_ANM_RiverBoulder_A', 'SM_JVD_BlueGraniteRock_A', 'SM_JVD_ScrubBush_A']` | PASS |
| `MPC_Environment` Wind Dep | Present on `M_WG_FoliageMasked` | `mpc_wind_dep_ok = True` | PASS |
| `MAP CHECK` | `0` Errors, `0` Warnings | `Map check complete: 0 Error(s), 0 Warning(s), took 1,122.842ms` | PASS |
| Dirty Packages | `0` | `dirty_maps_after = 0`, `dirty_content_after = 0` | PASS |
| Cross-Region / Shared Safety | Zero edits outside Javadi actor | `git diff --name-only` shows only `N2PBSHNS6F10ETJZ9D9WH3.uasset` | PASS |

---

## 3. Exact Changed-File Manifest Ready for Review (`30` Intended Paths — Uncommitted)

- **Branch & HEAD:** `stage5f-javadi-hills` at `f716f5ac20de14449c2c8261c69b61efeb53f0a8` (no remote, no commit, no push).
- **Modified tracked (`1`):**
  - `Content/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_JavadiHills/B/65/N2PBSHNS6F10ETJZ9D9WH3.uasset` (`filter: lfs`)
- **New untracked (`29`):**
  - **Reports (`4`):**
    - `Docs/World/Stage5F/STAGE5F_CHECKPOINT3B_BASELINE.md`
    - `Docs/World/Stage5F/JAVADI_PERFORMANCE_PROFILING_REPORT.md`
    - `Docs/World/Stage5F/JAVADI_FOLIAGE_OPTIMIZATION_REPORT.md`
    - `Docs/World/Stage5F/STAGE5F_CHECKPOINT3B_VERIFICATION.md`
  - **Benchmark & Profiling Data (`5`):**
    - `WorldData/Derived/stage5f_c3b_baseline.json`
    - `WorldData/Derived/stage5f_c3b_ab_profiling.json`
    - `WorldData/Derived/stage5f_c3b_cloud_and_foliage_breakdown.json`
    - `WorldData/Derived/stage5f_c3b_opt1_clouds.json`
    - `WorldData/Derived/stage5f_c3b_post_opt1_ab.json`
  - **Scripts (`3`):**
    - `WorldData/Scripts/bench_javadi_c3b.ps1`
    - `WorldData/Scripts/profile_javadi_c3b_ab.ps1`
    - `WorldData/Scripts/profile_javadi_c3b_clouds.ps1`
  - **Evidence Screenshots (`17`, `24,686,056` B, `filter: lfs`):**
    - `Docs/World/Screenshots/s5f_c3b_base_01_sandalwood.png` (`1,553,127` B)
    - `Docs/World/Screenshots/s5f_c3b_base_02_bamboo.png` (`1,422,032` B)
    - `Docs/World/Screenshots/s5f_c3b_base_03_agriculture.png` (`1,669,190` B)
    - `Docs/World/Screenshots/s5f_c3b_base_04_komutteri.png` (`1,534,682` B)
    - `Docs/World/Screenshots/s5f_c3b_base_05_rocky_ridge.png` (`1,319,305` B)
    - `Docs/World/Screenshots/s5f_c3b_base_06_roots_closeup.png` (`1,547,334` B)
    - `Docs/World/Screenshots/s5f_c3b_base_07_elev_sandalwood.png` (`1,390,134` B)
    - `Docs/World/Screenshots/s5f_c3b_opt1_01_sandalwood.png` (`1,440,590` B)
    - `Docs/World/Screenshots/s5f_c3b_opt1_02_bamboo.png` (`1,290,355` B)
    - `Docs/World/Screenshots/s5f_c3b_opt1_03_agriculture.png` (`1,606,180` B)
    - `Docs/World/Screenshots/s5f_c3b_opt1_04_komutteri.png` (`1,406,866` B)
    - `Docs/World/Screenshots/s5f_c3b_opt1_05_rocky_ridge.png` (`1,201,281` B)
    - `Docs/World/Screenshots/s5f_c3b_opt1_06_roots_closeup.png` (`1,505,243` B)
    - `Docs/World/Screenshots/s5f_c3b_opt1_07_elev_sandalwood.png` (`1,291,366` B)
    - `Docs/World/Screenshots/s5f_c3b_statgpu.png` (`1,551,319` B)
    - `Docs/World/Screenshots/s5f_c3b_cloudtest_simple_tuned.png` (`1,511,310` B)
    - `Docs/World/Screenshots/s5f_c3b_cloudtest_tn_cov60.png` (`1,445,742` B)
- **Excluded & Preserved Untouched:** `5` `WorldData/Scripts/__pycache__/*.pyc` + `96` legacy untracked files.
- **Note:** `git diff --check` exited `0`; Unreal Editor is cleanly shut down (`LogExit: Exiting.`).
