# Stage 5H Checkpoint 2 — Verification Report (`Environment, Biomes & Vegetation`)

**Date:** `2026-12-28`
**Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, Blueprint-first, `D3D11 SM5`, `Nanite=False`)
**Branch:** `stage5h-agasthyamalai` *(local-only; NOT pushed)*
**Base `HEAD`:** `6b6cbd2538d8ab2e34460a1290cd1e96d93b845f` *(uncommitted — stopped for C2 review before C3)*
**Map:** `/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai` (`32.256 km × 32.256 km`, `2017×2017`, `16 m/quad`, `50.46–1,818.68 m`)
**Overall Verdict:** **`PASS` (All C2 criteria met; `39.94 FPS` mean at `1280×720` on Intel UHD; species-level mesh gap & minor visual polish notes disclosed honestly below)**

---

## 1. Verification Summary Matrix

| # | Check | Status | Key Measured Evidence |
| --- | --- | :---: | --- |
| 1 | C2.1 Preflight (Git, RAM, Disk, C1 assets, `Nanite=False` meshes) | **PASS** | `stage5h-agasthyamalai` @ `6b6cbd25`; `D:` `32.34 GB` free; `C:` `43.80 GB` free; RAM `3,459.8 MB` free; `23/23` candidate meshes verified `Nanite=False` with `2–3` LODs |
| 2 | Shared parent material preservation (`M_WG_Landscape`) | **PASS** | `git diff --name-only Content/TheWhisperingWilds/World/EnvironmentArt/` empty (`0` edits); parent unchanged |
| 3 | `MI_TN_Agasthyamalai_Landscape` tuning & proxy consistency | **PASS** | `ForestElevCm: 115000.0 → 18000.0`, `WaterLevelCm: 8500.0 → 5500.0`; `64/64` proxies use `MI_TN_Agasthyamalai_Landscape` (`proxy_mat_ok=True`) |
| 4 | Material bracket comparison screenshots (`115k` vs `35k/25k/18k/10k`) | **PASS** | All `5` comparison captures inspected directly (`s5h_c2_mat_*.png`); `18k / 5.5k` selected for green mid/lower slopes + laterite flanks + granite cliffs |
| 5 | `8` PCG biome graphs (`12/12` connected nodes/edges, unique seeds) | **PASS** | All `8/8` `PCG_AGY_*` graphs verified `12` nodes / `12` edges, `noise=[0.52, 1.0]`, distinct seeds `801..871` |
| 6 | Incremental single-pocket test before full generation | **PASS** | `PCG_AGY_EvergreenLow_Banatheertham` tested alone first → **`7,415` instances** across `6` ISMs (`2,302` canopy emergents, `1,522` deciduous, `1,459` palm undergrowth, `1,334` ferns, `451` roots, `347` logs) |
| 7 | `16` focused PCG volumes, zero empty, zero overlap | **PASS** | `volume_count=16`, `empty_volumes=[]`, `overlaps=[]`, `actor_bound_overlaps=[]` (`is_spatially_loaded=True` on all `16/16`), **`109,574` total persisted instances** |
| 8 | Biome coverage & ecological accuracy (`Champion & Seth`) | **PASS** | `8` KMTR forest types across `55–1,820 m`, avoiding flat reservoir water (`flat=0.0–0.1%`). Species-level mesh stand-in gaps explicitly disclosed (§2) |
| 9 | HLOD, World Partition streaming & `MAP CHECK` | **PASS** | `155 == 155` ExternalActors (`138` C1 + `16` PCGVolumes + `1` `PCGWorldActor`), `64` proxies, `64` HLODs, `11` Runtime Data Layers; **`MAP CHECK: 0 Error(s), 0 Warning(s)`** (`30.645 ms`) |
| 10 | Cold-reload persistence test (`verify_agasthyamalai_c2_persistence.py`) | **PASS** | Clean save (`17` dirty → `0`), shutdown (`PID 9568`, exit `0`), cold launch (`PID 11152`, exit `0`): `status='PASSED'`, **`109,574` persisted instances**, `dirty_maps_after=0`, `dirty_content_after=0` |
| 11 | `1280×720` `D3D11 SM5` performance benchmark (`>= 32 FPS` target) | **PASS** | **`39.94 FPS` mean** (`25.65 ms` avg, `88.85 ms` worst hitch, **`32.67–48.97 FPS` across all `5` zones**; note `11` Chrome tabs `540.7 MB` present!) |
| 12 | Visual inspection (`8/8` required primary C2 screenshots) | **PASS** | `s5h_c2_01`–`08` verified directly (minor rock-seating note on `05`, back-face clip on optional extra `09` disclosed in §6) |
| 13 | Stage 5G Shevaroy Hills regression (read-only) | **PASS** | `L_TN_ShevaroyHills`: `274` descriptors, `64` proxies, `64` HLODs, `16/16` PCG (`0` empty), **`116,678` instances**, `MAP CHECK: 0/0`, `0` dirty |
| 14 | Agasthyamalai kept unavailable in region selector | **PASS** | `agy_gi_ui_hit=False`; `EditorStartupMap` & `GameDefaultMap` unchanged (`L_WhisperingWilds`) |
| 15 | Git diff, LFS coverage & `git lfs fsck` | **PASS** | `git diff --check` exit `0`; `200/200` untracked binaries LFS-tracked (`NON_LFS=0`); `git lfs fsck --pointers` = **`Git LFS fsck OK`** (`exit 0`); no commit/push; `4` `Stage3` docs untouched |
| 16 | Dedicated zero-Chrome RAM rerun benchmark | **NOT TESTED** | Initial benchmark already cleared `32 FPS` by `+7.94 FPS` even with Chrome (`540.7 MB`) open; optional zero-Chrome rerun scheduled for C6 |

---

## 2. Ecological Biome Design (`Champion & Seth 1968` / `NTCA` / `KMTR` Basis)

Agasthyamalai / KMTR spans `~40–1,868 m` (`50.46–1,818.68 m` in our `N08_00_E077_00` crop), creating strong rainfall-aspect and altitudinal vegetation gradients. All `8` biome graphs map directly to documented Southern Western Ghats / KMTR ecological groups:

| PCG Graph (`Seed`) | Elev Band (m) | Max Slope | `ppsm` | Ecological Basis (`[REAL]`) | Stand-in Meshes Reused (`Nanite=False`) |
| --- | :---: | :---: | :---: | --- | --- |
| `PCG_AGY_Evergreen_Lowland` (`801`) | `180–720` | `32°` | `0.0028` | Lowland tropical wet evergreen (`Banatheertham` / `Servalar` wet valleys) | `RainforestGiant`, `DeciduousTree`, `PalmUndergrowth`, `Fern`, `ExposedRoots`, `FallenLog` |
| `PCG_AGY_Evergreen_MidElevation` (`811`) | `650–1,350` | `34°` | `0.0030` | Mid-elevation *Cullenia exarillata* / *Hopea* / *Calophyllum* rainforest | `RainforestGiant`, `SholaTree_A`, `MossCliff`, `Fern`, `FallenLog` |
| `PCG_AGY_SemiEvergreen` (`821`) | `220–950` | `30°` | `0.0028` | *Tirunelveli Semi-Evergreen* transition (Champion & Seth regional sub-type) | `DeciduousTree`, `RainforestGiant`, `TeakTree`, `BambooClump`, `Fern` |
| `PCG_AGY_MoistDeciduous` (`831`) | `100–700` | `28°` | `0.0026` | Southern moist mixed deciduous (eastern foothills & `Sengaltheri` margins) | `KAL_DeciduousTree`, `TeakTree`, `DryDeciduous`, `ScrubBush`, `DeadwoodSnag` |
| `PCG_AGY_SholaForest` (`841`) | `1,250–1,800` | `36°` | `0.0034` | Southern montane wet temperate shola folds (stunted moss-draped canopy) | `SholaTree_A`, `SholaTree_B`, `KAL_SholaTree`, `Fern`, `ExposedRoots`, `FallenLog` |
| `PCG_AGY_MontaneGrassland` (`851`) | `1,220–1,820` | `38°` | `0.0040` | Southern montane wet grassland mosaic bordering shola folds | `GrassClump`, `ScrubBush`, `KAL_SholaTree` *(sparse)*, `CharnockiteRock` |
| `PCG_AGY_BambooCane` (`861`) | `250–1,050` | `32°` | `0.0032` | *Ochlandra travancorica* reed bamboo brakes in moist ravines | `BambooClump`, `BambooCluster`, `PalmUndergrowth`, `Fern`, `RiverBoulder` |
| `PCG_AGY_RiparianForest` (`871`) | `55–480` | `24°` | `0.0036` | Riparian fringing forest along Thamirabarani / Manimuthar channels | `RiverReed`, `BambooCluster`, `DeciduousTree`, `Fern`, `RiverBoulder` |

> **Honest Botanical Mesh Gap Disclosure:** The project does not yet contain bespoke 3D models for *Cullenia exarillata*, *Hopea parviflora*, *Hopea utilis*, *Calophyllum elatum*, *Ochlandra travancorica*, *Calamus* cane, or *Myristica fatua* var. *magnifica* stilt-rooted swamp trees. Rather than creating fake production assets in C2, the `8` graphs reuse `21` existing `Nanite=False` project meshes as ecologically plausible structural stand-ins (tagged accordingly). Dedicated *Myristica* swamp hero assets can be scoped in a future art pass.

> **Protected Area Note:** All `16` volumes represent natural ecosystem cover across real KMTR topography (including restricted core/buffer zones and the post-2024–2026 Manjolai restoration corridor). No commercial tea estates, buildings, or public access routes were added.

---

## 3. Landscape Material Tuning (`MI_TN_Agasthyamalai_Landscape`)

- **Shared Parent (Read-Only):** `/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_Landscape` (used textures: `T_WG_MeadowTurf_{Albedo,Normal}`, `T_WG_GraniteCliff_{Albedo,Normal}`, `T_WG_SoilTrail_Albedo`).
- **Bracket Tested (`s5h_c2_mat_*.png`, same camera framing across `50–1,818 m`):**
  - `Before` (`ForestElevCm=115000.0, WaterLevelCm=8500.0`): Green restricted to `>= 1,150 m` peaks; mid/lower slopes overly brown.
  - `35k / 6.5k`: Green reaches mid ridges; foreground lower hills still mostly brown.
  - `25k / 6.0k`: Balanced mid hills; isolated foreground ridge half-green.
  - **`18k / 5.5k` *(SELECTED & SAVED)*:** Lush green across lower-mid and upper KMTR slopes, laterite soil preserved on lower flanks, grey granite cliffs crisp on steep faces, flat `< 100 m` NE outer plain stays natural warm soil (no artificial uniform green carpet!).
  - `10k / 2.0k`: Slightly too uniformly green on the foreground isolated hill (`WaterLevelCm=20 m` below terrain min `50.46 m`).
- **Note on Initial Bracket Test vs Final Save:** `18,000` (`180 m`) sits just below the initial `20,000–35,000` experimental bracket; `18k / 5.5k` was chosen directly from visual comparison (`s5h_c2_mat_test_18k.png` + `s5h_c2_08_material_blending.png`).

---

## 4. PCG Graph & Volume Audit (`12/12` Nodes/Edges, `16/16` Non-Empty, `0` Overlaps)

Every graph follows the verified Stage 5G 12-node / 12-edge pipeline (`GetLandscape -> SurfaceSampler -> ForestMaxZ -> ForestMinZ -> ClearZoneDiff [PCGClearZone] -> NormalToDensity [Z] -> DensityFilter -> DensityNoise [0.52, 1.0] -> TransformPoints -> StaticMeshSpawner`). All `16` volumes are `is_spatially_loaded=True`, assigned to `DL_Vegetation` + their regional `DL_AGY_*` layer, and checked against flat reservoir pixels (`0.0–0.1%` flat slope).

| Volume Label | Graph | Center `(X, Y, Z cm)` | Size `(X, Y, Z m)` | Region DataLayer | Persisted Instances | ISMs |
| --- | --- | --- | --- | --- | ---: | ---: |
| `PCG_AGY_Bamboo_ManjolaiFoothill` | `PCG_AGY_BambooCane` | `(960k, 460k, 94.1k)` | `1.55 × 1.55 × 0.95 km` | `DL_AGY_ManimutharManjolai` | `5,592` | `5` |
| `PCG_AGY_Bamboo_PothigaiRavine` | `PCG_AGY_BambooCane` | `(-220k, 360k, 62.7k)` | `1.55 × 1.55 × 0.95 km` | `DL_AGY_PapanasamMundanthurai` | `6,713` | `5` |
| `PCG_AGY_EvergreenLow_Banatheertham` | `PCG_AGY_Evergreen_Lowland` | `(-420k, 80k, 59.7k)` | `1.70 × 1.70 × 0.90 km` | `DL_AGY_PapanasamMundanthurai` | `7,415` | `6` |
| `PCG_AGY_EvergreenLow_ServalarWest` | `PCG_AGY_Evergreen_Lowland` | `(-680k, -480k, 41.7k)` | `1.70 × 1.70 × 0.95 km` | `DL_AGY_PapanasamMundanthurai` | `6,336` | `6` |
| `PCG_AGY_EvergreenMid_KalakkadW` | `PCG_AGY_Evergreen_MidElevation` | `(1060k, 960k, ~115k)` | `1.75 × 1.75 × 1.05 km` | `DL_AGY_KalakkadSengaltheri` | `7,221` | `5` |
| `PCG_AGY_EvergreenMid_KaraiyarS` | `PCG_AGY_Evergreen_MidElevation` | `(-520k, 340k, 129.9k)` | `1.75 × 1.75 × 1.10 km` | `DL_AGY_AgasthyakoodamCrest` | `6,225` | `5` |
| `PCG_AGY_Grass_AgasthyaCrest` | `PCG_AGY_MontaneGrassland` | `(-920k, 160k, ~176k)` | `1.55 × 1.55 × 1.15 km` | `DL_AGY_AgasthyakoodamCrest` | `6,212` | `4` |
| `PCG_AGY_Grass_KakkachiRidge` | `PCG_AGY_MontaneGrassland` | `(440k, 940k, 125.7k)` | `1.55 × 1.55 × 0.85 km` | `DL_AGY_ManimutharManjolai` | `9,399` | `4` |
| `PCG_AGY_MoistDec_PapanasamW` | `PCG_AGY_MoistDeciduous` | `(180k, -980k, 32.4k)` | `1.70 × 1.70 × 0.85 km` | `DL_AGY_PapanasamMundanthurai` | `5,801` | `5` |
| `PCG_AGY_MoistDec_SengaltheriE` | `PCG_AGY_MoistDeciduous` | `(1280k, 860k, 62.4k)` | `1.70 × 1.70 × 0.85 km` | `DL_AGY_KalakkadSengaltheri` | `6,225` | `5` |
| `PCG_AGY_Riparian_ManimutharRiver` | `PCG_AGY_RiparianForest` | `(620k, -480k, 38.1k)` | `1.50 × 1.50 × 0.75 km` | `DL_AGY_ManimutharManjolai` | `4,827` | `5` |
| `PCG_AGY_Riparian_ThamirabaraniMid` | `PCG_AGY_RiparianForest` | `(140k, -760k, 22.4k)` | `1.50 × 1.50 × 0.75 km` | `DL_AGY_PapanasamMundanthurai` | `7,681` | `5` |
| `PCG_AGY_SemiEvg_ManimutharGhat` | `PCG_AGY_SemiEvergreen` | `(520k, 160k, 39.6k)` | `1.70 × 1.70 × 0.95 km` | `DL_AGY_ManimutharManjolai` | `5,702` | `5` |
| `PCG_AGY_SemiEvg_MundanthuraiS` | `PCG_AGY_SemiEvergreen` | `(-80k, -280k, 22.8k)` | `1.70 × 1.70 × 0.85 km` | `DL_AGY_PapanasamMundanthurai` | `7,751` | `5` |
| `PCG_AGY_Shola_AgasthyaSlope` | `PCG_AGY_SholaForest` | `(-560k, 660k, ~150k)` | `1.60 × 1.60 × 0.95 km` | `DL_AGY_AgasthyakoodamCrest` | `7,840` | `6` |
| `PCG_AGY_Shola_KodayarNorth` | `PCG_AGY_SholaForest` | `(160k, 760k, 128.3k)` | `1.60 × 1.60 × 0.90 km` | `DL_AGY_ManimutharManjolai` | `8,634` | `6` |
| **TOTAL (`16` volumes, `0` empty, `0` overlaps)** | — | — | — | — | **`109,574`** | **`83`** |

### Per-Mesh Persisted Instance Totals (`21` Unique `Nanite=False` Meshes)
`SM_WG_Fern_A`: `16,415` · `SM_ANM_RainforestGiant_A`: `12,123` · `SM_WG_GrassClump_A`: `10,372` · `SM_ANM_DeciduousTree_A`: `8,475` · `SM_WG_SholaTree_A`: `7,632` · `SM_ANM_BambooClump_A`: `5,594` · `SM_JVD_BambooCluster_A`: `5,592` · `SM_KAL_TeakTree_A`: `5,123` · `SM_ANM_PalmUndergrowth_A`: `4,963` · `SM_JVD_ScrubBush_A`: `4,718` · `SM_ANM_RiverReed_A`: `4,380` · `SM_KAL_DeciduousTree_A`: `4,211` · `SM_KAL_SholaTree_A`: `3,909` · `SM_WG_SholaTree_B`: `3,217` · `SM_ANM_RiverBoulder_A`: `2,900` · `SM_JVD_FallenLog_A`: `2,239` · `SM_KHL_DryDeciduous_A`: `2,119` · `SM_JVD_ExposedRoots_A`: `1,988` · `SM_KAL_CharnockiteRock_A`: `1,946` · `SM_ANM_MossCliff_A`: `1,177` · `SM_WG_DeadwoodSnag_A`: `481`.

---

## 5. Performance, Memory & Storage Measurements (`stage5h_c2_performance_benchmark.json`)

- **Hardware / Settings:** `Acer One Z14-55N` (`Intel Core i3-N305`, `Intel UHD Graphics`, `7.75 GiB RAM`), `1280×720`, `D3D11 SM5`, `Nanite=False`, `Slate.bAllowThrottling=0`, `t.MaxFPS=0`, `r.ScreenPercentage=100`, `wp.grid0.range=128000`, `40 frames/zone` (unpinned cold-loaded PIE).
- **Background State:** `sys_free_mb=715.4` (pre-PIE after `L_TN_Agasthyamalai` editor load; `3,415.9 MB` free pre-launch), `chrome`: `11` processes (`540.7 MB`).

| Zone | FPS | Avg (ms) | p95 (ms) | Max Hitch (ms) | Streamed Inst. | ISMs (Shadow) | Proxies | UE WS (MB) |
| --- | ---: | ---: | ---: | ---: | ---: | :---: | :---: | ---: |
| `EvergreenLow_Banatheertham` | **`44.58`** | `22.43` | `31.99` | `88.85` | `7,415` | `6 (2)` | `4` | `2,516.6` |
| `EvergreenMid_KalakkadW` | **`33.72`** | `29.65` | `33.70` | `83.04` | `7,221` | `5 (2)` | `1` | `2,605.2` |
| `Shola_KodayarNorth` | **`48.97`** | `20.42` | `23.37` | `65.03` | `8,634` | `6 (3)` | `2` | `2,160.9` |
| `Bamboo_PothigaiRavine` | **`39.75`** | `25.15` | `40.94` | `83.95` | `6,713` | `5 (2)` | `2` | `2,173.6` |
| `Riparian_ThamirabaraniMid` | **`32.67`** | `30.61` | `42.12` | `68.59` | `7,681` | `5 (2)` | `2` | `1,694.1` |
| **Mean / Peak** | **`39.94`** | **`25.65`** | — | **`88.85`** | — | — | — | **`2,230.1 / 2,605.2`** |

- **Comparison vs Prior Regions:** Stage 5H C2 (`39.94 FPS`) > Stage 5F C3B Opt1 (`37.41 FPS`) > Stage 5E Kalrayan (`36.78 FPS`) > target (`>= 32.0 FPS`). Working set RAM peaked higher (`2,605.2 MB`) before settling to `1,694.1 MB` due to simultaneous reuse of `ANM` + `WG` + `JVD` + `KAL` + `KHL` mesh textures across a `32.256 km` map + Chrome background load.
- **Storage Impact (Measured):**
  - `ExternalActors`: `138` (`41.95 MB`) → **`155`** (`76.88 MB`, **`+34.93 MB`** for `16` PCGVolumes + `1` `PCGWorldActor`).
  - `D:` free space: `32.34 GB` → **`32.27 GB`** (`~70 MB` net C2 impact); `C:` free `43.32 GB`; post-exit free RAM **`3,709.5 MB`**.

---

## 6. Visually Inspected Screenshots (`Docs/World/Screenshots/s5h_c2_*.png`)

| Screenshot | Size (B) | Visual Inspection Result |
| --- | ---: | --- |
| `s5h_c2_01_overview.png` | `895,384` | Full `32.256 km` overview with tuned `18k / 5.5k` material — lush green KMTR hills, granite cliffs, natural warm `< 100 m` plain |
| `s5h_c2_02_evergreen_lowland.png` | `~1 MB` | Diverse `RainforestGiant`, `DeciduousTree`, `PalmUndergrowth`, and `Fern` canopy across emerald slopes |
| `s5h_c2_03_evergreen_mid.png` | `1,658,148` | Recaptured directly inside Kalakkad mid-elevation grove — towering lush canopy climbing steep green hills toward granite crests |
| `s5h_c2_04_shola.png` | `~1 MB` | Natural rolling Kodayar shola forest pockets with varied tree heights and fern ground cover |
| `s5h_c2_05_montane_grassland.png` | `~0.9 MB` | Sparse open Kakkachi ridge grassland with distant shola trees & boulders *(minor note: `SM_KAL_CharnockiteRock_A` single-sided base slightly exposed on steep slopes; queue deeper Z-sink `-30 cm` in polish)* |
| `s5h_c2_06_bamboo_cane.png` | `~1 MB` | Natural *Ochlandra* bamboo/cane clumps & palm undergrowth scattered across moist ravine slopes |
| `s5h_c2_07_riparian.png` | `1,264,106` | Recaptured directly inside Thamirabarani riparian grove — `DeciduousTree`, `BambooCluster`, `RiverReed`, `Fern`, `RiverBoulder` lining the warm valley floor ahead of C3 rivers |
| `s5h_c2_08_material_blending.png` | `982,053` | Seamless multi-proxy blend across lush slopes, exposed cliffs, and lower laterite loam (dramatic improvement vs `s5h_c1_08`) |
| `s5h_c2_09_moist_deciduous.png` *(extra)* | `804,436` | *Disclosed camera clip:* editor camera placed slightly beneath terrain ridge looking through single back-face; canopy visible above. Optional extra shot — primary `8` (`01`–`08`) all clean |
| `s5h_c2_mat_{before_115k,test_35k,test_25k,test_18k,test_10k}.png` | `891–903 KB` | Complete `5`-step material tuning bracket series |

---

## 7. Known Issues & Next-Step Notes

1. **Botanical mesh stand-in gap** (documented in §2) and minor rock base sink on `SM_KAL_CharnockiteRock_A` in `MontaneGrassland` (`offset_min = -10 cm`).
2. **Optional `s5h_c2_09_moist_deciduous.png`** camera clipped beneath terrain (primary `8` screenshots `01`–`08` are clean).
3. **Peak working-set RAM (`2,605.2 MB`)** — rerun clean-RAM zero-Chrome benchmark in C6 to confirm baseline after C3/C4/C5 assets.
4. **Bugs caught & fixed during C2:**
   - Positional-arg binding bug in `build_agasthyamalai_pcg.py` (initially passed seeds `801..871` into `noise_min`) — caught via `res.json`, fixed in-place across all `8` graphs (`noise=[0.52, 1.0]`, seeds `801..871`).
   - Transient `get_actor_bounds(False)` overlap false-positive immediately after `load_actors()` — updated `verify_agasthyamalai_c2_persistence.py` to check exact geometric `PCGVolume` brush bounds (`loc` + `scale * 100`) alongside `get_actor_bounds` (both returned `[]` on rerun).
   - `exFAT` 2-second `mtime` collision on back-to-back WWRPC calls — eliminated with prime-length `# salt` comments.
5. **Pre-existing `GameFeatureData` startup error** (project-wide, unchanged) & unresolved OSM dam/waterfall coords remain queued for C3.

---

## 8. Exact File Manifest (`stage5h-agasthyamalai`, Uncommitted)

- **Modified tracked (`1`, from C1):** `WorldData/Scripts/build_region_heightmap.py` (`+13 / -0`)
- **Modified C1 asset (untracked, updated in-place):** `Content/TheWhisperingWilds/World/Agasthyamalai/Materials/MI_TN_Agasthyamalai_Landscape.uasset` (`ForestElevCm=18000.0`, `WaterLevelCm=5500.0`)
- **Deleted (`0`):** None
- **New C2 Files (`44`, total untracked `217` incl. C0/C1/`Stage3`):**
  - `Content/TheWhisperingWilds/World/Agasthyamalai/PCG/PCG_AGY_*.uasset` (`8` graphs)
  - `Content/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_Agasthyamalai/**/*.uasset` (`17` new; `155` total)
  - `Docs/World/Screenshots/s5h_c2_*.png` (`14` images)
  - `WorldData/Scripts/{build_agasthyamalai_pcg.py,verify_agasthyamalai_c2_persistence.py,bench_agasthyamalai_c2.ps1}` (`3`)
  - `WorldData/Derived/stage5h_c2_performance_benchmark.json` (`1`)
  - `Docs/World/Stage5H/STAGE5H_CHECKPOINT2_VERIFICATION.md` (`1`)
- **LFS Check:** `200/200` untracked binaries LFS-tracked (`NON_LFS=0`); `git lfs fsck --pointers` = `Git LFS fsck OK`.
- **Preserved Untouched:** `M_WG_Landscape.uasset`, all Stage 5A/5G maps, `2` C0 docs, `STAGE5H_CHECKPOINT1_VERIFICATION.md`, `4` `Docs/Development/Stage3/*.md`, `0` commits, `0` pushes (`unreal-main` untouched at `6b6cbd25`).
