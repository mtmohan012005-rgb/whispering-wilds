# Stage 5G Checkpoint 2 — Shevaroy Hills Landscape Foundation

**Date:** `2026-12-21`
**Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, Blueprint-only, `D3D11 SM5`, `Nanite=False`)
**Branch:** `stage5g-shevaroy-hills` (Parent commit: `9c5786f461b709b180cdab7f273c8981efb2a0aa`)
**Map:** `/Game/TheWhisperingWilds/Maps/L_TN_ShevaroyHills`

---

## 1. Source Heightmap & Important Resolution / DSM Caveats

| Property | Verified Value |
| --- | --- |
| Imported Heightmap | `WorldData/Derived/Shevaroy_EasternGhats_20km_2017x2017_height16.png` (`I;16` grayscale, `2017 × 2017`) |
| Heightmap Size & SHA-256 | `5,126,250` bytes · `8E212C9D2DAA950F8D378B9352A694E8478C08809000C7E8D621C7DBD2400C98` |
| Source DEM Tile | `WorldData/DEM/Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif` (`44,046,827` bytes · `DCC1E8C6820F73FE81BC9121F8C308CA6BDC289A338AD9BB9A6A69A540D7692A`) |
| Geographic Center & Bounds | `11.7950° N, 78.2200° E` · `11.703839°–11.886161° N`, `78.127497°–78.312503° E` |
| Vertical Datum / Native CRS | `EGM2008` (`EPSG:3855`) / `EPSG:4326` (WGS84), `AREA_OR_POINT = Point` |
| Attribution | `(c) DLR e.V. 2010-2014 and (c) Airbus DS Geo GmbH 2014-2018, provided under COPERNICUS by the European Union and ESA.` |

> **Resolution Caveat:** **`10.000 m` per quad** (`actor_scale_xy = 1000.0`) is the **output Unreal landscape vertex spacing** produced by cubic resampling of the `20.160 km` crop onto `2017 × 2017` vertices. It does **NOT** imply `10 m` native source-data resolution; the underlying Copernicus DEM GLO-30 tile has **`~30 m` (`0.0002777778°`)** native spacing.

> **DSM Caveat:** Copernicus GLO-30 is a **Digital Surface Model (DSM)** that can include tree canopy, buildings, quarries, and temple superstructures. No arbitrary smoothing, erosion, noise, flattening, sculpting, or height rescaling was applied during import; documented minor surface bumps on the SW Salem foothill plain remain preserved faithfully.

---

## 2. Actual Unreal Landscape & World Partition Configuration

Reused the proven Stage 5F `L_TN_JavadiHills` import pipeline (`M_HeightmapDecodeToRT` → transient `RTF_RGBA32F` → `landscape_import_heightmap_from_render_target`, template `"Flat Middle"` edit layer neutralized to `visible=False, alpha=0.0`):

| Setting | Measured / Verified Value |
| --- | --- |
| Template | `/Engine/Maps/Templates/OpenWorld` |
| Footprint / Runtime World Bounds | `20,160 m × 20,160 m` · `(-1008000.0, -1008000.0, 30508.5)` to `(1008000.0, 1008000.0, 164187.6)` cm |
| Elevation Range (Observed RT Bounds) | **`305.085 m` – `1,641.876 m`** (`height16` metadata: `305.09 m` – `1,641.90 m`) |
| Landscape Actor Location (cm) | `(-1008000.0, -1008000.0, 97349.1)` (`Z = 973.491 m` midpoint) |
| Landscape Actor Scale (cm) | `(1000.0, 1000.0, 261.096)` (`10.0 m/quad`, `0.0204 m` 16-bit step) |
| Actual Streaming Proxies | **`64`** `LandscapeStreamingProxy` actors (`252,000 × 252,000 cm` = `2.52 × 2.52 km` each, `8 × 8` grid) |
| Components per Proxy / Total | **`4`** (`2 × 2`) per proxy · **`256`** total `LandscapeComponent`s (`16 × 16`) |
| World Partition Actors | `138` descriptors == `138` `.uasset` ExternalActors (`42,082,705` B) + `5` ExternalObjects (`10,147` B) |
| HLOD Layer & Actors | `/Game/TheWhisperingWilds/Maps/L_TN_ShevaroyHills_HLOD0_Instancing` (`1,651` B) · **`64`** `WorldPartitionHLOD` actors |
| Landscape Material Instance | `/Game/TheWhisperingWilds/World/ShevaroyHills/Materials/MI_TN_ShevaroyHills_Landscape` (`8,248` B) |
| Shared Material Parent (Unmodified) | `/Game/TheWhisperingWilds/World/KalrayanHills/Materials/M_KAL_Landscape` (`WaterLevelCm = 32000.0`, `ForestElevCm = 88000.0`) |
| Volumetric Cloud (Set Day-1) | `MI_TN_VolumetricClouds` (`bottom = 3.2 km`, `height = 5.5 km`, `tracing_start_max_distance = 340.0 km`) |
| Collision | Enabled on all `64/64` `LandscapeStreamingProxy` actors |
| `PlayerStart` | Grounded at `Yercaud_Town` (`-136000.0, 108000.0, z+120 cm`), `is_spatially_loaded = False` |
| `WaterBrushManager` | `wbm_count = 0` (none spawned in Checkpoint 2) |

---

## 3. Runtime Data Layers (`11` Registered — All `DataLayerType.RUNTIME`)

- **Reused Shared Functional Layers (`7`, unmodified):** `DL_Terrain` (`65` actors: `1` Landscape + `64` proxies), `DL_Sky` (`6` non-spatially-loaded core sky actors), `DL_Water`, `DL_Vegetation`, `DL_RoadsSettlements`, `DL_Navigation`, `DL_Audio`.
- **New Shevaroy Sub-Zone Assets (`4`, `Content/TheWhisperingWilds/World/DataLayers/`):**
  - `DL_SHV_YercaudPlateau.uasset` (`1,550` B)
  - `DL_SHV_ServarayanCrest.uasset` (`1,555` B)
  - `DL_SHV_KaradiyurEscarpment.uasset` (`1,575` B)
  - `DL_SHV_GhatApproach.uasset` (`1,540` B)

---

## 4. Scope Boundaries Respected

Zero PCG graphs/volumes, roads, rivers, waterfalls, settlements, wildlife, NPCs, POIs, `BP_DayNightDirector`, `BP_WeatherDirector`, `BP_WG_WeatherFX`, fast travel, or `WBP_WorldMap` updates were created in Checkpoint 2. `EditorStartupMap` and `GameDefaultMap` in `Config/DefaultEngine.ini` strictly remain `/Game/TheWhisperingWilds/Maps/L_WhisperingWilds.L_WhisperingWilds`.
