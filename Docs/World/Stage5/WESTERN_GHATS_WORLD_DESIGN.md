# Stage 5A World Architecture & Western Ghats Expansion — The Whispering Wilds

- **Engine & Runtime Target:** Unreal Engine `5.8.4` (Blueprint-first; `"Modules": []`), Windows PC (`D3D11`, `PCD3D_SM5`)
- **Active Branch:** `stage5a-western-ghats-world`
- **Stage 4 Test World (Preserved):** `/Game/TheWhisperingWilds/Maps/L_TN_TestRegion_Nilgiris` (`8.064 km × 8.064 km`)
- **Stage 5A Expansion World:** `/Game/TheWhisperingWilds/Maps/L_TN_WesternGhats` (`20.160 km × 20.160 km`, `406.4 km²`)
- **Startup Map (Preserved):** `/Game/TheWhisperingWilds/Maps/L_WhisperingWilds`

---

## 1. Geographic Honesty & Real vs. Fictional Classification

Every dataset and placed gameplay feature separates real Tamil Nadu elevation/location references from fictional game content:

1. **Verified Real Terrain (`Copernicus DEM GLO-30`):**
   - **Western Ghats Expansion (`L_TN_WesternGhats`):** Cropped directly from `Copernicus_DSM_COG_10_N11_00_E076_00_DEM.tif` (`44,177,013 B`, `SHA-256: 717EDB70DCD7F132EBF44466189A9F461D8137B3C36713EE407B8456F1F14884`), centered at **`11.3650° N, 76.7350° E`**, spanning `20.160 km × 20.160 km` (`lon 76.6426°–76.8274° E, lat 11.2738°–11.4562° N`), continuous elevation **`391.81 m` to `2,633.01 m`** (`2,241.20 m` relief, max slope `79.34°`).
   - **Verified Satellite Regional DEM Packages Prepared in `WorldData/Derived/`:**
     - **Anamalai & Valparai (`TN_ANAMALAI`):** `N10_00_E076_00` (`45,925,574 B`, `SHA-256: CE4FD32BBC9A7E6BE9048FFE45AAB042DE9A857D4C15FBB2BD2FE3741FC7D683`), centered `10.3300° N, 76.9550° E` (`8.064 km`, `733.33–1,650.32 m`).
     - **Kolli Hills & Eastern Ghats (`TN_KOLLI_HILLS`):** `N11_00_E078_00` (`44,046,827 B`, `SHA-256: DCC1E8C6820F73FE81BC9121F8C308CA6BDC289A338AD9BB9A6A69A540D7692A`), centered `11.2485° N, 78.3387° E` (`8.064 km`, `506.84–1,338.27 m`).
     - **Agasthyamalai (`TN_AGASTHYAMALAI`):** `N08_00_E077_00` (`38,110,725 B`, `SHA-256: 3A2B6EF731804315D6437EBADC051E3239DD8E62BF3D0674BC38C9FCB562463D`), centered `8.6180° N, 77.2460° E` (`8.064 km`, `260.60–1,818.75 m`).
2. **Fictional Gameplay Placements (`FICTIONAL` / `REAL terrain / FICTIONAL placements`):**
   - `TN_PASUMAI_THADAM` (`bHasRealCoords = False`) is strictly fictional.
   - All game hamlets, tea outposts, mountain switchback roads, forest trails, reservoir docks, wildlife habitat triggers, waterfalls, and mission camps inside `L_TN_WesternGhats` and `L_TN_TestRegion_Nilgiris` are geographically inspired fictional game placements—never claimed as real cadastral streets or exact hydrology.

---

## 2. Scalable Tamil Nadu Macro Registry (`13` Regions in `DA_WorldRegionRegistry`)

`BP_WorldRegionDefinition` now carries `SourceDemTile`, `StreamingDataLayer`, `WorldLevelPath`, `ConnectedRegionsCsv`, `MacroMapNormX`, and `MacroMapNormY` alongside its 21 baseline schema fields:

| Region ID (`DA_Region_*`) | Region Name & Biome Role | Real Lat / Lon | Elev. Range (m) | World / Status | Connected Regions |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `TN_NILGIRIS` | Nilgiris — Ooty & Doddabetta Highland | 11.4050, 76.7200 | 1896.8–2633.1 | `L_TN_TestRegion_Nilgiris` & `L_TN_WesternGhats` (NE/NW Plateau) | `TN_DENSE_FORESTS`, `TN_COONOOR_GHAT`, `TN_WG_AVALANCHE`, `TN_PASUMAI_THADAM` |
| `TN_COONOOR_GHAT` | Coonoor Ghat & Kallar Escarpment Cliffs | 11.3385, 76.7620 | 391.8–2390.1 | `L_TN_WesternGhats` SE Quadrant (**Implemented**) | `TN_NILGIRIS`, `TN_WG_AVALANCHE`, `TN_ANAMALAI`, `TN_CHETTINAD` |
| `TN_WG_AVALANCHE` | Avalanche & Mukurthi Shola Valleys | 11.3385, 76.6650 | 1338.9–2492.2 | `L_TN_WesternGhats` SW Quadrant (**Implemented**) | `TN_NILGIRIS`, `TN_COONOOR_GHAT`, `TN_DENSE_FORESTS` |
| `TN_DENSE_FORESTS` | Mudumalai / Pykara Shola Forest Belt | 11.4400, 76.6450 | 850.0–1250.0 | `L_TN_WesternGhats` NW Edge & Foothill Corridor | `TN_NILGIRIS`, `TN_WG_AVALANCHE` |
| `TN_ANAMALAI` | Anamalai & Valparai Grass Hills | 10.3300, 76.9550 | 733.3–1650.3 | DEM Sourced & Derived (`N10_00_E076_00`) | `TN_COONOOR_GHAT`, `TN_AGASTHYAMALAI`, `TN_CHETTINAD` |
| `TN_AGASTHYAMALAI` | Agasthyamalai & Southern Ghats | 8.6180, 77.2460 | 260.6–1818.8 | DEM Sourced & Derived (`N08_00_E077_00`) | `TN_ANAMALAI`, `TN_CHETTINAD` |
| `TN_KOLLI_HILLS` | Kolli Hills & Eastern Ghats | 11.2485, 78.3387 | 506.8–1338.3 | DEM Sourced & Derived (`N11_00_E078_00`) | `TN_DELTA`, `TN_COONOOR_GHAT` |
| `TN_DELTA` | Cauvery River & Delta Agricultural Plains | 10.7828, 79.1318 | 20–90 | Specified (`DA_Region_DeltaPlains`) | `TN_KOLLI_HILLS`, `TN_PICHAVARAM`, `TN_CHETTINAD` |
| `TN_CHETTINAD` | Rural Tamil Nadu & Chettinad Highways | 10.0661, 78.7800 | 80–110 | Specified (`DA_Region_RuralHighways`) | `TN_COONOOR_GHAT`, `TN_ANAMALAI`, `TN_DELTA`, `TN_AGASTHYAMALAI` |
| `TN_PICHAVARAM` | Pichavaram Mangroves & Estuarine Wetlands | 11.4289, 79.7766 | 0–5 | Specified (`DA_Region_WetlandsPichavaram`) | `TN_DELTA`, `TN_MAMALLAPURAM` |
| `TN_MAMALLAPURAM` | Mamallapuram Coast & Fishing Villages | 12.6208, 80.1945 | 0–25 | Specified (`DA_Region_CoastalMamallapuram`) | `TN_PICHAVARAM`, `TN_CHENNAI` |
| `TN_CHENNAI` | Chennai — George Town & High Court | 13.0795, 80.2875 | 3–15 | Specified (`DA_Region_UrbanChennai`) | `TN_MAMALLAPURAM` |
| `TN_PASUMAI_THADAM` | Pasumai Thadam Sanctuary | *None (`FICTIONAL`)* | 0–50 | Interior Level Instance (Specified) | `TN_NILGIRIS`, `TN_WG_AVALANCHE` |

**Avoiding One Oversized State Landscape:** Rather than forcing Tamil Nadu's `>500 km` span into one monolithic Landscape, each regional block (`8–20 km`) lives in its own World Partition persistent world (`L_TN_WesternGhats`, planned `L_TN_Anamalai`, `L_TN_KolliHills`, `L_TN_Agasthyamalai`, `L_TN_CauveryDelta`, etc.) connected via macro regional transition gates and tracked globally in `DA_WorldRegionRegistry` + `WBP_WorldMap`.

---

## 3. Western Ghats World Architecture (`L_TN_WesternGhats`)

### 3.1 Coordinate System & Streaming Grid
- **Landscape Extent:** `20,160 m × 20,160 m` (`2017 × 2017` vertices, `10.0 m/quad`, `Scale = (1000.0, 1000.0, 437.7353)`, Origin `(-1008000, -1008000, 151240.7) cm`).
- **World Partition Proxies:** `64` (`8 × 8`) `LandscapeStreamingProxy` tiles, each `2,520 m × 2,520 m`.
- **Compass Alignment (Verified vs DEM):** `-X` = West, `+X` = East, `-Y` = North, `+Y` = South, `+Z` = Elevation (`100 cm = 1 m`, `Z = 39,181..263,301 cm`).
- **Streaming Boundaries & Loading Range:** World Partition `RuntimeSpatialHash` streams local `2.52 km` tiles within `LoadingRange` (`180,000–250,000 cm`), ensuring crossing between Pykara (NW), Ooty/Doddabetta (NE), Avalanche (SW), and Coonoor Gorge (SE) unloads distant proxies/PCG/POIs rather than keeping all `406.4 km²` loaded simultaneously.

### 3.2 Real Geographic Zone Mapping (`L_TN_WesternGhats` Quadrants)

| Quadrant & Real Anchor | Unreal Coordinate Span (`cm`) | Elevation (`m`) | Stage 5A Features & Connections |
| :--- | :--- | :---: | :--- |
| **NW — Pykara / Mudumalai Shola** | `X [-1008000..0], Y [-1008000..0]` | `1841–2598` | Pykara Highland Reservoir (`WaterBodyLake` @ `-830000, -671000`), Dense Shola forest & Wildlife Corridor (`Elephant/Gaur` habitat zone), Forest trail spur south to Avalanche & east to Ooty Saddle. |
| **NE — Ooty & Doddabetta Highland** | `X [0..+1008000], Y [-1008000..0]` | `1715–2633` | Doddabetta High Point (`24000, -406000, 2633m`) Mission Lookout & Wildlife (`Nilgiri Tahr`) zone; Ridge tea plantations; Mountain road south toward Coonoor Ghat. |
| **SW — Avalanche & Deep Valleys** | `X [-1008000..0], Y [0..+1008000]` | `1339–2375` | Deep mountain river canyon flowing NW -> SE (`-830000,-671000` -> `-229000,647000` -> `489000,562000`), Timber Bridge crossing, Remote Ghats Hamlet (`BP_Settlement_GhatsHamlet`), fern & rock gorges. |
| **SE — Coonoor & Kallar Ghat Drop** | `X [0..+1008000], Y [0..+1008000]` | `392–2119` | `72.2°` natural escarpment cliff (`723000, 684000`), **Coonoor Escarpment Waterfall** plunging into Kallar Pool (`648000, 841000, ~831m`), Hairpin Mountain Ghat Road climbing from `~850 m` gorge floor up to plateau ridge! |

### 3.3 Data Layer Architecture
`L_TN_WesternGhats` pairs the 7 functional Stage 4 Data Layers (`DL_Terrain`, `DL_Water`, `DL_Sky`, `DL_Vegetation`, `DL_RoadsSettlements`, `DL_Navigation`, `DL_Audio`) with 4 spatial regional Data Layers (`DL_Region_OotyDoddabetta`, `DL_Region_CoonoorGhat`, `DL_Region_AvalancheValleys`, `DL_Region_MudumalaiShola`) so future narrative acts and region streaming can toggle or selectively load regional gameplay sets independently.
