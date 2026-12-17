# Stage 4 Baseline Audit — The Whispering Wilds

**Project:** `D:/TheWhisperingWilds/TheWhisperingWilds.uproject`
**Audit Date:** 2026-12-13
**Git Branch:** `stage4-world-foundation` (base commit `bd4778d`)

---

## 1. Engine, Plugins & Build Environment
- **Unreal Engine:** `5.8.4` (`"EngineAssociation": "5.8"`), Blueprint-only project (`"Modules": []`, no `Source/` directory).
- **Plugins enabled:** `ModelingToolsEditorMode`, `ModelContextProtocol`, `ToolsetRegistry`, `AllToolsets`, `MetaHuman`, `MetaHumanCharacter`, `MetaHumanSDK`, `PCG`, `Niagara`, `Water`.
- **Rendering Configuration (`Config/DefaultEngine.ini`):**
  - Target RHI: `DefaultGraphicsRHI=DefaultGraphicsRHI_DX11`, `D3D11TargetedShaderFormats=PCD3D_SM5`.
  - `r.DynamicGlobalIlluminationMethod=0` (Lumen disabled for Intel UHD / D3D11 SM5 hardware compatibility), `r.ReflectionMethod=2` (SSR), `r.Shadow.Virtual.Enable=0`, `r.Nanite.ProjectEnabled=False`, `r.AntiAliasingMethod=2` (TAA).
- **Host C++ Toolchain:** No MSVC / Visual Studio / Windows SDK installed (`Saved/Logs/AutoSDKInfo.txt` shows `Win64 INVALID 10.0.22621.0`). Therefore world controllers and data schemas are implemented cleanly as Blueprint actors and PrimaryDataAssets rather than compiled C++ modules.

## 2. Existing Maps & Startup Flow
- **Startup Map:** `/Game/TheWhisperingWilds/Maps/L_WhisperingWilds` (both `EditorStartupMap` and `GameDefaultMap` in `Config/DefaultEngine.ini`). Remains 100% preserved as the opening cinematic, seven-character reveal, end title, and main menu entry point (`BP_OpeningCinematic`, `BP_CharacterRevealManager`, `BP_TitleSequence`, `WBP_TitleScreen`, `WBP_MainMenu`, `WBP_CharacterGallery`, `WBP_DialogueSubtitle`).
- **World Map (`Stage 4`):** `/Game/TheWhisperingWilds/Maps/L_TN_TestRegion_Nilgiris` (separate World Partition map built on real Copernicus GLO-30 Nilgiris DEM data, `8.064 km x 8.064 km`, `2017 x 2017` vertices, `16 LandscapeStreamingProxy`s).

## 3. Existing Stage 4 Assets Audited Before Completion Pass
- **Terrain Source & Helpers (`WorldData/`):** Verified Copernicus GLO-30 tile `N11_00_E076_00` (`44,177,013` bytes, SHA-256 verified), `Nilgiris_Ooty_8km_2017x2017_height16.png`, and `build_nilgiris_heightmap.py`.
- **Sky & Weather Directors (`Content/TheWhisperingWilds/World/Environment/`):**
  - `BP_DayNightDirector` + `MPC_Environment` + `M_PP_NightGrade` exist and drive `SunLight` (solar/lunar arc with `18:00` twilight fix), `SkyLight` (`RealTimeCapture`), and `ExponentialHeightFog`.
  - `BP_WeatherDirector` smoothly interpolates 7 states (`0..6`) for `Rain`, `Wetness`, `Wind`, `Cloud`, `FogMul`, `SunMul`, `SkyMul` into `MPC_Environment`.
- **Vegetation (`Content/TheWhisperingWilds/World/Vegetation/`):**
  - 8 procedural multi-LOD proxy meshes (`SM_Veg_*_TEMP`, 5 LODs each, `Nanite=False`) and 3 PCG volumes (`PCG_Nilgiris_Forest`, `PCG_Nilgiris_Grassland`, `PCG_Nilgiris_GroundCover`).
- **Ambience (`Content/TheWhisperingWilds/World/Audio/Ambience/`):**
  - 3 looping ambient sound waves (`Amb_ForestLoop_TEMP`, `Amb_GrasslandWindLoop_TEMP`, `Amb_StreamLoop_TEMP`).

## 4. Audited Gaps Targeted for Stage 4 Completion
1. **Region Data Architecture:** Missing Unreal DataAssets / Blueprint struct schema (`BP_WorldRegionDefinition`, `DA_Region_*`) and full 9-archetype mapping in docs; typo in `TAMILINADU_WORLD_DESIGN.md` vs required `TAMILNADU_WORLD_DESIGN.md`.
2. **Landscape Material & Layers:** Landscape currently uses flat `M_TN_TerrainHeightRamp` instead of a 7-layer procedural Landscape Material (`Grass`, `Forest Soil`, `Rock`, `Mountain`, `Sand`, `Wetlands`, `Agricultural`) with slope/altitude/wetness blending. Missing repeatable `WorldData/Scripts/import_heightmap.py`.
3. **Data Layers:** Map `DataLayers` array is empty (`[]`) despite documented layer plan (`DL_Terrain`, `DL_Water`, `DL_Sky`, `DL_Vegetation`, `DL_RoadsSettlements`, `DL_Navigation`, `DL_Audio`).
4. **PCG Orientation, Culling & Lockstep Wind:** Trees lean perpendicular to terrain normals (`absolute_rotation = False`), `instance_start/end_cull_distance = 0`, `body_instance = NoCollision`, and `M_Veg_Wind_TEMP` sways without per-instance phase variation.
5. **Water System:** `Water` plugin is enabled, but `L_TN_TestRegion_Nilgiris` contains zero `WaterZone`, `WaterBodyLake`, or `WaterBodyRiver` actors (`Amb_StreamBed_TEMP` sits on dry terrain).
6. **Sky & Weather Polish:** Missing night star field visual, dynamic cloud coverage material link, rain Niagara particle emitter, and thunderstorm lightning/wind audio modulation.
7. **Roads, Bridges, Settlements & Navigation:** Missing modular road splines, river bridge, settlement outpost assembly, `NavMeshBoundsVolume`, and `WBP_WorldMap` overview UI (with fast travel locked).
