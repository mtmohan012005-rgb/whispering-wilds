# Stage 5F Asset Register, Reuse Matrix & Performance Budget (`Javadi Hills`)

---

## 1. Zero-Duplication Reuse Strategy (Existing Valid Project Assets)

Stage 5F will **reuse directly** (never duplicate) these verified assets already present in `D:\TheWhisperingWilds`:

### Core Engine, Sky, Weather & Shared World Blueprints
- **Directors & Weather VFX (`/Game/TheWhisperingWilds/World/Environment/`):** `BP_DayNightDirector`, `BP_WeatherDirector`, `BP_WG_WeatherFX`, `MPC_Environment`, `MI_TN_VolumetricClouds`, `M_SkyStars`, `M_PP_Rain`, `M_PP_NightGrade`.
- **World Data & Map Systems:** `BP_WorldRegionDefinition`, `BP_WorldRegionRegistry`, `BP_WorldPOIMarker`, `BP_WildlifeHabitatZone`, `BP_WorldMapController`, `Font_Tamil`, `F_Tamil`.
- **Shared Functional DataLayers (`7`):** `DL_Terrain`, `DL_Water`, `DL_Sky`, `DL_Vegetation`, `DL_RoadsSettlements`, `DL_Navigation`, `DL_Audio`.
- **Terrain Decode & Shared Corridor/VFX Art (`/Game/TheWhisperingWilds/World/Terrain/` & `EnvironmentArt/`):** `M_HeightmapDecodeToRT`, `MI_WG_MountainHighway`, `MI_WG_TrailRoad`, `M_WG_WaterfallCascade`, `NS_WG_WaterfallMist`, `NS_WG_RainSheet`, `SM_WG_RoadSegment`, `SM_WG_TrailSegment`, `SM_WG_TimberBridge`, `SM_WG_WaterfallRibbon`, `SM_WG_MilestonePost`, `SM_WG_WoodenSignpost`, `SM_WG_CairnStones`, `SM_WG_WatchTower`, `SM_WG_DeadwoodSnag_A`, `SM_WG_FallenLog_A`, `SM_WG_Fern_A`, `SM_WG_GrassClump_A`.

### Existing Eastern Ghats & Forest Regional Art (Safe Cross-Region Reuse)
- **Anamalai (`World/Anamalai/Meshes/`):** `SM_ANM_BambooClump_A`, `SM_ANM_RiverBoulder_A`, `SM_ANM_RiverReed_A`, `SM_ANM_TimberStation`.
- **Kolli Hills (`World/KolliHills/Meshes/`):** `SM_KHL_DryDeciduous_A`, `SM_KHL_JackfruitTree_A`, `SM_KHL_DryScrub_A`, `SM_KHL_MarketShandy`, `SM_KHL_VillageShrine`.
- **Pachaimalai (`World/Pachaimalai/Meshes/`):** `SM_PCM_GreenScrub_A`, `SM_PCM_MalayaliHut_A`, `SM_PCM_ForestPillarShrine`.
- **Kalrayan Hills (`World/KalrayanHills/Meshes/`):** `SM_KAL_TeakTree_A`, `SM_KAL_OrchardTree_A`, `SM_KAL_MilletPlot_A`, `SM_KAL_SanthaiStall`, `SM_KAL_DamBundSegment`.

---

## 2. Exact Assets & Files Stage 5F Will Create or Modify

### A. Existing Files to Modify (`3` Expected Modifications)
1. **`WorldData/Scripts/build_region_heightmap.py` *(Done in Checkpoint 1)*:** `TN_JAVADI` preset added (`N12_00_E078_00` Copernicus GLO-30 tile, `12.5500° N, 78.8600° E`, `28,224 m`, `2017×2017`, all 6 existing presets preserved).
2. **`/Game/TheWhisperingWilds/World/Data/DA_WorldRegionRegistry.uasset`:** Append `TN_JAVADI` to `RegionIdsCsv` (confirming zero duplicate IDs).
3. **`/Game/TheWhisperingWilds/UI/WBP_WorldMap.uasset`:** Add `IMG_JavadiAtlas`, left-panel `PIN_JVD_*` (6 markers), right-panel `PIN_InsetJavadi` at **`(0.458, 0.248)–(0.556, 0.272)`** (clear of `PIN_InsetKalrayan` `(0.450, 0.308)` and `PIN_Chennai` `(0.566, 0.242)`), `ApplyJavadiPins()`, toggle visibility in existing `Apply*Pins()`, and extend `UpdatePlayerMarker` (`_isJvd`, `_halfExt = 1411200.0`). Keep `BTN_FastTravelLocked` disabled (`bIsEnabled=False`).

### B. New Files & Unreal Assets Stage 5F Will Create
- **Source DEM & Derived Terrain (`WorldData/`):**
  - *(Checkpoint 1 Done)* `WorldData/DEM/Copernicus_DSM_COG_10_N12_00_E078_00_DEM.tif` (`42,883,371 B`, SHA-256 verified)
  - *(Checkpoint 1 Done)* `WorldData/Derived/Javadi_EasternGhats_28km_2017x2017_{height16,packed_rgba,hillshade}.png`, `_metadata.json`
  - *(Later Checkpoints)* `WorldData/Derived/javadi_routes.json`, `T_JVD_WorldMap_Atlas.png`, `stage5f_performance_benchmark.json`
- **Generation & Verification Scripts (`WorldData/Scripts/`):**
  - `plan_javadi_routes.py`, `build_stage5f_javadi_{textures,meshes,audio}.py`, `build_javadi_world_map_atlas.py`, `import_stage5f_javadi_assets.py`, `build_javadi_terrain.py`, `build_javadi_hydro_roads.py`, `build_javadi_settlements_habitats.py`, `build_javadi_pcg_sky_weather.py`, `upgrade_stage5f_world_map.py`, `verify_javadi_persistence.py`, `verify_stage5f_pie_suite.ps1`, `final_audit_stage5f.ps1`
- **Unreal Map, HLOD & External Data (`Content/TheWhisperingWilds/`):**
  - `Maps/L_TN_JavadiHills.umap` + `Maps/L_TN_JavadiHills_HLOD0_Instancing.uasset` + `__ExternalActors__/` + `__ExternalObjects__/`
  - `World/Data/DA_Region_JavadiHills.uasset` (`RegionId = "TN_JAVADI"`)
  - `UI/T_JVD_WorldMap_Atlas.uasset` (`1400×920`, `TC_EDITOR_ICON`, imported via `C:` scratch while on `L_WhisperingWilds`)
  - `4` New Sub-Zone `DataLayerAsset`s (`World/DataLayers/`): `DL_JVD_KavalurObservatory`, `DL_JVD_JamunamarathurPlateau`, `DL_JVD_CheyyarPambarValleys`, `DL_JVD_AlangayamPolurGhat`
- **Javadi-Specific Regional Assets (`Content/TheWhisperingWilds/World/JavadiHills/`):**
  - **Textures (`Textures/`):** `T_JavadiHills_HeightPacked` (`2017×2017` RGBA8) + focused Javadi PBR texture set (Blue-Grey Granite cliff, Sandalwood bark/foliage, Red Laterite/Loam plateau soil, Tamarind/Dry Scrub, Observatory white dome plaster & stone masonry).
  - **Materials (`Materials/`):** `M_JVD_Landscape` + `MI_TN_JavadiHills_Landscape` + Javadi-specific material instances.
  - **Unique Javadi Multi-LOD Meshes (`Meshes/`, `Nanite=False`):**
    - `SM_JVD_ObservatoryDome_A` (Vainu Bappu astronomical dome landmark)
    - `SM_JVD_ObservatoryPavilion_A` (research wing / telescope control building)
    - `SM_JVD_SandalwoodTree_A` (native *Santalum album* silhouette)
    - `SM_JVD_TamarindTree_A` (broad spreading Eastern Ghats plateau canopy)
    - `SM_JVD_BlueGraniteOutcrop_A` (signature bluish-grey granite massif rock)
    - `SM_JVD_KomutteriJetty_A` (timber lake pier & island landing boardwalk, `NoCollision` rails / blocking deck)
  - **Audio (`Audio/`):** `Amb_JVD_PlateauWind.wav`, `Amb_JVD_SandalwoodForest.wav`, `Amb_JVD_BeemaCascade.wav` (and imported `.uasset` looping cues).
  - **PCG Graphs (`PCG/`):** `PCG_JVD_DryDeciduous`, `PCG_JVD_ScrubFoothills`, `PCG_JVD_SandalwoodReserve`, `PCG_JVD_BambooValleys`, `PCG_JVD_BlueGraniteRidges`, `PCG_JVD_RiparianStreams`, `PCG_JVD_TribalOrchardsMillet`, `PCG_JVD_PlateauClearings`.
- **Stage 5F Documentation & Visual Evidence (`Docs/World/`):**
  - `Docs/World/Stage5F/` verification, world design, biome catalog, asset register, PCG/sky/settlement reports & `Docs/World/Screenshots/s5f_*.png`.

---

## 3. Target Performance & Resource Budget (Acer One Z14-55N Reference)
Anchored directly to `WorldData/Derived/stage5e_performance_benchmark.json` (`1280×720`, D3D11 SM5, `Intel Core i3-N305`, `Intel UHD Graphics`, `7.75 GiB RAM`):

| Budget Metric | Stage 5E Observed (Kalrayan) | Stage 5F Target Budget (Javadi Hills) | Control Mechanism |
|---|---:|---:|---|
| **Mean FPS (`5`-Zone Benchmark)** | `36.78 FPS` | **`>= 32.0 FPS`** (target `34–38 FPS`) | Focused `1.75–2.10 km` `PCGVolume`s + `D3D11 SM5` |
| **Mean / Worst Frame Time** | `27.27 ms` / `30.03 ms` | **`<= 31.2 ms`** mean / **`<= 33.3 ms`** worst zone | Restrict heavy waterfall cascades + mist to `1–2` gorge views |
| **Max Streaming Hitch** | `91.0 ms` | **`<= 100.0 ms`** | Keep active cell count `<= 280` actors & `1–2` `LandscapeStreamingProxy` tiles per view |
| **Peak Working Set RAM** | `1,239.5 MB` | **`<= 1,300 MB`** (hard cap `< 1,350 MB`) | Reuse Stage 5A–5E textures/meshes instead of duplicating 25+ redundant sets |
| **PCG Culling & Shadowing** | `205,745` persisted instances | **`160,000 – 210,000`** persisted instances | Distance-cull small shrubs/grass at `65–115 m` (`cast_shadow=False`); shadows only on canopy trees (`200–320 m`) |
| **Repository & LFS Disk Footprint** | ~`0.45 GiB` (Stage 5E) | **`<= 0.65 GiB`** combined tree + LFS (`~25 GiB` free on `C:` & `D:`) | Reuse `SM_*` packs; keep source PNGs/WAVs lean and tracked under `.gitattributes` LFS |
