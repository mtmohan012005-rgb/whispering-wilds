# Kalrayan Hills & Eastern Ghats World Design (`L_TN_KalrayanHills`)

## 1. Geographic Grounding & Honest Provenance
Kalrayan Hills (`கல்வராயன் மலை`, `TN_KALRAYAN`) represents the **Periya Kalrayan** and **Chinna Kalrayan** Eastern Ghats massifs spanning Salem and Kallakurichi districts, draining into the **Gomukhi** and **upper Manimuktha** watersheds. All elevation terrain, valleys, escarpments, and major watershed alignments come directly from the verified Copernicus GLO-30 DEM tile `Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif` without invented real-world coordinates or synthetic rectangular walls.

- **Map Asset:** `/Game/TheWhisperingWilds/Maps/L_TN_KalrayanHills`
- **World Partition Extent:** `28.224 km × 28.224 km` (`-1,411,200 cm` to `+1,411,200 cm`), `64` `LandscapeStreamingProxy` actors (`8 × 8` grid) + HLOD (`/Game/TheWhisperingWilds/Maps/L_TN_KalrayanHills_HLOD0_Instancing`).
- **Offsite Truth Discipline:** The main Manimuktha Dam (`~11.808° N, 78.989° E`) lies east outside the `78.58548°–78.84452° E` Kalrayan DEM window and is **not** falsely placed inside the playable terrain; instead, verified upper **Manimuktha NE tributaries** flowing down toward the eastern foothill outflow represent that watershed honestly.

## 2. Waypoints, Landmarks & REAL vs `[FICTIONAL]` Classification

| Waypoint / Area | Coords `(X, Y, Z cm)` | DEM Elev | Classification & Role |
|---|---|---|---|
| `PeriyaKalrayan_PeakRef` | `(-971574.7, 1038179.3, 120956.9)` | `1,209.6 m` | **REAL** DEM massif crest (`11.73111° N, 78.62583° E`) |
| `Karumandurai_Ref` | `(-956647.5, -12163.1, 78497.5)` | `785.0 m` | **REAL** Karumandurai horticulture panchayat (`11.8261° N, 78.6272° E`) |
| `ChinnaKalrayan_NorthCrest` | `(-599266.7, -995166.0, 82267.0)` | `822.7 m` | **REAL** northern Chinna Kalrayan crest (`11.9150° N, 78.6600° E`) |
| `Vellimalai_Ref` | `(-42493.5, 273117.8, 68154.7)` | `681.5 m` | **REAL** Vellimalai plateau area (`11.8003° N, 78.7111° E`) |
| `PeriyarFalls_Rim` | `(672268.2, 190187.3, 62545.7)` | `625.5 m` | **REAL** Periyar Falls upper scarp rim (`11.8078° N, 78.7767° E`, `31.6°` slope) |
| `PeriyarFalls_PlungePool` | `(817600.0, 93800.0, 25906.6)` | `259.1 m` | **REAL** eastern gorge plunge basin beneath Periyar scarp |
| `Gomukhi_DamWall` / `Basin` | `(1181318.0, 441964.3, 18327.3)` | `183.3 m` | **REAL** Gomukhi Dam eastern foothills site (`11.78503° N, 78.82342° E`) |
| `Vellimalai_VillageHub` | `(-49000.0, 267400.0, 67292.8)` | `672.9 m` | **FICTIONAL** market village, Santhai shandy, granary & shrine on flat plateau bench |
| `Karumandurai_OrchardHub` | `(-971600.0, -56000.0, 78366.7)` | `783.7 m` | **FICTIONAL** farm depot, huts & millet/orchard layout on real Karumandurai bench |
| `ChinnaKalrayan_Hamlet` | `(-494200.0, -562800.0, 79991.6)` | `799.9 m` | **FICTIONAL** northern millet & sorghum hamlet |
| `PeriyaKalrayan_OverlookPad` | `(-931000.0, 1003800.0, 117028.0)` | `1170.3 m` | **FICTIONAL** forest watchtower & stone cairn overlooking Periya Peak |
| `MegamFalls_Overlook` | `(263200.0, -240800.0, 83370.4)` | `833.7 m` | **FICTIONAL** gameplay position inspired by Megam Falls |
| `Gomukhi_GateSettlement` | `(1187200.0, 473200.0, 18300.5)` | `183.0 m` | **FICTIONAL** dam checkpost & shandy downstream of spillway |
| `Manimuktha_NE_Outpost` | `(793800.0, -788200.0, 22802.8)` | `228.0 m` | **FICTIONAL** NE tributary camp |

## 3. Data Layers (`11` Runtime Data Layers)
- **Functional (`7`):** `DL_Terrain` (includes `Landscape`, `64` proxies & fixed `Landscape_WaterBrushManager`), `DL_Sky`, `DL_Water`, `DL_Vegetation`, `DL_RoadsSettlements`, `DL_Audio`, `DL_Navigation`.
- **Regional Sub-Zones (`4`):** `DL_KAL_ChinnaKalrayan`, `DL_KAL_PeriyaKalrayan`, `DL_KAL_GomukhiWatershed`, `DL_KAL_ManimukthaValley`.

## 4. Hydrology, Roads & Bridges (`kalrayan_routes.json`)
- **Water Systems:** `WaterZone_KAL`, `2` lakes (`WaterBodyLake_KAL_GomukhiDam` at `18,650 cm`, `WaterBodyLake_KAL_PeriyarPool` at `26,250 cm`), `5` masonry `GomukhiDamWall_KAL_0..4` segments, `5` A*-routed rivers (`WaterBodyRiver_KAL_GomukhiUpper`, `PeriyarToGomukhi`, `GomukhiOutflow`, `ManimukthaTrib`, `KarumanduraiBrook`), and `2` multi-segment waterfalls (`WaterfallRibbon_KAL_Periyar_0..11` continuous overlapping chute & `WaterfallRibbon_KAL_Megam_0..7` + `4` Niagara mist emitters + `2` spatial `Amb_KAL_Waterfall_*` cues).
- **Road & Trail Network:** `5` Chaikin-smoothed ghat highways (`2,157` `RoadSeg_KAL_*` `SplineMeshActor`s) and `4` forest trails (`603` `TrailSeg_KAL_*` `SplineMeshActor`s), flanked by `8` `Milestone_KAL_*` and `8` `HairpinPost_KAL_*` markers and guarded by `1,394` `ClearZone_KAL_*` (`PCGClearZone`) exclusions.
- **4 Verified `0.0 cm` Planar Bridges:** `Bridge_KAL_Bridge_GomukhiUpperHighway` (`(-33600, 663600)`), `Bridge_KAL_Bridge_PeriyarGorgeTrail` (`(1100400, 268800)`), `Bridge_KAL_Bridge_ManimukthaNEStream` (`(898800, -772800)`), and `Bridge_KAL_Bridge_KarumanduraiBrook` (`(-999600, 58800)`).
