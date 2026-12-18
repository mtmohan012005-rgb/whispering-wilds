# Stage 5B — Anamalai Asset Register

All assets below were generated specifically for `L_TN_Anamalai` under `/Game/TheWhisperingWilds/World/Anamalai/` (plus verified Stage 5A shared infrastructure in `/Game/TheWhisperingWilds/World/Environment/`, `/Game/TheWhisperingWilds/World/EnvironmentArt/`, and `/Game/TheWhisperingWilds/World/DataLayers/`). Zero Stage 4 `*_TEMP` placeholders were used for final Anamalai vegetation or terrain, and zero Stage 5A `L_TN_WesternGhats` / `L_TN_TestRegion_Nilgiris` / `L_WhisperingWilds` assets were altered.

---

## 1. Anamalai Biome Textures (22 Biome PNGs + Packed DEM)

Source directory: `D:\TheWhisperingWilds\WorldData\Generated\Anamalai\Textures\` (generated via FFT spectral periodic noise and vectorized toroidal Voronoi cracks in `WorldData/Scripts/build_stage5b_anamalai_textures.py`) and `D:\TheWhisperingWilds\WorldData\Derived\Anamalai_Valparai_8km_2017x2017_packed_rgba.png`.

| UE Asset Path | Resolution | Compression | sRGB | Role |
|---|---|---|---|---|
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_Anamalai_HeightPacked` | `2017x2017` | `TC_VECTOR_DISPLACEMENTMAP` | `False` | Packed 16-bit Copernicus DEM heightmap (`TF_NEAREST`, `TMGS_NO_MIPMAPS`) |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_GrassHillsTurf_Albedo` | `1024x1024` | `TC_DEFAULT` | `True` | Montane Grass Hills emerald-gold sedge & shola turf |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_GrassHillsTurf_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Turf micro-normal relief |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_HumusLoam_Albedo` | `1024x1024` | `TC_DEFAULT` | `True` | Dark moist rainforest humus, leaf litter & laterite pebble soil |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_HumusLoam_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Forest loam normal relief |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_WetGneiss_Albedo` | `1024x1024` | `TC_DEFAULT` | `True` | Dark Anamalai hornblende-gneiss cliff stone with damp moss patches |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_WetGneiss_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Banded gneiss cliff tangent normal map |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_RainforestBark_Albedo` | `512x512` | `TC_DEFAULT` | `True` | Moss & lichen-flecked evergreen canopy trunk bark |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_RainforestBark_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Evergreen buttress bark normal map |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_TeakBark_Albedo` | `512x512` | `TC_DEFAULT` | `True` | Furrowed moist-deciduous Teak / *Terminalia* bark |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_TeakBark_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Furrowed Teak bark normal map |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_BambooCulm_Albedo` | `512x512` | `TC_DEFAULT` | `True` | Olive-gold segmented bamboo stems with nodal rings |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_BambooCulm_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Segmented bamboo culm normal map |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_StationTimber_Albedo` | `512x512` | `TC_DEFAULT` | `True` | Oiled monsoon teak planks for raised forestry station |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_StationTimber_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Timber plank relief normal |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_EvergreenLeaf_RGBA` | `512x512` | `TC_DEFAULT` | `True` | Glossy deep-emerald drip-tip rainforest foliage cards (edge-dilated alpha) |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_EvergreenLeaf_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Evergreen leaf vein normal |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_DeciduousLeaf_RGBA` | `512x512` | `TC_DEFAULT` | `True` | Broad serrated olive-emerald Teak / Rosewood leaf cards |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_DeciduousLeaf_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Deciduous leaf vein normal |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_BambooLeaf_RGBA` | `512x512` | `TC_DEFAULT` | `True` | Slender radiating bamboo & *Pandanus* lance leaf cards |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_BambooLeaf_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Bamboo blade normal |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_PalmUndergrowth_RGBA` | `512x512` | `TC_DEFAULT` | `True` | Broad tropical wild-banana / cardamom / rattan frond cards |
| `/Game/TheWhisperingWilds/World/Anamalai/Textures/T_ANM_PalmUndergrowth_Normal` | `512x512` | `TC_NORMALMAP` | `False` | Tropical frond normal |

---

## 2. Materials & Optimized Terrain Shader (`M_ANM_Landscape` + 14 Instances = 15 Materials)

| UE Asset Path | Parent / Type | Key Parameters / Optimizations |
|---|---|---|
| `/Game/TheWhisperingWilds/World/Anamalai/Materials/M_ANM_Landscape` | Base Material (`94` expressions, 5 samplers) | Altitude (`WaterLevelCm`, `ForestElevCm`), slope (`VertexNormalWS.Z < 0.76`), macro anti-tiling, `45%` valley-floor turf moss blend into humus loam below `ForestElevCm` (`c_valley_moss = 0.45`), `MPC_Environment.Wetness` darkening `c_wet_d = 0.62`, and wet roughness clamped to **`>= 0.66` (`c_wet_r = 0.66`)** to eliminate integrated-GPU SSR glare |
| `/Game/TheWhisperingWilds/World/Anamalai/Materials/MI_TN_Anamalai_Landscape` | `M_ANM_Landscape` | `WaterLevelCm = 99600.0`, `ForestElevCm = 123000.0` |
| `/Game/TheWhisperingWilds/World/Anamalai/Materials/MI_ANM_RainforestBark` | `M_WG_OpaquePBR` | `T_ANM_RainforestBark_*`, `BaseRoughness = 0.88` |
| `/Game/TheWhisperingWilds/World/Anamalai/Materials/MI_ANM_TeakBark` | `M_WG_OpaquePBR` | `T_ANM_TeakBark_*`, `BaseRoughness = 0.88` |
| `/Game/TheWhisperingWilds/World/Anamalai/Materials/MI_ANM_BambooCulm` | `M_WG_OpaquePBR` | `T_ANM_BambooCulm_*`, `BaseRoughness = 0.56` |
| `/Game/TheWhisperingWilds/World/Anamalai/Materials/MI_ANM_StationTimber` | `M_WG_OpaquePBR` | `T_ANM_StationTimber_*`, `BaseRoughness = 0.78` |
| `/Game/TheWhisperingWilds/World/Anamalai/Materials/MI_ANM_StationRoof` | `M_WG_OpaquePBR` | Slate-tinted `T_ANM_WetGneiss_*`, `UVTile = 1.5`, `BaseRoughness = 0.74` |
| `/Game/TheWhisperingWilds/World/Anamalai/Materials/MI_ANM_StationStone` | `M_WG_RockCliffPBR` | `T_ANM_WetGneiss_*` + `T_ANM_HumusLoam_Albedo` top cap |
| `/Game/TheWhisperingWilds/World/Anamalai/Materials/MI_ANM_MossCliff` | `M_WG_RockCliffPBR` | `T_ANM_WetGneiss_*` + `T_ANM_GrassHillsTurf_Albedo` moss cap |
| `/Game/TheWhisperingWilds/World/Anamalai/Materials/MI_ANM_RiverBoulder` | `M_WG_RockCliffPBR` | `T_ANM_WetGneiss_*` + `T_ANM_HumusLoam_Albedo` |
| `/Game/TheWhisperingWilds/World/Anamalai/Materials/MI_ANM_EvergreenLeaf` | `M_WG_FoliageMasked` | `T_ANM_EvergreenLeaf_*`, `RoughnessVal = 0.48`, `WindAmpCm = 7.5`, `SubsurfaceMul = 0.38` |
| `/Game/TheWhisperingWilds/World/Anamalai/Materials/MI_ANM_DeciduousLeaf` | `M_WG_FoliageMasked` | `T_ANM_DeciduousLeaf_*`, `RoughnessVal = 0.54`, `WindAmpCm = 8.5`, `SubsurfaceMul = 0.42` |
| `/Game/TheWhisperingWilds/World/Anamalai/Materials/MI_ANM_BambooLeaf` | `M_WG_FoliageMasked` | `T_ANM_BambooLeaf_*`, `RoughnessVal = 0.52`, `WindAmpCm = 12.0`, `SubsurfaceMul = 0.40` |
| `/Game/TheWhisperingWilds/World/Anamalai/Materials/MI_ANM_PalmUndergrowth` | `M_WG_FoliageMasked` | `T_ANM_PalmUndergrowth_*`, `RoughnessVal = 0.48`, `WindAmpCm = 9.5`, `SubsurfaceMul = 0.44` |
| `/Game/TheWhisperingWilds/World/Anamalai/Materials/MI_ANM_RiverReed` | `M_WG_FoliageMasked` | `T_ANM_BambooLeaf_*`, `RoughnessVal = 0.55`, `WindAmpCm = 11.0`, `SubsurfaceMul = 0.38` |

---

## 3. Multi-LOD Anamalai StaticMeshes (`Nanite = False`)

All 8 meshes built in Z-up centimeters (`WorldData/Scripts/build_stage5b_anamalai_meshes.py`), verified on import (`import_stage5b_anamalai_assets.py`):

| Mesh Asset | LOD Count | Tris `[LOD0, LOD1, LOD2]` | Z Span (cm) | Material Slots | Collision Policy |
|---|---|---|---|---|---|
| `SM_ANM_RainforestGiant_A` | 3 (`1.0 / 0.28 / 0.09`) | `[1256, 292, 184]` | `-70.4 .. 1978.8` | `bark`, `leaf` | Trunk (`bark`) blocking, foliage (`leaf`) disabled |
| `SM_ANM_DeciduousTree_A` | 3 (`1.0 / 0.28 / 0.09`) | `[868, 280, 168]` | `-51.7 .. 1548.2` | `bark`, `leaf` | Trunk (`bark`) blocking, foliage (`leaf`) disabled |
| `SM_ANM_BambooClump_A` | 3 (`1.0 / 0.28 / 0.09`) | `[1080, 288, 160]` | `-36.1 .. 1038.9` | `culm`, `leaf` | Culm (`culm`) blocking, foliage (`leaf`) disabled |
| `SM_ANM_PalmUndergrowth_A` | 3 (`1.0 / 0.28 / 0.09`) | `[120, 56, 32]` | `-14.0 .. 122.0` | `frond` | Non-blocking (`remove_collisions` + section disabled) |
| `SM_ANM_RiverReed_A` | 3 (`1.0 / 0.28 / 0.09`) | `[84, 40, 24]` | `-42.0 .. 195.6` | `reed` | Non-blocking (`remove_collisions` + section disabled) |
| `SM_ANM_MossCliff_A` | 3 (`1.0 / 0.28 / 0.09`) | `[256, 86, 30]` | `-177.1 .. 223.4` | `rock` | `CTF_USE_COMPLEX_AS_SIMPLE` |
| `SM_ANM_RiverBoulder_A` | 3 (`1.0 / 0.28 / 0.09`) | `[126, 84, 30]` | `-89.4 .. 83.6` | `rock` | `CTF_USE_COMPLEX_AS_SIMPLE` |
| `SM_ANM_TimberStation` | 2 (`1.0 / 0.20`) | `[384, 348]` | `-120.0 .. 530.0` | `stone`, `timber`, `roof` | `CTF_USE_COMPLEX_AS_SIMPLE` (walkable piers/stairs/deck) |

---

## 4. Regional Ambient Audio Beds (`22050 Hz` 16-bit Mono Seamless Loops)

| UE Asset Path | Duration | RMS | Role |
|---|---|---|---|
| `/Game/TheWhisperingWilds/World/Anamalai/Audio/Amb_ANM_RainforestChorus` | `10.0 s` | `0.151` | Humid rainforest canopy wind, cicada shimmer & distant bird/hornbill calls (`looping=True`) |
| `/Game/TheWhisperingWilds/World/Anamalai/Audio/Amb_ANM_MonsoonRiver` | `10.0 s` | `0.134` | Sholayar gorge waterfall & Valparai stream turbulent surge (`looping=True`) |
| `/Game/TheWhisperingWilds/World/Anamalai/Audio/Amb_ANM_ForestWind` | `10.0 s` | `0.103` | Grass Hills montane gust swells & bamboo culm creaks (`looping=True`) |

---

## 5. Reused Shared Stage 5A Infrastructure (Referenced Without Modification)

- Sky/Weather Directors & FX: `BP_DayNightDirector`, `BP_WeatherDirector`, `BP_WG_WeatherFX`, `MPC_Environment`, `M_PP_NightGrade`, `M_PP_Rain`, `NS_WG_RainSheet`, `NS_WG_WaterfallMist`, `SM_WG_NightSkyDome`
- Water & Infrastructure Meshes: `SM_WG_RoadSegment`, `SM_WG_TrailSegment`, `SM_WG_TimberBridge`, `SM_WG_WaterfallRibbon`, `SM_WG_WatchTower`, `SM_WG_HamletCottage` (reference only / kept in Western Ghats; Kadamparai Ridge uses curated highland shelters/timber stations), `SM_WG_WoodenSignpost`, `SM_WG_MilestonePost`, `SM_WG_CairnStones`, `SM_WG_FallenLog_A`, `SM_WG_DeadwoodSnag_A`
- Living World & UI Framework: `BP_WorldPOIMarker`, `BP_WildlifeHabitatZone`, `DA_Region_Anamalai`, `DA_WorldRegionRegistry`, `WBP_WorldMap`, `BP_WorldMapController`

---

## 6. Stage 5B PCG Graphs & Populated Volumes (`56` Total Assets Under `/Game/TheWhisperingWilds/World/Anamalai/`)

Asset inventory count verified via `EditorAssetLibrary.list_assets('/Game/TheWhisperingWilds/World/Anamalai', recursive=True)` = **`56`** assets (`23` textures incl. `T_Anamalai_HeightPacked`, `15` materials = `M_ANM_Landscape` + `14` MaterialInstances, `8` meshes, `3` audio waves, `7` `PCGGraph`s; plus `/Game/TheWhisperingWilds/UI/T_ANM_WorldMap_Atlas` under `UI/`). All `13` `PCGVolume` actors generated cleanly with **`122,147`** total ISM instances (`0` empty volumes):

| `PCGGraph` Asset | `PCGVolume` Actors (`13` total) | Populated ISM Instances |
|---|---|---:|
| `/Game/TheWhisperingWilds/World/Anamalai/PCG/PCG_ANM_TropicalEvergreen` | `PCG_ANM_Valparai_Evergreen`, `PCG_ANM_Sholayar_Evergreen`, `PCG_ANM_Kadamparai_Evergreen` | `6,515 + 7,068 + 5,922 = 19,505` |
| `/Game/TheWhisperingWilds/World/Anamalai/PCG/PCG_ANM_Undergrowth` | `PCG_ANM_Valparai_Understory`, `PCG_ANM_Topslip_Understory`, `PCG_ANM_Kadamparai_Under` | `14,203 + 12,625 + 10,816 = 37,644` |
| `/Game/TheWhisperingWilds/World/Anamalai/PCG/PCG_ANM_RiparianBank` | `PCG_ANM_Gorge_Riparian`, `PCG_ANM_Sholayar_Riparian`, `PCG_ANM_EastValley_Riparian` | `15,081 + 12,576 + 15,908 = 43,565` |
| `/Game/TheWhisperingWilds/World/Anamalai/PCG/PCG_ANM_MoistDeciduous` | `PCG_ANM_Topslip_Deciduous` | `6,181` |
| `/Game/TheWhisperingWilds/World/Anamalai/PCG/PCG_ANM_ValleyEstate` | `PCG_ANM_Valparai_Estate` | `3,855` |
| `/Game/TheWhisperingWilds/World/Anamalai/PCG/PCG_ANM_MontaneShola` | `PCG_ANM_GrassHills_Montane` | `3,722` |
| `/Game/TheWhisperingWilds/World/Anamalai/PCG/PCG_ANM_GrassHills` | `PCG_ANM_GrassHills_Crest` | `7,675` |
| **Total Across `L_TN_Anamalai`** | **`13` `PCGVolume`s (`0` zero-count)** | **`122,147`** |
