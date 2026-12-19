# Pachaimalai Hills Open World Design — Stage 5D (`L_TN_Pachaimalai`)

- **Map Asset:** `/Game/TheWhisperingWilds/Maps/L_TN_Pachaimalai` (World Partition enabled)
- **Registry ID:** `TN_PACHAIMALAI` (`DA_Region_Pachaimalai`, indexed in `DA_WorldRegionRegistry`)
- **Playable Footprint:** `8.064 km × 8.064 km` (`65.03 km²`, `2017 × 2017` vertices @ `4.0 m/quad`, local bounds `[-403200, +403200]` cm on X & Y)
- **Real Terrain Provenance:** Copernicus DEM GLO-30 `N11_00_E078_00` (`11.3200° N, 78.6000° E`, Tiruchirappalli–Salem borderlands, `225.23–1,066.91 m`)

---

## 1. Geographic Truth Model (`REAL` vs. `FICTIONAL`)

- **[REAL — Elevation Relief, Top Sengattupatti Axis & Eastern Ghats Hydrology Profile]:**
  - The terrain heightfield is derived strictly from `Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif` (`225.23–1,066.91 m`), capturing the steep SW Turaiyur escarpment climb (`367 m -> 780 m`), undulating Top Sengattupatti / Pachaiyoor central agricultural plateau (`720–868 m`), steep NE granitic gneiss gorge drop (`~720 m -> 292.5 m` into `225.23 m` Swetha Nadi foothills), and NW rocky summit massif reaching `1,066.91 m`.
  - Four waypoints represent **REAL terrain references**: `TopSengattupatti_Ref` (`11.30704° N, 78.58738° E`, `780.6 m`), `Koraiyar_WaterfallCrest` (NE Copernicus escarpment rim `719.6 m`; cascade visual placement is artistic/fictionalized along the real rocky drop), `PachaiPeak_SholaCrest` (`1,011.4 m` ridge beside `1,066.9 m` DEM apex), and `SouthCrest_Viewpoint` (`977.9 m`).
- **[FICTIONAL — Gameplay Villages, Crops, Check-Dam, Outpost & Routes]:**
  - `Pachaiyoor_VillageHub` (`Malayali` cultural plateau village archetype), `Turaiyur_GhatGate`, `Kombaiyoor_TapiocaHamlet` (`867.6 m` terrace), `Pachaimalai_EcoOutpost`, `Swetha Nadi Foothill Check-Dam`, `Gneiss Pillar Shrine`, `Cauvery-Palar Divide Survey`, and all road/trail/bridge alignments are **fictional gameplay constructs inspired by Tiruchirappalli/Salem upland archetypes**.

---

## 2. World Partition, Landscape & Runtime Data Layers (`11` Total)

- **Landscape Import Transform (`Pachaimalai_EasternGhats_8km_2017x2017_metadata.json`):**
  - `Location`: `(-403200.0, -403200.0, 64607.3)` cm (`actor_location_z_m = 646.073 m`)
  - `Scale`: `(400.0, 400.0, 164.3908)` (`vertical_precision_m = 0.01284 m`)
  - `World Partition Grid`: `1` `Landscape`, `64` `LandscapeStreamingProxy` actors (`8 × 8` tiles), `64` HLOD actors (`L_TN_Pachaimalai_HLOD0_Instancing`), `1,449` persisted ExternalActor descriptors (`0` missing).
  - `Landscape Shader`: `/Game/TheWhisperingWilds/World/Pachaimalai/Materials/MI_TN_Pachaimalai_Landscape` (`M_PCM_Landscape`: `76` expressions, `ForestElevCm = 23,200.0`, `WaterLevelCm = 24,400.0`, fast valley-loam to emerald-turf slope transition, banded granitic gneiss cliffs on `VertexNormalWS.Z < 0.78`, `MPC_Environment.Wetness` darkening with `Roughness >= 0.68`).
  - `DEM Trace Agreement`: All `7` probe locations (`PachaiyoorHub`, `TuraiyurGate`, `KombaiyoorAgri`, `KoraiyarCrest`, `PlungePool`, `CheckDam`, `PachaiPeak`) verified within millimeter tolerance of DEM elevation (`74821.3`, `36692.9`, `86756.4`, `71957.3`, `29254.2`, `24860.7`, `101143.1 cm`).
- **Runtime Data Layers (Activated):**
  - `7` Shared Layers: `DL_Terrain`, `DL_Water`, `DL_Sky`, `DL_Vegetation`, `DL_RoadsSettlements`, `DL_Audio`, `DL_Navigation`.
  - `4` Regional Layers (`/Game/TheWhisperingWilds/World/DataLayers/`):
    1. `DL_PCM_TuraiyurFoothills` (`1,565 B`) — SW Turaiyur Gate (`366.9 m`), scrub foothills, western gneiss flank, and rising Ghat corridor.
    2. `DL_PCM_KoraiyarGorgeFalls` (`1,570 B`) — NE rocky escarpment (`719.6 m -> 292.5 m`), `10`-segment waterfall cascade, plunge pool, and Veera Ramar-inspired check-dam (`248.6 m`).
    3. `DL_PCM_PachaiyoorPlateau` (`1,565 B`) — Central Pachaiyoor Village (`748.2 m`), Top Sengattupatti axis (`780.6 m`), Kombaiyoor tapioca hamlet (`867.6 m`), orchard plateau, and Eco-Outpost (`724.3 m`).
    4. `DL_PCM_PachaiPeakShola` (`1,555 B`) — Upper Sal massif, NW `1,066.9 m` summit zone, and northern grassland ridges.

---

## 3. Hydrology, Roads, Bridges, Settlements & Living World

1. **Hydrology (`DL_Water` / `DL_Audio`):**
   - `WaterZone_PCM` (`8600 m × 8600 m`) + **`2` `WaterBodyLake`s**: `WaterBodyLake_PCM_KoraiyarPool` (`294.5 m` water surface) & `WaterBodyLake_PCM_VeeraRamarDam` (`251.0 m` water surface).
   - **`5` DEM-Descending `WaterBodyRiver` Splines:** `PlateauFeeder` (`17` pts), `GorgeToDam` (`19` pts), `SwethaOutflow` (`24` pts), `WestValleyBrook` (`17` pts, seated safely inside west basin valley `776.3 -> 735.3 m`), and `SouthValleyBrook` (`24` pts).
   - **NE Cascade:** `10`-segment `WaterfallRibbon_PCM_0..9` (`NoCollision`), `4` `WaterfallRock_PCM_*` cliffs, dual `NS_WG_WaterfallMist` emitters (`Crest` & `Plunge`), and `Amb_PCM_Waterfall` ambient cascade sound (`Amb_PCM_KoraiyarCascade`).
2. **Chaikin-Smoothed `SplineMeshActor` Network & Timber Bridges (`DL_RoadsSettlements`):**
   - **`607` `RoadSeg_PCM_*` + `178` `TrailSeg_PCM_*` (`785` `SplineMeshActor`s)** across `8` A*/Chaikin-smoothed DEM routes (`pachaimalai_routes.json`), with `_SETTLEMENT_CENTERS` hub trimming (`1,100–2,600 cm`), `-140 cm` endpoint soil taper, `BlockAll` collision, and `ld_max_draw_distance` (`650 m` roads / `420 m` trails).
   - **`3` Tangent-Aligned Timber Bridges:** `Bridge_NorthPlateauTrailStream`, `Bridge_WestPlateauStream`, and `Bridge_OutpostMidStream`.
3. **Cultural Architecture, Navigation & Living-World Anchors:**
   - **`25` Settlement Meshes:** Veranda huts (`SM_PCM_MalayaliHut_A`), bamboo eco-pavilion (`SM_PCM_EcoPavilion`), gneiss pillar shrine (`SM_PCM_ForestPillarShrine`), sacred jackfruit, tapioca & cashew plots, timber granary & lookout towers, `45,000`-intensity warm lanterns (`DL_RoadsSettlements`).
   - **`4` `NavMeshBoundsVolume`s:** Validated synchronous pathfinding at Pachaiyoor (`1,122.4–1,518.5 cm`).
   - **`12` `BP_WorldPOIMarker`s & `7` `BP_WildlifeHabitatZone`s:** Properly delimited habitat zones (`Indian Gaur`, `Spotted Deer`, `Sambar Deer`, `Wild Boar`, `Bonnet Macaque`, `Slender Loris`, `Yellow-throated Bulbul & Hill Birds`) integrated without uncontrolled AI spawning.

---

## 4. Sky, Northeast Monsoon Weather & World Map

- **Shared Directors Preserved:** Reuses `BP_DayNightDirector` (`Env_DayNight`), `BP_WeatherDirector` (`Env_Weather`), `BP_WG_WeatherFX` (`Env_WeatherFX_PCM`), `MoonDirectionalLight`, `SM_WG_NightSkyDome`, `PPV_Pachaimalai_Exposure`, and `Amb_PCM_WindGlobal` / `Amb_PCM_ForestGlobal`.
- **World Map Integration (`WBP_WorldMap` + `BP_WorldMapController`):**
  - `DA_Region_Pachaimalai` (`4,294 B`) registered alongside Western Ghats, Anamalai, and Kolli Hills in `DA_WorldRegionRegistry`.
  - Bilingual English + Tamil header (`தமிழ்நாடு - மேற்கு & கிழக்குத் தொடர்ச்சி மலை (பச்சைமலை)`), `T_PCM_WorldMap_Atlas` (`1400×920`), `6` Pachaimalai inset markers + state overview inset box, live `[PLY] ARUN (YOU)` tracking, and **`BTN_FastTravelLocked` explicitly kept disabled (`ft_enabled = False`)**.
