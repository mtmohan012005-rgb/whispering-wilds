# Stage 5F Checkpoint 3 — Javadi Hills PCG Graph & Volume Report

**PCG Graph Folder:** `/Game/TheWhisperingWilds/World/JavadiHills/PCG/` (`8` `.uasset` files, `2,250,151` B total)
**Build / Upgrade Scripts:** `WorldData/Scripts/build_javadi_pcg.py`, `WorldData/Scripts/upgrade_c3_natural_forest.py`
**Verification Script:** `WorldData/Scripts/verify_javadi_pcg_persistence.py`

---

## 1. Verified Graph Architecture (`14` Connected Nodes, `14` Output Edges, `0` Disconnected)

Unlike earlier stages where slope filtering was only added on `RockyRidges`, **all `8` `PCG_JVD_*` graphs** share a complete, verified 14-node pipeline with elevation, slope, **coherent 2D Perlin spatial noise** (`PCGSpatialNoiseSettings`, `154–222 m` grove wavelength), **post-noise `ClumpFilter`** (carving curving sunlit clearings), micro density jitter, scale/rotation variation (`scale_z 0.65..1.52`), grounding offset (`-8..-1 cm`), reusable `PCGClearZone` exclusion input, culling, and explicit collision profiles:

1. `Landscape` (`PCGGetLandscapeSettings`) `.Out` → `Sampler.Surface`
2. `Sampler` (`PCGSurfaceSamplerSettings`, `looseness=1.35`, focused biome `ppsm`) `.Out` → `ForestMaxZ.In`
3. `ForestMaxZ` (`PCGFilterByAttributeSettings`, `LESSER` max Z cm) `.InsideFilter` → `ForestMinZ.In`
4. `ForestMinZ` (`PCGFilterByAttributeSettings`, `GREATER` min Z cm) `.InsideFilter` → `ClearZoneDiff.Source`
5. `GetActorData_0` (`PCGDataFromActorSettings`, `actor_selection_tag = "PCGClearZone"`, `GET_SINGLE_POINT`) `.Out` → `BoundsModifier_0.In`
6. `BoundsModifier_0` (`PCGBoundsModifierSettings`, `SCALE (1.4, 1.5, 4.0)`) `.Out` → `ClearZoneDiff.Differences`
7. `ClearZoneDiff` (`PCGDifferenceSettings`, `BINARY`, `keep_zero_density_points = False`) `.Out` → `NormalToDensity_0.In`
8. `NormalToDensity_0` (`PCGNormalToDensitySettings`, `normal=(0,0,1)`, `strength=1.0`) `.Out` → `DensityFilter_0.In`
9. `DensityFilter_0` (`PCGDensityFilterSettings`, biome slope window `[lower_bound, upper_bound]`, `keep_zero_density_points = False`) `.Out` → `Spatial Noise_0.In`
10. `Spatial Noise_0` (`PCGSpatialNoiseSettings`, `PERLIN2D`, `iterations=3`, `contrast=1.65`, `MAGIC_SCALE_FACTOR=0.0001`, `scale3d=0.45..0.65`) `.Out` → `DensityFilter_1.In`
11. `DensityFilter_1` (`PCGDensityFilterSettings`, `[clump_lo, 1.0]`, carves natural sunlit clearings between dense groves) `.Out` → `DensityNoise.In`
12. `DensityNoise` (`PCGAttributeNoiseSettings`, `MULTIPLY`, `0.72..1.0` subtle per-point variation) `.Out` → `Randomise.In`
13. `Randomise` (`PCGTransformPointsSettings`, `yaw=0..360°`, tilt `±1.5..6°`, widened height `scale_z 0.65..1.52`, `offset Z = -8..-1 cm`) `.Out` → `Spawner.In`
14. `Spawner` (`PCGStaticMeshSpawnerSettings`, weighted entries incl. `SM_JVD_ExposedRoots_A` in 4 woodland/riparian biomes, culling distances, `cast_shadow`, explicit `BodyInstance` collision profile) `.Out` → `DefaultOutputNode.Out`

*(Verified exact `edges_out = 14`, `0` disconnected nodes across all `8` graphs.)*

### Spatial Clustering Proof (`PCG_JVD_Sandalwood_West`, `13 × 13` Grid of `100 m × 100 m` Cells)
- **`34` completely zero-tree natural clearings** (`50` cells `≤ 10` instances = `29.6%` sunlit glades)
- **`51` dense clustered forest grove cells** (`≥ 100` instances/ha, up to **`144`/ha**)
- `min = 0`, `median = 52`, `mean = 60.4`, `max = 144`, `stdev = 51.8` (CV `= 0.86`) — organic patchiness rather than uniform grid dispersion.

---

## 2. Live Reusable Exclusion Verification (`PCGClearZone`)

No fictitious roads, trails, water, bridges, or settlement actors were created during Checkpoint 3. Every graph includes the live `PCGDataFromActorSettings(tag="PCGClearZone")` → `BoundsModifier` → `PCGDifferenceSettings.Differences` path ready for Checkpoint 4+ exclusion volumes.

**Non-destructive live test on `PCG_JVD_Sandalwood_West` (post-upgrade 14-node DAG):**
- Baseline generated count: **`11,300`** instances
- Temporary `700 m × 700 m` `StaticMeshActor` (`Cube`) tagged `PCGClearZone` placed over a spawned `SM_JVD_SandalwoodTree_A` position & regenerated: **`9,883`** instances (**`1,417` instances cleanly excluded**; note `TriggerBox` is ignored by `GET_SINGLE_POINT`, whereas `StaticMeshActor` works deterministically — matching Checkpoint 4+ roads/bridges/settlements)
- Temporary actor deleted (`leftovers = []`) & volume regenerated: **`11,300`** instances exact deterministic restore.

*(Pre-upgrade 12-node test also verified `12,065 → 8,747 → 12,065`, `-3,318` instances.)*

---

## 3. Graph Inventory, Culling & Collision Summary

| Graph Asset | File Size (B) | `ppsm` | Noise Scale / `clump_lo` | Elev (m) | Slope `cos` | Understory Cull (cm) | Canopy / Rock Cull (cm) | Blocking / `NoCollision` Profiles |
| --- | ---: | ---: | --- | --- | --- | --- | --- | --- |
| `PCG_JVD_Sandalwood` | `287,127` | `0.0132` | `0.48` (`~208 m`) / `0.48` | `540–880` | `0.927–1.0` | `8500–16500` | `19000–31000` (shadow) | Trees, Log & Roots (`w=22`): `BlockAll`; Scrub & Grass: `NoCollision` |
| `PCG_JVD_Bamboo` | `282,203` | `0.0145` | `0.55` (`~182 m`) / `0.49` | `470–790` | `0.899–1.0` | `8500–17000` | `17500–31000` (shadow) | Teak, Log & Roots (`w=20`): `BlockAll`; Bamboo & Fern: `NoCollision` |
| `PCG_JVD_DryDeciduous` | `291,677` | `0.0125` | `0.45` (`~222 m`) / `0.46` | `440–960` | `0.883–1.0` | `9000–17000` | `20000–32000` (shadow) | Trees, Snag, Log & Roots (`w=20`): `BlockAll`; Scrub: `NoCollision` |
| `PCG_JVD_ScrubForest` | `277,823` | `0.0155` | `0.52` (`~192 m`) / `0.46` | `210–620` | `0.883–1.0` | `10000–16500` | `13000–28000` | Sandalwood & Granite: `BlockAll`; Scrub & Acacia: `NoCollision` |
| `PCG_JVD_HillGrassland` | `277,966` | `0.0175` | `0.50` (`~200 m`) / `0.44` | `780–1170` | `0.848–1.0` | `9000–16500` | `14000–30000` | Shola & Granite: `BlockAll`; Grass & Scrub: `NoCollision` |
| `PCG_JVD_Riverbanks` | `282,707` | `0.0155` | `0.60` (`~167 m`) / `0.47` | `220–735` | `0.899–1.0` | `8500–15500` | `12000–26000` | RiverBoulder & Roots (`w=18`): `BlockAll`; Reed, Fern & Bamboo: `NoCollision` |
| `PCG_JVD_Agriculture` | `277,597` | `0.0140` | `0.65` (`~154 m`) / `0.45` | `615–820` | `0.978–1.0` | `10500–17500` | `19000–32000` (shadow) | Tamarind, Jackfruit & Orchard: `BlockAll`; MilletPlot: `NoCollision` |
| `PCG_JVD_RockyRidges` | `273,051` | `0.0135` | `0.55` (`~182 m`) / `0.43` | `280–950` | `0.0–0.946` | `10000–16500` | `15000–28000` | BlueGranite & RiverBoulder: `BlockAll`; Scrub: `NoCollision` |

*(Note: `PCG_JVD_RockyRidges` retains the `SM_KAL_CharnockiteRock_A` → `SM_ANM_RiverBoulder_A` swap to avoid Stage 5E's inverted-winding rock slivers without modifying any Stage 5E asset.)*

---

## 4. Per-Volume Persistence Table (`16` Non-Overlapping `1.25–1.45 km` Core Volumes)

All `16` volumes run `PCGComponentGenerationTrigger.GENERATE_ON_DEMAND`, `is_spatially_loaded = True`, assigned to `DL_Vegetation` plus their matching regional `DL_JVD_*` Data Layer, and survived fresh cold-reload (`verify_javadi_pcg_persistence.main()`) with **`0` empty volumes** and **`0` regenerated instances**:

| `PCGVolume` Label | Assigned Graph | Center (cm) | Footprint (km) | Regional Data Layer | `SM_JVD_ExposedRoots_A` | Persisted Instances |
| --- | --- | --- | --- | --- | ---: | ---: |
| `PCG_JVD_Agri_Jamunamarathur` | `PCG_JVD_Agriculture` | `(360000, -280000, 77758)` | `1.30 × 1.30` | `DL_JVD_JamunamarathurValley` | `0` | `13,144` |
| `PCG_JVD_Agri_KavalurPlateau` | `PCG_JVD_Agriculture` | `(-429800, -340000, 67401)` | `1.25 × 1.25` | `DL_JVD_KavalurPlateau` | `0` | `15,505` |
| `PCG_JVD_Bamboo_BeemaValley` | `PCG_JVD_Bamboo` | `(75600, -628600, 63887)` | `1.30 × 1.30` | `DL_JVD_KomutteriBasin` | `715` | `11,544` |
| `PCG_JVD_Bamboo_WestGorge` | `PCG_JVD_Bamboo` | `(-780000, 260000, 67492)` | `1.30 × 1.30` | `DL_JVD_KavalurPlateau` | `859` | `13,349` |
| `PCG_JVD_DryDecid_East` | `PCG_JVD_DryDeciduous` | `(620000, -180000, 73874)` | `1.40 × 1.40` | `DL_JVD_JamunamarathurValley` | `987` | `15,343` |
| `PCG_JVD_DryDecid_North` | `PCG_JVD_DryDeciduous` | `(-220000, -680000, 65578)` | `1.40 × 1.40` | `DL_JVD_KavalurPlateau` | `903` | `13,865` |
| `PCG_JVD_DryDecid_South` | `PCG_JVD_DryDeciduous` | `(-20000, 640000, 73977)` | `1.40 × 1.40` | `DL_JVD_CheyyarEscarpment` | `915` | `14,153` |
| `PCG_JVD_Grass_SEScarpCrest` | `PCG_JVD_HillGrassland` | `(140000, 990000, 89306)` | `1.30 × 1.30` | `DL_JVD_CheyyarEscarpment` | `0` | `22,920` |
| `PCG_JVD_Grass_SWHighPoint` | `PCG_JVD_HillGrassland` | `(-1190000, 605000, 113362)` | `1.30 × 1.30` | `DL_JVD_KavalurPlateau` | `0` | `18,613` |
| `PCG_JVD_River_CheyyarOutflow` | `PCG_JVD_Riverbanks` | `(543200, 884800, 40719)` | `1.30 × 1.30` | `DL_JVD_CheyyarEscarpment` | `492` | `9,114` |
| `PCG_JVD_River_KomutteriBasin` | `PCG_JVD_Riverbanks` | `(270200, -543200, 69304)` | `1.25 × 1.25` | `DL_JVD_KomutteriBasin` | `745` | `14,757` |
| `PCG_JVD_Rock_EastEscarpment` | `PCG_JVD_RockyRidges` | `(820000, 340000, 75670)` | `1.45 × 1.45` | `DL_JVD_CheyyarEscarpment` | `0` | `8,010` |
| `PCG_JVD_Sandalwood_Central` | `PCG_JVD_Sandalwood` | `(-40000, 220000, 66027)` | `1.35 × 1.35` | `DL_JVD_JamunamarathurValley` | `585` | `10,705` |
| `PCG_JVD_Sandalwood_West` | `PCG_JVD_Sandalwood` | `(-590000, -120000, 70002)` | `1.35 × 1.35` | `DL_JVD_KavalurPlateau` | `651` | `11,300` |
| `PCG_JVD_Scrub_AlangayamNW` | `PCG_JVD_ScrubForest` | `(-1150000, -1080000, 49683)` | `1.35 × 1.35` | `DL_JVD_KavalurPlateau` | `0` | `18,065` |
| `PCG_JVD_Scrub_CheyyarSE` | `PCG_JVD_ScrubForest` | `(880000, 940000, 23606)` | `1.35 × 1.35` | `DL_JVD_CheyyarEscarpment` | `0` | `15,670` |
| **TOTAL (`16` Volumes / `8` Graphs)** | **All `8` verified** | **`28.224 km` subregion** | **Core grove boxes** | **`DL_Vegetation` + `DL_JVD_*`** | **`6,852`** | **`226,057` (`0` empty)** |
