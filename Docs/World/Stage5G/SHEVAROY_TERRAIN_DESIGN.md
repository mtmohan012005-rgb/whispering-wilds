# Stage 5G Checkpoint 1 — Shevaroy Hills Terrain Design

**Date:** `2026-12-21`
**Map Target (Future Checkpoint 2):** `/Game/TheWhisperingWilds/Maps/L_TN_ShevaroyHills`
**Heightmap Prefix:** `WorldData/Derived/Shevaroy_EasternGhats_20km_2017x2017_*`
**Visual Evidence Inspected:** `Shevaroy_EasternGhats_20km_2017x2017_hillshade.png` + scratch diagnostic overlay with verified OSM `SH-188` polylines and landmark pins.

---

## 1. Visual Terrain Quality Review (Hillshade + OSM Alignment)

1. **Mountain Ridges & Structural Lineament:**
   - Dominant **SW–NE Eastern Ghats ridge spine** rises smoothly from the western/southern Salem plain (`305–420 m`) to the Servarayan / Solaikaradu crest (`1,603–1,641 m`).
   - Sharp **north–south / SW–NE fault-controlled eastern valley** cleanly separates the central plateau from the eastern spur framing the `SH-188` Kuppanur ascent.
2. **Coffee Plantation & Upland Plateaus (`1,300–1,620 m`):**
   - Rolling high-elevation tableland wraps cleanly from **Lady's Seat** (`1,372 m`, SW) through **Yercaud Lake / Town** (`1,347–1,412 m`), **National Orchidarium** (`1,420 m`), **Botanical Garden** (`1,436 m`), **Pagoda Point** (`1,366 m`, SE), **Nagalur** (`1,367 m`), and up to **Servarayan Temple** (`1,612 m`). Ideal terrain pockets for future `PCG_SHV_CoffeeEstate` (`SM_KHL_CoffeeBush_A` under shade trees), `PCG_SHV_SholaEvergreen`, and `PCG_SHV_HillOrchards`.
3. **Valleys, Escarpments & Gorges:**
   - **NW Karadiyur escarpment** drops sharply (`276 m` relief in `600 m`) overlooking the western plains.
   - **Killiyur Falls gorge (`11.79060, 78.19709`)** cuts directly NW below Yercaud Lake's `1,347 m` basin with **`254.2 m` local relief** (`1,142–1,396 m`), validating real downstream overflow drainage visually on the hillshade.
   - Deep **SE/NE ravines** (`Vaniyar` direction) provide natural corridors for `PCG_SHV_KottacheduTeak` & `PCG_SHV_RiparianStreams`.
4. **`SH-188` Terrain Corridor:**
   - Verified OSM `SH-188` Salem–Yercaud hairpins climb directly up the SW escarpment spurs past Lady's Seat to the Yercaud basin; verified OSM `SH-188` Kuppanur–Yercaud switchbacks hug the eastern valley flank straight down to Kuppanur (`375 m`).
   - **Steep-grade engineering note:** `p95 slope = 33.98°`, `max = 66.43°`. Checkpoint 4 road ribbons will require Chaikin smoothing, road-bench height clamping, and `(x, -y, z)` + `(v0, v2, v1)` OBJ winding to prevent edge clipping on the `20` hairpin curves.
5. **Minor DSM Surface Artifacts & Boundary Quality:**
   - Lower SW plain (Salem periphery) exhibits subtle quarry/building/tree-clump bumps intrinsic to a `30 m` **DSM** resampled cubically to `10 m/quad`. No NoData holes, zero tile seams, zero edge cliffs (max 1-px border jump `6.94–8.59 m`).

---

## 2. Unreal Landscape & World Partition Plan (For Checkpoint 2 — Not Built Yet)

| Parameter | Value |
| --- | --- |
| Map Name | `L_TN_ShevaroyHills` (`OpenWorld` template) |
| Vertices / Quads | `2017 × 2017` vertices / `2016 × 2016` quads |
| Quad Size / Actor Scale XY | `10.000 m` / `1000.0` (`20.160 km × 20.160 km`) |
| `actor_scale_z` | `261.0960` |
| `actor_location_z_m` | `973.491 m` (`97,349.1 cm`) |
| Streaming Layout | `8 × 8` (`64` `LandscapeStreamingProxy` actors, `2,520 m` each) |
| HLOD Layer | `L_TN_ShevaroyHills_HLOD0_Instancing` (`64` `WorldPartitionHLOD` actors) |
| Landscape Material | New `MI_TN_ShevaroyHills_Landscape` (parent `M_KAL_Landscape`, **zero** edits to shared parent) |
| Volumetric Cloud (Day 1) | `MI_TN_VolumetricClouds` (`3.2 km` bottom, `5.5 km` height, `340.0 km` max trace distance) |
| Rendering Target | `D3D11 SM5`, `Nanite = False`, `r.DynamicGlobalIlluminationMethod = 0`, `set_lods` only |

---

## 3. Biome Elevation Zonation Plan (PCG Strategy — Future Checkpoint 3)

| Elevation Band | `%` of Map | Proposed Biome / PCG Graphs | Reused Core Assets |
| --- | ---: | --- | --- |
| `< 500 m` | `37.7%` | `PCG_SHV_ScrubFoothills` | `SM_KHL_DryScrub_A`, `SM_JVD_ScrubBush_A`, `SM_KAL_ScrubAcacia_A` |
| `500–900 m` | `21.0%` | `PCG_SHV_DryDeciduous`, `PCG_SHV_KottacheduTeak` (NE) | `SM_KHL_DryDeciduous_A`, `SM_KAL_TeakTree_A`, `SM_KAL_DeciduousTree_A` |
| `900–1,200 m` | `22.5%` | `PCG_SHV_RiparianStreams`, `PCG_SHV_CharnockiteRidges` | `SM_KAL_CharnockiteRock_A`, `SM_ANM_RiverBoulder_A`, `SM_ANM_BambooClump_A` |
| `1,200–1,450 m` | `15.8%` | `PCG_SHV_CoffeeEstate`, `PCG_SHV_HillOrchards` | `SM_KHL_CoffeeBush_A`, `SM_KHL_JackfruitTree_A`, `SM_KAL_OrchardTree_A`, `SM_KHL_CropPlot_A` |
| `>= 1,450 m` | `2.9%` | `PCG_SHV_SholaEvergreen` | `SM_KAL_SholaTree_A`, `SM_JVD_ExposedRoots_A`, `SM_JVD_FallenLog_A` |

*Target `16` focused `1.25–1.95 km` PCG volumes (`160k–215k` persisted instances), distance-culled non-shadow undergrowth (`65–115 m`), targeting `>= 32.0 FPS` at `1280×720` on `i3-N305` / `Intel UHD` in clean RAM (`>= 1.2 GB` free).*
