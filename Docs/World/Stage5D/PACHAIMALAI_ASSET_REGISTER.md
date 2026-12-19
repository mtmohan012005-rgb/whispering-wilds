# Stage 5D — Pachaimalai Hills Asset Register (`70` Subfolder + Map / UI / Registry Assets)

All dedicated Pachaimalai content resides cleanly under `/Game/TheWhisperingWilds/World/Pachaimalai/` (`70` `.uasset`s across Textures, Materials, Meshes, Audio, and PCG) plus `L_TN_Pachaimalai.umap`, `L_TN_Pachaimalai_HLOD0_Instancing.uasset`, `DA_Region_Pachaimalai.uasset`, `T_PCM_WorldMap_Atlas.uasset`, `4` regional DataLayers, and shared Stage 5A–5C systems. Zero legacy Stage 4 `*_TEMP` assets are referenced, and zero existing Stage 4/5A/5B/5C maps or startup sequences are broken.

---

## 1. Textures (`30` Generated PBR PNGs + Packed DEM + `T_PCM_WorldMap_Atlas` = `32`)

- **PBR Source Folder:** `D:\TheWhisperingWilds\WorldData\Generated\Pachaimalai\Textures\` (`30` files: albedo/RGBA & normal maps generated deterministically via `build_stage5d_pachaimalai_textures.py`) -> `/Game/TheWhisperingWilds/World/Pachaimalai/Textures/` (`31` `.uasset`s including `T_Pachaimalai_HeightPacked`).
- **World Terrain Surfaces:** `T_PCM_EmeraldTurf_*`, `T_PCM_ValleyLoam_*`, `T_PCM_GraniteGneiss_*`, plus `T_Pachaimalai_HeightPacked` (`2017 × 2017` packed Copernicus GLO-30 DEM heightmap).
- **Bark & Foliage Cards:** `T_PCM_SalBark_*`, `T_PCM_SalCanopy_*`, `T_PCM_DecidBark_*`, `T_PCM_DecidLeaf_*`, `T_PCM_JackfruitBark_*`, `T_PCM_JackfruitLeaf_*`, `T_PCM_CashewLeaf_*`, `T_PCM_TapiocaLeaf_*`, `T_PCM_GreenScrub_*`.
- **Village Cultural Surfaces:** `T_PCM_MudPlaster_*`, `T_PCM_BambooThatch_*`, `T_PCM_GneissStone_*`.
- **UI Atlas:** `/Game/TheWhisperingWilds/UI/T_PCM_WorldMap_Atlas` (`1400 × 920` `.uasset` `670,392 B`, imported cleanly in isolation from `T_PCM_WorldMap_Atlas.png`).

---

## 2. Materials (`1` Master Landscape Shader + `16` Material Instances = `17`)

| UE Asset (`/Game/TheWhisperingWilds/World/Pachaimalai/Materials/`) | Parent | Notes |
|---|---|---|
| `M_PCM_Landscape` | Base Material | `76` material expressions; valley loam (`ForestElevCm=23,200`) blending smoothly to macro-varied emerald turf (`0.000095` ramp) + granitic gneiss cliff mask (`VertexNormalWS.Z < 0.78`) + `WaterLevelCm=24,400` + `MPC_Environment.Wetness` response (`Roughness >= 0.68`) |
| `MI_TN_Pachaimalai_Landscape` | `M_PCM_Landscape` | Regional instance applied to `L_TN_Pachaimalai` (`WaterLevelCm = 24,400.0`, `ForestElevCm = 23,200.0`) |
| `MI_PCM_SalBark`, `MI_PCM_DecidBark`, `MI_PCM_JackfruitBark` | `M_WG_OpaquePBR` | Bark instances (`BaseRoughness = 0.88–0.90`) |
| `MI_PCM_AgriLoam`, `MI_PCM_MudPlaster`, `MI_PCM_GneissStone`, `MI_PCM_BambooThatch`, `MI_PCM_VillageTimber` | `M_WG_OpaquePBR` | Village architecture & agricultural plot soil (`BaseRoughness = 0.78–0.90`) |
| `MI_PCM_GneissOutcrop` | `M_WG_RockCliffPBR` | Granitic gneiss cliff body with emerald turf moss cap |
| `MI_PCM_SalCanopy`, `MI_PCM_DecidLeaf`, `MI_PCM_JackfruitFoliage`, `MI_PCM_CashewOrchard`, `MI_PCM_TapiocaCrop`, `MI_PCM_GreenScrub` | `M_WG_FoliageMasked` | Foliage wind sway (`6.5–9.5 cm`) & subsurface instances (`RoughnessVal = 0.48–0.58`) |

---

## 3. Custom Multi-LOD Static Meshes (`10` `.uasset`s, `Nanite = False`)

Source OBJs: `D:\TheWhisperingWilds\WorldData\Generated\Pachaimalai\Meshes\` (`28` files: `27` LOD OBJs + `pachaimalai_meshes_manifest.json`).

| UE Mesh (`/Game/TheWhisperingWilds/World/Pachaimalai/Meshes/`) | LODs | Triangle Budget `[LOD0, LOD1, LOD2]` | Collision Mode | Role |
|---|---:|---|---|---|
| `SM_PCM_SalTree_A` | `3` | `[198, 110, 104]` | Trunk solid / leaves `NoCollision` | Sal & moist plateau tree |
| `SM_PCM_DryDeciduous_A` | `3` | `[198, 110, 104]` | Trunk solid / leaves `NoCollision` | Eastern Ghats dry-deciduous tree |
| `SM_PCM_JackfruitTree_A` | `3` | `[234, 110, 104]` | Trunk solid / leaves `NoCollision` | *Artocarpus heterophyllus* orchard/sacred tree |
| `SM_PCM_CashewOrchard_A` | `3` | `[132, 100, 80]` | Trunk solid / leaves `NoCollision` | Hill plantation cashew tree |
| `SM_PCM_TapiocaPlot_A` | `3` | `[48, 20, 16]` | `NoCollision` (all sections) | Terraced cassava (*maravalli*) agricultural bed |
| `SM_PCM_GreenScrub_A` | `3` | `[36, 8, 4]` | `NoCollision` (all sections) | Hill evergreen scrub bush |
| `SM_PCM_GneissOutcrop_A` | `3` | `[126, 60, 24]` | `CTF_UseComplexAsSimple` | Granitic gneiss cliff/ridge formation |
| `SM_PCM_MalayaliHut_A` | `2` | `[126, 90]` | `CTF_UseComplexAsSimple` | Plastered hill veranda house |
| `SM_PCM_EcoPavilion` | `2` | `[138, 114]` | `CTF_UseComplexAsSimple` | Bamboo-thatch eco-outpost shelter |
| `SM_PCM_ForestPillarShrine` | `2` | `[132, 108]` | `CTF_UseComplexAsSimple` | Stone-pillar village/forest shrine |

---

## 4. Regional Audio (`3`), PCG Graphs (`9`), Data Layers (`4`), World Data & Shared Reused Assets

- **Regional Audio (`3` SoundWaves, `441,044 B` source WAVs under `WorldData/Generated/Audio/`):** `Amb_PCM_PachaiForestChorus`, `Amb_PCM_MonsoonRidgeWind`, `Amb_PCM_KoraiyarCascade`.
- **Regional PCG Graphs (`9`):** Listed completely in `Docs/World/Stage5D/PACHAIMALAI_BIOME_CATALOG.md`.
- **Map, DataLayers & World Data:** `/Game/TheWhisperingWilds/Maps/L_TN_Pachaimalai` (`13,160 B`), `L_TN_Pachaimalai_HLOD0_Instancing` (`1,641 B`), `1,449` ExternalActors under `Content/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_Pachaimalai/`, `DA_Region_Pachaimalai` (`4,294 B`), `DL_PCM_TuraiyurFoothills`, `DL_PCM_KoraiyarGorgeFalls`, `DL_PCM_PachaiyoorPlateau`, `DL_PCM_PachaiPeakShola`.
- **Shared Assets Extended/Reused Cleanly:** `DA_WorldRegionRegistry` & `WBP_WorldMap` (updated for 4 playable Tamil Nadu regions), `BP_WorldMapController`, `BP_DayNightDirector`, `BP_WeatherDirector`, `BP_WG_WeatherFX`, `BP_WorldPOIMarker`, `BP_WildlifeHabitatZone`, plus shared Stage 5A/5B flora/road/bridge/water/VFX meshes (`SM_WG_RoadSegment`, `SM_WG_TrailSegment`, `SM_WG_TimberBridge`, `SM_WG_WaterfallRibbon`, `SM_WG_WatchTower`, `SM_WG_GrassClump_A`, `SM_WG_Fern_A`, `SM_WG_FallenLog_A`, `SM_WG_DeadwoodSnag_A`, `SM_ANM_BambooClump_A`, `SM_ANM_RiverBoulder_A`, `SM_ANM_RiverReed_A`, `SM_ANM_TimberStation`, `NS_WG_WaterfallMist`).
