# Anamalai Biome & Wildlife Habitat Catalog — Stage 5B

- **Region:** `/Game/TheWhisperingWilds/Maps/L_TN_Anamalai` (`TN_ANAMALAI`, `733.33–1,650.32 m`)
- **Asset Root:** `/Game/TheWhisperingWilds/World/Anamalai/` (plus curated reuse of compatible Nilgiri/Western Ghats flora & debris without mismatched dry pines or Ooty road signage)

---

## 1. Distinct Anamalai Biome Strata (`7` Ecological Zones)

Unlike high-elevation Ooty conifer ridges (`2,000–2,633 m`) and Coonoor steep cliff tea terraces, our `N10_00_E076_00` Anamalai window sits across **tropically warm, hyper-humid lower-to-mid elevations (`733–1,650 m`)**:

| Biome Zone | Elevation Band (m) | Terrain Surface (`M_ANM_Landscape`) | Primary Meshes (`SM_ANM_*` + compatible) | Representative PCG Graph (`PCG_ANM_*`) |
|---|---|---|---|---|
| **1. NW Gorge Riparian & Reservoir Shore** | `733–1,020` | Wet dark silt, slick bank clay & mossy gneiss boulders | `SM_ANM_RiverReed_A`, `SM_ANM_RiverBoulder_A`, `SM_ANM_BambooClump_A` | `PCG_ANM_RiparianBank` (`Gorge_Riparian`, `Sholayar_Riparian`, `EastValley_Riparian`) |
| **2. Tropical Evergreen Rainforest** | `940–1,220` | Humus-rich rainforest floor loam + 45% valley turf moss blend (`< 1,230 m`) | `SM_ANM_RainforestGiant_A`, `SM_ANM_DeciduousTree_A`, `SM_ANM_BambooClump_A`, `SM_WG_DeadwoodSnag_A` | `PCG_ANM_TropicalEvergreen` (`Valparai_Evergreen`, `Sholayar_Evergreen`, `Kadamparai_Evergreen`) |
| **3. Moist Deciduous & Bamboo Forest** | `980–1,280` | Leaf-litter soil & dappled scrub loam (NE/N quadrant) | `SM_ANM_DeciduousTree_A`, `SM_ANM_RainforestGiant_A`, `SM_ANM_BambooClump_A`, `SM_ANM_MossCliff_A` | `PCG_ANM_MoistDeciduous` (`Topslip_Deciduous`) |
| **4. Dense Forest Undergrowth & Clearings** | `950–1,320` | Humus loam & fern floor under breaks in emergent canopy | `SM_ANM_PalmUndergrowth_A`, `SM_WG_Fern_A`, `SM_WG_FallenLog_A`, `SM_ANM_RiverBoulder_A` | `PCG_ANM_Undergrowth` (`Valparai_Understory`, `Topslip_Understory`, `Kadamparai_Under`) |
| **5. Valley Shade Plantation Margin `[FICTIONAL]`** | `1,040–1,180` | Shaded valley clearing soil near SW Hamlet & Valparai Estate | `SM_ANM_PalmUndergrowth_A`, `SM_ANM_BambooClump_A`, `SM_ANM_DeciduousTree_A` | `PCG_ANM_ValleyEstate` (`Valparai_Estate`) |
| **6. Upper Montane Shola Pockets** | `1,220–1,460` | Damp montane humus in sheltered SE valleys | `SM_ANM_RainforestGiant_A`, `SM_ANM_DeciduousTree_A`, `SM_ANM_MossCliff_A` | `PCG_ANM_MontaneShola` (`GrassHills_Montane`) |
| **7. Anamalai Grass Hills & Wind Ridges** | `1,320–1,650` | Open green montane turf + exposed gneiss outcrops (SE crest) | `SM_WG_GrassClump_A`, `SM_ANM_MossCliff_A`, `SM_ANM_RiverBoulder_A` | `PCG_ANM_GrassHills` (`GrassHills_Crest`) |

**Design Safeguard ("Do not reuse unrelated vegetation blindly"):** High-altitude Ooty/Doddabetta pine (`SM_WG_Conifer_A`) is **excluded** from Anamalai (`TN_ANAMALAI` peaks below native pine plantation style and represents tropical rainforest -> deciduous bamboo -> southern grass-hills!). Conversely, `5` brand-new custom procedural Anamalai plant/geology assets (`SM_ANM_RainforestGiant_A`, `SM_ANM_DeciduousTree_A`, `SM_ANM_BambooClump_A`, `SM_ANM_PalmUndergrowth_A`, `SM_ANM_RiverReed_A`) and wet mossy geology (`SM_ANM_MossCliff_A`, `SM_ANM_RiverBoulder_A`) establish a distinct silhouette, canopy height, and color palette.

---

## 2. Geographically Grounded Wildlife Habitat Registry (`BP_WildlifeHabitatZone`)

These `BP_WildlifeHabitatZone` volumes establish real species, activity cycle, elevation/biome bindings, and zone radii as data foundations (no fabricated fake AI pathing/spawners claiming complete creature AI):

| Habitat ID | Real Species & Tamil Name | Real Anamalai Ecological Reference | Planned Placement Zone | Biome & Elev (m) | Activity Cycle |
|---|---|---|---|---|---|
| `HAB_ANM_LionTailedMacaque` | Lion-tailed macaque (*சோலைமந்தி*) | Endangered canopy primate of Anamalai / Valparai fragmented rainforests | Central-South Tropical Evergreen Belt | `TropicalEvergreen` (`1,020–1,200 m`) | Diurnal |
| `HAB_ANM_AsianElephant` | Asian elephant (*ஆசிய யானை*) | Topslip–Valparai forest corridor moving between bamboo thickets & Sholayar water | NE Moist Deciduous & Bamboo Corridor | `MoistDeciduous / Bamboo` (`1,000–1,160 m`) | Crepuscular / Nocturnal |
| `HAB_ANM_IndianGaur` | Indian gaur (*காட்டுமாடு*) | Valparai forest-grassland clearings & riverbanks | East Valley Drainage Meadow | `DeciduousClearing / Riparian` (`1,080–1,220 m`) | Crepuscular / Diurnal |
| `HAB_ANM_SambarDeer` | Sambar & Spotted deer (*கடமான் / புள்ளிமான்*) | Wet riparian reservoir fringes & open bamboo glades | NW Sholayar Shore Terrace | `Riparian / Bamboo` (`995–1,090 m`) | Dawn / Dusk |
| `HAB_ANM_NilgiriLangur` | Nilgiri langur (*கருமந்தி*) | Upper moist shola belts rising above `1,200 m` toward Grass Hills | SE Upper Shola Ravine | `MontaneShola` (`1,220–1,420 m`) | Diurnal |
| `HAB_ANM_NilgiriTahr` | Nilgiri tahr (*வரையாடு*) | High rocky escarpment cliffs & wind-swept SE Grass Hills ridges | SE Grass Hills Crest | `MontaneGrassland` (`1,420–1,640 m`) | Diurnal |
| `HAB_ANM_GreatHornbill` | Great Indian hornbill (*இருவாச்சி*) | Tall buttressed evergreen canopy trees near deep gorge drops | NW Rainforest Canopy Rim | `TropicalEvergreen` (`950–1,150 m`) | Diurnal |

---

## 3. Performance-Aware PCG Culling & Exclusion Rules

- **Culling Distances (verified on all `7` `PCG_ANM_*` `PCGGraph` `StaticMeshSpawner` nodes spanning `13` `PCGVolume`s / `122,147` ISM instances):**
  - Forest floor ferns (`SM_WG_Fern_A`): `StartCullDistance = 6,500 cm`, `EndCullDistance = 10,500 cm` (`65–105 m`).
  - Tropical undergrowth fronds (`SM_ANM_PalmUndergrowth_A`), river reeds (`SM_ANM_RiverReed_A`), & crest grass (`SM_WG_GrassClump_A`): `StartCullDistance = 7,500 cm`, `EndCullDistance = 12,500 cm` (`75–125 m`).
  - Fallen logs (`8,000–14,000 cm`), river boulders (`10,000–20,000 cm`), & snags (`16,000–26,000 cm`).
  - Bamboo clumps (`SM_ANM_BambooClump_A`): `16,000–28,000 cm` (`160–280 m`); moss cliffs (`SM_ANM_MossCliff_A`): `18,000–32,000 cm` (`180–320 m`).
  - Rainforest giants (`SM_ANM_RainforestGiant_A`) & deciduous canopy (`SM_ANM_DeciduousTree_A`): `24,000–42,000 cm` (`240–420 m`).
- **LOD Transitions on New `SM_ANM_*` Meshes:** `LOD0 = 1.0`, `LOD1 = 0.28`, `LOD2 = 0.09` (Nanite `False`; leaf sections non-blocking; trunks complex-as-simple).
- **Exclusion Volumes (`PCGClearZone`):** Spawned with `NoCollision` / `generate_overlap_events = False` (`Query`/`Physics` disabled so player and NavMesh never collide with clear boxes) around all roads (`9 m`), forest trails (`5 m`), `rx * 1.45, ry * 1.45` Sholayar & Gorge lakes, waterfall splash apron, and settlement plazas (Valparai `7,200 cm`, Grass Hills `4,500 cm`, Topslip/Kadamparai/Sholayar hubs).
