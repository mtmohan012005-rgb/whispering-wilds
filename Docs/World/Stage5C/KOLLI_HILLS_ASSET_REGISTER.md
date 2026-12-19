# Stage 5C — Kolli Hills & Eastern Ghats Asset Register

All dedicated Stage 5C assets live under `/Game/TheWhisperingWilds/World/KolliHills/` (plus curated Stage 5A/5B shared infrastructure under `/Game/TheWhisperingWilds/World/Environment/`, `/Game/TheWhisperingWilds/World/EnvironmentArt/`, `/Game/TheWhisperingWilds/World/Anamalai/`, and `/Game/TheWhisperingWilds/World/DataLayers/`). Zero Stage 4 `*_TEMP` placeholders are used, and zero prior region maps or assets (`L_WhisperingWilds`, `L_TN_TestRegion_Nilgiris`, `L_TN_WesternGhats`, `L_TN_Anamalai`) are altered or removed.

---

## 1. Kolli Hills Biome & Architectural Textures (`24` PBR PNGs + Packed DEM)

Source directory: `D:\TheWhisperingWilds\WorldData\Generated\KolliHills\Textures\` (`build_stage5c_kolli_textures.py`) + `D:\TheWhisperingWilds\WorldData\Derived\KolliHills_EasternGhats_8km_2017x2017_packed_rgba.png`.

| UE Asset Path | Resolution | Compression | sRGB | Role |
|---|---|---|---|---|
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KolliHills_HeightPacked` | `2017x2017` | `TC_VECTOR_DISPLACEMENTMAP` | `False` | Packed 16-bit Copernicus DEM heightmap (`TF_NEAREST`, `TMGS_NO_MIPMAPS`, `never_stream=True`) |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_RedLoam_Albedo` | `1024x1024` | `TC_DEFAULT` | `True` | Warm red ferralitic Eastern Ghats scrub & plateau soil |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_RedLoam_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Loam soil normal relief |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_Charnockite_Albedo` | `1024x1024` | `TC_DEFAULT` | `True` | Weathered banded Eastern Ghats charnockite cliff & iron oxide stone |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_Charnockite_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Banded cliff tangent normal |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_MontaneTurf_Albedo` | `1024x1024` | `TC_DEFAULT` | `True` | Upper plateau olive-emerald grass & shola sedge turf |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_MontaneTurf_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Turf micro-normal |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_DryDecidBark_Albedo` | `512x512` | `TC_DEFAULT` | `True` | Grey-brown furrowed silver-oak & dry deciduous bark |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_DryDecidBark_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Deciduous bark normal |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_JackfruitBark_Albedo` | `512x512` | `TC_DEFAULT` | `True` | Mottled lichen-flecked *Artocarpus heterophyllus* trunk bark |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_JackfruitBark_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Jackfruit bark normal |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_HillPlaster_Albedo` | `512x512` | `TC_DEFAULT` | `True` | Sun-warmed ochre & lime-washed Tamil hill-village plaster |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_HillPlaster_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Hand-troweled plaster wall normal |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_ChiseledStone_Albedo` | `512x512` | `TC_DEFAULT` | `True` | Dressed grey-buff sandstone & granite blocks for shrine mandapams & plinths |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_ChiseledStone_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Ashlar masonry normal |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_DryDecidLeaf_RGBA` | `512x512` | `TC_DEFAULT` | `True` | Warm olive-sage Eastern Ghats deciduous foliage card (edge-dilated alpha) |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_DryDecidLeaf_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Leaf card vein normal |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_CoffeeLeaf_RGBA` | `512x512` | `TC_DEFAULT` | `True` | Deep glossy shade-coffee branch cards with crimson-red cherry clusters |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_CoffeeLeaf_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Coffee foliage normal |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_JackfruitFoliage_RGBA` | `512x512` | `TC_DEFAULT` | `True` | Broad glossy green leaves & golden-olive jackfruit clusters |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_JackfruitFoliage_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Jackfruit leaf normal |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_ScrubThorns_RGBA` | `512x512` | `TC_DEFAULT` | `True` | Warm olive-ochre lower-foothill thorny acacia & dry scrub sprays |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_ScrubThorns_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Dry scrub foliage normal |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_CropMillet_RGBA` | `512x512` | `TC_DEFAULT` | `True` | Golden-green finger-millet & hill crop tufts |
| `/Game/TheWhisperingWilds/World/KolliHills/Textures/T_KHL_CropMillet_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Millet crop tuft normal |

---

## 2. Materials & Optimized Terrain Shader (`M_KHL_Landscape` + `14` Instances = `15` Materials)

| UE Asset Path | Parent / Type | Key Parameters / Optimizations |
|---|---|---|
| `/Game/TheWhisperingWilds/World/KolliHills/Materials/M_KHL_Landscape` | Base Material (`51` expressions, 5 samplers) | Elevation stratification (`ForestElevCm = 92,000.0` transitioning red scrub loam -> `85%` grassy plateau turf), steep charnockite rock mask (`VertexNormalWS.Z < 0.78`), macro anti-tiling, shoreline (`WaterLevelCm = 65600.0`), `MPC_Environment.Wetness` darkening (`0.65`) with wet roughness clamped to **`>= 0.68`** |
| `/Game/TheWhisperingWilds/World/KolliHills/Materials/MI_TN_KolliHills_Landscape` | `M_KHL_Landscape` | `WaterLevelCm = 65600.0`, `ForestElevCm = 92000.0` |
| `MI_KHL_DryDecidBark` / `MI_KHL_JackfruitBark` | `M_WG_OpaquePBR` | `BaseRoughness = 0.90` / `0.88` |
| `MI_KHL_AgriSoil` / `MI_KHL_HillPlaster` / `MI_KHL_ChiseledStone` | `M_WG_OpaquePBR` | Cultural hill village & crop mound materials (`BaseRoughness = 0.82–0.90`) |
| `MI_KHL_VillageTimber` / `MI_KHL_TerracottaRoof` | `M_WG_OpaquePBR` | Reused Stage 5A timber & Mangalore roof tiles tuned for rural houses & shandy stalls |
| `MI_KHL_CharnockiteCliff` | `M_WG_RockCliffPBR` | `T_KHL_Charnockite_*` with `T_KHL_MontaneTurf_Albedo` top cap |
| `MI_KHL_DryDecidLeaf` / `MI_KHL_JackfruitFoliage` / `MI_KHL_CoffeeBush` / `MI_KHL_DryScrub` / `MI_KHL_CropMillet` | `M_WG_FoliageMasked` | Subsurface & wind-sway foliage instances (`RoughnessVal = 0.46–0.60`, `WindAmpCm = 6.5–10.0`) |

---

## 3. Multi-LOD Kolli Hills StaticMeshes (`9` Meshes, `Nanite = False`)

Built in Z-up centimeters (`build_stage5c_kolli_meshes.py`), with aggressive early LOD screen thresholds (`[1.0, 0.24, 0.07]` / `[1.0, 0.18]`) for `Intel UHD Graphics` performance:

| Mesh Asset | LODs | Tris `[LOD0, LOD1, LOD2]` | Z Span (cm) | Collision Policy |
|---|---|---|---|---|
| `SM_KHL_DryDeciduous_A` | 3 | `[198, 110, 104]` | `-55.6 .. 1203.6` | Trunk blocking, leaf section non-blocking |
| `SM_KHL_JackfruitTree_A` | 3 | `[234, 110, 104]` | `-61.2 .. 1105.6` | Trunk blocking, leaf section non-blocking |
| `SM_KHL_CoffeeBush_A` | 3 | `[48, 16, 8]` | `-9.6 .. 165.8` | Non-blocking (`remove_collisions`) |
| `SM_KHL_DryScrub_A` | 3 | `[36, 8, 4]` | `-14.7 .. 145.8` | Non-blocking (`remove_collisions`) |
| `SM_KHL_CropPlot_A` | 3 | `[48, 20, 16]` | `-18.0 .. 106.2` | Non-blocking (`remove_collisions`) |
| `SM_KHL_EasternGhatsCliff_A` | 3 | `[126, 60, 24]` | `-191.3 .. 189.7` | `CTF_USE_COMPLEX_AS_SIMPLE` |
| `SM_KHL_HillHome_A` | 2 | `[124, 88]` | `-110.0 .. 398.0` | `CTF_USE_COMPLEX_AS_SIMPLE` (plinth & veranda walls) |
| `SM_KHL_MarketShandy` | 2 | `[148, 112]` | `-90.0 .. 315.0` | `CTF_USE_COMPLEX_AS_SIMPLE` (weekly shandy stall deck & roof) |
| `SM_KHL_VillageShrine` | 2 | `[132, 108]` | `-90.0 .. 412.0` | `CTF_USE_COMPLEX_AS_SIMPLE` (stepped stone mandapam) |

---

## 4. Regional Ambient Audio Beds (`22050 Hz` 16-bit Mono Seamless `10.0 s` Loops)

| UE Asset Path | Bytes | RMS | Role |
|---|---:|---:|---|
| `/Game/TheWhisperingWilds/World/KolliHills/Audio/Amb_KHL_EasternGhatsForest` | `441,044` | `0.1339` | Warm deciduous cicadas, foliage rustle & Eastern Ghats bird calls (`looping=True`) |
| `/Game/TheWhisperingWilds/World/KolliHills/Audio/Amb_KHL_GhatWindVillage` | `441,044` | `0.1085` | Escarpment ridge gusts with gentle distant bronze shrine bell chimes (`looping=True`) |
| `/Game/TheWhisperingWilds/World/KolliHills/Audio/Amb_KHL_GorgeCascade` | `441,044` | `0.1177` | Peryaaru gorge canyon waterfall rumble & stream flow (`looping=True`) |

---

## 5. UI Atlas, World Map & Curated Shared Reuse Without Duplication

- **Stage 5C World Map Atlas Texture:** `/Game/TheWhisperingWilds/UI/T_KHL_WorldMap_Atlas` (`1400×920`, `TC_EDITOR_ICON`, `TEXTUREGROUP_UI`, `TMGS_NO_MIPMAPS`, `sRGB=True`, source `WorldData/Derived/T_KHL_WorldMap_Atlas.png`, `SHA-256: 95416535496CF6799CA13E10F99077F0F9A884297FC50C3703AC26A10CD2A292`) integrated into `WBP_WorldMap` alongside `DA_Region_KolliHills` & `DA_WorldRegionRegistry`.
- **Weather & Sky:** `BP_DayNightDirector`, `BP_WeatherDirector`, `BP_WG_WeatherFX`, `MPC_Environment`, `M_PP_NightGrade`, `M_PP_Rain`, `NS_WG_RainSheet`, `NS_WG_WaterfallMist`, `SM_WG_NightSkyDome`
- **Landscape Flora & Infrastructure:** `SM_WG_SholaTree_A/B`, `SM_WG_Fern_A`, `SM_WG_GrassClump_A`, `SM_WG_FallenLog_A`, `SM_WG_DeadwoodSnag_A`, `SM_ANM_RainforestGiant_A`, `SM_ANM_DeciduousTree_A`, `SM_ANM_BambooClump_A`, `SM_ANM_PalmUndergrowth_A`, `SM_ANM_RiverReed_A`, `SM_ANM_RiverBoulder_A`, `SM_ANM_TimberStation`, `SM_WG_RoadSegment`, `SM_WG_TrailSegment`, `SM_WG_TimberBridge`, `SM_WG_WaterfallRibbon`, `SM_WG_WatchTower`, `SM_WG_MilestonePost`, `SM_WG_WoodenSignpost`, `SM_WG_CairnStones`
- **Navigation & Living World UI:** `BP_WorldPOIMarker`, `BP_WildlifeHabitatZone`, `DA_Region_KolliHills`, `DA_WorldRegionRegistry`, `WBP_WorldMap`, `BP_WorldMapController` (`66/66` validated assets cleanly via UE `EditorValidatorSubsystem`: `0` invalid, `0` warnings).
