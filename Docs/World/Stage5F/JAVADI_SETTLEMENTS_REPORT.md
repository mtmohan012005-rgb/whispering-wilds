# Javadi Hills Settlements & Architecture Report (Stage 5F Checkpoint 5)

**Date:** `2026-12-21`
**Map:** `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills`
**Data Layers:** `DL_RoadsSettlements`, `DL_JVD_Settlements`, plus regional layers (`DL_JVD_KavalurPlateau`, `DL_JVD_JamunamarathurValley`, `DL_JVD_KomutteriBasin`, `DL_JVD_CheyyarEscarpment`)
**Material Isolation:** All `7` new Javadi modular meshes use multi-slot references directly to existing read-only shared `M_TN_*` materials (`M_TN_OutpostWall`, `M_TN_ModularStone`, `M_TN_ModularTimber`, `M_TN_TerracottaRoof`, `M_TN_LanternGlow`). Zero shared master materials were modified.

---

## 1. Javadi-Specific Modular Assets (`7` New Multi-LOD Meshes, `Nanite = False`)

Exported via `WorldData/Scripts/build_stage5f_c5_meshes.py` with Y-negation, outward `(v0, v2, v1)` winding, material-grouped sections, and mathematically verified `inward_roof_slopes = 0`. Imported via `WorldData/Scripts/build_stage5f_c5_assets.py` using UE's native `set_lods` reduction (`LOD0 = 100%`, `LOD1 = 55%` at screen size `0.25`) to avoid UE `5.8`'s multi-material Interchange `ImportLOD` `SourceMaterials` assertion.

| Asset | LOD0 Tris | Collision | Slots (`read-only M_TN_*`) | Role |
| --- | ---: | --- | --- | --- |
| `SM_JVD_HillHouse_A` | `212` | Complex-as-Simple | `lantern, roof, stone, timber, wall` | Tamil Nadu tiled hill house with raised plinth, *thinnai* veranda & pillars |
| `SM_JVD_MarketShelter_A` | `188` | Complex-as-Simple | `lantern, roof, stone, timber` | Open-bay village *santhai* canopy with benches & produce crates |
| `SM_JVD_GrainStore_A` | `116` | Complex-as-Simple | `roof, stone, timber, wall` | Agricultural granary / storage building on raised stone piers |
| `SM_JVD_PublicHall_A` | `240` | Complex-as-Simple | `lantern, roof, stone, timber, wall` | Panchayat / forest-range building with arcade veranda & signboard frame |
| `SM_JVD_FenceCourtyard_A` | `168` | `NoCollision` (smooth nav) | `stone, timber` | Modular `8 m` rural stone-and-timber courtyard wall/fence |
| `SM_JVD_ViewpointShelter_A` | `152` | Complex-as-Simple | `lantern, roof, stone, timber` | Hilltop viewpoint pavilion with corner benches & hipped tile roof |
| `SM_JVD_Signboard_A` | `56` | `NoCollision` (smooth nav) | `roof, stone, timber, wall` | Rural signboard with tiled rain cap and stone footing |

Reused regional variety (no cookie-cutter repetition): `SM_KAL_MalayaliHut_A`, `SM_KAL_SanthaiStall`, `SM_KAL_MilletPlot_A`, `SM_KHL_HillHome_A`, `SM_KHL_MarketShandy`, `SM_KHL_VillageShrine`, `SM_KHL_JackfruitTree_A`, `SM_PCM_MalayaliHut_A`, `SM_PCM_EcoPavilion`, `SM_PCM_ForestPillarShrine`, `SM_ANM_TimberStation`, `SM_WG_HamletCottage`, `SM_WG_WatchTower`, `SM_WG_CairnStones`, `SM_WG_MilestonePost`.

---

## 2. Placed Settlement & Landmark Zones (`8` Zones, All Upright & Grounded)

Every site was pre-checked against the Copernicus DSM (`slope <= 4.4°`), road access, and river/lake clearance prior to placement.

| Zone | Classification | UE `(X, Y)` cm | Elev / Slope | Road / Water Dist | Key Structures & Lighting |
| --- | --- | --- | --- | --- | --- |
| **Jamunamarathur** | **REAL** OSM `5157803800` *(buildings stylized)* | `(315436, -513608)` | `710.0 m / 1.6°` | `11 m / 468 m` | `PublicHall`, `MarketShelter`, `SanthaiStall`, `HillHouse`, `HillHome`, `GrainStore`, `VillageShrine`, `Fence×2`, `Signboard`, `Milestone`, `Jackfruit`, `3` lanterns (`220 cd`), `PlayerStart` (`is_spatially_loaded = False`) |
| **Kavalanūr / Kavalur** | **REAL** OSM `5159807317` *(no fake observatory domes)* | `(-465939, -348505)` | `690.7 m / 3.0°` | `253 m / 2,978 m` | `HillHouse`, `PCM_MalayaliHut`, `GrainStore`, `MarketShelter`, `Fence`, `Signboard`, `MilletPlot`, `2` lanterns (`220 cd`) |
| **Alangayam** | **REAL** OSM town `4262361230` | `(-1168049, -803510)` | `503.6 m / 1.1°` | `189 m / 4,325 m` | `PublicHall`, `MarketShandy`, `HillHouse`, `HamletCottage`, `GrainStore`, `Signboard`, `Milestone`, `2` lanterns (`220 cd`) |
| **Komattiyūr** | **REAL** OSM `5157804158` | `(209524, -560615)` | `700.2 m / 3.0°` | `53 m / 977 m` | `KAL_MalayaliHut`, `HillHouse`, `EcoPavilion`, `Fence`, `ForestPillarShrine`, `Signboard`, `1` lantern (`220 cd`) |
| **Patrakadu** | **REAL** OSM hamlet `12053673094` | `(1270824, -101304)` | `703.4 m / 4.4°` | `126 m / 2,890 m` | `TimberStation`, `HillHome`, `Signboard`, `1` lantern (`220 cd`) |
| **Beema Ridge Viewpoint** | **FICTIONAL** *(near real Bheemanmadavu valley)* | `(102000, -598000)` | `651.0 m / 3.8°` | `138 m / 164 m` | `ViewpointShelter`, `CairnStones`, `Signboard`, `1` lantern (`180 cd`) |
| **Cheyyar Valley Farmstead** | **FICTIONAL** *(shifted clear of local road)* | `(847600, 749600)` | `248.9 m / 2.1°` | clear / `296 m` | `GrainStore`, `PCM_MalayaliHut`, `Fence×2`, `MilletPlot`, `Jackfruit`, `1` lantern (`180 cd`) |
| **Kavalur Observation Post** | **FICTIONAL** | `(-488000, -268000)` | `695.7 m / 3.1°` | `176 m / 2,657 m` | `WatchTower`, `ViewpointShelter`, `Signboard`, `1` lantern (`200 cd`) |

---

## 3. Spatial Ambient Audio (`4` New Javadi Loops + `2` Reused)

All `8` `AmbientSound` emitters live on `DL_Audio` + regional Data Layer with `override_attenuation = True`, `spatialize = True`, and `auto_activate = True` (zero duplicate global audio managers):
- **New `10 s` seamless `22050 Hz` mono PCM loops** (`WorldData/Scripts/build_stage5f_c5_audio.py`): `Amb_JVD_VillageAmbience` (Jamunamarathur, Alangayam), `Amb_JVD_AgriMeadow` (Kavalanūr, CheyyarFarm), `Amb_JVD_DryForestBirds` (Sandalwood West), `Amb_JVD_NightHillAmbience` (Beema Ridge).
- **Reused loops:** `Amb_StreamLoop_TEMP` (Komutteri Lake/River), `Amb_KAL_PeriyarCascade` (Bheemanmadavu valley).

---

## 4. Visual QA Fixes Applied During Checkpoint 5

1. **UE Python `Rotator` axis order:** Fixed `unreal.Rotator(0.0, yaw, 0.0)` (which writes `pitch`!) to `unreal.Rotator(pitch=0.0, yaw=yaw, roll=0.0)` across all `Set_JVD_*` and `ClearZone_JVD_*` actors (`tilted_count = 0`).
2. **Daylight lantern exposure:** Reduced `PointLight` lanterns from `32,000 cd` / `2,800 cm` to `180–220 cd` / `850 cm` (`cast_shadows = False`) — eliminated white auto-exposure blowout while preserving warm local dusk lighting.
3. **Roof-slope face winding:** Reversed `add_hipped_roof`, `add_gable_roof`, and `PublicHall` porch top-face winding (`inward_roof_slopes = 0`), reimported all `7` meshes, and visually verified solid sunlit terracotta roofs across all recaptured screenshots.
4. **Cheyyar Farmstead road clearance:** Shifted `CheyyarFarmstead` slightly SE from `(845000, 748000)` to `(847600, 749600)` so buildings sit cleanly off the local road corridor.
