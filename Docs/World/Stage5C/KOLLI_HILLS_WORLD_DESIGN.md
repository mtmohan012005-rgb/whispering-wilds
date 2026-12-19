# Kolli Hills & Eastern Ghats Open World Design — Stage 5C (`L_TN_KolliHills`)

- **Map Asset:** `/Game/TheWhisperingWilds/Maps/L_TN_KolliHills` (created from `/Engine/Maps/Templates/OpenWorld`, World Partition enabled)
- **Registry ID:** `TN_KOLLI_HILLS` (`DA_Region_KolliHills`, indexed in `DA_WorldRegionRegistry`)
- **Playable Footprint:** `8.064 km × 8.064 km` (`65.03 km²`, `2017 × 2017` heightfield @ `4.0 m/quad`, UE bounds `[-403200, +403200]` cm on X & Y)
- **Real Terrain Provenance:** Copernicus DEM GLO-30 `N11_00_E078_00` (`11.2485° N, 78.3387° E`, Namakkal district reference point, elevation `506.84–1,338.27 m`)

---

## 1. Geographic Truth Model (`REAL` vs. `FICTIONAL`)

- **[REAL — Elevation Relief & Eastern Ghats Macro Characteristics]:**
  - The terrain mesh derives strictly from `Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif` (`506.84–1,338.27 m`), preserving the sharp western escarpment fault wall dropping `600 m+` into deep dendritic canyons (`506.84 m` NW gorge exit), undulating central plateau basins (`~1,055–1,180 m`), closed eastern farm valley sink (`976.9 m`), and southern/northeastern ridges peaking at `1,338.27 m`.
  - Seasonally, Kolli Hills receives both the Southwest monsoon fringe (`Jun–Sep`) and stronger Northeast monsoon rains (`Oct–Dec`), producing lush seasonal streams, dense morning hill mist, warm dry foothills (`< 880 m`), and cool plateau agroforestry pockets.
- **[FICTIONAL — Villages, Shandy Markets, Temples, Hairpin Highway, Check-Dam & Camps]:**
  - All settlement buildings (`Malaiyoor Village & Weekly Shandy`, `Karavalli Foothill Ghat Gate`, `Solakkadu Shade Coffee Estate`, `Vellaiyoor Jackfruit Hamlet`, `Aruvikarai Gorge Overlook`, `Seekupara Crest Tower`), stone shrine mandapams, roads, bridges, check-dam pond walls, and POI/wildlife markers are **fictional gameplay settlements inspired by Namakkal / Kolli Hills cultural archetypes**. Zero real villages, private estates, or sacred temple layouts are claimed as surveyed real-world positions.

---

## 2. World Partition, Landscape & Data Layers (`11` Runtime Layers)

- **Landscape Transform (`KolliHills_EasternGhats_8km_2017x2017_metadata.json`):**
  - `Location`: `(-403200.0, -403200.0, 92255.4)` cm
  - `Scale`: `(400.0, 400.0, 162.3892)`
  - `Landscape`: `1`, `LandscapeStreamingProxy`: `64` (`8 × 8` tiles, `1,008 m × 1,008 m`), HLODs, `WorldPartitionMiniMap`, `2,554` total World Partition actor descriptors (`61` dedicated Kolli Hills `.uasset`s).
  - `Material`: `/Game/TheWhisperingWilds/World/KolliHills/Materials/MI_TN_KolliHills_Landscape` (`M_KHL_Landscape`, `ForestElevCm = 92,000.0`, `WaterLevelCm = 65,600.0`).
- **Runtime Data Layers (`ACTIVATED` by default):**
  - `7` Shared Functional Layers: `DL_Terrain`, `DL_Water`, `DL_Sky`, `DL_Vegetation`, `DL_RoadsSettlements`, `DL_Audio`, `DL_Navigation`.
  - `4` New Regional Layers under `/Game/TheWhisperingWilds/World/DataLayers/`:
    1. `DL_KHL_WestGhatEscarpment` — Western foothills (`~731 m`), dry scrub slopes, Karavalli Ghat Gate, `SM_KHL_EasternGhatsCliff_A` escarpment outcrops, and serpentine switchback Ghat highway climb.
    2. `DL_KHL_GorgeFalls` — NW amphitheater gorge waterfall cascade (`1,001.9 m` crest -> `~668 m` plunge pool), dual `NS_WG_WaterfallMist` emitters, stone overlook shrine, and outflow channel (`~532 m`).
    3. `DL_KHL_MalaiyoorPlateau` — Central `0.7°` village basin (`1,080.5 m`), cultural hill village (`SM_KHL_HillHome_A`, `SM_KHL_MarketShandy`, `SM_KHL_VillageShrine`), `PlayerStart`, southern shola stream, and high Seekupara lookout (`1,274.7 m`).
    4. `DL_KHL_EastCoffeeAgri` — Northern shaded coffee estates (`(161600, -212800)` @ `1,170.9 m`), Vellaiyoor agricultural village (`(320000, -11200)` @ `987.5 m`), jackfruit & millet plots, and closed-basin Check-Dam reservoir (`(345600, -57600)` @ `~985.5 m`).

---

## 3. Hydrology, Roads & Cultural Settlements (`kolli_hills_routes.json`)

1. **Hydrology (`DL_Water` / `DL_Audio`):**
   - `WaterBodyLake_KHL_GorgePool`: Placed in the NW canyon plunge bowl (`(-364000, -285000)`, surface `~668 m`), fed by `WaterBodyRiver_KHL_GorgeFeeder` (`1,173.3 -> 994.6 m`) pouring down the `10`-segment `WaterfallRibbon_KHL_*` escarpment cascade (`~1,002 -> ~668 m`) and draining out via `WaterBodyRiver_KHL_GorgeOutflow` (`~613 -> 515.8 m`).
   - `WaterBodyLake_KHL_CheckDam`: Placed inside the natural closed eastern sink (`(345600, -57600)`, floor `976.9 m`, tucked `165 m × 145 m` ellipse @ surface `~985.5 m` cleanly separated from valley ridges and trails), fed downslope by `WaterBodyRiver_KHL_EastValleyStream` (`1,128.2 -> 979.0 m`).
   - `WaterBodyRiver_KHL_SouthSholaStream`: Highland seasonal brook flowing north from `(-85000, 210000)` (`1,223.6 m`) toward central valley drainage (`(-128000, 83200)` `1,085.0 m`).
2. **Ghat Hairpins, Plateau Highways, Trails & Bridges (`DL_RoadsSettlements` / `DL_Navigation`):**
   - **Ghat Hairpins Highway (`Road_GhatHairpins_to_Malaiyoor`, `453` spline segments, `mean slope 12.8°`):** Serpentine switchback contours climbing `350 m` up the western escarpment (`Karavalli Gate 731 m -> Mid-Ghat 947 m -> Crest Saddle 1,101 m -> Malaiyoor Hub 1,080.5 m`), marked with roadside hairpin posts.
   - **Plateau Highways & Trails (`1,106` `RoadSeg_KHL_` + `286` `TrailSeg_KHL_` = `1,392` segments total):** Connecting Malaiyoor Village to Solakkadu Coffee Camp, Vellaiyoor Agricultural Hamlet, and Aruvikarai Gorge Overlook across `3` timber bridges (`Bridge_KHL_EastAgriStream`, `Bridge_KHL_NWGorgeFeeder`, `Bridge_KHL_CentralSouthStream`).
   - **Cultural Village Architecture (`NoCollision` pads + `RecastNavMesh` + `4` `NavMeshBoundsVolume`s + `95,714` biome PCG instances across `15` volumes):** Veranda plastered houses (`SM_KHL_HillHome_A`), weekly *santhai* market pavilions (`SM_KHL_MarketShandy`), granite pillared shrine mandapams (`SM_KHL_VillageShrine`) shaded by sacred jackfruit trees (`SM_KHL_JackfruitTree_A`), `45,000`-intensity night lanterns, and multilingual rural signposts.

---

## 4. Regional Sky, Weather & World Map Integration

- **Existing Weather Architecture Reused (`0` Duplication):** `BP_DayNightDirector`, `BP_WeatherDirector`, and `BP_WG_WeatherFX` drive sunrise plateau mist (`FogDensity = 0.0018`, `FogMul = 1.25`), warmer clear plateau daylight, seasonal overcast clouds, monsoon rainfall transitions (`MPC_Environment.Wetness`, roughness clamped `>= 0.68`), lightning pulses, starfield night dome (`SM_WG_NightSkyDome`), and moonlight (`MoonDirectionalLight`), paired with `Amb_KHL_EasternGhatsForest`, `Amb_KHL_GhatWindVillage`, and `Amb_KHL_GorgeCascade`.
- **Tamil Nadu Atlas Integration:** Registers `TN_KOLLI_HILLS` in `DA_WorldRegionRegistry` & `DA_Region_KolliHills`, adds `IMG_KolliAtlas` (`T_KHL_WorldMap_Atlas`) and `6` `PIN_KHL_*` map markers to `WBP_WorldMap` (`ApplyKolliPins` alongside `ApplyAnamalaiPins` & `ApplyWGPins`), maintains English + Tamil labels and `REAL` vs `FICTIONAL` distinction, and keeps `BTN_FastTravelLocked` strictly disabled (`IsEnabled = False`).
