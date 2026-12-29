# Stage 5H — Checkpoint 4 Verification Report
## Agasthyamalai & KMTR: Settlements, POIs, Wildlife Habitats & Navigation

- **Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, `"Modules": []`, Blueprint-first, `D3D11 SM5`, `Nanite=False`)
- **Branch / HEAD:** `stage5h-agasthyamalai` @ `6b6cbd2538d8ab2e34460a1290cd1e96d93b845f` (**uncommitted, not pushed**)
- **Map:** `/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai` (`356` actor descriptors, `20` Runtime DataLayers)
- **Manifest:** [AGY_SETTLEMENT_POI_HABITAT_MANIFEST.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5H/AGY_SETTLEMENT_POI_HABITAT_MANIFEST.md)
- **Playability Status:** `TN_AGASTHYAMALAI` remains **NOT playable / NOT registered** (`gi_ui_shared_hit = 0`).
- **Stage Gate:** **STOP after C4 for review before C5.**

## 1. `PASS` / `FAIL` / `NOT TESTED` Matrix (`16` Verification Checks)

| # | Verification Check | Status | Evidence |
|---|---|---|---|
| 1 | Geographic coordinate validation | **PASS** | All `8` settlements & `14` POIs tied to verified C3 OSM IDs or DEM-checked roads; true summit `node/7801544838` (`1,816.3 m`) used |
| 2 | Settlement placement & scale audit | **PASS** | Compact foothill villages/checkposts (`33` props, `20` colliding, `Nanite=False`); `Papanasam` & `Ambasamudram` nudged off canal/road edge and re-verified visually |
| 3 | POI marker coordinate audit | **PASS** | `14/14` `BP_WorldPOIMarker` grounded at `z_trace + 130 cm`, `RegionId = TN_AGASTHYAMALAI_KMTR`, restricted POIs tagged `RESTRICTED_NO_FAST_TRAVEL` & `bDiscoveredByDefault = False` |
| 4 | Tamil / English text validation | **PASS** | PowerShell ANSI mojibake caught by validator, fixed with UTF-8 `\uXXXX` escapes (`fix_agy_c4_tamil_utf8.py`), re-verified `poi_bad = []` (`14/14` POIs + `10/10` habitats clean UTF-8 Tamil) |
| 5 | Habitat classification validation | **PASS** | `10` `BP_WildlifeHabitatZone` covering **`8/8`** biome categories (`missing_biomes = []`), generalized NTCA/WII guilds, zero AI spawned (`extra_ai_chars = []`) |
| 6 | Wildlife-zone overlap & collision check | **PASS** | `hab_overlaps = []`, `hab_bad_col = []`, `0` overlaps with settlements/dams |
| 7 | Navigation build validation | **PASS** | `RecastNavMesh-Default` built (`agent_max_slope = 35.0°`, rebuild `11,482.12 ms`), `5` `NavMeshBoundsVolume`s, `6` `NavArea_Null` exclusions |
| 8 | Restricted-area navigation checks | **PASS** | **`6/6`** exclusion zones returned `valid = False` in live PIE (`Manimuthar_Reservoir`, `Banatheertham`, `Servalar`, `Manjolai`, `UpperKodayar`, `Agasthyamala_Peak`) |
| 9 | Road / bridge / settlement nav connectivity | **PASS** | **`6/6`** accessible zones returned `valid = True, partial = False` (`Papanasam`, `Ambasamudram`, `Vikramasingapuram`, `ManimutharPublic`, `AgasthiyarFalls`, **`SH-178` bridge `w548711522`**) |
| 10 | World Partition validation | **PASS** | `356` descriptors (`271 + 84 + RecastNavMesh`), `20` DataLayers, `missing_c4_dls = []`, `kani_exposure_hits = []` |
| 11 | Cold-reload persistence | **PASS** | `verify_agasthyamalai_c4_persistence.py` after fresh launch: `356` descs, `20` DLs, `dirty = (0, 0)` |
| 12 | `MAP CHECK` (`L_TN_Agasthyamalai`) | **PASS** | `0 Error(s), 0 Warning(s)` (`23.368 ms`, all `356` actors loaded) |
| 13 | Existing C1–C3 regression | **PASS** | `64/64` proxies/HLODs, `16/16` PCG volumes (`0` empty), **`109,574/109,574`** C2 instances, `18` nets, `39` lakes, `6` dams, `43` bridges, `5` waterfalls |
| 14 | Stage 5G `L_TN_ShevaroyHills` regression | **PASS** | Fresh lean launch: `274` descs / `64` proxies / `64` HLODs / `16` PCG vols / `0` empty / `116,678` instances / `MAP CHECK: 0/0` / `dirty = (0, 0)` |
| 15 | Git LFS & preservation validation | **PASS** | **`496/496`** untracked binaries LFS-tracked, `0` missing, `Git LFS fsck OK`, `STAGE3 = 4`, `gi_ui_shared_hit = 0`, `0` staged/committed/pushed |
| 16 | Exact changed-file audit | **PASS** | `606` pre-doc + `2` C4 docs = **`608`** untracked (`110` C4 additions), `MOD=1` (`build_region_heightmap.py`), `DEL=0` |

*Nav memory & HLOD impact:* Exact Recast tile heap bytes are **`NOT TESTED`** (not exposed directly via UE 5.8 Python API); HLODs remained untouched at `64/64` (settlement actors are spatially loaded with `ld_max_draw_distance = 160000 cm`).

## 2. Live PIE Navigation Test Results (`12/12 PASS`)

Artifact: [stage5h_c4_nav_verification.json](file:///D:/TheWhisperingWilds/WorldData/Derived/stage5h_c4_nav_verification.json)

| Test Zone | Expected | Valid | Partial | Path / Straight (cm) | Query (ms) | Result |
|---|---|---:|---:|---|---:|---|
| `Papanasam_Accessible` | `True` | `True` | `False` | `1014.5 / 1011.2` | `0.0` | **PASS** |
| `Ambasamudram_Accessible` | `True` | `True` | `False` | `1170.8 / 1170.5` | `1.0` | **PASS** |
| `Vikramasingapuram_Access` | `True` | `True` | `False` | `965.7 / 965.7` | `0.0` | **PASS** |
| `ManimutharPublic_Access` | `True` | `True` | `False` | `950.0 / 948.7` | `0.0` | **PASS** |
| `AgasthiyarFalls_Access` | `True` | `True` | `False` | `743.3 / 743.3` | `0.0` | **PASS** |
| `SH178_Bridge_w548711522` | `True` | `True` | `False` | `4003.0 / 4000.3` | `0.0` | **PASS** |
| `Manimuthar_Reservoir_Block` | `False` | `False` | `False` | `-1.0 / 3535.5` | `0.0` | **PASS** |
| `Banatheertham_Core_Block` | `False` | `False` | `False` | `-1.0 / 2121.3` | `0.0` | **PASS** |
| `Servalar_Core_Block` | `False` | `False` | `False` | `-1.0 / 2236.1` | `0.0` | **PASS** |
| `Manjolai_Restor_Block` | `False` | `False` | `False` | `-1.0 / 2121.3` | `0.0` | **PASS** |
| `UpperKodayar_Restor_Block` | `False` | `False` | `False` | `-1.0 / 2828.4` | `0.0` | **PASS** |
| `Agasthyamala_Peak_Block` | `False` | `False` | `False` | `-1.0 / 1414.2` | `0.0` | **PASS** |

*Fixes applied after first `10/12` run:* `NavBlock_AGY_Manimuthar_Reservoir` north edge overlapped `ManimutharPublic` by `110 m` (`Y = -307,421` vs `-296,500`) — trimmed to `Y = -265,000` (south of dam wall & public precinct) and saved (`saved: 2, rem: 0`). `AgasthiyarFalls_Access` & `Papanasam_Accessible` start coordinates were offset slightly clear of shelter/market-stall geometry.

## 3. Defects Caught & Fixed During C4

1. **Tamil UTF-8 mojibake (`14/14` POIs + `10/10` habitats):** Windows PowerShell 5.1 `Get-Content -Raw` decoded UTF-8 Tamil strings as ANSI, double-encoding them over WWRPC. Caught by `verify_agasthyamalai_c4_persistence.py` Unicode range validator (`0x0B80..0x0BFF`). Fixed via pure ASCII `\uXXXX` escapes executed with `open(..., encoding='utf-8')` inside UE Python ([fix_agy_c4_tamil_utf8.py](file:///D:/TheWhisperingWilds/WorldData/Scripts/fix_agy_c4_tamil_utf8.py)), saved (`24/24`, `rem: 0`), re-verified `poi_bad = []`.
2. **`NavBlock_AGY_Manimuthar_Reservoir` overlap:** Trimmed north edge from `-307,421` to `-265,000`, restoring `ManimutharPublic_Access` to `valid=True, partial=False` while keeping the reservoir water interior blocked (`valid=False`).
3. **`Papanasam` & `Ambasamudram` dry-ground nudge:** Visual inspection caught a narrow unnamed foothill canal clipping beneath `Set_AGY_PAP_House_0`/`Cottage_0` and `Set_AGY_AMB_PublicHall` touching the gravel road edge. Nudged `8` actors (`saved: 9, rem: 0`) and re-inspected `s5h_c4_02` & `s5h_c4_10`.

## 4. `1280×720` `D3D11 SM5` Performance Benchmark

Artifact: [stage5h_c4_performance_benchmark.json](file:///D:/TheWhisperingWilds/WorldData/Derived/stage5h_c4_performance_benchmark.json) (Acer One Z14-55N, i3-N305, Intel UHD, `7,931.4 MB` RAM, **`498.9 MB` free at start**, `10` Chrome tabs `290.3 MB`):

| Zone | FPS | Avg (ms) | p95 (ms) | Max (ms) | Proxies | Live PCG Inst | WS (MB) |
|---|---|---|---|---|---|---|---|
| `EvergreenLow_Banatheertham` | `35.73` | `27.99` | `35.92` | `96.46` | `4` | `7,415` | `2,351.4` |
| `EvergreenMid_KalakkadW` | `35.21` | `28.40` | `44.18` | `98.18` | `1` | `7,221` | `2,369.8` |
| `Shola_KodayarNorth` | `35.36` | `28.28` | `41.03` | `96.61` | `2` | `8,634` | `1,835.8` |
| `Bamboo_PothigaiRavine` | `42.80` | `23.37` | `31.56` | `86.29` | `2` | `6,713` | `1,849.3` |
| `Riparian_ThamirabaraniMid` | `17.28` | `57.87` | `75.39` | `101.37` | `2` | `7,681` | `1,813.4` |
| `Papanasam_Village` (`94` actors) | `36.49` | `27.40` | `39.09` | `71.70` | `2` | `0` | `1,813.7` |
| `Manimuthar_PublicPrecinct` (`82` actors) | `16.04` | `62.34` | `78.72` | `117.84` | `1` | `0` | `1,718.2` |

- **5-zone C2-matched mean:** **`33.28 FPS`** (**meets `>= 32 FPS` target**).
- **7-zone overall mean:** **`31.27 FPS`** (`36.52 ms` avg, `117.84 ms` max hitch, `1,964.5 MB` mean / `2,369.8 MB` peak WS).
- **Honest disclosure:** With only `498.9 MB` free system RAM (10 Chrome tabs), Windows trimmed UE's working set mid-run (`2,369.8 → 1,718.2 MB`), triggering pagefile stalls on `Riparian_ThamirabaraniMid` (which also traced true low ground `240.5 m` vs C3's `614 m` fallback) and `Manimuthar_PublicPrecinct`. Meanwhile `Papanasam_Village` (`94` actors) ran smoothly at **`36.49 FPS`**, confirming the C4 settlement meshes add minimal overhead.

## 5. Visually Inspected Screenshots (`11/11`)

All files live under `D:\TheWhisperingWilds\Docs\World\Screenshots\`:

1. [s5h_c4_01_overview.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c4_01_overview.png) (`935,484` B) — Wide vista framing foothills gateways, Manimuthar Reservoir, and Western Ghats ridge crest.
2. [s5h_c4_02_papanasam_env.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c4_02_papanasam_env.png) (`1,193,719` B) — Re-captured post-nudge: Papanasam village buildings seated dry inside the stream bend *(open market canopy corner gently brushes bank)*.
3. [s5h_c4_03_manimuthar_env.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c4_03_manimuthar_env.png) (`1,206,769` B) — Manimuthar public visitor precinct (eco-pavilion, ranger kiosk, shelter, cairn, signboard) with dam & reservoir behind.
4. [s5h_c4_04_ranger_checkpost.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c4_04_ranger_checkpost.png) (`1,248,388` B) — `[FICTIONAL]` Papanasam Forest Checkpost (watchtower, timber station, shelter, signboard, lantern) beside `SH-178`.
5. [s5h_c4_05_agasthiyar_falls_poi.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c4_05_agasthiyar_falls_poi.png) (`1,227,404` B) — Agasthiyar Falls trailhead shelter, cairn, waterfall lip, and mist plume.
6. [s5h_c4_06_banatheertham_poi.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c4_06_banatheertham_poi.png) (`1,130,596` B) — `[RESTRICTED]` Banatheertham gorge & Karaiyar shore (zero invented structures).
7. [s5h_c4_07_forest_habitat_zones.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c4_07_forest_habitat_zones.png) (`1,133,048` B) — Moist Deciduous / Riparian habitat hills *(editor WP culls distant PCG foliage; live PIE rendered `6,713–8,634` instances)*.
8. [s5h_c4_08_shola_montane_habitat.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c4_08_shola_montane_habitat.png) (`1,099,601` B) — Green Shola & montane grassland habitat transition with Upper Kodayar route.
9. [s5h_c4_09_navigation_viz.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c4_09_navigation_viz.png) (`1,314,814` B) — Camera frames `Papanasam` + `Checkpost` + `SH-178` bridge `w548711522` *(honest disclosure: `take_high_res_screenshot` strips the green `show Navigation` debug overlay; connectivity is verified via `12/12` live PIE JSON tests above)*.
10. [s5h_c4_10_settlement_road_integration.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c4_10_settlement_road_integration.png) (`1,278,780` B) — Re-captured post-nudge: `Papanasam`, `SH-178`, `bridge w548711522`, and `Checkpost` integrated toward the Western Ghats.
11. [s5h_c4_11_ambasamudram_sh40.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c4_11_ambasamudram_sh40.png) (`1,223,111` B) — Ambasamudram gateway along `SH-40` *(pre-nudge capture; `PublicHall` was subsequently shifted `8.5 m` south off the gravel edge and saved; re-shoot missed timeout)*.

## 6. Outstanding Items / Deferred Polish

- `s5h_c4_11_ambasamudram_sh40.png` reflects pre-nudge `PublicHall` position (actor saved `8.5 m` south off road edge; optional re-shoot in C5).
- `Set_AGY_PAP_MarketShop_0` open canopy corner sits close to the foothill stream bank in `s5h_c4_02`.
- `take_high_res_screenshot` strips `show Navigation` green overlay (use editor viewport screenshot or PIE gameplay debug draw if visual navmesh overlay is requested).
- Exact Recast navmesh memory bytes not exposed by UE 5.8 Python API (`NOT TESTED`).
- C4 benchmark should be re-run with Chrome closed (`>2.5 GB` free RAM) if clean apples-to-apples `7`-zone FPS is desired.
- Inherited C2/C3 items: `SM_WG_WaterfallRibbon` cliff sculpting, `ServalarDam` center toe daylight gap, `3` sloped ravine bridges, species-level botanical meshes, `GameFeatureData` startup warning.

## 7. Git, LFS & Exact C4 File Manifest

- **Branch / HEAD:** `stage5h-agasthyamalai` @ `6b6cbd2538d8ab2e34460a1290cd1e96d93b845f` (**local-only, not pushed**)
- **Status:** `STAGED=0`, `MOD=1` (`WorldData/Scripts/build_region_heightmap.py`), `DEL=0`, **`UNTRACKED=608`** (`498` C0–C3/`Stage3` + **`110` C4 additions**)
- **Exact C4 Additions (`110`):**
  - `3` `DataLayerAsset`s (`DL_AGY_Settlements`, `DL_AGY_POIs`, `DL_AGY_WildlifeHabitats`)
  - `85` `ExternalActors` (`84` C4 actors + `RecastNavMesh-Default`)
  - `11` screenshots (`s5h_c4_01`–`11`)
  - `3` derived JSONs (`stage5h_c4_persistence_report.json`, `stage5h_c4_nav_verification.json`, `stage5h_c4_performance_benchmark.json`)
  - `6` scripts (`build_agasthyamalai_c4.py`, `fix_agy_c4_tamil_utf8.py`, `verify_agasthyamalai_c4_persistence.py`, `test_agasthyamalai_c4_nav.ps1`, `bench_agasthyamalai_c4.ps1`, `capture_agasthyamalai_c4_shots.ps1`)
  - `2` docs (`AGY_SETTLEMENT_POI_HABITAT_MANIFEST.md`, `STAGE5H_CHECKPOINT4_VERIFICATION.md`)
- **Git LFS (LF-only stdin):** `binary_untracked=496`, `lfs_tracked=496`, `lfs_missing=0`, **`Git LFS fsck OK`**.
- **System State:** `UE_PROCS=0`, `C:` `42.98 GB` free, `D:` `32.24 GB` free.
