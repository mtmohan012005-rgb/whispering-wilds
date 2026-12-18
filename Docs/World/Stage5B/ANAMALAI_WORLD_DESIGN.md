# Anamalai Open World Design — Stage 5B (`L_TN_Anamalai`)

- **Map Asset:** `/Game/TheWhisperingWilds/Maps/L_TN_Anamalai` (created from `/Engine/Maps/Templates/OpenWorld`, World Partition enabled)
- **Registry ID:** `TN_ANAMALAI` (`DA_Region_Anamalai`, indexed in `DA_WorldRegionRegistry`)
- **Playable Footprint:** `8.064 km × 8.064 km` (`65.03 km²`, `2017 × 2017` heightfield @ `4.0 m/quad`, UE bounds `[-403200, +403200]` cm on X & Y)
- **Real Terrain Provenance:** Copernicus DEM GLO-30 `N10_00_E076_00` (`10.3300° N, 76.9550° E`, elevation `733.33–1,650.32 m`)

---

## 1. Geographic Accuracy vs. Fictional Gameplay Designators

- **[REAL — Elevation & Macro Geography]:**
  - The terrain relief (`733.33–1,650.32 m`) matches real Copernicus GLO-30 Valparai–Sholayar–Grass Hills topography inside `N10_00_E076_00`: a flat western reservoir basin arm (~`994 m`, corresponding to Upper Sholayar Reservoir's eastern inlet around `10.33° N, 76.92° E`), deep northwestern gorge outlet (`733.33 m`), central east-to-west valley drainage (`~1,060–1,130 m`), and southeastern montane grass-hill ridges rising to `1,650.32 m`.
  - Real Tamil Nadu macro coordinates (`10.3300° N, 76.9550° E`, Tamil label **ஆனைமலை மற்றும் வால்பாறை புல்வெளி மலைகள்**) remain unchanged on `DA_Region_Anamalai` and `WBP_WorldMap`.
- **[FICTIONAL — Settlements, Roads, Lookouts, Mission Hooks & Habitat Markers]:**
  - All roads, forest trails, bridges, waterfalls, outposts, range camps, research lookouts, and mission/wildlife zone Blueprints inside `L_TN_Anamalai` are geographically inspired fictional game placements tailored for navigation and survival exploration—never represented as exact Survey of India cadastral infrastructure.

---

## 2. World Partition, Landscape Scale & Data Layers

- **Landscape Transform (derived directly from `4.0 m` ground sample spacing of `Anamalai_Valparai_8km_2017x2017`):**
  - `Location`: `(-403200.0, -403200.0, 119182.5)` cm
  - `Scale`: `(400.0, 400.0, 179.1002)`
  - `Material`: `/Game/TheWhisperingWilds/World/Anamalai/Materials/MI_TN_Anamalai_Landscape` (`M_ANM_Landscape`)
  - `Partitioning`: `64` (`8 × 8`) `LandscapeStreamingProxy` tiles (`1,008 m × 1,008 m` each).
- **Data Layer Architecture (`11` Runtime Data Layers on `L_TN_Anamalai`, all initialized `ACTIVATED`):**
  - `7` Shared Functional Data Layers (reused cleanly from Stage 4/5A): `DL_Terrain`, `DL_Water`, `DL_Sky`, `DL_Vegetation`, `DL_RoadsSettlements`, `DL_Audio`, `DL_Navigation`.
  - `4` Anamalai Regional Data Layers (newly created under `/Game/TheWhisperingWilds/World/DataLayers/`):
    1. `DL_ANM_SholayarGorge` — NW reservoir arm (`WaterBodyLake_ANM_Sholayar`), NW escarpment gorge waterfall & plunge pool (`738 m`), spillway overlook.
    2. `DL_ANM_ValparaiRainforest` — Central tropical evergreen forest belt, Valparai Timber Station `[FICTIONAL]` hub, main valley river & bridges.
    3. `DL_ANM_TopslipDeciduous` — NE moist deciduous corridor (`~1,040–1,280 m`), bamboo thickets, elephant & gaur habitat zones, NE Forest Range Camp `[FICTIONAL]`.
    4. `DL_ANM_GrassHills` — SE montane shola valleys and high Anamalai Grass Hills peaks (`1,320–1,650 m`), mountain ridge trail, Nilgiri tahr & langur habitats, SE Grass Hills Lookout `[FICTIONAL]`.

---

## 3. Verified Hydrology & Route Topology (Copernicus DEM Derived)

1. **Hydrology (`DL_Water` / `DL_Audio`):**
   - **Upper Sholayar Reservoir Basin `[REAL basin]`: `WaterBodyLake_ANM_Sholayar`** placed over the flat NW Copernicus DEM reservoir depression (`centroid (-359665, -106256)`, `920 m × 720 m` surface static mesh at `Z = 998.1 m` / `99811.9 cm`, `affects_landscape = False`).
   - **Lower Sholayar Gorge Plunge Pool: `WaterBodyLake_ANM_GorgePool`** at the NW gorge floor `(-363200, -393200, ~769.4 m surface / 738 m DEM floor)`.
   - **Valparai Valley Main River & Tributaries (`4` `WaterBodyRiver` splines):** `WaterBodyRiver_ANM_ValparaiRiver` descending naturally from eastern drainage `(246800, 186800, 1110.7 m)` southwest/west into Upper Sholayar (`~996 m`), `WaterBodyRiver_ANM_GrassHillsStream` draining SE highland slopes down to Valparai, `WaterBodyRiver_ANM_GorgeSpillway` feeding the NW cascade crest, and `WaterBodyRiver_ANM_GorgeOutflow` exiting the plunge pool—all traced downslope via Copernicus DEM elevation without flowing uphill.
   - **Sholayar Escarpment Waterfall & Mist Cascade:** `10`-segment `SM_WG_WaterfallRibbon` cascade (`NW rim ~960 m` -> `NW Gorge Pool ~769 m`), enlarged flanking boulder shoulders (`WaterfallRock_ANM_*`), dual `NS_WG_WaterfallMist` Niagara emitters (crest + plunge), and dedicated regional water ambience (`Amb_ANM_MonsoonRiver`).
2. **Slope-Traced Road & Trail Network (`DL_RoadsSettlements`, `DL_Navigation`):**
   - **Anamalai Rainforest Highway & Trails (`1,212` `<= 24 m` `SplineMeshActor` segments across `6` routes):** `SW_Valparai` (`176`), `Valparai_Sholayar` (`171`), `Valparai_Topslip` (`138`), `Valparai_GrassHills` (`342`), `Sholayar_Gorge` (`138`), and `Topslip_EastValley` (`247`), connecting SW Kadamparai Valley (`(-223200, 216800)`), Valparai Timber Station Hub (`(26800, 6800)`, `PlayerStart`), Sholayar Overlook (`(-253200, -103200)`), Topslip Camp (`(206800, -183200)`), and the Grass Hills Tower summit shoulder (`(377600, 278800)`, `~1,549 m`, below the `1,650.32 m` DEM summit crest), with bridges (`SM_WG_TimberBridge`), `-140 cm` endpoint soil tapers, and hub plaza trims.
   - **Navigation & World Partition Scope:** `RecastNavMesh-Default` (`RuntimeGeneration=Dynamic`) + `4` `NavMeshBoundsVolume` volumes (`NavMesh_ANM_ValparaiHub`, `NavMesh_ANM_SholayarWatch`, `NavMesh_ANM_TopslipCamp`, `NavMesh_ANM_Kadamparai`) across `2,306` World Partition actors (`12` `BP_WorldPOIMarker`, `7` `BP_WildlifeHabitatZone`, `6` `45,000`-intensity settlement night lanterns).

---

## 4. Regional Weather, Sky & World Map Integration

- **Zero Duplication of Sky/Weather Controllers:** `L_TN_Anamalai` spawns existing `BP_DayNightDirector`, `BP_WeatherDirector`, `BP_WG_WeatherFX`, `SM_WG_NightSkyDome`, and `MoonDirectionalLight` (`IsSpatiallyLoaded = False`, aligned `DL_Sky`), driven by tropical Anamalai defaults (`Higher base humidity, lush forest wind audio Amb_ANM_ForestWind & rainforest chorus Amb_ANM_RainforestChorus`, slightly warmer noon tint and dense valley mist transitions).
- **World Map Integration (`WBP_WorldMap` & `DA_WorldRegionRegistry`):**
  - `DA_Region_Anamalai` links `TN_ANAMALAI` to `/Game/TheWhisperingWilds/Maps/L_TN_Anamalai`, `MI_TN_Anamalai_Landscape`, `T_ANM_WorldMap_Atlas`, and the Anamalai biome audio beds inside `DA_WorldRegionRegistry`.
  - `WBP_WorldMap` dynamically inspects the active level (`L_TN_TestRegion_Nilgiris`, `L_TN_WesternGhats`, and `L_TN_Anamalai` `±403,200 cm`) via dedicated `ApplyAnamalaiPins` / `ApplyWGPins` graph branches so live `[PLY] ARUN (YOU)` tracking (`z_order = 6`), Tamil Nadu state inset highlighting, and region pin labels switch cleanly per map while keeping `BTN_FastTravelLocked` strictly disabled (`IsEnabled = False`).
