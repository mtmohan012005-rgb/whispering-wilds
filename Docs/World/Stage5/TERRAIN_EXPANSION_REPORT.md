# Stage 5A Terrain & Western Ghats Expansion Report

**Map Asset:** `/Game/TheWhisperingWilds/Maps/L_TN_WesternGhats`
**Template:** `/Engine/Maps/Templates/OpenWorld` (World Partition enabled)
**Playable Domain:** `20.160 km × 20.160 km` (`2017 × 2017` pixels @ `10.0 m/px`, UE world `[-1008000, +1008000]` cm on X & Y)
**Geographic Provenance:** Copernicus GLO-30 DEM tile `Copernicus_DSM_COG_10_N11_00_E076_00_DEM.tif` (`SHA-256: 717EDB70DCD7F132EBF44466189A9F461D8137B3C36713EE407B8456F1F14884`)
**Elevation Span:** `391.81 m` to `2,633.01 m` (`2,241.20 m` relief; max slope `79.34°`)

---

## 1. Heightmap Import & World Partition Setup

- **Importer Script:** `WorldData/Scripts/build_western_ghats_terrain.py` (uses `WorldData/Derived/WesternGhats_20km_2017x2017_packed_rgba.png` -> `/Game/TheWhisperingWilds/World/Terrain/T_WesternGhats_HeightPacked`, `TC_VECTOR_DISPLACEMENTMAP`, `sRGB=False`, `TF_NEAREST`).
- **Landscape Transform:**
  - `Location`: `(-1008000.0, -1008000.0, 151240.7)` cm
  - `Scale`: `(1000.0, 1000.0, 437.7353)`
  - `Material`: `/Game/TheWhisperingWilds/World/Terrain/MI_TN_WesternGhats_Landscape` (`WaterLevelCm = 76500.0`, `ForestElevCm = 112000.0`)
- **Partitioning:** `64` `LandscapeStreamingProxy` actors (`8 × 8` tiles, `2.52 km` per tile, `p0_0_0 = (-1008000, -1008000)`, `p7_7_0 = (+756000, +756000)`), `64` `WorldPartitionHLOD` actors, and `11` Runtime Data Layers (`DL_Terrain`, `DL_Sky`, `DL_Water`, `DL_Vegetation`, `DL_RoadsSettlements`, `DL_Audio`, `DL_Navigation` plus regional layers `DL_Region_OotyDoddabetta`, `DL_Region_CoonoorGhat`, `DL_Region_AvalancheValleys`, `DL_Region_MudumalaiShola`).

### Elevation Verification Line-Traces (Live UE Collision Trace)

| Landmark / Probe | UE `(X, Y)` cm | DEM Expected (cm) | UE Line-Trace (cm) | Delta (cm) |
|---|---:|---:|---:|---:|
| Doddabetta Peak `[REAL]` | `(24000, -406000)` | `263301.0` | `263043.8` | `-257.2` (~0.1% peak cell sample) |
| Pykara Reservoir Basin `[REAL]` | `(-830000, -671000)` | `213542.0` | `213539.3` | `-2.7` |
| Ooty Saddle Hub `[REAL]` | `(-110000, -129000)` | `194388.0` | `199815.5` | `+5427.5` (slope adj. point) |
| Avalanche Valley `[REAL]` | `(-229000, 647000)` | `172507.0` | `172505.1` | `-1.9` |
| Coonoor Cliff Rim `[REAL]` | `(489000, 562000)` | `199627.0` | `199623.7` | `-3.3` |
| Kallar Plunge Pool `[REAL]` | `(648000, 841000)` | `83075.0` | `83073.4` | `-1.6` |
| Map Corners (`NW / NE / SW / SE`) | `(±990000, ±990000)` | `—` | `212106.3 / 186132.8 / 173096.5 / 42921.6` | Orientation verified (`-Y=N, +X=E, +Z=Up`) |

---

## 2. Hydrology & Cliff Waterfall Cascade (`DL_Water` / `DL_Audio`)

- **`WaterZone_WG`**: covers `(2100000 × 2100000)` cm (`WaterBody` static-mesh tiles enabled; `affects_landscape = False` to preserve exact Copernicus DEM elevations across `64` proxies).
- **Water Bodies:**
  - `WaterBodyLake_WG_Pykara` at `(-918000, -821000, 214111.2)` (`Pykara Basin`, `0.0°` natural slope).
  - `WaterBodyLake_WG_KallarPool` at `(650000, 857000, 78060.1)` (`Waterfall Plunge`, `0.3°` natural slope).
  - `WaterBodyRiver_WG_OotyAvalanche` (monotonically sloped downhill from Ooty Saddle `~2005 m` to Avalanche Valley `~1806 m`).
  - `WaterBodyRiver_WG_CoonoorCascade` (Coonoor Spring `~1912 m` -> Waterfall Crest `1880 m`).
  - `WaterBodyRiver_WG_KallarOutflow` (Plunge Pool `~780 m` -> Kallar Downstream `~597 m`).
- **Coonoor Escarpment Waterfall:** `8` scaled translucent animated `SplineMeshActor` cascade segments (`WaterfallRibbon_00..07`, fanned `1.2x` crest -> `3.4x` plunge), `2` `NiagaraActor` emitters (`WaterfallMist_Crest`, `WaterfallMist_Plunge` using `NS_WG_WaterfallMist`), and `2` spatial `AmbientSound` emitters (`Amb_WG_WaterfallCrest`, `Amb_WG_WaterfallPlunge`).

---

## 3. Terrain-Traced Roads, Trails, Bridges & Settlements (`DL_RoadsSettlements`, `DL_Navigation`)

Solved directly on the DEM grid via slope-penalized A* (`WorldData/Scripts/plan_western_ghats_routes.json` & `build_western_ghats_hydro_roads.py`, `89` total road/trail `SplineMeshActor`s + `8` waterfall ribbons = `97` `SplineMeshActor`s):
- **Mountain Highways (`SM_WG_RoadSegment`):** `RoadSeg_MudumalaiOoty` (`16` spans), `RoadSeg_OotyAvalanche` (`13` spans), `RoadSeg_OotyCoonoorTea` (`15` spans), `RoadSeg_CoonoorHairpin` (`24` switchback spans climbing ~`960 m` relief).
- **Forest Trails (`SM_WG_TrailSegment`):** `TrailSeg_AvalancheAnamalai` (`13` spans), `TrailSeg_PykaraMudumalai` (`8` spans).
- **Crossings & Roadside Props:** `3` `SM_WG_TimberBridge` spans (`Bridge_WG_AvalancheValley`, `Bridge_WG_CoonoorStream`, `Bridge_WG_KallarOutflow`), junction `SM_WG_WoodenSignpost` actors, `SM_WG_MilestonePost` posts, and `SM_WG_CairnStones`.
- **Fictional Settlements & Landmarks `[FICTIONAL]`:**
  - **Avalanche Ghats Hamlet** `(-293000, 572000)`: `4` `SM_WG_HamletCottage` dwellings, `1` `SM_WG_WatchTower`, courtyard hearth cairn + warm amber lantern, `12` terraced kitchen tea shrubs, `NavMesh_WG_AvalancheHamlet`.
  - **Ooty Saddle Staging Outpost** `(-61000, -43000)`: cottage + watchtower + `NavMesh_WG_OotyHub` adjacent to `PlayerStart`.
  - **Ridge Lookouts:** `Anamalai` south lookout (`-627000, 588000`), `Doddabetta` peak tower (`24000, -406000`), and `Coonoor Waterfall` overlook (`602000, 636000`, `NavMesh_WG_WaterfallOverlook`).

---

## 4. Production PCG Biome Population (`15` Volumes, `149,332` Verified Instances)

Measured via `gather_step4_stats.py` (`431` total level actors; all meshes filtered by `PCGClearZone` exclusions along roads, settlements, and lakes):

| Region / Volume | Biome Graph (`PCG_WG_*`) | Live Instances |
|---|---|---:|
| `PCG_WG_Ooty_Forest` | `PCG_WG_SholaForest` (`820–2280 m`) | `5,457` |
| `PCG_WG_Ooty_Ground` | `PCG_WG_GroundCover` (`780–2540 m`) | `13,634` |
| `PCG_WG_Doddabetta_Conifer` | `PCG_WG_ConiferRidge` (`1900–2580 m`) | `5,421` |
| `PCG_WG_Doddabetta_Rocks` | `PCG_WG_CliffOutcrops` (`720–2640 m`) | `4,276` |
| `PCG_WG_Mudumalai_Shola` | `PCG_WG_SholaForest` | `7,490` |
| `PCG_WG_Mudumalai_Ground` | `PCG_WG_GroundCover` | `16,880` |
| `PCG_WG_Pykara_Forest` | `PCG_WG_SholaForest` | `4,274` |
| `PCG_WG_Pykara_Ground` | `PCG_WG_GroundCover` | `9,404` |
| `PCG_WG_Avalanche_Forest` | `PCG_WG_SholaForest` | `6,532` |
| `PCG_WG_Avalanche_Ground` | `PCG_WG_GroundCover` | `14,166` |
| `PCG_WG_Avalanche_Rocks` | `PCG_WG_CliffOutcrops` | `4,222` |
| `PCG_WG_Coonoor_Tea` | `PCG_WG_TeaPlantation` (`1520–2120 m`) | `39,601` |
| `PCG_WG_Coonoor_Forest` | `PCG_WG_SholaForest` | `6,353` |
| `PCG_WG_Coonoor_Cliffs` | `PCG_WG_CliffOutcrops` | `6,673` |
| `PCG_WG_Kallar_Forest` | `PCG_WG_SholaForest` | `4,949` |
| **Total Production Biome Instances** | **5 Production PCG Graphs** | **`149,332`** |

---

## 5. Multi-Region Elevation Datasets Prepared (Future Sub-Regions)

Repeatable `WorldData/Scripts/build_region_heightmap.py` pipeline also derived verified `2017 × 2017` DEM packages for adjacent Stage 5B+ expansions:
- `Anamalai_Valparai_8km_2017x2017_*` (`N10_00_E076_00`, `733.33–1650.32 m`)
- `KolliHills_EasternGhats_8km_2017x2017_*` (`N11_00_E078_00`, `506.84–1338.27 m`)
- `Agasthyamalai_8km_2017x2017_*` (`N08_00_E077_00`, `260.60–1818.75 m`)

---

## 6. Visual Inspection Loop Fixes (Verified in Screenshots)

1. Fixed UE Python `unreal.Rotator(roll, pitch, yaw)` positional argument bug (`fix_western_ghats_rotations.py`, `98` packages saved).
2. Fixed `MI_TN_WesternGhats_Landscape` `WaterLevelCm` (`213500 -> 76500`) & `ForestElevCm` (`155000 -> 112000`) so montane biomes render lush highland turf and granite rock slopes instead of wet shoreline soil.
3. Rebuilt `SM_WG_WatchTower` (`180` tris, full-height columns up to roof) and `SM_WG_HamletCottage` roof alignment; fixed `ExponentialHeightFog` base (`Z = 55000`, `falloff = 0.045`) to eliminate opaque lower-canyon fog; fixed lantern `LinearColor` amber channel swap (`PointLight` BGRA vs LinearRGB); added bend `PCGClearZone` exclusions and grounded trail endpoints (`polish_step4_final.py`).
4. Inspected fresh captures: [s5a_p4_avalanche_hamlet.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_p4_avalanche_hamlet.png), [s5a_p4_coonoor_tea.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_p4_coonoor_tea.png), [s5a_p4_coonoor_waterfall.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_p4_coonoor_waterfall.png), [s5a_p4_pykara_lake.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_p4_pykara_lake.png).
