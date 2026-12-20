# Kalrayan Hills PCG Generation & Persistence Report

## 1. Graph Architecture Audit (`8` Biome Graphs)
All `8` `PCGGraph` assets under `/Game/TheWhisperingWilds/World/KalrayanHills/PCG/` passed automated node and edge inspection:
- **Standard Biomes (`10` nodes / `10` edges each):** `PCGGetLandscapeSettings` -> `PCGSurfaceSamplerSettings` -> `PCGFilterByAttributeSettings` (`GREATER` min elevation Z, `LESSER` max elevation Z) -> `PCGDataFromActorSettings` (tag `PCGClearZone`) -> `PCGBoundsModifierSettings` -> `PCGDifferenceSettings` -> `PCGAttributeNoiseSettings` -> `PCGTransformPointsSettings` -> `PCGStaticMeshSpawnerSettings`.
- **Slope-Filtered Ridge Biome (`12` nodes / `12` edges):** `PCG_KAL_RockyRidges` adds `PCGNormalToDensitySettings` (`Z`) + `PCGDensityFilterSettings` (`0.0 .. 0.90`) between `PCGDifferenceSettings` and `PCGAttributeNoiseSettings`, restricting Charnockite rock and gorge boulder spawning to steeper Periya/Periyar slopes.
- **Exclusion Discipline:** `1,394` `ClearZone_KAL_*` `PCGClearZone` actors (roads, trails, bridges, reservoir basins, dam bund wall, and settlement plazas) feed `PCGDifferenceSettings`, keeping roads, settlements, bridges, and water unobstructed across every biome.
- **Generation Mode & Persistence:** Every `PCGVolume` runs `PCGComponentGenerationTrigger.GENERATE_ON_DEMAND` (`1`), generated cleanly during build (`generate_local(True)`) and saved into its World Partition ExternalActor package.

## 2. Iterative Density & Visual Polish Tuning
- **Initial Wide Pass:** `16` `4.4–5.4 km` volumes (`ppsm = 0.00028–0.00072`) yielded `163,728` instances and `42.96 FPS`, but PIE visual inspection (`task-5734` captures) showed sparse canopy/orchard/riparian presence near settlements and gorge corridors.
- **Final Verified Focused Pass:** Resized the `16` `PCGVolume`s to focused `1.75–2.10 km` ecosystem envelopes around key villages, orchards, crests, riverbanks, bridges, and Periyar/Megam gorges with `8×–10×` higher `ppsm` (`0.0024–0.0056`), increasing persisted output to **`205,745` instances** with `0` empty volumes while actually reducing peak memory (`1239.5 MB` vs `1375.5 MB`) and sustaining `36.78 FPS` on Intel UHD.

## 3. Per-Volume Persistence Table (Fresh Reload Verified)
Verified by [verify_kalrayan_persistence.py](file:///D:/TheWhisperingWilds/WorldData/Scripts/verify_kalrayan_persistence.py) (`task-5802`) after clean shutdown and fresh launch onto `L_TN_KalrayanHills`:

| `PCGVolume` Label | Assigned Graph | Persisted Instances | Empty? |
|---|---|---|---|
| `PCG_KAL_PeriyaCrest_Grass` | `PCG_KAL_Grassland` | `18,751` | No |
| `PCG_KAL_EastFoothill_Scrub` | `PCG_KAL_ScrubForest` | `17,457` | No |
| `PCG_KAL_ChinnaCrest_Grass` | `PCG_KAL_Grassland` | `16,775` | No |
| `PCG_KAL_Vellimalai_Clearings` | `PCG_KAL_ForestClearings` | `15,925` | No |
| `PCG_KAL_Manimuktha_Riverbank` | `PCG_KAL_Riverbanks` | `15,689` | No |
| `PCG_KAL_Karumandurai_Agri` | `PCG_KAL_Agriculture` | `14,637` | No |
| `PCG_KAL_Chinna_Agri` | `PCG_KAL_Agriculture` | `13,865` | No |
| `PCG_KAL_GomukhiDam_Scrub` | `PCG_KAL_ScrubForest` | `13,145` | No |
| `PCG_KAL_GomukhiDam_Riverbank` | `PCG_KAL_Riverbanks` | `12,254` | No |
| `PCG_KAL_Manimuktha_Valley` | `PCG_KAL_ValleyVegetation` | `10,835` | No |
| `PCG_KAL_MegamCanyon_Valley` | `PCG_KAL_ValleyVegetation` | `10,506` | No |
| `PCG_KAL_PeriyaSouth_Decid` | `PCG_KAL_DryDeciduous` | `10,420` | No |
| `PCG_KAL_Central_Decid` | `PCG_KAL_DryDeciduous` | `10,313` | No |
| `PCG_KAL_PeriyarGorge_Valley` | `PCG_KAL_ValleyVegetation` | `9,889` | No |
| `PCG_KAL_ChinnaNorth_Decid` | `PCG_KAL_DryDeciduous` | `9,594` | No |
| `PCG_KAL_Periyar_RockyRidges` | `PCG_KAL_RockyRidges` | `5,690` | No |
| **TOTAL (`16` Volumes / `8` Graphs)** | **All `8` graphs loaded** | **`205,745`** | **`0` empty (`0` regenerated on reload)** |
