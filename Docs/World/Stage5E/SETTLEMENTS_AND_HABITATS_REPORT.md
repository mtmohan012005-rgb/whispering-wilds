# Kalrayan Hills Settlements, Navigation, POIs & Wildlife Habitats Report

## 1. Settlements, Architectural Details & Clear Zones (`DL_RoadsSettlements`)
All settlement structures sit on level Copernicus DEM benches and reuse the modular Kalrayan/Eastern Ghats architecture (`SM_KAL_MalayaliHut_A`, `SM_KAL_SanthaiStall`, `SM_KAL_OrchardTree_A`, `SM_KAL_MilletPlot_A`, plus shared `SM_PCM_ForestPillarShrine`, `SM_ANM_TimberStation`, `SM_WG_WatchTower`, `SM_WG_CairnStones`). Every decorative millet bed (`SM_KAL_MilletPlot_A`), `PCGClearZone` box, and habitat sphere uses `NoCollision` to keep player navigation smooth.

1. **Vellimalai Plateau Market Hub (`(-49000, 267400, 67293 cm)` — REAL area, `[FICTIONAL]` village layout):** `Set_KAL_Vellimalai_Hut0..2`, `Set_KAL_Vellimalai_Santhai`, `Set_KAL_Vellimalai_Granary`, `Set_KAL_Vellimalai_Shrine`, `Set_KAL_Vellimalai_SacredOrchard`, `Set_KAL_Vellimalai_WatchTower`, `Set_KAL_Vellimalai_Millet0` (`NoCollision`), `3` non-shadowed warm amber lanterns (`Lantern_KAL_Vellimalai*`), `ClearZone_KAL_Set_Vellimalai` (`56 m × 56 m`), and `PlayerStart`.
2. **Karumandurai Orchard & Fruit Hub (`(-971600, -56000, 78367 cm)` — REAL panchayat area, `[FICTIONAL]` depot/orchard layout):** `Set_KAL_Karumandurai_Depot`, `Hut0..1`, `Orchard0..1`, `Millet0`, `Lantern_KAL_Karumandurai`, `ClearZone_KAL_Set_Karumandurai` (`54 m × 54 m`).
3. **Chinna Kalrayan Terrace Hamlet (`(-494200, -562800, 79992 cm)` — `[FICTIONAL]` plateau millet hamlet):** `Hut0..1`, `Santhai`, `Millet0`, `Lantern_KAL_Chinna`, `ClearZone_KAL_Set_Chinna` (`48 m × 48 m`).
4. **Gomukhi Dam Gate & Checkpost (`(1187200, 473200, 18301 cm)` — `[FICTIONAL]` checkpost near REAL Dam):** `Checkpost`, `Stall`, `Tower`, `Lantern_KAL_GomukhiGate`, `ClearZone_KAL_Set_GomukhiGate` (`50 m × 50 m`).
5. **Manimuktha NE Tributary Outpost (`(793800, -788200, 22803 cm)` — `[FICTIONAL]` stream camp):** `Stall`, `Hut`, `Cairn`, `Lantern_KAL_Manimuktha`, `ClearZone_KAL_Set_ManimukthaOut` (`46 m × 46 m`).
6. **Periya Peak Overlook & Megam Falls Cairn:** `Set_KAL_PeriyaPeak_Tower`, `Set_KAL_PeriyaPeak_Cairn`, `Lantern_KAL_PeriyaPeak` (`(-931000, 1003800)`), and `Set_KAL_Megam_Cairn` (`(263200, -240800)`), with `ClearZone_KAL_Set_PeriyaPad` (`42 m × 42 m`).

Total verified static settlement/landmark meshes persisted: `28` (`settlement_meshes: 28`), plus `8` point light lanterns (`Lantern_KAL_*`).

## 2. Navigation Coverage (`DL_Navigation`)
- **`5` `NavMeshBoundsVolume`s:** `NavMesh_KAL_Vellimalai` (`260 m × 260 m`), `NavMesh_KAL_Karumandurai` (`240 m × 240 m`), `NavMesh_KAL_ChinnaHamlet` (`200 m × 200 m`), `NavMesh_KAL_GomukhiGate` (`200 m × 200 m`), and `NavMesh_KAL_ManimukthaOutpost` (`180 m × 180 m`).
- **Live PIE Pathfinding Check (`verify_stage5e_pie_suite.ps1`):** `NavigationSystemV1.project_point_to_navigation` + `find_path_to_location_synchronously` inside Vellimalai (`(-49000, 267400)` -> `(-48100, 266600)`) returned **`ps=True, pe=True, valid=True, len_cm=1769.9 cm`**.

## 3. POI Markers (`12` `BP_WorldPOIMarker`s — `6` REAL / `6` `[FICTIONAL]`)

| Marker ID | English Label | Tamil Label | Category | `bIsRealGeography` |
|---|---|---|---|---|
| `POI_KAL_Vellimalai` | `Vellimalai Hill Hub (REAL 11.80N)` | `வெள்ளிமலை (உண்மை இடம்)` | Settlement | `True` (area REAL; layout fictional) |
| `POI_KAL_Karumandurai` | `Karumandurai Orchards (REAL 11.83N)` | `கருமந்துறை பழத்தோட்டம்` | Farming | `True` (panchayat REAL; props fictional) |
| `POI_KAL_GomukhiDam` | `Gomukhi Dam Reservoir (REAL 11.785N)` | `கோமுகி அணைக்கட்டு (உண்மை)` | Water | `True` |
| `POI_KAL_PeriyarFalls` | `Periyar Falls Scarp (REAL 11.808N)` | `பெரியார் அருவிப் பள்ளத்தாக்கு` | Landmark | `True` |
| `POI_KAL_PeriyaPeak` | `Periya Kalrayan Crest (REAL 1210m)` | `பெரிய கல்வராயன் சிகரம்` | Landmark | `True` |
| `POI_KAL_ChinnaRidge` | `Chinna Kalrayan North Ridge (REAL)` | `சின்ன கல்வராயன் வடக்கு` | Landmark | `True` |
| `POI_KAL_ChinnaHamlet` | `Chinna Plateau Millet Hamlet [FICTIONAL]` | `சின்ன கல்வராயன் திணை கிராமம்` | Settlement | `False` |
| `POI_KAL_GomukhiGate` | `Gomukhi Foothill Checkpost [FICTIONAL]` | `கோமுகி அடிவார நுழைவு [கற்பனை]` | Exploration | `False` |
| `POI_KAL_MegamCascade` | `Megam Gorge Cascade [FICTIONAL pos]` | `மேகம் அருவிப் பார்வை [கற்பனை]` | Landmark | `False` |
| `POI_KAL_ManimukthaHeadwaters` | `Manimuktha Tributary Camp [FICTIONAL]` | `மணிமுக்தா நீரோடை முகாம்` | Exploration | `False` |
| `POI_KAL_VellimalaiSanthai` | `Vellimalai Hill Shandy [FICTIONAL]` | `வெள்ளிமலை வாரச் சந்தை [கற்பனை]` | Resource | `False` |
| `POI_KAL_WatershedMission` | `Gomukhi Headwaters Bridge [FICTIONAL]` | `கோமுகி நீர்வள ஆய்வு` | Mission | `False` |

## 4. Wildlife Habitat Zones (`7` `BP_WildlifeHabitatZone`s, No Uncontrolled Actor Sprawl)
Each zone configures non-colliding `SphereComponent` metadata (`bIsRealSpecies=True`) for future AI ecosystems:
1. `HAB_KAL_IndianGaur` (`(-880000, 820000)`, `r=420 m`, `PeriyaUpperDeciduousMeadow`, Crepuscular)
2. `HAB_KAL_SpottedDeer` (`(-120000, 180000)`, `r=350 m`, `VellimalaiClearingWoodland`, Dawn/Dusk)
3. `HAB_KAL_SambarDeer` (`(420000, -320000)`, `r=360 m`, `ManimukthaUpperRavineForest`, Dawn/Dusk)
4. `HAB_KAL_WildBoar` (`(-780000, -280000)`, `r=320 m`, `KarumanduraiMilletEdge`, Nocturnal)
5. `HAB_KAL_SlenderLoris` (`(980000, 210000)`, `r=300 m`, `GomukhiFoothillScrubAcacia`, Nocturnal)
6. `HAB_KAL_BonnetMacaque` (`(660000, 200000)`, `r=300 m`, `PeriyarEscarpmentGallery`, Diurnal)
7. `HAB_KAL_GiantSquirrelAndBirds` (`(-460000, -640000)`, `r=360 m`, `ChinnaTeakSholaCanopy`, Diurnal)
