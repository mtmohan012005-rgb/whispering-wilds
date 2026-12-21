# Javadi Hills Wildlife Habitat Report (Stage 5F Checkpoint 5)

**Date:** `2026-12-21`
**Map:** `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills`
**Blueprint Reused:** `/Game/TheWhisperingWilds/World/Data/BP_WildlifeHabitatZone`
**Region ID:** `TN_JAVADI`
**Data Layers:** `DL_Vegetation`, `DL_JVD_WildlifeHabitats`, plus regional layer
**AI Scope:** **Habitat metadata & placement zones ONLY.** Zero wildlife AI, pawns, movement controllers, or uncontrolled populations were spawned in Checkpoint 5.

---

## 1. Ecological Literature & Record Check

Sources consulted (`2026-12-21`):
- Tamil Nadu Forest Department management reports covering **Pattarakadu, Veerapanur, Alangayam, and Amirthi** reserve forest ranges in the Jawadhu Hills (*The Hindu*, environmental clearance documentation, and regional fauna studies).
- Regional Tiruvannamalai / Vellore Forest Division biodiversity records for dry deciduous, scrub, gallery, and rocky Eastern Ghats habitats.

### Key Honesty Decision — Indian Giant Squirrel (`Ratufa indica`)
- While the prompt asked to *investigate* Indian giant squirrel alongside other species, authoritative records show `Ratufa indica` is primarily a Western Ghats species with patchy Eastern Ghats occurrences, and **direct occurrence inside our `28.224 × 28.224 km` Javadi Hills bounding box could not be independently verified** (separate regional literature notes *Ratufa macroura*, the Grizzled Giant Squirrel, in broader Tiruvannamalai Forest Division tracts).
- Accordingly, **no `Indian Giant Squirrel` habitat zone was placed inside `L_TN_JavadiHills`**. Only species with reliable Jawadhu Hills reserve-forest support were instantiated below.

---

## 2. Placed Habitat Zones (`7` `BP_WildlifeHabitatZone` Actors)

All zone `SphereComponent`s are set to `NoCollision` (`CollisionEnabled.NO_COLLISION`) so they never block navigation, projectiles, or physics.

| Habitat ID | Species (English) | Tamil Name | Biome Type | Radius (m) | Activity Cycle | Approx. UE `(X, Y)` cm |
| --- | --- | --- | --- | ---: | --- | --- |
| `HAB_JVD_SpottedDeer` | Spotted Deer (Chital, *Axis axis*) | புள்ளிமான் | `JamunamarathurClearingWoodland` | `340` | `DawnDusk` | `(260000, -440000)` |
| `HAB_JVD_SambarDeer` | Sambar Deer (*Rusa unicolor*) | கடமான் | `NorthDryDeciduousSlopes` | `380` | `DawnDusk` | `(-140000, -640000)` |
| `HAB_JVD_WildBoar` | Wild Boar (*Sus scrofa*) | காட்டுப் பன்றி | `KavalurMilletAgricultureEdge` | `320` | `Nocturnal` | `(-400000, -290000)` |
| `HAB_JVD_IndianGreyMongoose` | Indian Grey Mongoose (*Urva edwardsii*) | சாம்பல் கீரி | `CheyyarFoothillScrubForest` | `300` | `Diurnal` | `(880000, 940000)` |
| `HAB_JVD_BonnetMacaque` | Bonnet Macaque (*Macaca radiata*) | குல்லாய் குரங்கு | `BeemaValleyBambooGallery` | `280` | `Diurnal` | `(75600, -628600)` |
| `HAB_JVD_NativeHillBirds` | Indian Peafowl & Hill Avifauna (*Pavo cristatus*, hornbills, flycatchers) | மயில் மற்றும் மலைப் பறவைகள் | `KavalurSandalwoodCanopy` | `420` | `Diurnal` | `(-590000, -120000)` |
| `HAB_JVD_IndianGaur` | Indian Gaur — Low-Density Range (*Bos gaurus*) | காட்டெருமை | `SWHighDeciduousRidge` | `400` | `Crepuscular` | `(-980000, 480000)` |

---

## 3. Future Wildlife System Readiness

- Each actor stores structured `HabitatId`, `SpeciesName`, `TamilSpeciesName`, `RegionId = TN_JAVADI`, `BiomeType`, `ZoneRadiusCm`, `ActivityCycle`, and `bIsRealSpecies = True`.
- Future wildlife AI spawners can query `DL_JVD_WildlifeHabitats` by biome and activity cycle without altering terrain, roads, or PCG assets.
