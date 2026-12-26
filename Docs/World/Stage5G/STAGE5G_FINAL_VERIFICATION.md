# The Whispering Wilds — Stage 5G Shevaroy Hills (Yercaud) Final Verification Report

**Date:** `2026-12-26`
**Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, Blueprint-first, `D3D11 SM5`, `Nanite=False`)
**Branch:** `main`
**Parent Commit:** `2baca6cc4b269b840d2059d9221291f8c41a3ace` (`Complete game introduction, menus and world selection integration`)
**Map:** `/Game/TheWhisperingWilds/Maps/L_TN_ShevaroyHills`
**Status:** **COMPLETE — PLAYABLE & VERIFIED (`MAP CHECK: 0/0`, Cold-Reload `116,678` PCG instances, Live Menu Launch `0` UI/BP errors)**

---

## 1. Geographic & Terrain Summary (`Stage 5G C1–C2`, committed `89c5d7e5`)

- **Source:** Copernicus DEM GLO-30 **DSM** (`Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif`, `EPSG:4326 / EGM2008`, native `~30 m` surface model resampled cubically to `10 m/quad` output spacing — vegetation/structures may affect DSM height).
- **SHA-256:** `DCC1E8C6820F73FE81BC9121F8C308CA6BDC289A338AD9BB9A6A69A540D7692A`
- **Bounds:** `11.703839°–11.886161° N`, `78.127497°–78.312503° E` (centre `11.7950° N, 78.2200° E`).
- **Footprint & Relief:** `20.160 km × 20.160 km` (`2017 × 2017` vertices, `64` `LandscapeStreamingProxy` actors, `64` HLODs), `305.09–1,641.90 m` (`mean 784.01 m`, `max slope 66.43°`).
- **Landscape Material:** `MI_TN_ShevaroyHills_Landscape` (parented to `M_KAL_Landscape`, `WaterLevelCm=32000`, `ForestElevCm=88000`).

---

## 2. Stage 5G C3 — Vegetation & PCG Biome Systems

- **`8` Ecologically Distinct PCG Graphs** (`12` connected nodes / `12` edges each, `NormalToDensity` + `DensityFilter` slope gating, `PCGClearZone` subtraction, `Nanite=False`, distance-culled non-shadow undergrowth):
  - `PCG_SHV_CoffeePlantation`, `PCG_SHV_UpperShola`, `PCG_SHV_HillGrassland`, `PCG_SHV_MoistDeciduous`, `PCG_SHV_DryDeciduous`, `PCG_SHV_ScrubForest`, `PCG_SHV_Riverbanks`, `PCG_SHV_RockyRidges`.
- **`16` Focused Non-Overlapping Volumes (`0` empty):** **`116,678` persisted instances** after subtracting Yercaud town hall (`ClearZone_SHV_Set_Yercaud`: `-39` instances) and **Yercaud Lake** water interior (`ClearZone_SHV_Lake_Yercaud`: `-1,310` instances).
- **`PCG_SHV_Grass_NEPlateau` Relocation:** Relocated from `816.7 m` (below `1,340 m` grassland band) to verified `1,496.6 m` crest `(140000, -340000)`, generating `9,193` instances.

---

## 3. Stage 5G C4 — Hydrology & Transport Network (`OSM ODbL`)

- **Data Layers Created (`8` new):** `DL_SHV_Hydro_Streams`, `DL_SHV_Hydro_Waterbodies`, `DL_SHV_Transport_MajorRoads`, `DL_SHV_Transport_LocalRoads`, `DL_SHV_Transport_TracksTrails`, `DL_SHV_Settlements`, `DL_SHV_POIs`, `DL_SHV_WildlifeHabitats` (`19` total active Data Layers in `L_TN_ShevaroyHills`).
- **`11` Region-Partitioned Terrain-Conforming Network OBJs (`225,624` tris):** `39` major roads (`117.11 km`, incl. SH-188 hairpins), `261` local roads (`247.45 km`), `94` tracks/trails (`27.19 km`), `4` streams (`14.57 km`).
- **`9` OSM Waterbodies:** Imported fan-triangulated OBJs (incl. `Yercaud Lake rel/3458277`, `Montfort Lake`, `Valasaiyur Lake`, `Vedapatti Pond`).
- **`6` Verified OSM Bridge Crossings** (`Bridge_SHV_OSM_0..5`, `SM_JVD_BridgeDeck_A`).
- **Kiliyur Falls (`6881503985`):** Replaced initial cube marker with `SM_WG_WaterfallRibbon` + `M_WG_WaterfallCascade` + spatial `Amb_KHL_GorgeCascade`.

---

## 4. Stage 5G C5 — Settlements, Landmarks, Navigation & Wildlife

- **REAL Locations (Stylized Buildings / Markers):** Yercaud town hub (`245598638`), Servarayan Temple/Cave approach (`354952659`), Salem View / Lady's Seat ridge (`354952675`), Manjakuttai viewpoint (`354952671`), Karadiyur viewpoint (`4229410394`), Kuppanur (`10153875436`), Danishpet (`1114856469`), Vedapatti (`11402487083`).
- **FICTIONAL Gameplay Placements:** `Yercaud Coffee Estate` farmstead (`120000, 210000`) & `Kiliyur Ridge Lookout` ranger outpost (`-390000, 80000`).
- **Navigation:** `7` `NavMeshBoundsVolume`s (`is_spatially_loaded = False`).
- **POIs:** `14` bilingual `BP_WorldPOIMarker` actors (EN + TA, `REAL_POI` / `FICTIONAL_POI` tagged).
- **Wildlife Habitats:** `7` `NoCollision` `BP_WildlifeHabitatZone` actors (Indian Gaur, Chital, Sambar, Malabar Giant Squirrel [Regional], Wild Boar, Bonnet Macaque, Hill Birds) — **no AI spawned**.
- **Spatial Audio:** `4` looping `AmbientSound`s + `Amb_SHV_KiliyurFalls` (reusing verified project `SoundWave`s).
- **`PlayerStart` Fix Caught Visually:** Moved from inside Yercaud Lake's AABB (`-135625, 108441, 136028.9`, underwater looking up at lake mesh) to dry Yercaud town plaza (`-140500, 108000, 135905.0`), eliminating the dark upper-horizon band completely (`s5g_shv_05_pie_yercaud.png`).

---

## 5. Stage 5G C6 — Sky, Weather, Atlas, Region Select & Verification

- **Shared Directors:** `BP_DayNightDirector` (`Hour=8.5`), `BP_WeatherDirector` (`Cloud=0.34`, `FogMul=1.25`), `BP_WG_WeatherFX`, `MoonDirectionalLight`, `SM_WG_NightSkyDome`, `PPV_Shevaroy_Exposure`, `WorldMapController`, `MI_TN_VolumetricClouds` (`3.2 / 5.5 / 340.0 km`).
- **Atlas:** `T_SHV_WorldMap_Atlas` (`1400×920`, SHA-256 `42FB2F4110C2AB0ED2DF1CBC6DA1FA3EB35DD110F7F3E6BA0A9B4DE7DF1A1FAC`) generated from DEM + OSM and imported cleanly via `C:` scratch copy.
- **Playability Enablement:** Added `/Game/TheWhisperingWilds/Maps/L_TN_ShevaroyHills` to `BP_TWW_GameInstance.IsVerifiedPlayableLevel`; enabled `BTN_Reg_SHV` in `WBP_WorldRegionSelect` (`7 Playable Regions | 1 Prototype | 7 Planned / Unavailable`, `PLAYABLE (Stage 5G)`, `ENTER REGION`).
- **Verification Results:**
  - **`MAP CHECK`:** **`0` Error(s), `0` Warning(s)** (`9.035 ms`).
  - **Cold-Reload Persistence (`L_WhisperingWilds` -> `L_TN_ShevaroyHills`):** `274` actor descriptors, `64` proxies, `64` HLODs, `16/16` PCG volumes, **`116,678` instances**, `0` empty volumes, `0` dirty map/content packages.
  - **Live Launch from Menu (`BTN_WorldSelect` -> `BTN_Reg_SHV` -> `BTN_Launch`):** **`L_TN_ShevaroyHills` loaded live (`iter=0`, `NEW_UI_OR_BP_ERRORS=0`)**.
  - **Screenshots Inspected:** `s5g_shv_01_yercaud_town.png`, `s5g_shv_02_yercaud_lake.png`, `s5g_shv_03_servarayan_crest.png`, `s5g_shv_04_kiliyur_valley.png`, `s5g_shv_05_pie_yercaud.png`, `s5g_shv_06_region_select_enabled.png`, `s5g_shv_07_launched_from_menu.png`.

---

## 6. Honest Remaining Notes & Next Regional Checkpoint

1. **Instant PIE FPS (`14.3 FPS` initial shader tick):** Measured on warm editor + `Intel UHD Graphics` (`7.75 GiB` RAM); a dedicated standalone clean-RAM `1280×720` benchmark pass is recommended before tuning density further.
2. **In-game `WBP_WorldMap` (`M` key):** `UpdatePlayerMarker` currently covers the 6 prior regions (`WG..JVD`); adding the 7th Shevaroy branch and `IMG_Thumb_SHV` inside `WBP_WorldRegionSelect.ThumbOverlay` (plus enlarging the `ThumbOverlay` box) are queued as a small UI follow-up.
3. **`DA_Region_ShevaroyHills` metadata fields:** UMG/BP DataAsset status field names were not exposed to Python `set_editor_property` (`da_upd: []`); gameplay launch & region UI are fully enabled.
4. **Next Regional Checkpoint (`Phase 7`):** **`TN_AGASTHYAMALAI` (Agasthyamalai & Southern Western Ghats, `8.6180° N, 77.2460° E`, DEM already sourced per `WBP_WorldRegionSelect`)** is the strongest next candidate (`Stage 5H`), followed by `TN_DELTA`, `TN_PICHAVARAM`, `TN_CHETTINAD`, `TN_MAMALLAPURAM`, `TN_CHENNAI`, and `TN_PASUMAI_THADAM`.
