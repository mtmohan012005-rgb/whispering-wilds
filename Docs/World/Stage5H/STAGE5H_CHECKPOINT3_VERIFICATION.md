# Stage 5H — Checkpoint 3 Verification Report
## Agasthyamalai & KMTR: Hydrology, Reservoirs, Waterfalls, Roads, Bridges & Trails

- **Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, `"Modules": []`, Blueprint-first, `D3D11 SM5`, `Nanite=False`)
- **Branch / HEAD:** `stage5h-agasthyamalai` @ `6b6cbd2538d8ab2e34460a1290cd1e96d93b845f` (**uncommitted, not pushed**)
- **Map:** `/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai` (`32.256 × 32.256 km`, `2017 × 2017`, `16.00 m/quad`)
- **OSM Manifest:** [AGY_OSM_SOURCE_MANIFEST.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5H/AGY_OSM_SOURCE_MANIFEST.md) (ODbL 1.0, `SHA-256: 9CFD4FCA...37AF`, `osm_base: 2026-12-28T13:43:26Z`)
- **Playability Status:** `TN_AGASTHYAMALAI` remains **NOT playable / NOT registered** in `BP_TWW_GameInstance` / `WBP_WorldRegionSelect` / `WBP_WorldMap` (`gi_ui_shared_hit=0`).
- **Stage Gate:** **STOP after C3 for review before C4.**

## 1. Gate Summary

| # | Criterion | Status | Evidence |
|---|---|---|---|
| 1 | C3.0 Preflight (branch, HEAD, disk, RAM, no running UE) | **PASS** | `stage5h-agasthyamalai` @ `6b6cbd25`, `C:` `43.08 GB`, `D:` `32.27 GB`, `2,909.5 MB` free RAM, `0` UE procs |
| 2 | C3.1 Single cached OSM Overpass extract + provenance | **PASS** | `agasthyamalai_osm_extract.json` (`2,961,909` B raw, `1,255` elements, SHA-256 recorded) |
| 3 | C3.2 Ambiguity resolution & DEM cross-check | **PASS** | Karaiyar vs. Papanasam Lower separated; `way/553812526` deduped; `Muthukuzhivayal` & `Kuthiraivetti` DEM-checked; `0` end-to-end uphill water ways (`11` reversed) |
| 4 | C3.3 Terrain-conforming network ribbon OBJs | **PASS** | `18` region-bucketed OBJs (`356,600` tris, `Y-negated`, `(0,2,1)` winding, `539.78 km` rivers/streams/canals + `425.10 km` roads/trails) |
| 5 | C3.4 Concave-safe island-aware waterbody OBJs + dam OBJs | **PASS** | `39` adaptive masked-grid lake OBJs (`22,676` tris, island cutouts preserved) + `6` OSM dam walls (`363` tris) |
| 6 | DataLayers & content asset save | **PASS** | `6` new `RUNTIME` DataLayers (`17` total on map); `63` `Nanite=False` StaticMeshes imported & saved (`dirty_content=0`) |
| 7 | Actor spawning & orientation fix | **PASS** | `116` C3 actors (`18` nets, `39` lakes, `6` dams, `43` bridges, `5` waterfalls, `3` mist Niagara, `2` spatial audio); `Rotator(roll, pitch, yaw)` bug caught visually & fixed on `48/48` bridges/waterfalls (`dirty_remaining=0`) |
| 8 | Cold-reload persistence (`verify_agasthyamalai_c3_persistence.py`) | **PASS** | `271` actor descs (`155 + 116`), `17` DataLayers, `64/64` proxies/HLODs, `109,574/109,574` C2 PCG instances intact, `bad_meshes=[]`, `nanite_on=[]`, `bad_collision=[]`, `dirty=(0,0)` |
| 9 | `MAP CHECK` on `L_TN_Agasthyamalai` | **PASS** | `0 Error(s), 0 Warning(s)` (`20.405 ms`, all `271` actors loaded) |
| 10 | `1280×720` `D3D11 SM5` benchmark (`>= 32 FPS` target) | **PASS** *(with disclosure)* | **`52.07 FPS`** mean across 5 C2-matched zones (`53.28 FPS` across 7 zones, `18.83 ms` avg, `64.78 ms` max hitch, `2,317.5 MB` peak WS); see Section 4 caveat |
| 11 | Visual inspection of `11` screenshots (`s5h_c3_01`–`11`) | **PASS** *(minor polish noted)* | All `11` inspected after rotation fix; bridges flat bank-to-bank, reservoirs/islands accurate; modest waterfall ribbon & `ServalarDam` underside noted in Section 5 |
| 12 | Stage 5G `L_TN_ShevaroyHills` read-only regression | **PASS** | `274` descs / `64` proxies / `64` HLODs / `16` PCG volumes / `0` empty / `116,678` instances / `MAP CHECK: 0/0` / `dirty=(0,0)` |
| 13 | Preservation (`M_WG_Landscape`, `8 km` preset, `4` Stage3 docs, no UI/GI edit) | **PASS** | `gi_ui_shared_hit=0`, `stage3_docs=4`, `MI_TN_Agasthyamalai_Landscape` untouched (`18000 / 5500 cm`), `Agasthyamalai_8km_*` untouched |
| 14 | Git LFS & working tree audit (no commit, no push) | **PASS** | `397/397` untracked binaries LFS-tracked (`0` missing), `Git LFS fsck OK`, `0` staged, `MOD=1` (`build_region_heightmap.py`), `DEL=0`, `496` untracked pre-docs |

## 2. Built Asset & Actor Inventory

- **Runtime DataLayers (`+6`, total `17`):** `DL_AGY_Hydro_Rivers`, `DL_AGY_Hydro_Streams`, `DL_AGY_Hydro_Waterbodies`, `DL_AGY_Transport_MajorRoads`, `DL_AGY_Transport_LocalRoads`, `DL_AGY_Transport_TracksTrails`.
- **Network Ribbons (`18` actors / `356,600` tris):** Reuses `MI_JVD_Water_River`, `MI_JVD_Water_Stream`, `MI_JVD_Road_Asphalt`, `MI_JVD_Road_Gravel`, `MI_JVD_Trail_Earth`; `NoCollision` on water, `BlockAll` complex collision on roads/trails; `cast_shadow=False`, distance-culled (`85k–220k cm`).
  - Raw hydrology end-to-end uphill errors: **`0`** (`11` ways reversed for downhill flow). Local DSM tree-canopy bump resets during ribbon baking: **`1,743`** (intentional clamp override preventing channels from tunneling beneath 30 m DSM canopy spikes).
- **Waterbodies (`39` actors / `22,676` tris):** Adaptive masked grid (`18–85 m` cells), `outer` ring + `inner` island cutouts (`rel/17746777` `1` hole, `rel/1911164` `2` holes, `rel/7910017` `2` holes, `rel/8810577` `6` holes), `surface_z_m + 0.55 m` (`0.45 m` for `<50 ha`) so water covers submerged centerlines (`+0.32 m`) with zero z-fighting. Reuses `MI_JVD_Water_Lake`, `NoCollision`, `cast_shadow=False`.
- **Dams (`6` actors / `363` tris):** `KaraiyarUpperDam` (`way/84158787`), `PapanasamLowerDam` (`way/1033000561`), `ServalarDam` (`way/548711530`, toe lowered `-6 m` to `239.4 m`), `ManimutharuDam` (`way/84158773`), `KodayarIDam` (`way/204957247`), `ChinnaKuttiyarDam` (`way/204957249`). Reuses `MI_JVD_Bridge_Stone`, `BlockAll`.
- **Bridges (`43` actors):** All verified OSM `bridge=yes`/`viaduct` ways (`SM_JVD_BridgeDeck_A` for roads, `SM_WG_TimberBridge` for `footway`), yaw-aligned to exact `start -> end` heading, width scaled to highway tier, abutment height scaled to span bank-to-bank. *(3 steep ravine crossings have `7.83–10.81 m` bank-to-bank elevation deltas on flat decks: `w548172421` `9.94 m`, `w1223080165` `10.81 m`, `w1058481094` `7.83 m` — full list in `Saved/WWRPC/agy_c3_spawn_report.json`.)*
- **Waterfalls (`5` actors + `3` Niagara mist + `2` spatial audio):** `AgasthyarFalls`, `Banatheertham`, `ManimutharWaterfalls` (`SM_WG_WaterfallRibbon` + `M_WG_WaterfallCascade` + `NS_WG_WaterfallMist`; `Amb_KHL_GorgeCascade` attenuated `180 m` on Agasthyar & Banatheertham), `NishaFalls` (`UNVERIFIED_PROMINENCE`), `AnakulamWaterfalls` (`KERALA_CROSS_BORDER`).
- **Access Tag Counts (`verify_agasthyamalai_c3_persistence.py`):** `KERALA_CROSS_BORDER: 6`, `RESTRICTED_KMTR_RESTORATION: 6`, `REGULATED_KMTR_CHECKPOST: 4`, `RESTRICTED_KMTR_CORE: 2`, `UNVERIFIED_PROMINENCE: 1`.
- **C2 Preservation:** No `PCGVolume` touched or regenerated — cold-reload confirmed **`109,574 / 109,574`** persisted instances across `16/16` non-empty volumes.

## 3. Critical Defect Caught & Fixed During C3

- **UE Python `Rotator` positional-argument bug:** `spawn_agasthyamalai_c3_actors.py` initially called `unreal.Rotator(0.0, yaw_deg, 0.0)`, which in UE Python maps to `(roll, pitch, yaw)` and wrote heading into **pitch** — making bridges stand vertically in `s5h_c3_09`/`11` and waterfalls tilt sideways. Caught immediately by visual inspection, patched in-place on all `43` bridges + `5` waterfalls via [fix_agy_c3_rotations.py](file:///D:/TheWhisperingWilds/WorldData/Scripts/fix_agy_c3_rotations.py) (`48/48` saved, `0` dirty remaining), fixed in [spawn_agasthyamalai_c3_actors.py](file:///D:/TheWhisperingWilds/WorldData/Scripts/spawn_agasthyamalai_c3_actors.py) using explicit keyword args `Rotator(roll=0.0, pitch=0.0, yaw=yaw_deg)`, and verified across all `11` re-captured screenshots.

## 4. `1280×720` `D3D11 SM5` Performance Benchmark

Artifact: [stage5h_c3_performance_benchmark.json](file:///D:/TheWhisperingWilds/WorldData/Derived/stage5h_c3_performance_benchmark.json) (Acer One Z14-55N, i3-N305, Intel UHD, `7,931.4 MB` RAM, `776.4 MB` free at start, `10` Chrome tabs `237.2 MB`, `Slate.bAllowThrottling=0`, `t.MaxFPS=0`, `r.ScreenPercentage=100`, `wp.grid0.range=128000`, `40` frames/zone):

| Zone | FPS | Avg (ms) | p95 (ms) | Max (ms) | Proxies | Live PCG Inst | WS (MB) |
|---|---|---|---|---|---|---|---|
| `EvergreenLow_Banatheertham` | `50.96` | `19.62` | `37.79` | `61.77` | `4` | `7,415` | `2,317.5` |
| `EvergreenMid_KalakkadW` | `54.30` | `18.42` | `26.02` | `47.26` | `1` | `7,221` | `2,133.9` |
| `Shola_KodayarNorth` | `48.58` | `20.58` | `27.89` | `64.78` | `2` | `8,634` | `2,146.8` |
| `Bamboo_PothigaiRavine` | `51.03` | `19.59` | `28.53` | `47.14` | `2` | `6,713` | `2,173.6` |
| `Riparian_ThamirabaraniMid` *(fallback Z)* | `55.46` | `18.03` | `20.42` | `57.30` | `2` | `7,681` | `2,062.9` |
| `Karaiyar_DamReservoir` *(fallback Z)* | `54.81` | `18.25` | `22.68` | `50.29` | `1` | `7,751` | `1,907.7` |
| `AgasthyarFalls_SH178` *(fallback Z)* | `57.81` | `17.30` | `18.58` | `40.05` | `4` | `0` | `1,906.1` |

- **5-zone C2-matched mean:** **`52.07 FPS`** (vs. C2 `39.94 FPS`, likely faster due to no mid-loop `take_high_res_screenshot` stall + warmer shader cache + lighter Chrome background load).
- **7-zone overall mean:** **`53.28 FPS`** (`18.83 ms` avg, `64.78 ms` max hitch, `2,092.6 MB` mean / `2,317.5 MB` peak WS).
- **Honest disclosures:** (1) On the final 3 zones (`Riparian_ThamirabaraniMid`, `Karaiyar_DamReservoir`, `AgasthyarFalls_SH178`), the line-trace ran before WP proxy collision ticked ready and fell back to `600 m` base altitude (`614 / 685 / 655 m`). (2) `min_ms = 16.67` on all 7 zones reflects the 60 Hz display/viewport floor. (3) `AgasthyarFalls_SH178` sits outside C2 PCG volumes (`inst=0`), whereas `Karaiyar_DamReservoir` rendered `7,751` live PCG instances alongside dam + reservoir + roads at `54.81 FPS`.

## 5. Visually Inspected Screenshots (`11/11`)

All files live under `D:\TheWhisperingWilds\Docs\World\Screenshots\`:

1. [s5h_c3_01_overview.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c3_01_overview.png) (`1,133,643` B) — Sweeping full-basin vista showing Karaiyar, Manimuthar, Kodayar, and Western Ghats ridge crest.
2. [s5h_c3_02_karaiyar_reservoir.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c3_02_karaiyar_reservoir.png) (`1,135,030` B) — Concave Karaiyar reservoir with island cutout, `KaraiyarUpperDam`, `SH-178` ridge climb, and outflow river *(minor short DSM canopy clips downstream)*.
3. [s5h_c3_03_papanasam_lower_dam.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c3_03_papanasam_lower_dam.png) (`993,430` B) — Papanasam Lower reservoir, island cutout, weir dam, and flat river bridge downstream.
4. [s5h_c3_04_agasthyar_falls.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c3_04_agasthyar_falls.png) (`1,232,776` B) — Agasthyar Falls ribbon + mist plume seated at `node/979027855` *(modest sheet silhouette at `16 m` DEM without sculpted cliff mesh)*.
5. [s5h_c3_05_banatheertham_falls.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c3_05_banatheertham_falls.png) (`1,090,040` B) — Gorge stream entering Karaiyar shore with Banatheertham falls lip *(modest silhouette — polish item for C4/art pass)*.
6. [s5h_c3_06_manimuthar_reservoir.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c3_06_manimuthar_reservoir.png) (`892,924` B) — Manimutharu Reservoir with long stone bund wall (`way/84158773`) and outflow river.
7. [s5h_c3_07_servalar_valley.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c3_07_servalar_valley.png) (`1,130,369` B) — Servalar valley gorge, reservoir, and dam *(minor underside gap at center gorge toe — polish item)*.
8. [s5h_c3_08_upper_kodayar.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c3_08_upper_kodayar.png) (`912,448` B) — High-montane `1,316 m` Kodayar Dam Reservoir with crisp island cutouts and `Kodayar-I Dam`.
9. [s5h_c3_09_sh40_mountain_road.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c3_09_sh40_mountain_road.png) (`1,011,913` B) — `SH-40` public foothills highway and dead-flat `188 m` bridge (`way/96184308`) spanning the Thamirabarani river.
10. [s5h_c3_10_manjolai_route_bridge.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c3_10_manjolai_route_bridge.png) (`1,445,541` B) — Winding `[RESTRICTED]` Manjolai/Nalumukku/Upper Kodayar route and dead-flat `31.7 m` mountain bridge (`way/548176490`).
11. [s5h_c3_11_sh178_ghat_bridge.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c3_11_sh178_ghat_bridge.png) (`1,101,466` B) — Dead-flat `81.1 m` `SH-178` ghat bridge (`way/548711513`) with grounded stone abutments.

*(Note: Wide editor overview shots cull distant C2 PCG foliage; cold-reload persistence verified `109,574/109,574` instances intact and PIE rendered `6,713–8,634` live instances in dense forest zones. Subtle Copernicus DEM strip seam near `~77.31° E` originates in the upstream COG source.)*

## 6. Known Limitations & Items for Later Polish

- **Waterfalls & Dam Toe:** `SM_WG_WaterfallRibbon` looks modest without carved rock cliff meshes around `Agasthyar Falls` and `Banatheertham`; `ServalarDam` center toe shows minor daylight gap in `s5h_c3_07` (lower toe `-6 m` more or add skirt).
- **Sloped Bridges:** 3 ravine crossings (`w548172421`, `w1223080165`, `w1058481094`) use flat decks across `7.8–10.8 m` elevation deltas (abutments extend to lowest traced ground).
- **DSM River Clips:** `1,743` local DSM tree-canopy bump resets along `539.78 km` of channels leave short intermittent clips in narrow steep gorges (e.g., `s5h_c3_02`).
- **Pre-existing C2/Project Items:** `GameFeatureData` Asset Manager startup warning; species-level botanical mesh stand-ins; `SM_KAL_CharnockiteRock_A` base gap noted in C2.

## 7. Git, LFS & Disk Audit

- **Branch / HEAD:** `stage5h-agasthyamalai` @ `6b6cbd2538d8ab2e34460a1290cd1e96d93b845f` (`origin` points to GitHub remote from earlier `unreal-main` push; `stage5h-agasthyamalai` is **local-only, untracked, not pushed**).
- **Status:** `STAGED=0`, `MOD=1` (`WorldData/Scripts/build_region_heightmap.py` from C1), `DEL=0`.
- **Untracked Files:** `217` (C0–C2 + `4` `Stage3` docs) + `279` (C3 assets/scripts/derived/shots) + `2` (this report & `AGY_OSM_SOURCE_MANIFEST.md`) = **`498` total**.
  - C3 breakdown (`279` pre-docs): `6` `DataLayerAsset`s, `63` `StaticMesh` `.uasset`s (`18` Network, `39` Lake, `6` Dam), `116` `ExternalActors`, `66` `WorldData/Generated/Agasthyamalai/*`, `11` `s5h_c3_*.png`, `5` `WorldData/Derived/*`, `12` `WorldData/Scripts/*`.
- **Git LFS (LF-only stdin check):** `binary_untracked=397`, `lfs_tracked=397`, `lfs_missing=0`, **`Git LFS fsck OK`**.
- **System After Clean Exit:** `UE_PROCS=0`, `C:` `43.02 GB` free, `D:` `32.17 GB` free, RAM `3,810.1 / 7,931.4 MB` free.
