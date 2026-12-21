# Stage 5G Pre-Implementation Audit — Shevaroy Hills (Yercaud / சேர்வராயன் மலை)

**Audit Date:** `2026-12-21`
**Audit Mode:** Strictly read-only (zero Unreal asset edits, zero branch creation, zero staging/commit/push, zero Unity repo modifications)
**Project:** `D:\TheWhisperingWilds` (`TheWhisperingWilds.uproject`, Unreal Engine `5.8.4`, Blueprint-only, `"Modules": []`, `D3D11 SM5`)
**Target Region:** Shevaroy Hills / Servarayan Hills (`சேர்வராயன் மலை`) — Yercaud (`ஏற்காடு`), Salem District, Tamil Nadu
**Proposed Region ID:** `TN_SHEVAROY` *(verified absent from `DA_WorldRegionRegistry` and repository)*
**Recommendation:** **`READY WITH CONDITIONS`** *(see Section 8)*

---

## 1. Repository Baseline, Git LFS, Disk & Process Verification

| Check | Expected | Observed | Result |
| --- | --- | --- | --- |
| Active branch | `stage5f-javadi-hills` | `stage5f-javadi-hills` | PASS |
| `HEAD` commit | `9c5786f461b709b180cdab7f273c8981efb2a0aa` | `9c5786f461b709b180cdab7f273c8981efb2a0aa` (`Complete Stage 5F Checkpoint 6 Javadi final integration`) | PASS |
| Parent commit | `cead162bf881b9b5c203f04ccb802a50f3c19de2` | `cead162bf881b9b5c203f04ccb802a50f3c19de2` (`Complete Stage 5F Checkpoint 5 Javadi settlements and habitats`) | PASS |
| Staged files | `0` | `0` | PASS |
| Tracked modifications | `0` | `0` | PASS |
| Excluded untracked files | `102` | `102` (`96` legacy + `6` `WorldData/Scripts/__pycache__/*.pyc`) | PASS |
| Git remotes | `0` | `0` (`git remote -v` empty; no GitHub push configured) | PASS |
| `git lfs status` | Clean (`0` pending) | Clean (`0` to be committed, `0` unstaged) | PASS |
| `git lfs fsck` | `Git LFS fsck OK` | `Git LFS fsck OK` (exit `0`) | PASS |
| Unreal Editor / CrashReportClient | Closed (`0`) | `0` running processes | PASS |
| `D:` drive (`exFAT`) | Healthy, adequate free | `Healthy`, **`43.24 GB` free** / `114.60 GB` | PASS |
| `C:` drive (`NTFS`) | Healthy, adequate free | `Healthy`, **`55.35 GB` free** / `236.87 GB` | PASS |
| Host RAM snapshot | `~7.75 GiB` usable | `7,931.4 MB` total, `1,824.5 MB` free | PASS |

---

## 2. Existing Regional Architecture Audit (Stage 4 & Stages 5A–5F)

### 2.1 Existing Playable Maps & Ancestry (Read-Only Inventory)

| Stage | Branch / Commit | Map | ExternalActors | Region ID |
| --- | --- | --- | ---: | --- |
| Startup | `main` (`bd4778d3`) | `L_WhisperingWilds.umap` (`95,073` B, non-WP) | N/A | Startup cinematic & `WBP_MainMenu` |
| Stage 4 | `stage4-world-foundation` (`a5e82bb2`) | `L_TN_TestRegion_Nilgiris.umap` | `243` | Prototype (pre-existing `BP_WeatherDirector` NULL-mesh warning) |
| Stage 5A | `stage5a-western-ghats-world` (`f46404f4`) | `L_TN_WesternGhats.umap` | `458` | `TN_NILGIRIS` / `TN_WESTERN_GHATS` |
| Stage 5B | `stage5b-anamalai-region` (`5fe0db60`) | `L_TN_Anamalai.umap` | `2,306` | `TN_ANAMALAI` |
| Stage 5C | `stage5c-kolli-hills-region` (`4ec2fc4c`) | `L_TN_KolliHills.umap` | `2,554` | `TN_KOLLI_HILLS` |
| Stage 5D | `stage5d-pachaimalai-region` (`19623998`) | `L_TN_Pachaimalai.umap` | `1,449` | `TN_PACHAIMALAI` |
| Stage 5E | `stage5e-kalrayan-hills` (`d52e5286`) | `L_TN_KalrayanHills.umap` | `4,448` | `TN_KALRAYAN` |
| Stage 5F | `stage5f-javadi-hills` (`9c5786f4`) | `L_TN_JavadiHills.umap` | `315` | `TN_JAVADI` |

- **Pre-existing Shevaroy asset check:** Searched filenames, DataAssets, DataLayers, docs, and `WorldData/Scripts/` for `Shevaroy`, `Yercaud`, `Servarayan`, and `TN_SHEVAROY`. Result: **`0` existing assets or definitions** (only unrelated random base-32 ExternalActor GUID hashes contain `SHV`/`YCD`).
- **`DA_WorldRegionRegistry`:** Contains `16` IDs (`TN_NILGIRIS`, `TN_COONOOR_GHAT`, `TN_WG_AVALANCHE`, `TN_DENSE_FORESTS`, `TN_ANAMALAI`, `TN_AGASTHYAMALAI`, `TN_KOLLI_HILLS`, `TN_PACHAIMALAI`, `TN_DELTA`, `TN_PICHAVARAM`, `TN_CHETTINAD`, `TN_MAMALLAPURAM`, `TN_CHENNAI`, `TN_PASUMAI_THADAM`, `TN_KALRAYAN`, `TN_JAVADI`). `TN_SHEVAROY` has zero ID collision.

### 2.2 Shared Systems & Assets That Must NOT Be Modified
- `Config/DefaultEngine.ini` (`EditorStartupMap` & `GameDefaultMap` stay `L_WhisperingWilds`; `D3D11 SM5`, `Nanite=False`, `r.DynamicGlobalIlluminationMethod=0`).
- `/Game/TheWhisperingWilds/World/Environment/`: `BP_DayNightDirector`, `BP_WeatherDirector`, `BP_WG_WeatherFX`, `MPC_Environment`, `MI_TN_VolumetricClouds` (`3.2 / 5.5 / 340.0 km`), `M_SkyStars`, `M_PP_NightGrade`, `M_PP_Rain`.
- Shared landscape/foliage materials (`M_TN_Landscape`, `M_KAL_Landscape`, `M_WG_FoliageMasked`, `M_HeightmapDecodeToRT`, `M_TN_TerrainHeightRamp`).
- Shared DataLayers (`7` functional: `DL_Terrain`, `DL_Water`, `DL_Sky`, `DL_Vegetation`, `DL_RoadsSettlements`, `DL_Navigation`, `DL_Audio`).
- Shared Data/UI Blueprints (`BP_WorldRegionDefinition`, `BP_WorldRegionRegistry`, `BP_WorldPOIMarker`, `BP_WildlifeHabitatZone`, `BP_WorldMapController`, `WBP_MainMenu`, `WBP_CharacterGallery`, `WBP_TitleScreen`, `WBP_DialogueSubtitle`, `Font_Tamil`, `F_Tamil`).
- All existing Stage 4–5F maps, ExternalActors, ExternalObjects, and `DA_Region_*` assets.

### 2.3 High-Value Reusable Assets & Scripts Verified on Disk
- **Botanically fitting existing meshes (direct reuse, `Nanite=False`):**
  - *Coffee & Orchards:* `SM_KHL_CoffeeBush_A` (Kolli), `SM_KHL_JackfruitTree_A` (Kolli), `SM_KAL_OrchardTree_A` (Kalrayan), `SM_KHL_CropPlot_A` (Kolli).
  - *Teak (`Kottachedu`!) & Shola/Deciduous:* `SM_KAL_TeakTree_A`, `SM_KAL_SholaTree_A`, `SM_KAL_DeciduousTree_A`, `SM_KHL_DryDeciduous_A`, `SM_JVD_TamarindTree_A`, `SM_ANM_BambooClump_A`, `SM_JVD_BambooCluster_A`.
  - *Scrub, Ground & Rocks:* `SM_KHL_DryScrub_A`, `SM_JVD_ScrubBush_A`, `SM_KAL_ScrubAcacia_A`, `SM_KAL_CharnockiteRock_A` *(Shevaroy bedrock is charnockite!)*, `SM_KHL_EasternGhatsCliff_A`, `SM_ANM_RiverBoulder_A`, `SM_JVD_ExposedRoots_A`, `SM_JVD_FallenLog_A`.
  - *Hill Village & Market Modular Set:* `SM_JVD_HillHouse_A`, `SM_JVD_MarketShelter_A`, `SM_JVD_GrainStore_A`, `SM_JVD_PublicHall_A`, `SM_JVD_FenceCourtyard_A`, `SM_JVD_ViewpointShelter_A`, `SM_JVD_Signboard_A`, `SM_KHL_HillHome_A`, `SM_KHL_MarketShandy`, `SM_KHL_VillageShrine`, `SM_KAL_SanthaiStall`.
  - *Water/Roads/VFX:* Stage 5F C4 modular ribbon/bridge pattern (`build_stage5f_c4_*.py`), `NS_WG_WaterfallMist`, `NS_WG_RainSheet`, `M_WG_WaterfallCascade`.
- **Pipeline scripts to follow (Stage 5F proven pattern):**
  - `build_region_heightmap.py` (append `TN_SHEVAROY` preset without altering existing `7` presets!)
  - `build_javadi_terrain.py`, `build_javadi_pcg.py`, `build_javadi_hydro_roads_data.py`, `build_stage5f_c4_{meshes,network_meshes,assets}.py`, `build_javadi_hydro_roads.py`, `build_stage5f_c5_{meshes,audio,assets}.py`, `build_javadi_settlements_habitats.py`, `build_javadi_sky_weather.py`, `build_javadi_world_map_atlas.py`, `upgrade_stage5f_world_map.py`, `verify_javadi_c6_persistence.py`, `bench_javadi_c3b.ps1`, `verify_stage5f_multi_region_regression.py`.

### 2.4 Potential Conflicts & Inherited Risks
1. **`WBP_WorldMap` TN state inset crowding:** Shevaroy (`11.80° N, 78.22° E`) lies directly **west of Kalrayan** (`11.825° N, 78.715° E`), right near the existing `W. GHATS (PLAYABLE)` label on the right-hand inset. `PIN_InsetShevaroy` will require careful layout nudging and verifying all `7` playable map toggles (`UpdatePlayerMarker` grows from `5` to `6` `K2Node_IfThenElse` branches!).
2. **`Font_Tamil` temp-path dependency:** Existing UE log noted `Font_Tamil` references `C:/Users/mohan/AppData/Local/Temp/opencode/NirmalaTamil.ttf` (pre-existing asset; do not move/delete during Stage 5G, flag for future packaging hygiene).
3. **UE `5.8` Python / Interchange traps (must bake in from Day 1):**
   - OBJ importer mirrors RH `(x, y, z)` → LH `(x, -y, z)`: pre-negate `Y` and reverse triangle winding `(v0, v2, v1)`.
   - Never use `import_lod` on multi-material OBJs (crashes with `SourceMaterials.IsValidIndex`); use `StaticMeshEditorSubsystem.set_lods`.
   - Always pass keyword args to `unreal.Rotator(pitch=..., yaw=..., roll=...)`.
   - Assign global weather `AmbientSound`s to `DL_Sky` **only** (matching `Env_Weather`) to prevent World Partition `MapCheck` errors.
   - Use `MI_TN_VolumetricClouds` (`3.2 / 5.5 / 340.0 km`) from initial map creation (never leave default `m_SimpleVolumetricCloud_Inst`).

---

## 3. Shevaroy Hills & Yercaud Geographic Research & Source Register

### 3.1 Classification Framework
- **`VERIFIED-REAL`:** Location/feature independently corroborated by government, botanical, or multiple geographic references and matching DEM topography.
- **`APPROX-REAL`:** Named real-world feature whose approximate coordinate exists in secondary sources but requires OSM / Survey of India / Bhuvan validation before exact Unreal placement.
- **`DEM-INFERRED`:** Drainage channel, ridge crest, or pixel extremum extracted directly from `Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif` without an external named survey tie.
- **`FICTIONAL`:** Any gameplay outposts, styled vernacular buildings, trails, or mission hubs invented for *The Whispering Wilds*.

### 3.2 Authoritative & Secondary Source Register

| ID | Source Name | URL | Type / Authority | License / Notes | Accessed |
| --- | --- | --- | --- | --- | --- |
| S1 | Copernicus DEM GLO-30 Public (`N11_00_E078_00`) | https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N11_00_E078_00_DEM/Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif | ESA / European Commission (`COP-DEM_GLO-30-DGED`, `30 m` DSM, `EGM2008`) | Free, worldwide, royalty-free w/ DLR/Airbus/Copernicus attribution | Local copy `2026-12-17` |
| S2 | Salem District Administration — Yercaud & Taluk | https://salem.nic.in/ | Government of Tamil Nadu | Public district reference (Yercaud block/taluk, Pagoda Point, Killiyur overflow from Yercaud Lake) | `2026-12-21` |
| S3 | Botanical Survey of India — Southern Regional Centre / NOEG | https://bsi.gov.in/ | Government of India (MoEFCC) | National Orchidarium & Experimental Garden (`18.4 ha`, est. `1963`), *ex-situ* conservation of orchids & *Vernonia shevaroyensis* | `2026-12-21` |
| S4 | BGCI GardenSearch — National Orchidarium, Yercaud | https://tools.bgci.org/ (cited via `bgci.org`) | Botanical garden registry | `11.77479° N, 78.20970° E`, `18.4 ha`, est. `1963` | `2026-12-21` |
| S5 | Geological Society of India — Shevaroy Bauxite/Charnockite | https://geosocindia.org/ | Peer-reviewed journal archive | Archean charnockite bedrock capped by lateritic gibbsite/goethite bauxite on planation surfaces | `2026-12-21` |
| S6 | Anna University — Eastern Ghats / Ponnaiyar Basin Studies | https://annauniv.edu/ | Academic research | Humid tropical monsoon climate (`~17–33°C`, `800–1,600 mm` rainfall range across Eastern Ghats); Vaniyar–Pennaiyar drainage linkage | `2026-12-21` |
| S7 | *Nelumbo* (BSI) / *The Hindu* — *Vernonia (Monosis) shevaroyensis* | https://nelumbo-bsi.org/ ; https://www.thehindu.com/ | Botanical journal / regional press | Critically endangered tree endemic to Shevaroy Hills; TNBGP conservation surveys & BSI propagation | `2026-12-21` |
| S8 | Wikipedia — Shevaroy Hills, Yercaud, Thirumanimutharu, Vasishta Nadi | https://en.wikipedia.org/wiki/Shevaroy_Hills ; `Yercaud` | Secondary encyclopedia (corroboration only) | CC BY-SA 4.0; used for overview & flagged where coordinates mismatch DEM | `2026-12-21` |
| S9 | Geoview / Mapcarta / Wikimedia Commons (Landmark Coords) | https://geoview.info/ ; https://mapcarta.com/ ; https://commons.wikimedia.org/ | Crowd/gazetteer coordinates | Cross-checked directly against `N11_00_E078_00` DEM pixels (Section 3.3); verify via OSM in C4 | `2026-12-21` |
| S10 | Tamil Nadu State Highways Reference (`SH-188`) | Cited via Salem/Yercaud highway listings (`scribd.com` mirror) | Secondary copy of TN Highways list | `SH-188`: Salem Junction – Yercaud (`~30–32 km`, `20` hairpin bends); confirm official centerline via OSM/TN Highways in C4 | `2026-12-21` |

*License / Attribution Note:* OpenStreetMap extracts have **not** yet been downloaded for Stage 5G; when acquired in Checkpoint 4, store ODbL attribution explicitly (`© OpenStreetMap contributors`) as done in Stage 5F.

### 3.3 Landmark, Settlement, Hydrology & Coordinate Audit (Cross-Checked vs. `N11_E078` DEM)

| Feature | Type | Candidate Coord (Lat, Lon) | `N11_E078` DEM Sample | In `20.16 km` | Status / Uncertainty |
| --- | --- | --- | ---: | :---: | --- |
| **Yercaud Lake (Emerald Lake)** | Lake | `11.77940° N, 78.20340° E` | `1,422.07 m` | Yes | `VERIFIED-REAL` (plateau basin; lake-surface vs town `1,515 m` figure noted below) |
| **Yercaud Town Center** | Settlement | `11.77530° N, 78.20930° E` | `1,410.45 m` | Yes | `VERIFIED-REAL` (taluk/block HQ; coffee/tourism hub) |
| **BSI National Orchidarium (NOEG)** | Landmark / Research | `11.77479° N, 78.20970° E` | `1,420.03 m` | Yes | `VERIFIED-REAL` (BGCI `S4`; `18.4 ha`, est. `1963`) |
| **Anna Park** | Park / Landmark | `11.78467° N, 78.21152° E` | `1,353.05 m` | Yes | `VERIFIED-REAL` (Mapcarta `S9`; confirm exact boundary in OSM) |
| **Lady's Seat** | Viewpoint | `11.77050° N, 78.19810° E` | `1,371.79 m` | Yes | `VERIFIED-REAL` (SW rim overlooking Salem & ghat road) |
| **Pagoda Point (Pyramid Point)** | Viewpoint | `11.76630° N, 78.23900° E` | `1,369.89 m` | Yes | `VERIFIED-REAL` (SE rim overlooking Attur plains) |
| **Servarayan / Shevaroy Temple** | Peak / Temple | `11.81510° N, 78.21770° E` | **`1,611.75 m`** | Yes | `VERIFIED-REAL` (Geoview `S9` aligns w/ summit ridge — **reject** Wikipedia rough `11.8333, 78.2667` which samples `852.35 m` on eastern flank!) |
| **Solaikaradu (Shevaroy Peak)** | Peak | `11.83140° N, 78.23080° E` | **`1,603.58 m`** | Yes | `APPROX-REAL` (Geoview `S9`; confirm exact summit vs adjacent `1,641 m` pixel) |
| **`DEM_Max_Pixel_Massif`** | Crest sample | `11.83097° N, 78.22569° E` | **`1,641.00 m`** | Yes | `DEM-INFERRED` (`+21 m` over commonly cited `1,620 m` peak — likely DSM/EGM2008/temple-mast offset) |
| **Karadiyur View Point** | Viewpoint / Hamlet | `11.83875° N, 78.18961° E` | `1,186.41 m` | Yes | `VERIFIED-REAL` (Wikimedia `S9`; NW rim cliff drop) |
| **Killiyur Falls** | Waterfall | `11.76120° N, 78.21250° E` | `1,115.35 m` | Yes | `APPROX-REAL` (`~90 m` drop fed by Yercaud Lake overflow; verify exact lip in OSM/Bhuvan before C4) |
| **Kaveri Peak** | Peak / Estates | `11.81000° N, 78.25000° E` | `949.97 m` | Yes | `APPROX-REAL` (**SUSPECT:** `950 m` reads like lower east slope — do NOT place peak POI without authoritative coordinate!) |
| **Nagalur** | Village Panchayat | `11.82500° N, 78.20000° E` | `1,093.17 m` | Yes | `APPROX-REAL` (verify hamlet center in OSM before C5) |
| **Bear's Cave** | Landmark (private) | *Unverified* (`~11.79 N, 78.23 E`) | *Unverified* | Likely | **Unresolved** (private estate; no authoritative public pin verified) |
| **Kottachedu (Teak Forest)** | Forest / Hamlet | *Unverified* (~11 km NE of Yercaud) | *Unverified* | Verify | **Unresolved** (verify exact coordinates via OSM/TN Forest Dept in C4) |
| **Kuppanur (Ghat Approach)** | Foothill Village | *Unverified* | *Unverified* | Verify | **Unresolved** (alternate east/SE ascent road; confirm whether inside `20.16 km` vs `28.22 km`) |
| **Manjavadi Pass** | Ghat Pass / R.F. | `11.89400° N, 78.34800° E` | `736.79 m` | **No** (`28.22 km` only) | `APPROX-REAL` (outside recommended `20.16 km` core) |
| **Salem City Center** | Urban City | `11.66430° N, 78.14600° E` | `287.80 m` | **No** (outside all) | Offsite SW urban plain (keeps Stage 5G mountain-focused) |

### 3.4 Hydrology, Transport & Ecology Summary
- **Hydrology:**
  - **Thirumanimutharu River** (Cauvery tributary) originates from reserved forests on the southern Shevaroy slopes (incl. Kapputhu / Manjavadi R.F.) and drains SW past Salem toward the Cauvery.
  - **Vaniyar River** (Pennaiyar / Thenpennaiyar sub-basin) originates on the NE Shevaroy slopes (Kottachedu area), descending toward **Vaniyar Dam** (offsite Dharmapuri district).
  - **Vashishta Nadi** drains parallel Eastern Ghats valleys further east/southeast (Vellar basin — verify whether any headwater enters the eastern Shevaroy crop in C4).
  - **Yercaud Lake → Killiyur Falls** is the signature local plateau-to-gorge cascade (`~90 m` drop reported). Exact stream centerlines must come from OSM / Bhuvan + DEM flow accumulation in Checkpoint 4.
- **Roads:**
  - **Primary:** **`SH-188`** (Salem Junction – Yercaud, `~30–32 km`, famous **`20` hairpin bends**).
  - **Alternate:** **Kuppanur–Yercaud Ghat Road** (east/NE slope approach).
  - **Interior:** Loop roads connecting Yercaud, Nagalur, Karadiyur, Kottachedu, Pagoda Point, and Servarayan Temple — exact polylines to be sourced from OSM (`© OpenStreetMap contributors`) in C4.
- **Biomes, Flora & Mining Context:**
  - *Lower slopes (`< 900 m`):* Dry deciduous, southern thorn, and scrub forest.
  - *Mid/upper slopes (`900–1,450 m`):* Coffee plantations (*Coffea arabica/robusta*) shaded by silver oak (*Grevillea robusta*), pepper vines, citrus/orange, pear, banana, jackfruit, plus **Kottachedu teak** (*Tectona grandis*) plantation.
  - *High-elevation pockets (`>= 1,400 m`):* Semi-evergreen / shola-like forest remnants, orchids (BSI NOEG), critically endangered endemic **`Vernonia shevaroyensis`** (syn. *Monosis shevaroyensis*), and disjunct *Strobilanthes* species.
  - *Documented geology/disturbance:* Archean charnockite bedrock with lateritic bauxite cappings (gibbsite/goethite); historical bauxite mining (since ~1970s) caused localized deforestation and topsoil stripping on plateau patches (optional environmental storytelling hook, clearly tagged fictionalized if dramatized).
- **Documented Wildlife (Habitat Metadata Zones — No Unverified AI Populations):**
  - Mammals cited in regional references (`S8` / Shevaroy wildlife overviews): Indian gaur (*Bos gaurus*), sambar deer (*Rusa unicolor*), spotted deer (*Axis axis*), Indian giant squirrel (*Ratufa indica* — *verify primary Shevaroy transect source before adding a dedicated habitat zone*), Indian pangolin, jackal, civets, mongoose, hares.
  - Birds/Herps: Indian grey hornbill, racket-tailed drongo, whistling thrushes, shama, *Uropeltis ellioti*. *(Strict rule: tag every species with its actual citation confidence before C5 placement — do not claim unverified densities!)*

---

## 4. Copernicus DEM GLO-30 Coverage & Terrain Evaluation

### 4.1 Source Tile Metadata (Verified Locally on Disk)
- **File:** `D:\TheWhisperingWilds\WorldData\DEM\Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif` *(already present from Stages 5C–5E — **zero download needed!**)*
- **Size / SHA-256:** `44,046,827` B | `DCC1E8C6820F73FE81BC9121F8C308CA6BDC289A338AD9BB9A6A69A540D7692A`
- **CRS / Datum / Grid:** `EPSG:4326` (WGS84), vertical `EGM2008` (`EPSG:3855`), `AREA_OR_POINT = Point`, `3600 × 3600` `float32`, `0.0002777778°` (~`30 m`), `nodata = None`.
- **Bounds:** `77.999861° E – 78.999861° E`, `11.000139° N – 12.000139° N`.
- **DSM Limitation:** Copernicus GLO-30 is a **Digital Surface Model** (includes canopy, buildings, masts, and temple superstructures), which partly explains why `DEM_Max_Pixel_Massif` reads `1,641.00 m` vs the ~`1,620 m` cited summit elevation.

### 4.2 Candidate Playable Boundary Comparison (Centered `11.7950° N, 78.2200° E`, `2017 × 2017` Vertices)

| Extent | Quad Size | Lat / Lon Bounds | Elev Min–Max (Relief) | Mean / p95 / Max Slope | `scale_z` / Vert. Prec. | Gap to Kalrayan (`78.585° E`) | Masked / NaN |
| --- | ---: | --- | --- | --- | --- | ---: | --- |
| `16.128 km` | `8.00 m` | `11.72207–11.86793 N`, `78.14600–78.29400 E` | `320.92–1,641.85 m` (`1,320.94 m`) | `889.4 m` / `35.37°` / `67.02°` | `257.9952` / `0.02016 m` | `31.76 km` | `0 / 0` |
| **`20.160 km` *(Rec.)*** | **`10.00 m`** | **`11.70384–11.88616 N`, `78.12750–78.31250 E`** | **`305.09–1,641.90 m` (`1,336.81 m`)** | **`784.0 m` / `33.98°` / `66.43°`** | **`261.0960` / `0.02040 m`** | **`29.75 km`** | **`0 / 0`** |
| `24.192 km` | `12.00 m` | `11.68561–11.90439 N`, `78.10900–78.33100 E` | `289.23–1,641.85 m` (`1,352.62 m`) | `706.0 m` / `33.37°` / `66.30°` | `264.1845` / `0.02064 m` | `27.73 km` | `0 / 0` |
| `28.224 km` | `14.00 m` | `11.66738–11.92262 N`, `78.09050–78.34950 E` | `273.54–1,641.86 m` (`1,368.32 m`) | `644.6 m` / `32.99°` / `65.39°` | `267.2490` / `0.02088 m` | `25.71 km` | `0 / 0` |

**`20.160 km` Elevation Distribution (`2017×2017` sampled):** `<500 m`: `37.7%` | `500–900 m`: `21.0%` | `900–1,200 m`: `22.5%` | `1,200–1,450 m`: `15.8%` | `>= 1,450 m`: `2.9%`.
**Quadrant Means (`20.160 km`):** `NW = 801.1 m` (`326.6–1,627.8 m`), `NE = 1,115.9 m` (`484.2–1,641.9 m`), `SW = 559.8 m` (`305.1–1,469.5 m`), `SE = 659.4 m` (`309.9–1,477.3 m`).
**Tile Edge Margins (`20.160 km`):** `13.91 km` east of `78.00° E` west tile edge; `12.60 km` south of `12.00° N` north tile edge; **zero dual-tile mosaic required** and **zero overlap with Kolli (`11.21–11.28° N`), Pachaimalai (`11.28–11.36° N`), or Kalrayan (`78.59–78.84° E`)**.

**Why `20.160 km` (`10.00 m/quad`) beats `28.224 km` (`14.00 m/quad`) here:**
- Matches Stage 5A Western Ghats (`20.160 km`, `10 m/quad`), giving **40% finer horizontal resolution** for the **20 tight hairpin bends of `SH-188`**, the **`90 m` `Killiyur Falls` gorge**, and **Karadiyur's cliff rim**.
- Contains every verified core landmark (`Yercaud Lake`, `BSI Orchidarium`, `Anna Park`, `Lady's Seat`, `Pagoda Point`, `Servarayan Temple`, `Solaikaradu`, `Karadiyur`, `Killiyur Falls` valley) while excluding Salem City urbanization.
- *Trade-off:* Excludes `Manjavadi Pass` (`11.894° N, 78.348° E`). If the user wants `Manjavadi Pass` included, upgrade to `28.224 km` before Checkpoint 1.

---

## 5. Stage 5G Implementation Proposal

- **Branch (create only after approval):** `stage5g-shevaroy-hills` from `9c5786f461b709b180cdab7f273c8981efb2a0aa`.
- **Map & Asset Structure:**
  - Map: `/Game/TheWhisperingWilds/Maps/L_TN_ShevaroyHills.umap` (+ `L_TN_ShevaroyHills_HLOD0_Instancing.uasset`)
  - Content root: `/Game/TheWhisperingWilds/World/ShevaroyHills/{Textures,Materials,Meshes,NetworkMeshes,PCG,Audio}`
  - DataAsset: `/Game/TheWhisperingWilds/World/Data/DA_Region_ShevaroyHills` (`RegionId = TN_SHEVAROY`, `DisplayNameTa = சேர்வராயன் மலை (ஏற்காடு)`)
  - Atlas: `/Game/TheWhisperingWilds/UI/T_SHV_WorldMap_Atlas` (import via `L_WhisperingWilds` + `C:` scratch copy)
  - New Runtime DataLayers (reuse `7` shared + add ~`12` `DL_SHV_*`): `DL_SHV_YercaudPlateau`, `DL_SHV_ServarayanCrest`, `DL_SHV_KaradiyurEscarpment`, `DL_SHV_GhatApproach`, `DL_SHV_Hydro_Rivers`, `DL_SHV_Hydro_Streams`, `DL_SHV_Hydro_Waterbodies`, `DL_SHV_Transport_MajorRoads`, `DL_SHV_Transport_LocalRoads`, `DL_SHV_Transport_TracksTrails`, `DL_SHV_Settlements`, `DL_SHV_POIs`, `DL_SHV_WildlifeHabitats`.
- **Terrain & Heightmap:** Append `TN_SHEVAROY` preset (`11.7950° N, 78.2200° E`, `20,160 m`, `2017×2017`, `scale_xy=1000.0`, `scale_z=261.0960`, `actor_z=973.495 m` [midpoint of `305.09–1,641.90`]) to `build_region_heightmap.py`; `64` `LandscapeStreamingProxy` (`8×8`), `64` `WorldPartitionHLOD`, `MI_TN_ShevaroyHills_Landscape` (parent `M_KAL_Landscape`, zero edits to parent), `MI_TN_VolumetricClouds` (`3.2/5.5/340.0`) set immediately.
- **Hydrology & Transport (C4):** Fetch OSM extract (`© OpenStreetMap contributors`, ODbL) + verify `Killiyur Falls`, `Thirumanimutharu` headwaters, `Vaniyar` upper course, `Yercaud Lake`, `SH-188` (`20` hairpins), `Kuppanur` approach, and interior loop roads. Export `(x, -y, z)` + `(v0, v2, v1)` OBJ ribbons/lakes/bridges with `PCGClearZone` pads.
- **Settlements, Landmarks & Habitats (C5):** Yercaud town hub (fictionalized vernacular plaza + boathouse jetty), BSI Orchidarium conservatory compound (unique `SM_SHV_Glasshouse_A` + `SM_SHV_OrchidTerrace_A` or modular courtyard), `Servarayan` cave-temple shrine approach (`SM_SHV_ShrineCave_A`), `Lady's Seat` / `Pagoda Point` / `Karadiyur` viewpoints (stone pagoda pyramid mesh!), `Nagalur` / `Kottachedu` outposts (clearly labeled `REAL` vs `FICTIONAL`). `NavMeshBoundsVolume`s + `BP_WorldPOIMarker` (EN + TA) + `NoCollision` `BP_WildlifeHabitatZone`s.
- **PCG & Performance Strategy (`i3-N305` / `Intel UHD`, `7.75 GiB RAM`, `D3D11 SM5`):**
  - `8` regional PCG graphs (`PCG_SHV_CoffeeEstate`, `PCG_SHV_SholaEvergreen`, `PCG_SHV_KottacheduTeak`, `PCG_SHV_DryDeciduous`, `PCG_SHV_ScrubFoothills`, `PCG_SHV_RiparianStreams`, `PCG_SHV_HillOrchards`, `PCG_SHV_CharnockiteRidges`), `16` focused `1.25–1.95 km` ecosystem pockets, targeting **`160,000–215,000` persisted instances**, `Nanite=False`, `set_lods`, distance-culled non-shadow undergrowth (`65–115 m`).
  - Reference benchmark targets (clean RAM `>= 1.2 GB` free): **`>= 32.0 FPS` mean** (`1280×720`), `<= 1,500 MB` WS (anchor: Stage 5E `36.78 FPS` / `1,239.5 MB`, Stage 5F C3B Opt1 `37.41 FPS` / `1,374.1 MB`).
- **Expected Asset Count & Footprint:** ~`65–85` new Content `.uasset`s + ~`280–360` ExternalActors (`~0.18–0.30 GiB` working tree + LFS, well within `43.24 GB` free on `D:`).
- **Recommended Checkpoints:**
  - `C1`: Create `stage5g-shevaroy-hills`, append `TN_SHEVAROY` preset, build/validate `height16`/`packed_rgba`/`hillshade`/`metadata.json`, resolve OSM/Bhuvan landmark coords.
  - `C2`: Create `L_TN_ShevaroyHills` (terrain, `64/64` proxies/HLODs, `MI_TN_VolumetricClouds` day-1, DataLayers, cold-reload `MAP CHECK: 0/0`).
  - `C3`: Regional textures, unique Shevaroy meshes (`set_lods`), `8` `PCG_SHV_*` graphs, `16` focused volumes, clean-RAM benchmark (`>= 32 FPS`).
  - `C4`: OSM/DEM hydrology (`Yercaud Lake`, `Killiyur Falls`, `Thirumanimutharu`, `Vaniyar`), `SH-188` `20` hairpins, bridges, cold-reload trace check.
  - `C5`: Settlements, viewpoints, BSI conservatory landmark, `NavMesh`, bilingual POIs, `NoCollision` habitats, looping audio, cold-reload + PIE nav verification.
  - `C6`: Shared sky/weather (`DL_Sky` globals only), `T_SHV_WorldMap_Atlas`, `DA_Region_ShevaroyHills`, `DA_WorldRegionRegistry`, `WBP_WorldMap` (6-branch `UpdatePlayerMarker`, `BTN_FastTravelLocked=False`), clean-RAM benchmark, multi-region regression across all `8` prior maps (`L_WhisperingWilds` + `4` + `5A–5F`), final commit review.

---

## 6. Unresolved Geographic Uncertainties (Must Resolve Before C4/C5)

1. **`Servarayan Temple` / `Solaikaradu` vs `DEM_Max_Pixel_Massif` (`1,641 m` vs cited `1,620 m`):** Reconcile exact summit identity (`11.8151° N, 78.2177° E` temple vs `11.8314° N, 78.2308° E` Solaikaradu vs `11.83097° N, 78.22569° E` max pixel) and document the ~`21 m` DSM/EGM2008 offset.
2. **`Kaveri Peak` (`11.8100° N, 78.2500° E` → `950 m`):** Clearly suspect lower-slope approximation; obtain authoritative Survey of India / OSM peak node.
3. **`Killiyur Falls` lip & plunge coordinates:** Verify exact drop coordinate & `90 m` drop alignment against OSM/Bhuvan stream network.
4. **Unpinned features:** `Bear's Cave`, `Kottachedu Teak Forest`, `Nagalur` panchayat center, `Kuppanur` foothill junction, and exact **`SH-188` `20`-hairpin centerline**.
5. **Drainage boundaries:** Confirm exact split between `Thirumanimutharu` (SW → Cauvery), `Vaniyar` (NE → Pennaiyar), and whether any `Vashishta Nadi` headwater enters the `20.16 km` eastern edge.
6. **Wildlife species citations:** Verify primary TN Forest Department / peer-reviewed Shevaroy occurrence records (especially *Ratufa indica*, Indian pangolin, and *Uropeltis ellioti*) before authoring C5 habitat zones.
7. **Bauxite mining locations:** Verify historical lease footprints if depicting any reclaimed/scarred plateau patch, and keep any dramatized site explicitly labeled `FICTIONAL`.

---

## 7. Key Risks & Mitigations

| Risk | Severity | Mitigation |
| --- | --- | --- |
| `WBP_WorldMap` inset overlap (`PIN_InsetShevaroy` vs `W. GHATS` & `KALRAYAN`) | Medium | Redesign inset label anchor offsets cleanly during C6 and inspect live PIE capture for all `7` playable maps |
| Steep `SH-188` `20` hairpin road-to-DEM clipping (`p95 slope = 34°`) | High | Use `10 m/quad` (`20.16 km`) + Chaikin smoothing + road-bench height clamping + visual seam inspection |
| Host RAM contention (`7.75 GiB` laptop) skewing Intel UHD FPS | Medium | Close browsers/extra IDE sessions before certification; run isolated A/B checks as in Stage 5F C4/C5 |
| `exFAT` USB `D:` hiccup on large texture import | Medium | Import `T_SHV_WorldMap_Atlas` while on lightweight `L_WhisperingWilds` using `C:` scratch copy; save in small batches |
| `Font_Tamil` temp-path portability | Low (pre-existing) | Do not alter during Stage 5G; log for dedicated packaging cleanup pass |

---

## 8. Final Audit Verdict

### **`READY WITH CONDITIONS`**

**Why ready:**
- Stage 5F baseline (`stage5f-javadi-hills` at `9c5786f4`) is completely clean, `Git LFS fsck OK`, `0` UE processes running, `D:` healthy with `43.24 GB` free (`C:` `55.35 GB`).
- The required **`Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif`** tile (`DCC1E8C6...7692A`, `0` masked / `0` NaN) is **already on disk**, covers the entire Shevaroy massif with zero overlap against Stages 5C–5E, and requires zero downloads.
- Existing coffee, teak, shola, jackfruit, charnockite, village, and shared weather/map Blueprints provide high reuse with minimal new asset bloat.

**Conditions before implementation begins:**
1. Approve this audit and authorize creating branch `stage5g-shevaroy-hills` from `9c5786f461b709b180cdab7f273c8981efb2a0aa`.
2. Confirm playable boundary choice (**`20.160 km` recommended** at `10.00 m/quad` vs `28.224 km` to include `Manjavadi Pass`).
3. Resolve the `7` geographic uncertainties in Section 6 (especially OSM `SH-188` hairpins, `Killiyur Falls`, `Kaveri Peak`, `Kottachedu`, `Nagalur`, and `Solaikaradu` vs `1,641 m` DSM max) before Checkpoint 4/5 placement.
4. Keep shared materials, directors, `DefaultEngine.ini`, and Stages 4–5F maps strictly read-only, and certify final FPS in uncontested RAM (`>= 1.2 GB` free).
