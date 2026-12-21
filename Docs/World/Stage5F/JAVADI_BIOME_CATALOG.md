# Stage 5F — Javadi Hills Ecological Biome Catalog (`L_TN_JavadiHills`)

**Region:** Javadi Hills / Jawadhu Hills (`ஜவ்வாது மலை`), northern Eastern Ghats sub-range (Tirupattur, Vellore, and Tiruvannamalai districts, Tamil Nadu)
**Playable Terrain Window:** `28.224 km × 28.224 km`, center `12.5500° N, 78.8600° E`, elevation `208.23–1,164.11 m` (Copernicus DEM GLO-30 DSM)

---

## 1. Botanical & Ecological Reference Sources

- **Wildlife Institute of India (WII)** — *ENVIS Bulletin: Wildlife and Protected Areas* (*Floristic wealth of Javvadhu Hills, Eastern Ghats, with special emphasis on threatened plants*) — documents tropical dry deciduous, thorny scrub, moist valley refugia, and *Santalum album* status.
- **Classic Published Botanical Collection** — *“On a collection of plants from Javadi Hills, North Arcot District”* (*Indian Forester*) and subsequent phytosociological surveys identifying *Albizia amara*, *Anogeissus latifolia*, *Terminalia chebula* / *T. crenulata*, *Pterocarpus marsupium*, *Hardwickia binata*, *Azadirachta indica*, *Phyllanthus emblica*, *Ziziphus xylopyrus* / *Z. oenoplia*, and *Syzygium* spp.
- **Regional Forestry, Bamboo & Riverine Studies** — TNAU / ICFRE / *The Hindu* documentation of *Dendrocalamus strictus* (*kal moongil* dry bamboo brakes), *Pongamia pinnata* (*pungan* dry tropical riverine corridors), and historical poaching-driven decline of wild *Santalum album* alongside Tamil Nadu Forest Department protection and *patta* cultivation initiatives.
- **Jamunamarathur Agriculture Reports** — PIB / *The Hindu* documentation of Malayali community rain-fed *patta* farming centered on Jamunamarathur (tamarind / *Tamarindus indica*, jackfruit, mango, minor millets including *saamai* and *ragi*, and NTFP collection).
- **Climate:** Subtropical hill regime (`~12–32 °C`), annual rainfall `~1,300–1,900 mm` influenced by Southwest (Jun–Sep) and Northeast (Oct–Dec) monsoons, bluish-grey granite / charnockite bedrock with red ferruginous / gravelly loam soils.

> **Historic vs. Current Abundance Caveat:** Do **not** assume every historically documented species is uniformly abundant across the entire range today. In particular, wild mature **Indian Sandalwood (*Santalum album*)** declined severely over past decades from illicit felling, poaching networks, and host-plant degradation; therefore in `L_TN_JavadiHills` sandalwood is restricted strictly to two focused, sheltered reserve pockets (`PCG_JVD_Sandalwood_West`, `PCG_JVD_Sandalwood_Central`) and sparse foothill occurrences rather than blanketed across the 28 km landscape.

---

## 2. Eight Ecological Formations Mapped to Stage 5F Biomes

| Ecological Formation (Botanical Reference) | Stage 5F PCG Biome | Elevation (m) | Slope Filter | Moisture / Terrain Niche |
| --- | --- | --- | --- | --- |
| **Sandalwood Woodland** (*Santalum album* + dry-forest host associates) | `PCG_JVD_Sandalwood` | `540 – 880` | `≤ 22°` (`cos ≥ 0.927`) | Well-drained gravelly red loam spurs; restricted reserve pockets only |
| **Dry Bamboo Brakes** (*Dendrocalamus strictus* / *Bambusa bambos*) | `PCG_JVD_Bamboo` | `470 – 790` | `≤ 26°` (`cos ≥ 0.899`) | Drought-hardy clumps anchoring sheltered ravines & moist gullies |
| **Dry Mixed Deciduous Forest** (*Albizia amara*, *Anogeissus latifolia*, *Terminalia*, *Pterocarpus*, *Hardwickia*) | `PCG_JVD_DryDeciduous` | `440 – 960` | `≤ 28°` (`cos ≥ 0.883`) | Dominant mid-elevation canopy with irregular groves & natural clearings |
| **Dry Deciduous Scrub & Thorn Scrub** (*Ziziphus*, *Carissa*, *Dodonaea*, *Acacia*/*Vachellia*) | `PCG_JVD_ScrubForest` | `210 – 620` | `≤ 28°` (`cos ≥ 0.883`) | Hot dry lower foothills (Cheyyar SE `225–251 m`, Alangayam NW `471–610 m`) |
| **Dry Savannah & Higher-Elevation Moist Forest Patches** (*Cymbopogon*/*Andropogon* grass crests + *Syzygium*/shola pockets) | `PCG_JVD_HillGrassland` | `780 – 1,170` | `≤ 32°` (`cos ≥ 0.848`) | Exposed upper crests (`Candidate_SW_HighPoint`, SE scarp crest) with stunted moist-patch trees |
| **Dry Tropical Riverine Vegetation** (*Pongamia pinnata* proxy, sedges, reeds, bamboo, boulders) | `PCG_JVD_Riverbanks` | `220 – 735` | `≤ 26°` (`cos ≥ 0.899`) | Komutteri Lake basin & Cheyyar SE outflow corridors |
| **Plateau *Patta* Agriculture** (*Tamarindus indica*, jackfruit, mango, *saamai*/*ragi* millets) | `PCG_JVD_Agriculture` | `615 – 820` | `≤ 12°` (`cos ≥ 0.978`) | Gentle Jamunamarathur / Kavalur plateau fringe soils |
| **Exposed Bluish-Grey Granite Escarpments** (rocky crevices + hardy scrub) | `PCG_JVD_RockyRidges` | `280 – 950` | **`≥ 19°`** (`cos ≤ 0.946`) | Steep East Escarpment walls (`mean_slope = 22.6°`, `50.8% ≥ 22°`) |

---

## 3. Documented Species vs. Reused / Generic Visual Proxy Register

| Mesh Asset | Botanical Reference / Role | Classification | Notes |
| --- | --- | --- | --- |
| `SM_JVD_SandalwoodTree_A` | *Santalum album* (Indian Sandalwood) | **Javadi-specific authored** | Restricted to protected reserve pockets (`540–880 m`) |
| `SM_JVD_BambooCluster_A` | *Dendrocalamus strictus* / *Bambusa bambos* | **Javadi-specific authored** | Olive-gold segmented culms, arching dry-hill clumps |
| `SM_JVD_TamarindTree_A` | *Tamarindus indica* | **Javadi-specific authored** | Broad umbrella canopy with connected bipinnate fronds & russet pods |
| `SM_JVD_ScrubBush_A` | *Ziziphus* / *Carissa* / *Dodonaea* thorn & deciduous scrub | **Javadi-specific stylized proxy** | Compact low woody shrub (`NoCollision`) |
| `SM_JVD_BlueGraniteRock_A` | Javadhu bluish-grey granite / charnockite | **Javadi-specific geology** | Fractured outward-wound boulder with moss cap |
| `SM_JVD_FallenLog_A` | Weathered dry-forest timber deadwood | **Javadi-specific prop** | Flush-grounded `~3.8 m` log |
| `SM_JVD_ExposedRoots_A` | Gnarled radiating surface root buttresses | **Javadi-specific prop** | `~2.8 m` span, `2` LODs, reuses `MI_JVD_TamarindBark` |
| `SM_KAL_DeciduousTree_A` | *Albizia amara* / *Anogeissus* / *Terminalia* / *Hardwickia* canopy proxy | **Reused Eastern Ghats proxy** | Reused from Stage 5E (generic dry-deciduous visual proxy) |
| `SM_KAL_TeakTree_A` | Dry/moist deciduous timber canopy (*Tectona* / *Pterocarpus* proxy) | **Reused Eastern Ghats proxy** | Reused from Stage 5E |
| `SM_KAL_SholaTree_A` | Higher-elevation moist patch (*Syzygium* / shola proxy) | **Reused Eastern Ghats proxy** | Sparse upper-crest accents above `780 m` |
| `SM_KAL_OrchardTree_A` | Hill orchard canopy (mango / guava / *Pongamia* silhouette proxy) | **Reused Eastern Ghats proxy** | Reused from Stage 5E |
| `SM_KAL_ScrubAcacia_A` | Foothill thorny *Acacia*/*Vachellia* scrub proxy | **Reused Eastern Ghats proxy** | Reused from Stage 5E |
| `SM_KAL_MilletPlot_A` | Minor millets (*saamai* / *ragi*) | **Reused Eastern Ghats proxy** | `NoCollision` soil + crop tufts |
| `SM_KHL_JackfruitTree_A` | *Artocarpus heterophyllus* (Jackfruit) | **Reused Eastern Ghats** | Reused from Stage 5C |
| `SM_ANM_RiverBoulder_A` | Weathered riverine & cliff boulder | **Reused Tamil Nadu** | Reused from Stage 5B (replaces inverted Stage 5E rock) |
| `SM_ANM_RiverReed_A` | Riverine reeds / sedges | **Reused Tamil Nadu** | Reused from Stage 5B |
| `SM_WG_GrassClump_A` | Dry savannah grasses (*Cymbopogon* / *Andropogon* proxy) | **Reused generic proxy** | Reused from Stage 5A |
| `SM_WG_Fern_A` | Sheltered ravine ferns | **Reused generic proxy** | Reused from Stage 5A |
| `SM_WG_DeadwoodSnag_A` | Standing dry-forest snag | **Reused generic proxy** | Reused from Stage 5A |

*(Seasonal Appearance Note: `MPC_Environment` exposes a `Season` scalar parameter (`0.0`) ready for future monsoon/dry-season foliage tinting without duplicating global weather directors. Shared `M_WG_FoliageMasked` was left unmodified to avoid recompiling shaders across Stages 5A–5E.)*
