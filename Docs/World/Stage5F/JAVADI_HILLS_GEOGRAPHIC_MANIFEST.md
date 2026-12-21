# Stage 5F Geographic Data Manifest — Javadi Hills (`TN_JAVADI`)

**Truth Discipline:** All macro coordinates, terrain elevations, river origins, major settlements, and the Vainu Bappu Observatory reference are **REAL** geographical features in Tamil Nadu. All placed in-game buildings, farm plots, campsites, bridges, checkposts, and mission locations are **FICTIONAL** / geographically inspired gameplay placements and will carry explicit `[FICTIONAL]` labeling in game data and `WBP_WorldMap`.

---

## 1. Real-World Geographic Profile
- **Range & Names:** Javadi Hills / Jawadhu Hills (`ஜவ்வாது மலை`), northern Eastern Ghats sub-range spanning **Tirupattur**, **Vellore**, and **Tiruvannamalai** districts, Tamil Nadu.
- **Broad Real Range Footprint:** ~`80 km × 32 km` massif centered roughly near `12°34′ N, 78°50′ E`, with plateau summits typically `1,100–1,150 m` (local high points rising up to ~`1,350 m` across the wider range) and characteristic **bluish-grey granite / charnockite** bedrock.
- **Climate & Monsoon Regime:** Cooler subtropical hill climate relative to surrounding Tiruvannamalai / Vellore plains; receives rainfall from both the **South-West Monsoon** (Jun–Sep) and **North-East Monsoon** (Oct–Dec), with crisp winters (Oct–Feb) and mist along ghat ridges.

---

## 2. Elevation Data Provenance & Terrain Window Plan

| Field | Specification |
|---|---|
| **Source Product** | **Copernicus DEM GLO-30 DSM** (`COP-DEM_GLO-30-DGED`, Digital Surface Model — includes canopy/structures, **not** bare-earth DTM; 30 m native, Horizontal `EPSG:4326` / WGS84, Vertical `EGM2008` / `EPSG:3855`, Point-oriented `AREA_OR_POINT=Point`) |
| **Attribution** | `(c) DLR e.V. 2010-2014 and (c) Airbus DS Geo GmbH 2014-2018, provided under COPERNICUS by the European Union and ESA.` |
| **Primary Acquired Tile** | `Copernicus_DSM_COG_10_N12_00_E078_00_DEM.tif` (`12°–13° N`, `78°–79° E`, `42,883,371 B`, SHA-256 `11A678A641238CC970C93C6A0264F3C627C697123F904DC622004F5F672E5E8F`) — **acquired & verified in Checkpoint 1** |
| **Download URL** | `https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N12_00_E078_00_DEM/Copernicus_DSM_COG_10_N12_00_E078_00_DEM.tif` |
| **Selected Javadi Hills Playable Subregion (Single-Tile Bounds)** | Center **`12.5500° N, 78.8600° E`**, side **`28,224.0 m` (`28.224 km × 28.224 km`)**, `2017 × 2017` vertices (`14.0 m/quad`, `64` `8×8` World Partition proxies). Subset of the full `~80 km × 32 km` range.<br>Verified bounds: `lat 12.422375°–12.677625° N`, `lon 78.730127°–78.989873° E` (`INSIDE_TILE = True`, DSM `min = 208.23 m`, `max = 1,164.11 m`, `relief = 955.89 m`, `scale_xy = 1400.0`, `scale_z = 186.6966`, `actor_z = 686.17 m`) |
| **Offsite Region Boundary** | **Amirthi Falls** (`~12.75° N, 79.0833° E`) lies east of `79.0° E` (`OUT_OF_TILE` in `N12_00_E078_00`) and is explicitly classified as offsite under this selected playable subregion. |
| **Heightmap Outputs (`WorldData/Derived/`)** | `Javadi_EasternGhats_28km_2017x2017_{height16,packed_rgba,hillshade}.png` + `_metadata.json` (**generated & verified in Checkpoint 1**) |

---

## 3. Verified Real Anchors vs. Fictional Gameplay Placements

### Real Geographical Anchors (`REAL`)
1. **Vainu Bappu Observatory (Kavalur):** Exact observatory site `12°34′29.56″ N, 78°49′13.24″ E` (`12.574878° N, 78.820344° E`, ~`12.5748° N, 78.8205° E`), Copernicus DSM sample `702.52–706.85 m` (`1 km` max `727.03 m`; IIA summary page gives rounded `12°34′ N, 78°50′ E` & ~`750 m` / Wikipedia ~`725 m`; Tirupattur district; UE `(-429800, -274400, 70479.4 cm)`). Inside playable subregion.
2. **Jamunamarathur:** `12°35′50″ N, 78°53′16″ E` (`12.597222° N, 78.887778° E`), Copernicus DSM centre-pixel sample `703.47 m` (`height16` `703.42 m`; `2 km` radius `633.83–776.79 m`, vs wider published locality range `780–857 m`; Jawadhu Hills taluk HQ; UE `(302400, -522200, 70342.3 cm)`). Inside playable subregion.
3. **Komutteri Lake (Kolappan Lake):** `12.5991° N, 78.8849° E`, Copernicus DSM sample `694.99 m` (`height16` `693.05 m`, UE `(270200, -543200, 69305.2 cm)`), plateau lake near Jamunamarathur. Inside playable subregion.
4. **Bheemanmadavu Waterfalls (Beema Falls):** `12.60684° N, 78.86691° E` (Mulakaddu R.F., ~`5 km` from Jamunamarathur), Copernicus DSM sample `635.37–645.15 m` (`height16` `638.88 m`, `local 7px 624.2–654.3 m`; UE `(75600, -628600, 63888.0 cm)`). Inside playable subregion.
5. **Terrain High-Point & Peak Naming QA:**
   - **`Candidate_SW_HighPoint`:** `12.49528° N, 78.74861° E`, Copernicus DSM sample `1,163.80 m` (`height16` `1,164.12 m`; UE `(-1211000, 604800, 116412.0 cm)`), alongside `SE_Scarp_Crest` (`1,124.33 m` at `12.44960° N, 78.86722° E`) and `NE_Plateau_Crest` (`984.09 m` at `12.65521° N, 78.95586° E`). Preserved as a **neutral DEM raster sample**, not claimed as Melpattu summit.
   - **Melpattu / Thenmalai *(UNRESOLVED)*:** WII botanical publication cites Melpattu on Thenmalai hills at `~1,045 m`; secondary gazetteer `geographic.org` lists Melpattu village (`Chengam taluk`) at `12.4245° N, 78.8110° E` (DSM `931.92 m`, `1 km` max `1,044.46 m`), ~`10.4 km` SE of `Candidate_SW_HighPoint`. Exact surveyed summit coordinates remain unresolved pending authoritative triangulation.
6. **Watersheds — Cheyyar, Agaram & Pambar (Verified DEM Divide):** A central structural rift saddle at `~474–487 m` (`12.55°–12.59° N`) bifurcates north to the **Agaram / NNE exit** (`389.56–421.83 m`) and south-southwest to the **Pambar / Chengam outflow** (`341.85 m`), while eastern/southeastern scarp valleys drain down to **`208.23 m`** in the **Upper Cheyyar / Polur plain**.
7. **Gateway Corridor & Offsite Boundary References:** Polur approach (`SE`), Alangayam (`NW`, foothill `503.23 m` at `12.615° N, 78.750° E` in-subregion), and Chengam (`SW`); **Amirthi Falls** (`~12.750° N, 79.0833° E`) is `OUT_OF_TILE` east of `79.0° E` and stays explicitly offsite under this selected playable subregion.

### Fictional / Inspired Gameplay Placements (`[FICTIONAL]`)
- `Jamunamarathur_MarketHub [FICTIONAL]`: plateau shandy, grain/tamarind store, Malayali huts, watchtower & shrine positioned on level ground near the real Jamunamarathur plateau area.
- `Kavalur_ObservatoryOutpost [FICTIONAL]`: fictional forest checkpost, visitor trailhead, and sky-survey lookout adjacent to the real VBO site (`observatory dome` landmark + forest buffer; non-intrusive gameplay perimeter).
- `Komutteri_LakeLanding [FICTIONAL]`: timber jetty, footbridge to the central island, and lakeside rest cairns.
- `Beema_ForestCamp [FICTIONAL]`: small ranger survey shelter and suspension/timber gorge crossing near the real Beemanmadavu cascade valley.
- `Alangayam_NW_Gate [FICTIONAL]`, `Polur_SE_GhatGate [FICTIONAL]`, `Chengam_SouthOutpost [FICTIONAL]`: gameplay entry checkposts on the DEM foothill approaches (preserving regional honesty without claiming city/town road accuracy).

---

## 4. Hydrology, Road Network, Vegetation & Wildlife Plan

### Hydrology (`DL_Water`)
- **Plateaus & Lakes:** `WaterBodyLake_JVD_Komutteri` (island sculpted naturally around central shoal) + `WaterBodyLake_JVD_BeemaPlungePool` + local forest check-dam pools (inspired by Vengalparai check dam patterns).
- **Rivers & Tributaries:** DEM thalweg-routed `WaterBodyRiver_JVD_*` splines representing upper **Cheyyar** headwater drainage, **Agaram** western branch, **Pambar** valley stream, and **Beemanmadavu** feeder stream.
- **Waterfall System:** Multi-segment overlapping waterfall chute (`WaterfallRibbon_JVD_Beemanmadavu_*`) + `NS_WG_WaterfallMist` + spatial water cascade ambience.

### Roads, Ghat Hairpins & Trails (`DL_RoadsSettlements`)
- **Ghat Highways (`SplineMeshActor` + `ClearZone_JVD_*`):** A* slope-weighted ghat climb routes from **Polur (SE)**, **Alangayam (NW)**, and **Chengam (S)** connecting onto the central **Jamunamarathur – Kavalur (VBO)** plateau spine, complete with hairpin turn posts and milestone markers.
- **Forest Trails:** Ridge & valley foot trails linking Komutteri Lake, Beemanmadavu Falls overlook, SW `Candidate_SW_HighPoint` ridge cairns, and Sandalwood reserve patrols.
- **Bridges:** Zero-gap (`0.0 cm` planar) timber/masonry crossings over Cheyyar, Agaram, and Pambar river intersections with verified blocking collision.

### Vegetation Profiles (`8` Biome Bands — `DL_Vegetation`)
1. `PCG_JVD_DryDeciduous`: Main plateau & mid-slope Eastern Ghats deciduous canopy (`550–1050 m`).
2. `PCG_JVD_ScrubFoothills`: Lower warm slopes toward Chengam/Alangayam/Polur plains (`< 600 m`) with thorny scrub acacia.
3. `PCG_JVD_SandalwoodReserve`: Protected reserve forest pockets featuring native **sandalwood (*Santalum album*)** trees and medicinal understory.
4. `PCG_JVD_BambooValleys`: Moist shaded drainage hollows with **native bamboo clumps** and moister leaf litter.
5. `PCG_JVD_BlueGraniteRidges`: Steep cliff/escarpment normals (`PCGNormalToDensity` slope filter) showcasing **bluish-grey granite outcrops**.
6. `PCG_JVD_RiparianStreams`: Dense reeds, ferns, and boulders lining Cheyyar, Agaram, Pambar, and Komutteri margins.
7. `PCG_JVD_TribalOrchardsMillet`: Plateau patta cultivation plots near Jamunamarathur/Vellimalai slopes — jackfruit, tamarind, mango, guava/pomegranate & minor millets (`NoCollision` crop meshes).
8. `PCG_JVD_PlateauClearings`: Open meadow herbs, scattered shade trees, fallen logs, and rock cairns around observatories and trail clearings.

### Wildlife Habitat Zones (`7` Non-Spawning `BP_WildlifeHabitatZone` Metadata Volumes)
- `HAB_JVD_SpottedDeer` (open mixed deciduous clearings near Jamunamarathur, Dawn/Dusk)
- `HAB_JVD_BarkingDeer` (dense bamboo/moist valley hollows, Crepuscular)
- `HAB_JVD_SlothBear` (rocky granite caves & scrub-deciduous slope transition, Nocturnal)
- `HAB_JVD_WildBoar` (orchard & millet cultivation edges, Nocturnal)
- `HAB_JVD_BonnetMacaque` (Kavalur / plateau road verges & Beema valley, Diurnal)
- `HAB_JVD_PorcupineAndJackal` (lower dry scrub foothills & Agaram banks, Nocturnal)
- `HAB_JVD_PeafowlAndHornbill` (sandalwood & riparian tall-canopy belts, Diurnal)
