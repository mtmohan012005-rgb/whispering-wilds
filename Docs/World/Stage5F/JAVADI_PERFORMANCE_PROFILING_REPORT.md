# Stage 5F Checkpoint 3B — Javadi Hills Performance Profiling Report

**Date:** `2026-12-21`
**Tooling:** `WorldData/Scripts/profile_javadi_c3b_ab.ps1`, `WorldData/Scripts/profile_javadi_c3b_clouds.ps1`
**Raw Profiling Data:** `WorldData/Derived/stage5f_c3b_ab_profiling.json`, `WorldData/Derived/stage5f_c3b_cloud_and_foliage_breakdown.json`, `WorldData/Derived/stage5f_c3b_post_opt1_ab.json`
**Evidence Screenshot:** `Docs/World/Screenshots/s5f_c3b_statgpu.png`

---

## 1. Shared Material Safety Audit (`M_WG_FoliageMasked`)

Before changing any material or shader, AssetRegistry dependencies and referencers were audited for `/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_FoliageMasked`:

- **Properties:** `BLEND_MASKED`, `MSM_TWO_SIDED_FOLIAGE`, `two_sided = True`, `dithered_lod = False`, `mask_clip = 0.35`.
- **Dependencies:** `MPC_Environment`, `T_WG_SholaLeaf_Normal`, `T_WG_SholaLeaf_RGBA`.
- **Referencers (`31` total across ALL `6` regions):**
  - `Javadi`: `4` (`MI_JVD_SandalwoodLeaf`, `MI_JVD_TamarindLeaf`, `MI_JVD_BambooLeaf`, `MI_JVD_ScrubFoliage`)
  - `Kalrayan`: `6`, `Pachaimalai`: `6`, `Kolli`: `5`, `Anamalai`: `5`, `WesternGhats_WG`: `5`
- **Decision:** **`M_WG_FoliageMasked` was NOT modified**, protecting all five earlier Tamil Nadu regions from regressions or shader recompilation.
- **Javadi Mesh LOD Check (`Nanite = False` on all `7` meshes):**
  - `SM_JVD_SandalwoodTree_A`: `234 / 110 / 88` tris (`[1.0, 0.24, 0.07]`)
  - `SM_JVD_BambooCluster_A`: `450 / 240 / 104` tris (`[1.0, 0.24, 0.07]`)
  - `SM_JVD_TamarindTree_A`: `234 / 158 / 92` tris (`[1.0, 0.24, 0.07]`)
  - `SM_JVD_ScrubBush_A`: `36 / 8 / 4` tris (`[1.0, 0.22, 0.06]`)
  - `SM_JVD_BlueGraniteRock_A`: `108 / 48 / 16` tris (`[1.0, 0.24, 0.07]`)
  - `SM_JVD_FallenLog_A`: `62 / 30` tris (`[1.0, 0.16]`)
  - `SM_JVD_ExposedRoots_A`: `204 / 88` tris (`[1.0, 0.18]`)

---

## 2. Primary Bottleneck Isolation (Single-Variable A/B at `SandalwoodWest`)

Each rendering toggle was enabled individually (`30` measured frames after `6` warmup frames) and restored immediately afterward (`stage5f_c3b_ab_profiling.json`):

| Toggle | Avg (ms) | Delta vs `BASE_RECHECK` | FPS | Min / Max (ms) |
| --- | ---: | ---: | ---: | --- |
| `BASE` *(initial warmup)* | `70.85` | `+14.82` | `14.11` | `58.60 / 108.20` |
| **`NO_VOLCLOUD` (`r.VolumetricCloud 0`)** | **`22.34`** | **`-33.69 ms` (`-60.1%`)** | **`44.76`** | **`16.67 / 50.31`** |
| `SCREENPCT_75` (`r.ScreenPercentage 75`) | `40.89` | `-15.14` *(scales cloud raymarch)* | `24.46` | `35.37 / 47.63` |
| `NO_POSTPROC` | `54.93` | `-1.10` | `18.20` | `19.89 / 141.81` |
| `NO_AA` | `56.00` | `-0.03` | `17.86` | `50.82 / 70.79` |
| `BASE_RECHECK` | **`56.03`** | `0.00` | **`17.85`** | `51.61 / 68.21` |
| `NO_BLOOM` | `56.32` | `+0.29` | `17.76` | `49.96 / 64.43` |
| `NO_MOTIONBLUR` | `56.90` | `+0.87` | `17.58` | `50.19 / 69.35` |
| `NO_TRANSLUCENCY` | `56.95` | `+0.92` | `17.56` | `51.04 / 68.66` |
| `NO_STATICMESH` *(all PCG foliage/rocks off)* | `58.09` | `+2.06` *(masked by cloud stall)* | `17.21` | `53.38 / 66.15` |
| `NO_SHADOWS` | `58.59` | `+2.56` | `17.07` | `52.73 / 69.80` |
| `NO_FOG` | `59.31` | `+3.28` | `16.86` | `53.60 / 87.88` |
| `NO_LANDSCAPE` | `59.60` | `+3.57` | `16.78` | `53.99 / 76.90` |
| `NO_SKYATMO` | `59.63` | `+3.60` | `16.77` | `52.62 / 68.31` |

### Root Cause Confirmed
`L_TN_JavadiHills`'s `VolumetricCloud` actor (`N2PBSHNS6F10ETJZ9D9WH3`) had **not** yet reached the sky/weather checkpoint and was still running Unreal's unoptimized default cloud material (`/Engine/EngineSky/VolumetricClouds/m_SimpleVolumetricCloud_Inst`) with `layer_height = 10.0 km`, `layer_bottom_altitude = 5.0 km`, `tracing_start_max_distance = 350.0 km`, `tracing_max_distance = 50.0 km`, `r.VolumetricCloud.ViewRaySampleMaxCount = 768`, and `EmptySpaceSkipping = 0`. Every earlier completed region (`WesternGhats`, `Anamalai`, `Kolli`, `Pachaimalai`, `Kalrayan`) uses the tuned project asset `/Game/TheWhisperingWilds/World/Environment/MI_TN_VolumetricClouds` (`bottom = 3.2 km`, `height = 5.5 km`, `tracing_start_max_distance = 340.0 km`).

---

## 3. Volumetric Cloud Tier Comparison (`stage5f_c3b_cloud_and_foliage_breakdown.json` + Live Coverage Check)

| Test Case (`SandalwoodWest`) | Avg (ms) | FPS | Min / Max (ms) | Visual Notes |
| --- | ---: | ---: | --- | --- |
| `V0_BASE` (`m_SimpleVolumetricCloud_Inst`, `h=10`) | `60.77` | `16.45` | `52.72 / 72.69` | Heavy overcast clouds; GPU-bound |
| **`V1_MI_TN_5E` (`MI_TN_VolumetricClouds`, `b=3.2`, `h=5.5`, `tsm=340`)** | **`21.57`** | **`46.37`** | **`16.78 / 33.00`** | **Exact Stage 5A–5E standard (`Cloud_GlobalCoverage=0.35`, clear dry-season sky)** |
| `MI_TN_COV_060` *(live dynamic coverage `0.60`, density `0.80`)* | `26.98` | `37.07` | `16.67 / 37.58` | Headroom confirmed even at `0.60` weather coverage |
| `SIMPLE_TUNED_V1` (`h=4.0`, `vs=0.35`, `ss=0.35`, `tm=25`, `st=0.05`) | `29.00` | `34.49` | `20.48 / 42.06` | Soft puffy clouds preserved (`s5f_c3b_cloudtest_simple_tuned.png`) |
| `V2_SAMPLES_050` (`MI_TN` + `vs=0.5`, `ss=0.5`, `tm=35`) | `28.82` | `34.70` | `19.11 / 40.42` | No gain over `V1` (power/turbo variation) |
| `V3_SAMPLES_025` (`MI_TN` + `vs=0.25`, `ss=0.25`, `tm=25`) | `24.32` | `41.11` | `16.67 / 54.10` | No gain over `V1` |

*(Note on `V2`–`V6` and `U1`–`U6`: CPU/iGPU turbo boost variance on the 15 W `i3-N305` introduced `±2–4 ms` swing between rapid consecutive toggles, so `OPT1` was subsequently re-measured across all `5` zones × `40` frames and re-profiled below.)*

---

## 4. Post-Opt1 Unmasked Subsystem Breakdown (`stage5f_c3b_post_opt1_ab.json`)

With `MI_TN_VolumetricClouds` active on `L_TN_JavadiHills`, every remaining subsystem at `SandalwoodWest` sits inside `~0.4–2.1 ms` (within `±2–3 ms` i3-N305 thermal/turbo variance):

| Toggle (with `MI_TN_VolumetricClouds` Active) | Avg (ms) | FPS | Delta vs `OPT1_BASE` (`28.22 ms`) |
| --- | ---: | ---: | ---: |
| `OPT1_BASE` | `28.22` | `35.43` | `0.00 ms` |
| `OPT1_NO_SHADOWS` (`ShowFlag.DynamicShadows 0`) | `27.71` | `36.08` | `-0.51 ms` *(already near-free at `r.ShadowQuality=0`)* |
| `OPT1_LOD_SCALE_2` (`r.StaticMeshLODDistanceScale 2`) | `27.79` | `35.98` | `-0.43 ms` *(LODs already `234/110/88` tris)* |
| `OPT1_NO_STATICMESH` *(all `11,300` PCG instances off)* | `26.65` | `37.53` | `-1.57 ms` *(entire forest costs `< 1.6 ms`!)* |
| `OPT1_NO_LANDSCAPE` | `27.67` | `36.15` | `-0.55 ms` |
| `OPT1_NO_SKYATMO` | `27.60` | `36.23` | `-0.62 ms` |
| `OPT1_NO_FOG` (`ShowFlag.Fog 0`, `density=0.0436`, `start=0`) | `26.09` | `38.32` | `-2.13 ms` *(one `103.46 ms` hitch)* |
| `OPT1_RECHECK` | `24.89` | `40.17` | `-3.33 ms` *(thermal/turbo headroom)* |

**Conclusion:** The Javadi Hills forest (`226,057` instances, `7` meshes, `M_WG_FoliageMasked`, `6,852` exposed roots, `8` `PCG_JVD_*` graphs) is **NOT** the performance bottleneck (`< 1.6 ms` total in dense `SandalwoodWest`). Unoptimized default `VolumetricCloud` accounted for **`~60%` (`~33.7 ms`)** of the baseline frame time.
