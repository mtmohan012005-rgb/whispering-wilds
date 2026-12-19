# Kolli Hills & Eastern Ghats Biome & Wildlife Habitat Catalog — Stage 5C

- **Region:** `/Game/TheWhisperingWilds/Maps/L_TN_KolliHills` (`TN_KOLLI_HILLS`, `506.84–1,338.27 m`)
- **Asset Root:** `/Game/TheWhisperingWilds/World/KolliHills/` (plus curated Stage 5A/5B evergreen, shola, fern, bamboo, and river flora — excluding out-of-biome Western Ghats pines `SM_WG_Conifer_A` and tea bushes `SM_WG_TeaBush_A`)

---

## 1. Stratified Eastern Ghats & Kolli Hills Biomes (`9` Distinct `PCGGraph` Systems)

Unlike high-altitude Nilgiri pines or wet Western Ghats evergreen troughs, `L_TN_KolliHills` spans **dry Eastern Ghats red scrub foothills (`506–910 m`), steep charnockite cliffs, fertile shaded plateau plateaus (`980–1,200 m`), and cool southern upper shola ridges (`1,200–1,338 m`)**:

| Biome Zone | Elevation / Mask Rule | Terrain Shader Surface (`M_KHL_Landscape`) | Assigned Vegetation & Geology Meshes | Dedicated `PCGGraph` & Culling (`cm`) |
|---|---|---|---|---|
| **1. Lower Dry Scrub Foothills** | `< 91,000 cm` (`506–910 m`) | Warm red ferralitic loam (`T_KHL_RedLoam_*`) | `SM_KHL_DryScrub_A`, sparse `SM_KHL_DryDeciduous_A`, `SM_KHL_EasternGhatsCliff_A` | `PCG_KHL_LowerDryScrub` (`6,500–10,500` scrub; `20,000–34,000` trees) |
| **2. Dry-Moist Deciduous Forest** | `88,000–118,500 cm` | Red loam transitioning to grassy moss terrace | `SM_KHL_DryDeciduous_A`, `SM_ANM_DeciduousTree_A`, `SM_ANM_BambooClump_A`, `SM_WG_DeadwoodSnag_A` | `PCG_KHL_DeciduousForest` (`14,000–24,000` bamboo; `22,000–36,000` trees) |
| **3. Tropical Evergreen Ravines** | `102,000–125,000 cm` | Sheltered plateau loam + moss blend | `SM_ANM_RainforestGiant_A`, `SM_KHL_JackfruitTree_A`, `SM_ANM_PalmUndergrowth_A`, `SM_WG_Fern_A` | `PCG_KHL_EvergreenRavine` (`6,000–11,000` floor; `22,000–36,000` canopy) |
| **4. Shola-Like Upper Forest** | `118,500–133,800 cm` | Damp montane shola turf (`T_KHL_MontaneTurf_*`) | `SM_WG_SholaTree_A`, `SM_WG_SholaTree_B`, `SM_WG_Fern_A`, `SM_WG_FallenLog_A` | `PCG_KHL_UpperShola` (`6,000–12,500` floor; `22,000–35,000` shola) |
| **5. Mountain Grassland Crests** | `122,000–134,500 cm` | Wind-swept olive-gold montane grass ridge | `SM_WG_GrassClump_A`, `SM_KHL_EasternGhatsCliff_A`, `SM_ANM_RiverBoulder_A` | `PCG_KHL_MountainGrass` (`6,500–11,500` grass; `10,000–25,000` rock) |
| **6. Shaded Coffee Plantations `[FICTIONAL]`** | `104,000–122,500 cm` (NE Estate) | Plateau loam under high dappled canopy | `SM_KHL_CoffeeBush_A` (crimson-cherry bushes), shade `SM_KHL_DryDeciduous_A`, `SM_ANM_DeciduousTree_A` | `PCG_KHL_CoffeeShade` (`11,000–18,500` coffee [`10,590` inst]; `22,000–36,000` shade trees) |
| **7. Jackfruit & Agricultural Plots `[FICTIONAL]`** | `97,200–115,500 cm` (E. Valley & Village) | Mossy plateau loam ridges | `SM_KHL_JackfruitTree_A`, `SM_KHL_CropPlot_A` (millet/crops), `SM_KHL_CoffeeBush_A` | `PCG_KHL_AgriJackfruit` (`10,500–17,500` crops/coffee [`9,117` Malaiyoor, `7,477` Vellaiyoor]; `22,000–36,000` jackfruit) |
| **8. Steep Rocky Ridges & Escarpment Cliffs** | Slope-filtered walls (`51,000–129,000 cm`) | Banded weathered charnockite (`VertexNormal.Z < 0.78`) | `SM_KHL_EasternGhatsCliff_A`, `SM_ANM_RiverBoulder_A`, cliff-crevice `SM_KHL_DryScrub_A` | `PCG_KHL_RockyRidges` (`PCGNormalToDensity` `strength=1.0`, `PCGDensityFilter` `0.0–0.90`, `3,131` gorge / `2,305` W. escarpment) |
| **9. Riverbank & Check-Dam Vegetation** | `64,000–118,500 cm` (Water fringes) | Wet shoreline rock & silt apron | `SM_ANM_RiverReed_A`, `SM_ANM_RiverBoulder_A`, `SM_ANM_BambooClump_A`, `SM_WG_Fern_A` | `PCG_KHL_Riverbank` (`6,000–11,500` reeds/ferns; `14,000–24,000` bamboo; `7,960` CheckDam / `7,067` GorgePool) |

*Total verified across all `15` `PCGVolume`s: **`95,714` ISM instances**, `0` empty volumes (`PCG_KHL_WestFoothill_Scrub=8,425`, `PCG_KHL_MidSlope_Deciduous=4,501`, `PCG_KHL_SW_ElephantCorridor=4,467`, `PCG_KHL_NW_GorgeEvergreen=4,757`, `PCG_KHL_Central_SacredGrove=5,225`, `PCG_KHL_South_UpperShola=5,072`, `PCG_KHL_NE_SholaPocket=3,894`, `PCG_KHL_Seekupara_GrassCrest=11,726`).*

---

## 2. Geographically Grounded Wildlife Habitat Zones (`BP_WildlifeHabitatZone`)

Each `BP_WildlifeHabitatZone` encodes authentic Eastern Ghats / Kolli Hills species, habitat associations, diurnal/crepuscular/nocturnal rhythms, and zone radii as modular data foundations (no synthetic AI actors flooding the landscape):

| Habitat ID | Real Species & Tamil Name | Ecological Grounding in Eastern Ghats | Placement Biome & Elev (m) | Cycle |
|---|---|---|---|---|
| `HAB_KHL_IndianElephant` | Indian elephant (*இந்திய யானை*) | Intermittent SW/eastern dry-moist bamboo passage corridors | SW Deciduous & Bamboo (`~1,120–1,230 m`) | Crepuscular |
| `HAB_KHL_IndianGaur` | Indian gaur (*காட்டெருமை*) | Southern plateau upper shola edges & grass clearings | Upper Shola / Meadow (`~1,210–1,300 m`) | Crepuscular |
| `HAB_KHL_SambarDeer` | Sambar deer (*கடமான்*) | Check-dam riparian edges & east deciduous clearings | East Check-Dam Riparian (`~980–1,060 m`) | Dawn / Dusk |
| `HAB_KHL_WildBoar` | Wild boar (*காட்டுப் பன்றி*) | Agricultural crop borders & mixed scrub-deciduous ecotones | Scrub / Agri Fringe (`~1,040–1,140 m`) | Nocturnal |
| `HAB_KHL_Macaques` | Bonnet macaque (*குரங்கு*) | Eastern Ghats western cliff rims, roadside groves & Ghat canopy *(Eastern Ghats accurate species)* | Western Ghat Rim (`~920–1,120 m`) | Diurnal |
| `HAB_KHL_IndianGiantSquirrel` | Indian giant squirrel (*மலையணில்*) | Tall evergreen ravine & heritage jackfruit canopy | Plateau Evergreen Ravines (`~1,080–1,200 m`) | Diurnal |
| `HAB_KHL_NativeBirds` | Eastern Ghats native birds (*மலைப் பறவைகள்*) | Canyon cliffs, shola canopy & orchard avifauna (barbet, drongo, serpent eagle) | NW Gorge & Shola Rim (`~950–1,240 m`) | Diurnal |

---

## 3. Performance Optimization & Exclusion Rules

- **Cast-Shadow & Overdraw Control:** Dynamic shadows disabled on all high-frequency understory instances (`SM_KHL_CoffeeBush_A`, `SM_KHL_DryScrub_A`, `SM_KHL_CropPlot_A`, `SM_ANM_PalmUndergrowth_A`, `SM_ANM_RiverReed_A`, `SM_WG_Fern_A`, `SM_WG_GrassClump_A`); canopy trees switch to simplified LOD2 cards early (`[1.0, 0.24, 0.07]`). Four static-mesh village crop/coffee props (`Set_KHL_Malaiyoor_MarketPlot0`, `Set_KHL_Vellaiyoor_CropDemo0`, `Set_KHL_Coffee_SampleRow0/1`) also explicitly use `NoCollision`.
- **Exclusion Volumes (`PCGClearZone`):** All roads (`9 m` width), Ghat hairpins, forest trails (`4.75 m` radius), lakes/check-dam reservoir (`1.45×` rx/ry clearance), river channels, village plazas (`56×56 m` Malaiyoor, `42×42 m` Solakkadu Coffee Camp), and lookouts carry `NoCollision` `PCGClearZone` boxes subtracted automatically inside PCG graphs via `PCGDifference`.
