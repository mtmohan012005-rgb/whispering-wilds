# Javadi Hills Navigation & PCG Exclusion Verification (Stage 5F Checkpoint 5)

**Date:** `2026-12-21`
**Map:** `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills`
**Data Layer:** `DL_Navigation` (plus regional layer)
**NavMesh Volumes:** `7` `NavMeshBoundsVolume` actors (`is_spatially_loaded = False` for reliable runtime queries)

---

## 1. Regional `NavMeshBoundsVolume` Coverage

| Volume Label | Center `(X, Y)` cm | Footprint (m) | Height (m) |
| --- | --- | ---: | ---: |
| `NavMesh_JVD_Jamunamarathur` | `(315436, -513608)` | `240 × 220` | `70` |
| `NavMesh_JVD_Kavalanur` | `(-465939, -348505)` | `180 × 180` | `70` |
| `NavMesh_JVD_Alangayam` | `(-1168049, -803510)` | `200 × 180` | `70` |
| `NavMesh_JVD_Komattiyur` | `(209524, -560615)` | `160 × 160` | `70` |
| `NavMesh_JVD_Patrakadu` | `(1270824, -101304)` | `140 × 140` | `70` |
| `NavMesh_JVD_BeemaOverlook` | `(102000, -598000)` | `140 × 140` | `70` |
| `NavMesh_JVD_CheyyarFarm` | `(847600, 749600)` | `160 × 160` | `70` |

Decorative props (`SM_JVD_FenceCourtyard_A`, `SM_JVD_Signboard_A`, `SM_WG_MilestonePost`, `SM_WG_CairnStones`, `SM_KAL_MilletPlot_A`, `SM_KHL_JackfruitTree_A`) and all `7` `BP_WildlifeHabitatZone` spheres use `NoCollision` so navigation around village plazas, entrances, and viewpoints remains unobstructed.

---

## 2. Live PIE `NavigationSystemV1` Path Queries (Upright Buildings)

Measured via `WorldData/Scripts/test_javadi_c5_nav.ps1` (`find_path_to_location_synchronously` inside PIE on cold-relaunched unpinned `L_TN_JavadiHills`, saved to `WorldData/Derived/stage5f_c5_nav_verification.json`):

| Zone | Valid | Partial | Points | Path Length (cm) | Straight Dist (cm) | Result |
| --- | --- | --- | ---: | ---: | ---: | --- |
| `Jamunamarathur` | `True` | `False` | `2` | `962.5` | `961.8` | PASS |
| `Kavalanur` | `True` | `False` | `2` | `856.1` | `855.9` | PASS |
| `Alangayam` | `True` | `False` | `2` | `970.9` | `970.8` | PASS |
| `Komattiyur` | `True` | `False` | `2` | `624.7` | `657.6` | PASS |
| `Patrakadu` | `True` | `False` | `2` | `559.0` | `559.0` | PASS |
| `BeemaOverlook` | `True` | `False` | `2` | `452.8` | `452.8` | PASS |
| `CheyyarFarm` | `True` | `False` | `2` | `657.8` | `657.6` | PASS |

**`7/7` settlement and viewpoint navigation queries succeeded (`valid = True`, `partial = False`).**

---

## 3. Targeted PCG `PCGClearZone` Exclusions (`226,057 → 225,730`, `-327` Net)

`9` invisible `NoCollision` `PCGClearZone` pads were placed across all `8` settlement/viewpoint clearings plus `Bridge_JVD_OSM_531345106` (`32 × 26 m` rotated flat at `yaw = 156.7°`). **Only the `3` overlapping existing PCG volumes were regenerated** (preserving their `14`-node C3 `PCGSpatialNoise` graphs and leaving the other `13` volumes untouched):

| PCG Volume | C4 Before | After Pad Regen | Final (Bridge Yaw Fix) | Net Change | Instances Inside ClearZone Pads |
| --- | ---: | ---: | ---: | ---: | ---: |
| `PCG_JVD_River_KomutteriBasin` | `14,757` | `14,559` | **`14,564`** | `-193` | `0` (`Jamunamarathur`, `Komattiyūr`, `Bridge 531345106`) |
| `PCG_JVD_Agri_KavalurPlateau` | `15,505` | `15,405` | **`15,405`** | `-100` | `0` (`Kavalanūr`, `KavalurOutpost`) |
| `PCG_JVD_Bamboo_BeemaValley` | `11,544` | `11,510` | **`11,510`** | `-34` | `0` (`BeemaViewpoint`) |
| **Other `13` Volumes (Untouched)** | `184,251` | `184,251` | `184,251` | **`0`** | N/A |
| **All `16` Volumes Total** | **`226,057`** | **`225,725`** | **`225,730`** | **`-327`** | **`0` violations** |
