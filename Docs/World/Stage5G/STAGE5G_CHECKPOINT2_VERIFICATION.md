# Stage 5G Checkpoint 2 — Verification Report (`L_TN_ShevaroyHills`)

**Date:** `2026-12-21`
**Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, `D3D11 SM5`)
**Branch:** `stage5g-shevaroy-hills` (Parent commit: `9c5786f461b709b180cdab7f273c8981efb2a0aa`)
**Git State:** **UNCOMMITTED — stopped for Checkpoint 2 review** (no staging, no commit, no remote, no push).
**Overall Status:** **PASSED**

---

## 1. Preflight Gate & System Resources

Initial preflight halted twice when free RAM stood at `1,747.6 MB` (`1.707 GiB`) and `2,033.1 MB` (`1.985 GiB`) with Chrome open (`1,496.7–1,718.2 MB`). Only after Chrome was closed and free RAM cleared the strict `2 GB` (`2,048 MB`) gate did Unreal Editor launch:

| Stage | `D:` Free (`exFAT`) | `C:` Free (`NTFS`) | Free RAM / Total (MB) | Pagefile (`C:\pagefile.sys`) |
| --- | ---: | ---: | ---: | --- |
| Pre-Launch (Passed Gate) | `43.22 GB` (Healthy) | `58.39 GB` (Healthy) | **`3,098.0`** / `7,931.4` (`3.025 GiB`) | `14,848 MB` alloc (`100 MB` used, `1,548 MB` peak) |
| Cold Reopen Launch | — | — | **`3,641.8`** / `7,931.4` | — |
| Post-Verification (UE Closed) | `43.14 GB` (Healthy) | `57.64 GB` (Healthy) | **`3,616.3`** / `7,931.4` | — |

---

## 2. Cold-Restart Persistence, `MAP CHECK` & Elevation Probe Audit

After saving all `138` ExternalActors, `L_TN_ShevaroyHills.umap` (`13,178` B), `L_TN_ShevaroyHills_HLOD0_Instancing.uasset` (`1,651` B), and `5` Shevaroy shared packages with **`dirty_maps=0, dirty_content=0`**, Unreal Editor exited cleanly (`LogExit: Exiting.`) and cold-reopened directly into `L_TN_ShevaroyHills`. Read-only verification via `WorldData/Scripts/verify_shevaroy_persistence.py` confirmed:

| Check | Expected | Observed After Cold Reopen | Result |
| --- | --- | --- | --- |
| Map Loaded | `L_TN_ShevaroyHills` | `/Game/TheWhisperingWilds/Maps/L_TN_ShevaroyHills.L_TN_ShevaroyHills` | PASS |
| WP Descriptors == ExternalActors | Matching counts | **`138 == 138`** (`42,082,705` B) + `5` ExternalObjects (`10,147` B) | PASS |
| `Landscape` / `Proxy` / `HLOD` | `1 / 64 / 64` | **`1 / 64 / 64`** (`256` total `LandscapeComponent`s, `252,000 cm` proxies) | PASS |
| Runtime Data Layers | `11` (`7` shared + `4` `DL_SHV_*`) | Exact `11` Runtime DataLayers (`DL_Terrain=65`, `DL_Sky=6`) | PASS |
| Landscape Material & Collision | `MI_TN_ShevaroyHills_Landscape`, collision on | Assigned on `Landscape` + all `64/64` proxies; collision `True` on `64/64` | PASS |
| `VolumetricCloud` Day-1 | `MI_TN_VolumetricClouds`, `3.2/5.5/340.0` | Exact match | PASS |
| World Bounds (`cm`) | `±1008000` XY, `~30509..164190` Z | `(-1008000.0, -1008000.0, 30508.5)` to `(1008000.0, 1008000.0, 164187.6)` | PASS |
| `MAP CHECK` | `0` Errors, `0` Warnings | `Map check complete: 0 Error(s), 0 Warning(s), took 12.039ms to complete.` | PASS |
| Startup Config (`DefaultEngine.ini`) | `L_WhisperingWilds` | Both `EditorStartupMap` & `GameDefaultMap` unchanged | PASS |
| Dirty Packages | `0 / 0` | `dirty_maps_after = 0`, `dirty_content_after = 0` | PASS |

### Elevation Line-Trace Probes (`8/8` Within `2.42 cm`!)

| Probe Landmark | UE X (cm) | UE Y (cm) | Expected Z (cm) | Measured Z (cm) | Error (cm) |
| --- | ---: | ---: | ---: | ---: | ---: |
| `Yercaud_Lake` | `-104,000.0` | `130,000.0` | `134,698.0` | `134,695.85` | `2.15` |
| `Yercaud_Town` | `-136,000.0` | `108,000.0` | `135,826.0` | `135,823.92` | `2.08` |
| `Kiliyur_Falls` | `-250,000.0` | `49,000.0` | `128,476.5` | `128,474.33` | `2.17` |
| `Ladys_Seat` | `-239,000.0` | `271,000.0` | `137,237.6` | `137,235.25` | `2.35` |
| `Pagoda_Point` | `207,000.0` | `317,000.0` | `136,837.8` | `136,835.72` | `2.08` |
| `Servarayan_Temple` | `-25,000.0` | `-222,000.0` | `161,266.9` | `161,264.51` | `2.39` |
| `DEM_Max_Massif` | `62,000.0` | `-398,000.0` | `164,000.3` | `163,997.88` | `2.42` |
| `Kuppanur_Foothill` | `703,000.0` | `577,000.0` | `37,450.6` | `37,449.96` | `0.64` |

*(No warnings during import, save, validation, or cold reopen. Note: `10 m/quad` is output vertex spacing from `~30 m` native Copernicus GLO-30 DSM data.)*

---

## 3. Visually Inspected Screenshots (`8/8` under `Docs/World/Screenshots/s5g_c2_*.png`)

Initial PIE capture caught shot `01` above the template skydome (`z = 10.5 km`) and flat outward framing on `06`/`07`; those `3` shots were cleanly recaptured via the deterministic editor viewport camera with all `138` actors pinned read-only (`dirty_m=0, dirty_c=0`):

| File | Size (B) | Verified Visual Result |
| --- | ---: | --- |
| `s5g_c2_01_full_landscape.png` | `887,767` | Full `20.160 km` SW→NE overview matching Checkpoint 1 hillshade 1:1 (SW `SH-188` spurs, green plateau, SW–NE eastern fault valley, DSM plain bumps, zero seams/flips) |
| `s5g_c2_02_yercaud_lake_town.png` | `908,096` | Rolling Yercaud upland plateau bowl with seamless turf blending |
| `s5g_c2_03_kiliyur_gorge.png` | `892,237` | Deeply incised NW Kiliyur gorge descending below the Yercaud plateau into red-brown foothill loam |
| `s5g_c2_04_ladys_seat_sh188.png` | `904,808` | Steep SW escarpment spurs where `SH-188`'s `20` hairpin bends climb to Lady's Seat |
| `s5g_c2_05_pagoda_point_east.png` | `711,550` | Dramatic SE Pagoda Point rim overlooking rolling upland ridges |
| `s5g_c2_06_servarayan_crest.png` | `878,911` | Sunlit undulating hills along the `1,603–1,641 m` Servarayan / Solaikaradu crest |
| `s5g_c2_07_kuppanur_foothill.png` | `818,108` | Towering backlit Shevaroy Eastern Ghats wall viewed uphill NW from the `375 m` Kuppanur plain |
| `s5g_c2_08_material_blending.png` | `946,105` | Multi-proxy elevation/slope blending closeup (`T_KAL_HillTurf`, `T_KAL_ClayLoam`, `T_KAL_Charnockite`) with zero tile seams |

---

## 4. Exact Working-Tree Manifest & Validation (Uncommitted)

- **Checkpoint 1 preserved (`10` paths):** `build_region_heightmap.py` (modified), `4` `WorldData/Derived/Shevaroy_*` files, `5` `Docs/World/Stage5G/` C1/audit reports.
- **Checkpoint 2 new assets & outputs (`164` paths):**
  - `Content/TheWhisperingWilds/Maps/L_TN_ShevaroyHills.umap` (`13,178` B) & `L_TN_ShevaroyHills_HLOD0_Instancing.uasset` (`1,651` B)
  - `Content/TheWhisperingWilds/World/ShevaroyHills/Materials/MI_TN_ShevaroyHills_Landscape.uasset` (`8,248` B)
  - `4` `Content/TheWhisperingWilds/World/DataLayers/DL_SHV_*.uasset`
  - `138` `Content/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_ShevaroyHills/**/*.uasset`
  - `5` `Content/__ExternalObjects__/TheWhisperingWilds/Maps/L_TN_ShevaroyHills/**/*.uasset`
  - `8` `Docs/World/Screenshots/s5g_c2_*.png`
  - `4` `WorldData/Scripts/` (`build_stage5g_shevaroy_shared_assets.py`, `build_shevaroy_terrain.py`, `verify_shevaroy_persistence.py`, `capture_shevaroy_c2_shots.ps1`)
  - `2` `Docs/World/Stage5G/` (`STAGE5G_LANDSCAPE_FOUNDATION.md`, `STAGE5G_CHECKPOINT2_VERIFICATION.md`)
- **Excluded & preserved untouched (`102`):** `96` legacy untracked files + `6` `WorldData/Scripts/__pycache__/*.pyc` (+ any new `.pyc` noted in final Git check below).
- **Previous regions, shared materials, startup config, and Git remote:** `0` modifications, `0` staged files, `0` remotes, `0` commits, `0` pushes.
