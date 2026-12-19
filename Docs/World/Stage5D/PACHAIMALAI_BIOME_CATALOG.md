# Stage 5D — Pachaimalai Hills Biome Catalog (`9` PCG Graphs, `15` Volumes, `108,222` Persisted Instances)

All Stage 5D ecosystems are segregated by Copernicus DEM elevation bands, normal-slope thresholds (`PCGNormalToDensity` -> `PCGDensityFilter`), and `PCGClearZone` exclusion masks around roads (`1,200 cm` width), trails (`850 cm` width), water bodies, and settlement courtyards (`293` road/water clear zones + `6` village pads).

---

## 1. Biome Graph Taxonomy (`9` Dedicated `PCGGraph` Assets)

| # | `PCGGraph` Asset (`/Game/TheWhisperingWilds/World/Pachaimalai/PCG/`) | Elevation Band (`cm` / `m`) | Surface Sampler (`ppsm`) | Primary Flora & Geological Composition |
|---|---|---|---|---|
| 1 | `PCG_PCM_LowerGreenScrub` | `22,500–56,000` (`225–560 m`) | `0.0046` | `SM_PCM_GreenScrub_A` (`w=145`, cull `70–110 m`, `shadow=False`), `SM_PCM_DryDeciduous_A` (`w=52`, `160–260 m`, `shadow=True`), `SM_PCM_GneissOutcrop_A` (`w=24`, `140–220 m`, `shadow=False`) |
| 2 | `PCG_PCM_DryDeciduous` | `42,000–81,000` (`420–810 m`) | `0.0021` | `SM_PCM_DryDeciduous_A` (`w=135`, `175–280 m`, `shadow=True`), `SM_ANM_BambooClump_A` (`w=45`, `110–190 m`), `SM_PCM_GreenScrub_A` (`w=45`), `SM_WG_DeadwoodSnag_A` (`w=12`) |
| 3 | `PCG_PCM_SalMoistForest` | `66,000–96,000` (`660–960 m`) | `0.0022` | `SM_PCM_SalTree_A` (`w=125`, `175–280 m`, `shadow=True`), `SM_PCM_DryDeciduous_A` (`w=55`, `170–270 m`, `shadow=True`), `SM_WG_Fern_A` (`w=65`), `SM_WG_FallenLog_A` (`w=14`) |
| 4 | `PCG_PCM_HillGrasslands` | `86,000–107,500` (`860–1,075 m`) | `0.0058` | `SM_WG_GrassClump_A` (`w=165`, `65–115 m`), `SM_PCM_GreenScrub_A` (`w=55`), `SM_PCM_SalTree_A` (`w=28`, wind-stunted shola pockets, `shadow=True`), `SM_PCM_GneissOutcrop_A` (`w=34`) |
| 5 | `PCG_PCM_RockyGneissRidges` | `22,500–104,000` (Steep slopes only) | `0.0022` | `PCG_PCM_GneissOutcrop_A` (`w=115`, `160–260 m`), `SM_ANM_RiverBoulder_A` (`w=75`, `110–180 m`), `SM_PCM_GreenScrub_A` (`w=42`) |
| 6 | `PCG_PCM_RiverbankKoraiyar` | `22,500–84,000` (`225–840 m`) | `0.0046` | `SM_ANM_RiverReed_A` (`w=130`, `60–105 m`), `SM_ANM_RiverBoulder_A` (`w=75`, `110–185 m`), `SM_ANM_BambooClump_A` (`w=50`), `SM_PCM_GreenScrub_A` (`w=45`) |
| 7 | `PCG_PCM_TapiocaMillets` | `69,000–91,000` (`690–910 m`) | `0.0040` | `SM_PCM_TapiocaPlot_A` (`w=155`, `80–135 m`, `NoCollision`), `SM_PCM_CashewOrchard_A` (`w=45`, `shadow=True`), `SM_PCM_JackfruitTree_A` (`w=35`, `shadow=True`), `SM_PCM_GreenScrub_A` (`w=40`) |
| 8 | `PCG_PCM_JackfruitCashewOrchards` | `66,000–89,500` (`660–895 m`) | `0.0042` | `SM_PCM_JackfruitTree_A` (`w=78`, `175–280 m`, `shadow=True`), `SM_PCM_CashewOrchard_A` (`w=72`, `150–240 m`, `shadow=True`), `SM_PCM_TapiocaPlot_A` (`w=62`), `SM_PCM_GreenScrub_A` (`w=55`) |
| 9 | `PCG_PCM_ForestClearings` | `69,500–98,000` (`695–980 m`) | `0.0048` | `SM_WG_GrassClump_A` (`w=125`, `60–105 m`), `SM_WG_Fern_A` (`w=70`), `SM_PCM_SalTree_A` (`w=30`, `shadow=True`) |

---

## 2. Final Persisted `15` `PCGVolume` Distribution (`0` Empty Volumes)

Verified by `verify_pachaimalai_persistence.py` after fresh Unreal Engine `5.8.4` restart (`regenerated_instances_during_check: 0`):

| # | `PCGVolume` Label | Assigned Graph | Extent (`m`, XYZ scale center) | Persisted Instances |
|---|---|---|---|---:|
| 1 | `PCG_PCM_TuraiyurFoothill_Scrub` | `PCG_PCM_LowerGreenScrub` | `1300 × 1350 × 550` (`-3300, +2650`) | `6,709` |
| 2 | `PCG_PCM_WestGhat_Deciduous` | `PCG_PCM_DryDeciduous` | `1600 × 1600 × 600` (`-2450, +1650`) | `4,792` |
| 3 | `PCG_PCM_WestFlank_Cliffs` | `PCG_PCM_RockyGneissRidges` | `1450 × 1750 × 700` (`-2750, +750`) | `1,112` |
| 4 | `PCG_PCM_KoraiyarGorge_Cliffs` | `PCG_PCM_RockyGneissRidges` | `1400 × 1450 × 750` (`+1650, -1550`) | `2,693` |
| 5 | `PCG_PCM_KoraiyarPool_Riparian` | `PCG_PCM_RiverbankKoraiyar` | `1150 × 1150 × 550` (`+2140, -1780`) | `5,372` |
| 6 | `PCG_PCM_VeeraRamar_Riparian` | `PCG_PCM_RiverbankKoraiyar` | `1250 × 1200 × 500` (`+3240, -1660`) | `6,380` |
| 7 | `PCG_PCM_NorthPlateau_Clearing` | `PCG_PCM_ForestClearings` | `1600 × 1550 × 520` (`-512, -1152`) | `11,565` |
| 8 | `PCG_PCM_Pachaiyoor_Orchards` | `PCG_PCM_JackfruitCashewOrchards` | `1650 × 1650 × 520` (`-950, +950`) | `10,922` |
| 9 | `PCG_PCM_Kombaiyoor_Tapioca` | `PCG_PCM_TapiocaMillets` | `1550 × 1550 × 520` (`-832, +2368`) | `9,335` |
| 10 | `PCG_PCM_CentralPlateau_SalForest` | `PCG_PCM_SalMoistForest` | `1650 × 1650 × 550` (`-2100, -450`) | `5,917` |
| 11 | `PCG_PCM_NW_SalMassif` | `PCG_PCM_SalMoistForest` | `1650 × 1600 × 600` (`-1750, -2550`) | `5,567` |
| 12 | `PCG_PCM_EastPlateau_Deciduous` | `PCG_PCM_DryDeciduous` | `1650 × 1650 × 550` (`+850, +350`) | `5,584` |
| 13 | `PCG_PCM_SE_Foothill_Scrub` | `PCG_PCM_LowerGreenScrub` | `1650 × 1650 × 550` (`+2750, -1150`) | `11,068` |
| 14 | `PCG_PCM_PachaiPeak_GrassCrest` | `PCG_PCM_HillGrasslands` | `1550 × 1550 × 600` (`-2512, -3712`) | `9,682` |
| 15 | `PCG_PCM_SouthCrest_Grass` | `PCG_PCM_HillGrasslands` | `1450 × 1400 × 550` (`+688, +2688`) | `11,524` |
| **Total** | **15 `PCGVolume` Actors** | **9 Distinct `PCGGraph`s** | **Zero Empty Volumes** | **`108,222`** |

---

## 3. Wildlife Habitat Zones (`7` `BP_WildlifeHabitatZone` Actors)

| Habitat ID | Species (English / Tamil) | Biome & Elevation Context | Radius (`m`) | Activity Cycle |
|---|---|---|---:|---|
| `HAB_PCM_IndianGaur` | Indian Gaur / காட்டெருமை | `UpperSalMeadowClearing` (`NW Sal Massif`) | `300` | `Crepuscular` |
| `HAB_PCM_SpottedDeer` | Spotted Deer (Chital) / புள்ளிமான் | `NorthPlateauStreamClearing` (`720.6 m`) | `260` | `DawnDusk` |
| `HAB_PCM_SambarDeer` | Sambar Deer / கடமான் | `EasternSlopeDeciduous` | `260` | `DawnDusk` |
| `HAB_PCM_WildBoar` | Wild Boar / காட்டுப் பன்றி | `TapiocaOrchardForestEdge` | `240` | `Nocturnal` |
| `HAB_PCM_BonnetMacaque` | Bonnet Macaque / குல்லாய் குரங்கு | `GhatEscarpmentCanopy` | `240` | `Diurnal` |
| `HAB_PCM_SlenderLoris` | Slender Loris / தேவாங்கு | `NocturnalFoothillScrubCanopy` | `220` | `Nocturnal` |
| `HAB_PCM_YellowThroatedBulbul` | Yellow-throated Bulbul & Hill Birds / மஞ்சள் தொண்டை சின்னான் / பறவைகள் | `GneissGorgeScrubAvifauna` | `280` | `Diurnal` |
