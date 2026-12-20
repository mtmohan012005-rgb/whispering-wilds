# Stage 5E Verification Report — Kalrayan Hills (`L_TN_KalrayanHills`)

## 1. Fresh-Reload Persistence, Data Layer & MapCheck Results
Verified on a clean Unreal Engine `5.8.4` restart launched directly into `/Game/TheWhisperingWilds/Maps/L_TN_KalrayanHills` (`task-5801` / `task-5802` / `task-5834`):

| Check | Script / Tool | Observed Result |
|---|---|---|
| World Partition Descriptors & Disk Files | `verify_kalrayan_persistence.py` | `4,448` descriptors == `4,448` ExternalActors on disk + `5` ExternalObjects; **`0` missing files** |
| Landscape Proxies & HLOD | `verify_kalrayan_persistence.py` | **`64` `LandscapeStreamingProxy` actors** (all `MI_TN_KalrayanHills_Landscape`) + `L_TN_KalrayanHills_HLOD0_Instancing` |
| `Landscape_WaterBrushManager` DataLayer Fix | `DataLayerEditorSubsystem` + `MAP CHECK` | Assigned `Landscape_WaterBrushManager` cleanly to `DL_Terrain`; **reload `MAP CHECK`: `0` Errors, `0` Warnings** (`160.4 ms`) |
| PCG Persistence | `verify_kalrayan_persistence.py` | **`8/8` PCG graphs loaded**, **`16/16` PCG volumes non-empty**, **`205,745` persisted instances**, **`0` regenerated during reload check** |
| Hydrology, Dams, Waterfalls & Roads | `verify_kalrayan_persistence.py` | `1` `WaterZone_KAL`, `2` lakes (`GomukhiDam`, `PeriyarPool`), `5` dam bund segments, `5` rivers, `20` continuous waterfall segments, `2,157` road segments, `603` trail segments, `4` bridges |
| Settlements, Navigation, POIs & Habitats | `verify_kalrayan_persistence.py` | `28` settlement structures (`+ 8` lanterns), `5` `NavMeshBoundsVolume`s, `12` `BP_WorldPOIMarker`s (`6` REAL / `6` FICTIONAL), `7` `BP_WildlifeHabitatZone`s, `4` directors |
| Dirty Package State | `EditorLoadingAndSavingUtils` | `dirty_maps = 0`, `dirty_content = 0` after reload |
| BFS Dependency Audit | `final_audit_stage5e.ps1` | `4,635` BFS nodes traversed (`107` content packages + `4,453` external packages), **`missing_deps = []`** |
| Asset Validator | `EditorValidatorSubsystem` | `77` requested, `77` checked, **`77` valid, `0` invalid, `0` warnings** |
| Blueprint Compile Health | `BlueprintGraphEditor` | **`7/7` BPs `0` errors / `0` warnings** (`BP_DayNightDirector`, `BP_WeatherDirector`, `BP_WG_WeatherFX`, `BP_WorldPOIMarker`, `BP_WildlifeHabitatZone`, `BP_WorldMapController`, `WBP_WorldMap`) |
| Load Errors | `TheWhisperingWilds.log` | **`KAL_LOAD_ERRS = 0`** |

## 2. Gameplay, Collision, World Map & Streaming Verification (PIE)
- **NavMesh Pathfinding:** Vellimalai hub PIE query returned `ps=True, pe=True, valid=True, len_cm=1769.9 cm`.
- **Water & Bridge Collision (`4/4` Bridges, `3/3` WaterBodies, Dam Wall, Road):**
  - `Bridge_KAL_Bridge_GomukhiUpperHighway`: `blocking=True` (`z=77524.3 cm`)
  - `Bridge_KAL_Bridge_PeriyarGorgeTrail`: `blocking=True` (`z=19218.5 cm`)
  - `Bridge_KAL_Bridge_ManimukthaNEStream`: `blocking=True` (`z=22061.1 cm`)
  - `Bridge_KAL_Bridge_KarumanduraiBrook`: `blocking=True` (`z=75572.0 cm`)
  - `GomukhiDamWall_KAL_2`: `blocking=True` (`z=19220.0 cm`); `RoadSeg_KAL_Road_Gomukhi_617`: `blocking=True` (`z=68597.4 cm`)
  - `WaterBodyLake_KAL_GomukhiDam`, `WaterBodyLake_KAL_PeriyarPool`, `WaterBodyRiver_KAL_ManimukthaTrib`: all `CollisionEnabled.QUERY_ONLY` with `WaterBodyCollision` profile.
- **World Map Integration (`WBP_WorldMap` + `DA_Region_KalrayanHills` + `DA_WorldRegionRegistry`):**
  - Live PIE on `L_TN_KalrayanHills`: `TXT_RegionStatus` = `"ACTIVE: TN_KALRAYAN (28.22 km REAL DEM) | Pos (m): X=-454, Y=2704, Elev=688m | Fast Travel Locked"`, `IMG_KalrayanAtlas` visible, live `[PLY] ARUN (YOU)` tracking `(0.247, 0.556)`, Tamil header (`கல்வராயன் மலை`), and **`BTN_FastTravelLocked` disabled (`ft_enabled=False`)**.
- **World Partition Streaming Delta (`STREAM_DELTA_KAL`):** Warping from Vellimalai/Chinna to Periya Overlook (`(-931000, 1003800)`) cleanly streamed `LandscapeStreamingProxy_1_6_0` & `1_7_0`, `POI_KAL_PeriyaPeak`, and `18,751` local PCG instances (`1–2` proxies loaded per zone instead of loading the entire `28.224 km` world).

## 3. Five-Zone Intel UHD Performance Benchmark (`1280 × 720`, D3D11 SM5)
Measured on **Acer One Z14-55N** (`Intel Core i3-N305`, `Intel UHD Graphics`, `7.75 GiB RAM`, `Slate.bAllowThrottling 0, t.MaxFPS 0, r.ScreenPercentage 100`; see [stage5e_performance_benchmark.json](file:///D:/TheWhisperingWilds/WorldData/Derived/stage5e_performance_benchmark.json)):

| Zone | Mean Frame (`ms`) | Min / Max (`ms`) | Mean FPS | Working Set (`MB`) | Loaded Actors / Proxies | Streamed PCG Instances |
|---|---:|---:|---:|---:|---:|---:|
| `VellimalaiVillage` | `28.00` | `17.23 / 86.21` | `35.7` | `1239.5` | `280` / `2` | `15,925` |
| `GomukhiDam` | `26.01` | `17.94 / 83.05` | `38.4` | `1175.4` | `174` / `1` | `25,399` |
| `PeriyarFalls` *(heaviest)* | `30.03` | `21.83 / 85.57` | `33.3` | `1197.7` | `133` / `2` | `15,579` |
| `KarumanduraiOrchards` | `27.15` | `16.67 / 91.00` | `36.8` | `1207.8` | `132` / `2` | `14,637` |
| `ChinnaHamlet` | `25.18` | `19.04 / 78.83` | `39.7` | `995.6` | `138` / `1` | `13,865` |
| **Stage 5E Mean / Peak** | **`27.27`** | **`18.54` / `91.00`** | **`36.78`** | **`1163.2` / `1239.5`** | **`171` / `1.6`** | **`17,081` mean** |
| **Comparison vs Stage 5D (`26.42 FPS`)** | `-10.68 ms` | `-40.6 ms` hitch | **`+10.36 FPS`** | `-102.8 MB` peak | — | Nearly `2×` total (`205k` vs `108k`) |

## 4. Multi-Region & Startup Preservation (Live PIE Verified & Inspected)
- `L_TN_Pachaimalai` (Stage 5D): `296` loaded PIE actors, `ACTIVE: TN_PACHAIMALAI (8.06 km REAL DEM)`, Fast Travel locked (`s5e_preserve_pachaimalai.png`, `*_map_ui.png`).
- `L_TN_KolliHills` (Stage 5C): `466` loaded PIE actors, `ACTIVE: TN_KOLLI_HILLS (8.06 km REAL DEM)`, Fast Travel locked (`s5e_preserve_kolli.png`, `*_map_ui.png`).
- `L_TN_Anamalai` (Stage 5B): `51` loaded PIE actors, `ACTIVE: TN_ANAMALAI (8.06 km REAL DEM)`, Fast Travel locked (`s5e_preserve_anamalai.png`, `*_map_ui.png`).
- `L_TN_WesternGhats` (Stage 5A): `115` loaded PIE actors, `ACTIVE: TN_WESTERN_GHATS (20.16 km REAL DEM)`, Fast Travel locked (`s5e_preserve_wg.png`, `*_map_ui.png`).
- `L_TN_TestRegion_Nilgiris` (Stage 4): `59` loaded PIE actors intact (`s5e_preserve_nilgiris.png`).
- `L_WhisperingWilds` (Cinematic Startup Map, `Config/DefaultEngine.ini` preserved): `68` loaded PIE actors intact (`s5e_preserve_startup.png`).

## 5. Visual Evidence (`Docs/World/Screenshots/s5e_*.png`)
All `20` screenshots (`s5e_pie_01..09_ui.png` and `s5e_preserve_*.png`) were visually inspected:
- Confirmed continuous Periyar Falls cascade into Periyar Plunge Pool (`s5e_pie_04`), clear Gomukhi Reservoir behind masonry dam bund (`s5e_pie_02`), richer millet plots / bamboo / deciduous & orchard trees (`s5e_pie_01`, `03`, `05`, `07`), sunset Periya lookout (`s5e_pie_06`), night star dome & warm village lanterns (`s5e_pie_08`), clean non-overlapping Tamil Nadu World Map overlay (`s5e_pie_09_world_map_kalrayan_ui.png`), and intact prior regions (`s5e_preserve_*`).
