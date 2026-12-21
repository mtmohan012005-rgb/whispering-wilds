# Stage 5F Checkpoint 2 — Javadi Hills Terrain Build Report

**Project:** `D:\TheWhisperingWilds`
**Engine:** Unreal Engine `5.8.4` (`-ModelContextProtocolPort=8000`)
**Branch:** `stage5f-javadi-hills` (Parent commit: `d52e5286e4af82205b1aa82f826d99e305d17c8b`)
**Map Asset:** `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills` (`Content/TheWhisperingWilds/Maps/L_TN_JavadiHills.umap`, `13,160` bytes)
**Scope:** Landscape heightmap import, geographic transform, collision, and repeatable build scripts only (no roads, rivers, waterfalls, settlements, wildlife, or PCG generated in Checkpoint 2).

---

## 1. Source DEM & Heightmap Input Verification

- **Source DEM:** Copernicus DEM GLO-30 DSM (`WorldData/DEM/Copernicus_DSM_COG_10_N12_00_E078_00_DEM.tif`, EPSG:4326 horizontal, EGM2008 / EPSG:3855 vertical reference).
- **Selected Heightmap Input (used directly for Landscape import):**
  - Path: `WorldData/Derived/Javadi_EasternGhats_28km_2017x2017_height16.png`
  - Size / SHA-256: `5,511,434` bytes, `08E310EA101479FE8D020C841BAE0586FDF306CBCBE7C9E14278CEEA7C00B660`
  - Format: Genuine 16-bit grayscale PNG (`I;16`), `2017 x 2017` vertices (`uint16` range `0..65535`, `finite=True`).
  - `packed_rgba.png` (`6,431,554` bytes) was **not** imported as a conventional grayscale heightmap asset and no `T_JavadiHills_HeightPacked` `.uasset` was created in `Content/`.
- **Geographic Metadata (`WorldData/Derived/Javadi_EasternGhats_28km_2017x2017_metadata.json`, `3,192` bytes):**
  - Center coordinate: `12.5500° N, 78.8600° E` (`lat 12.422375061045093–12.677624938954908`, `lon 78.73012724560188–78.98987275439814`)
  - Playable subregion extent: `28.224 km x 28.224 km` (`2016 x 2016` quads at `14.0 m/quad`)
  - DEM elevation range: `208.23 m .. 1164.11 m` (mean `629.53 m`, relief `955.89 m`, vertical precision `0.01459 m`)

---

## 2. Repeatable Terrain Scripts

1. `WorldData/Scripts/build_stage5f_javadi_shared_assets.py`
   - Verifies all 7 shared Runtime `DataLayerAsset` files (`DL_Terrain`, `DL_Water`, `DL_Sky`, `DL_Vegetation`, `DL_RoadsSettlements`, `DL_Navigation`, `DL_Audio`).
   - Creates/configures `MI_TN_JavadiHills_Landscape` (parented to `M_KAL_Landscape`) and the 4 regional `DL_JVD_*` Runtime DataLayers cleanly on lightweight `L_WhisperingWilds`.
2. `WorldData/Scripts/build_javadi_terrain.py`
   - Creates `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills` from `/Engine/Maps/Templates/OpenWorld`.
   - Applies exact metadata transform without post-re-normalization:
     - `LS_LOC = (-1411200.0, -1411200.0, 68617.0)` cm (`686.17 m` Z offset)
     - `LS_SCALE = (1400.0, 1400.0, 186.6966)` cm (`14.0 m` XY quad spacing)
   - Disables the `OpenWorld` template's `Flat Middle` edit layer (`visible = False`, `heightmap_alpha = 0.0`, `weightmap_alpha = 0.0`) via `get_name_bp()` so plateau elevations remain unmodified across the center massif.
   - Reads `Javadi_EasternGhats_28km_2017x2017_height16.png` (`I;16` `uint16`) in memory (`PIL` + `numpy`), encodes a transient linear RGBA buffer (`srgb=False`, `TC_VECTOR_DISPLACEMENTMAP`, `TF_NEAREST`) decoded to `RTF_RGBA32F` via `/Game/TheWhisperingWilds/World/Terrain/M_HeightmapDecodeToRT`, and executes `landscape.landscape_import_heightmap_from_render_target(rt, True, 0)` followed by `force_layers_full_update()`.
   - Snaps template `PlayerStart` safely onto terrain at Jamunamarathur plateau `(302400.0, -522200.0, +120 cm above traced Z)`.
3. `WorldData/Scripts/verify_javadi_persistence.py`
   - Read-only fresh-reload verification script confirming map load, proxy count, ExternalActors/Objects disk parity, HLOD, 11 DataLayers, material assignment, collision, all 6 elevation probes, `MAP CHECK`, startup maps intact, and `0` dirty packages.

---

## 3. Elevation & Collision Verification Results

Vertical `line_trace_single` (`TRACE_TYPE_QUERY1` / `WorldStatic`) probes measured directly on the saved & freshly reloaded `L_TN_JavadiHills` terrain:

| Probe Point | World X (cm) | World Y (cm) | Expected DEM Z (cm) | Measured UE Z (cm) | Abs Error (cm) |
| --- | ---: | ---: | ---: | ---: | ---: |
| `Kavalur_VBO` | `-429800.0` | `-274400.0` | `70479.4` | `70477.96` | `1.44` |
| `Jamunamarathur` | `302400.0` | `-522200.0` | `70342.3` | `70340.92` | `1.38` |
| `Komutteri_Lake` | `270200.0` | `-543200.0` | `69305.2` | `69303.97` | `1.23` |
| `Bheemanmadavu_Falls` | `75600.0` | `-628600.0` | `63888.0` | `63886.64` | `1.36` |
| `Candidate_SW_HighPoint` | `-1211000.0` | `604800.0` | `116412.0` | `116409.87` | `2.13` |
| `Cheyyar_SE_Outflow` | `543200.0` | `884800.0` | `40719.7` | `40718.91` | `0.79` |

- **Maximum elevation probe error across all 6 checkpoints:** `2.13 cm` (`0.021 m`), consistent with `0.01459 m` 16-bit quantization.
- **Measured runtime world bounds:** `(-1411200.0, -1411200.0, 20822.7)` to `(1411200.0, 1411200.0, 116409.9)` cm (`28.224 km x 28.224 km`, elevation `208.23 m .. 1164.10 m`).
- **Landscape collision settings:** `collision_mip_level = 0`, `simple_collision_mip_level = 0`, `max_lod_level = -1`, `export_lod = 0`, `set_actor_enable_collision(True)` verified across `Landscape` and all `64` `LandscapeStreamingProxy` actors.
