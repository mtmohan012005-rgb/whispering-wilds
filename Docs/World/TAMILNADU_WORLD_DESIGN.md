# The Whispering Wilds — Tamil Nadu World Architecture & Stage 4 Design

- **Engine & Runtime Target:** Unreal Engine 5.8.4 (Blueprint-only project; `"Modules": []`), Windows PC (`DefaultGraphicsRHI=DefaultGraphicsRHI_DX11`, `PCD3D_SM5`)
- **Primary Test Map:** `/Game/TheWhisperingWilds/Maps/L_TN_TestRegion_Nilgiris`
- **Preserved Startup Map:** `/Game/TheWhisperingWilds/Maps/L_WhisperingWilds`
- **Related Documents:**
  - [WORLD_REGION_CATALOG.md](file:///D:/TheWhisperingWilds/Docs/World/WORLD_REGION_CATALOG.md)
  - [GEOGRAPHIC_DATA_SOURCES.md](file:///D:/TheWhisperingWilds/Docs/World/GEOGRAPHIC_DATA_SOURCES.md)
  - [STAGE4_VERIFICATION.md](file:///D:/TheWhisperingWilds/Docs/World/STAGE4_VERIFICATION.md)
  - [STAGE4_BASELINE_AUDIT.md](file:///D:/TheWhisperingWilds/Docs/World/STAGE4_BASELINE_AUDIT.md)
  - [world_region_layout.png](file:///D:/TheWhisperingWilds/Docs/World/world_region_layout.png) · [world_region_layout.svg](file:///D:/TheWhisperingWilds/Docs/World/world_region_layout.svg)

---

## 1. Geographic Integrity & Real vs. Fictional Distinction

All world design and documentation for **The Whispering Wilds** explicitly separates real Tamil Nadu geography from fictional narrative or gameplay layouts:

1. **Real Geographic Elevation & Macro Coordinates:**
   - The active terrain prototype (`L_TN_TestRegion_Nilgiris`) derives directly from **Copernicus DEM GLO-30** (`WorldData/DEM/Copernicus_DSM_COG_10_N11_00_E076_00_DEM.tif`), centered around **`11.405° N, 76.720° E`** (Udhagamandalam / Doddabetta basin in the Nilgiris, spanning `8.064 km × 8.064 km`, elevation range `1,896.83 m` to `2,633.08 m`).
   - Macro region coordinates (`ReferenceLat`, `ReferenceLon`) stored in `DA_Region_*` DataAssets represent real Tamil Nadu geographical anchors (Chennai, Mamallapuram, Kolli Hills, Pichavaram, Cauvery Delta, Chettinad, Agasthyamalai, Nilgiris) and are labeled `[REAL]` inside the world overview UI (`WBP_WorldMap`).
2. **Fictional & Geographically Inspired Placements:**
   - The hidden sanctuary (`TN_PASUMAI_THADAM`, `bHasRealCoords = False`) is purely fictional and carries `[FICTIONAL]` classification in data and UI.
   - All placed gameplay elements in the Nilgiris test region—including `Outpost_Nilgiri_Main`, the highland tea estate rows, the valley road network, stream bridge, Highland Lake, and meandering stream spline—are **geographically inspired** gameplay structures and are never claimed to depict exact real-world streets, water courses, or cadastral layouts.

---

## 2. Master World-Region Data Model & Tamil Nadu Catalog

Every Tamil Nadu biome and narrative zone uses a typed Unreal data structure (`BP_WorldRegionDefinition`, 21 fields) registered in `BP_WorldRegionRegistry` (`DA_WorldRegionRegistry`) under `/Game/TheWhisperingWilds/World/Data/`:

- **Core Schema Fields (`BP_WorldRegionDefinition`):**
  `RegionId`, `DisplayName`, `DisplayNameTa`, `TruthClassification`, `TerrainProfile`, `LandscapeMaterialPath`, `VegetationProfile`, `ClimateSummary`, `WeatherStatesCsv`, `WildlifeSpeciesCsv`, `AmbientAudioCuePath`, `NPCPopulationCsv`, `MissionHooksCsv`, `LandmarksCsv`, `ImplementationStatus`, `ReferenceLat`, `ReferenceLon`, `ExtentKm`, `ElevationMinM`, `ElevationMaxM`, `bHasRealCoords`.

### Verified Region Registry (`DA_Region_*`)

| DataAsset | `RegionId` | Display Name | Classification | Lat / Lon | Extent (km) | Elev. (m) | Status |
| :--- | :--- | :--- | :--- | :--- | :---: | :---: | :--- |
| `DA_Region_Nilgiris` | `TN_NILGIRIS` | Nilgiris & Western Ghats | REAL terrain / FICTIONAL placements | 11.405, 76.720 | 8.064 | 1896.8–2633.1 | **Implemented (Test Region)** |
| `DA_Region_PasumaiThadam` | `TN_PASUMAI_THADAM` | Pasumai Thadam Sanctuary | FICTIONAL (`bHasRealCoords=False`) | — | 0.5 | 0–50 | Specified (Fictional Interior) |
| `DA_Region_Agasthyamalai` | `TN_AGASTHYAMALAI` | Agasthyamalai & Southern Ghats | REAL | 8.618, 77.246 | 6.0 | 300–1866 | Specified |
| `DA_Region_KolliHills` | `TN_KOLLI_HILLS` | Kolli Hills & Eastern Ghats | REAL | 11.2485, 78.3387 | 6.0 | 200–1380 | Specified |
| `DA_Region_DenseForests` | `TN_DENSE_FORESTS` | Western Ghats Forest & Wildlife Corridor | REAL-INSPIRED | 11.580, 76.550 | 6.0 | 850–1250 | Specified |
| `DA_Region_DeltaPlains` | `TN_DELTA` | Cauvery Delta & Agricultural Plains | REAL terrain / FICTIONAL village plots | 10.7828, 79.1318 | 4.0 | 20–90 | Specified |
| `DA_Region_RuralHighways` | `TN_CHETTINAD` | Chettinad Plains & Rural Corridors | REAL | 10.0661, 78.780 | 2.0 | 80–110 | Specified |
| `DA_Region_WetlandsPichavaram` | `TN_PICHAVARAM` | Pichavaram Mangroves & Wetlands | REAL | 11.4289, 79.7766 | 2.0 | 0–5 | Specified |
| `DA_Region_CoastalMamallapuram` | `TN_MAMALLAPURAM` | Mamallapuram Coast & Fishing Villages | REAL | 12.6208, 80.1945 | 2.0 | 0–25 | Specified |
| `DA_Region_UrbanChennai` | `TN_CHENNAI` | Chennai — George Town & High Court | REAL city / FICTIONAL chase & interior beats | 13.0795, 80.2875 | 2.0 | 3–15 | Specified |

Each future region builds as its own independent World Partition terrain/Level Instance slice via the repeatable heightmap pipeline rather than forcing the entire state into a single giant Landscape actor.

---

## 3. Terrain, Scale, Coordinate Mapping & World Partition (`L_TN_TestRegion_Nilgiris`)

- **Landscape Dimensions & Transform:**
  - **Vertex Resolution:** `2017 × 2017` samples (`WorldData/Derived/Nilgiris_Ooty_8km_2017x2017_height16.png`)
  - **Horizontal Scale:** `400.0 cm` (4.0 m/vertex) → `(2017 - 1) × 4.0 m = 8,064.0 m` (`8.064 km × 8.064 km`, spanning `[-403200, +403200] cm` on X and Y)
  - **Vertical Scale:** `Z = 143.7988` at Landscape actor origin `(-403200.0, -403200.0, 226495.2) cm` (valley floor lakebed around `219,850 cm`, peaks rising above `246,000+ cm`)
  - **World Partition Proxies:** `64` (`8 × 8`) `LandscapeStreamingProxy_*` tiles (`1.008 km × 1.008 km` per tile)
  - **Coordinate Mapping:** Local DEM projection uses metric offsets centered on `11.405° N, 76.720° E` (`WorldData/Derived/Nilgiris_Ooty_8km_2017x2017_metadata.json`). Repeatable heightmap preparation lives in `WorldData/Scripts/build_nilgiris_heightmap.py` and `import_heightmap.py`.
- **7 World Partition Data Layers:**
  `DL_Terrain`, `DL_Water`, `DL_Sky`, `DL_Vegetation`, `DL_RoadsSettlements`, `DL_Navigation`, `DL_Audio`.
- **PCG Serialization & Landscape Material:**
  - `PCGWorldActor.landscape_cache_object.serialization_mode = ALWAYS_SERIALIZE`
  - **Material:** `/Game/TheWhisperingWilds/World/Terrain/M_TN_Landscape` & instance `/Game/TheWhisperingWilds/World/Terrain/MI_TN_Nilgiris_Landscape`
  - Supports procedural slope/height/wetness blending across grass, forest soil, rock, mountain surfaces, sand/shoreline, wetlands (`WaterLevelCm = 219850.0` tightly calibrated around the lake and stream bank), and agricultural slopes, plus dynamic surface darkening driven by `MPC_Environment.Wetness` (`MP_AMBIENT_OCCLUSION`).

---

## 4. Rendering Baseline, Dynamic Sky & Weather Architecture

- **Windows PC Rendering Configuration (`Config/DefaultEngine.ini`):**
  - RHI & Shader Model: `DefaultGraphicsRHI=DefaultGraphicsRHI_DX11`, `PCD3D_SM5`
  - Anti-Aliasing & Streaming: `r.AntiAliasingMethod=2` (TAA), `r.TemporalAA.Upsampling=True`, `r.CustomDepthTemporalAAJitter=True`, `r.TextureStreaming=True`
  - Nanite Disabled for Compatibility: `r.Nanite.ProjectEnabled=False`, `r.Nanite.Foliage=False`
- **Time-of-Day & Atmospheric Sky (`BP_DayNightDirector` / `Env_DayNight`):**
  - Controls `DirectionalLight` (sun), Moon illumination (`ApplySunTint`: warm dawn/dusk tints, crisp white noon, cool night moonlight), `SkyAtmosphere`, `SkyLight`, `VolumetricCloud` (`MI_TN_VolumetricClouds` / `MI_TN_CloudRuntime`), `SM_NightSkyDome` (`M_SkyStars` additive night star hemisphere using `-CameraVectorWS`, `NightFactor`, and `CloudCoverage`), and `ExponentialHeightFog`.
  - `ExponentialHeightFog` sits at **`Z = 222,000.0 cm`** (valley elevation) with `FogHeightFalloff = 0.04`, `StartDistance = 400.0`, and silver-blue inscattering (`0.45, 0.54, 0.65`) so low-lying dawn mist and mountain fog render physically inside the 2,200 m Nilgiri basin.
  - Supports Sunrise, Morning, Noon, Afternoon, Sunset, and Night (`Hour` `0.0–24.0`, `AutoAdvance`).
- **Dynamic Weather (`BP_WeatherDirector` / `Env_Weather`):**
  - Refactored modular functions (`InitCloudDMI`, `StepRainWet`, `StepWindCloud`, `StepFogPulse`, `StepSunSky`, `PublishCloudDMI`, `PublishWindAudio`, `PublishForestAudio`, `PublishWeather`) interpolating smoothly across states `0–6` (Clear, Cloudy, Light Rain, Heavy Rain, Thunderstorm, Mountain Fog, Windy).
  - Drives sky/sun/cloud parameters (`Rain`, `Wetness`, `Wind`, `Cloud`, `FogMul`, `SunMul`, `SkyMul`), `MPC_Environment` scalars (`RainIntensity`, `Wetness`, `WindStrength`, `CloudCoverage`, `FogMultiplier`, `SunMultiplier`, `SkyMultiplier`, `Season`, `WindSpeed`), surface wetness, post-process rain visuals, and ambient sound crossfades (`Amb_GrasslandWind_TEMP`, `Amb_ForestBed_TEMP` aligned on `DL_Sky` / non-spatial to avoid WP cross-reference errors, plus spatial `Amb_StreamBed_TEMP` by the river/lake).

---

## 5. Vegetation, Water, Roads, Settlement & Navigation Systems

- **Procedural Vegetation & Biome Coverage (5 PCG Volumes, `GENERATE_ON_DEMAND`):**
  - Total placed instances: **`23,584`** across `PCG_Nilgiris_Forest` (`3,006`: Broadleaf `1,880`, Conifer `1,064`, Snag `62`), `PCG_Nilgiris_GroundCover` (`4,280`: Fern `1,760`, Grass `1,005`, Log `127`, Rock `438`, Shrub `950`), `PCG_Volume_HighlandRock` (`1,099`: Rock `874`, Snag `225`), `PCG_Nilgiris_Grassland` (`6,550`: Fern `214`, Grass `5,868`, Shrub `468`), and `PCG_Volume_TeaPlantation` (`8,649`: Shrub `7,348`, Fern `1,301`).
  - Exclusions: Native PCG `ClearZoneDiff` (`PCGDataFromActorSettings` tag `"PCGClearZone"` + `BoundsModifier` + `PCGDifference`) excludes the lake (`ClearBox_Lake`, `ForestMinZ = 219930.0`), bridge/stream (`ClearBox_BridgeStream`), road network (`Road_Seg_00..75`), and outpost courtyard/porch (`ClearBox_Outpost`, `AlwaysLoaded`, `OverlapAllDynamic`).
  - *Honest Proxy Disclosure:* Static meshes (`SM_Veg_*_TEMP`) and ambient loops (`Amb_*_TEMP`) are clearly marked development placeholders pending art-pass replacement in future stages.
- **Water System (`DL_Water`):**
  - `WaterZone_Nilgiris`, `WaterBodyLake_Nilgiris` (`(-150000, -140000, 219850.0)`), and `WaterBodyRiver_Nilgiris` (8-point descending thalweg from `(-110000, -129000, 220483.0)` beneath the bridge `(-125000, -120000, 220459.0)` into the Highland Lake at `219854.0`, width `1,350 cm`, `always_generate_water_mesh_tiles = True`).
- **Roads, Bridge & Outpost (`DL_RoadsSettlements`):**
  - `76` landscape-traced `Road_Seg_00..75` segments, `Bridge_Nilgiri_*` spanning the valley stream (`(-125000, -120000, deck_z 220684.0)`), and reusable prefab `BP_Settlement_NilgiriOutpost` (`Outpost_Nilgiri_Main` at `(-99000, -140000, z_min 220559.8, span 31.6 cm, yaw -120.0)` with bungalow, veranda, tea shed, retaining wall, and warm amber `LanternLight` with `AutoActivate=True`, `CastShadow=False` on `LanternGlobe`).
- **Navigation, World Map UI & Fast Travel Lock:**
  - `RecastNavMesh-Default` configured with `RuntimeGeneration=Dynamic` (`Config/DefaultEngine.ini`) and `NavMesh_Nilgiris_Valley` (`(-126000, -141000, 222500)`, scale `(340, 320, 120)`) generating navigable surfaces dynamically across streamed terrain, roads, bridge, and outpost approaches.
  - `WBP_WorldMap` + `BP_WorldMapController` (`M` key `ToggleWorldMap`, bilingual English + Tamil UI `தமிழ்நாடு - உலக வரைபடம்`) showing active test region coordinates, player marker, landmark/mission pins, `[REAL]` vs `[FICTIONAL]` notices, and a deliberately disabled `BTN_FastTravelLocked` (`bIsEnabled=False`) until future gameplay and save-system stages unlock fast travel.

---

## 6. Startup Preservation & Future Roadmap

- `L_WhisperingWilds` remains `EditorStartupMap` and `GameDefaultMap` in `Config/DefaultEngine.ini`.
- `BP_OpeningCinematic` runs `LS_OpeningCinematic` and `LS_SixCharacterReveal`, presenting bilingual title/character cards before `WBP_MainMenu` transitions via `OpenLevel("L_TN_TestRegion_Nilgiris")`.
- **Stage 5+ Next Priorities:** Replace `SM_Veg_*_TEMP` and `Amb_*_TEMP` with final botanical/audio assets, add subsequent Tamil Nadu regional terrain slices (Agasthyamalai, Kolli Hills, Cauvery Delta, Pichavaram, Chennai) using the `build_nilgiris_heightmap.py` pipeline, bake HLODs (`L_TN_TestRegion_Nilgiris_HLOD0_Instancing`), and wire save-gated fast travel.
