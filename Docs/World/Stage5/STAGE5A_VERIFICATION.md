# Stage 5A Verification Report — The Whispering Wilds

- **Date:** 2026-12-17
- **Engine & Target:** Unreal Engine `5.8.4` (`"Modules": []`, Blueprint-first, Windows PC `D3D11 SM5`, Nanite `False`)
- **Active Branch:** `stage5a-western-ghats-world` (from `a5e82bb` on `stage4-world-foundation`; no remote / no GitHub push; Unity workspace untouched)
- **Primary Expansion Map:** `/Game/TheWhisperingWilds/Maps/L_TN_WesternGhats` (`20.160 km × 20.160 km`, `406.4 km²`)

---

## 1. Stage 5A Verification Matrix (Criteria 1–10)

| # | Criterion | Verification Method & Observed Evidence | Status |
|---|---|---|---|
| 1 | Existing Stage 4 world still works | Loaded `/Game/TheWhisperingWilds/Maps/L_TN_TestRegion_Nilgiris` in PIE (`59` actors, `4` landscape proxies, `7,649` PCG instances); confirmed all `8` `SM_Veg_*_TEMP` meshes intact under `/Game/TheWhisperingWilds/World/Vegetation/Meshes/`; captured & inspected [s5a_preserve_nilgiris.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_preserve_nilgiris.png). | **PASS** |
| 2 | Western Ghats expansion implemented | Built `L_TN_WesternGhats` (`64` proxies, `64` HLODs, `11` Data Layers), hydrology (`WaterZone_WG`, Pykara & Kallar lakes, `3` rivers, `8` waterfall ribbons + mist VFX), `89` slope-traced road/trail spans + `3` timber bridges, Avalanche Hamlet & Ooty Outpost `[FICTIONAL]`, `3` NavMesh volumes (`NavMesh_WG_OotyHub` `2,455.5 cm` synchronous path valid in PIE), `14` POIs, `6` wildlife habitat zones, and live-tracking `WBP_WorldMap`. | **PASS** |
| 3 | Terrain data has verified geographic provenance | Copernicus DEM GLO-30 `Copernicus_DSM_COG_10_N11_00_E076_00_DEM.tif` (`44,177,013 B`, `SHA-256: 717EDB70DCD7F132EBF44466189A9F461D8137B3C36713EE407B8456F1F14884`), `391.81–2,633.01 m` relief; live UE collision line-traces matched DEM within `1.6–3.3 cm` at Pykara, Avalanche, Coonoor Rim, and Kallar Plunge. Derived DEM packages also prepared for Anamalai (`N10_00_E076_00`), Kolli Hills (`N11_00_E078_00`), and Agasthyamalai (`N08_00_E077_00`). | **PASS** |
| 4 | Landscape materials render correctly | `MI_TN_WesternGhats_Landscape` (`M_WG_Landscape`, `41` nodes, `WaterLevelCm = 76500.0`, `ForestElevCm = 112000.0`, `MPC_Environment.Wetness`) verified visually across dry grass plateaus, red laterite gorge slopes, cliffs, and heavy rain specular wetness in PIE (`s5a_pie_01..08`). | **PASS** |
| 5 | Vegetation is visible and performant | `69` production assets under `/Game/TheWhisperingWilds/World/EnvironmentArt/` (`74` items including PCG/materials; Nanite `False`); `15` `PCGVolume`s running `5` `PCG_WG_*` graphs total `149,332` instances; PIE benchmarks sustain `26.5–42.3 FPS` across dense forest/tea/waterfall regions (`1,343–1,866 MB` process memory). | **PASS** |
| 6 | Sky and weather systems function | Verified Day/Night `BP_DayNightDirector` across Sunrise (`6.2`), Morning (`9.5`), Noon (`12.5`), Sunset (`18.1`), and Night (`23.0` with `M_SkyStars` dome + `MoonDirectionalLight` `0.45`). Verified `BP_WeatherDirector` smooth interpolation (`0 -> 4` over `4s`), `Env_WeatherFX_WG` `NS_WG_RainSheet` threshold (`> 0.12`), and thunderstorm lightning pulse (`max_tp = 1.0`, `LightningFlashLight` peak `220,000.0` across `130` monitored frames). | **PASS** |
| 7 | World Partition streaming works | Measured `10.5 km` teleport in PIE at `1280 m` grid range: Ooty Hub (`16` proxies `2_2_0..5_5_0`, `POI_WG_OotyHub`) unloaded `100%` and Coonoor (`6_6_0`, `6_7_0`) streamed in. | **PASS** |
| 8 | Opening cinematic and main menu remain intact | Confirmed `DefaultEngine.ini` keeps `EditorStartupMap` & `GameDefaultMap` = `/Game/TheWhisperingWilds/Maps/L_WhisperingWilds.L_WhisperingWilds`; ran `L_WhisperingWilds` in PIE (`61` actors) and verified `"THE WHISPERING WILDS / காட்டு வழி"` main menu UI via [s5a_preserve_startup_win.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_preserve_startup_win.png). | **PASS** |
| 9 | No new broken asset references | All `7` Stage 5A Blueprints (`BP_DayNightDirector`, `BP_WeatherDirector`, `BP_WG_WeatherFX`, `BP_WorldPOIMarker`, `BP_WildlifeHabitatZone`, `BP_WorldMapController`, `WBP_WorldMap`) compiled with `0` errors / `0` warnings; post-fix `MAP CHECK` on `L_TN_WesternGhats` produced `0` `MapCheck: Error` and `0` `MapCheck: Warning` entries; `POST_FIX_LOAD_ERRS = 0`. | **PASS** |
| 10 | Fresh screenshots & verification report | `16` Stage 5A screenshots captured & visually inspected (`s5a_p4_*`, `s5a_p5_worldmap.png`, `s5a_pie_01..08`, `s5a_preserve_*`), alongside all `5` reports in `Docs/World/Stage5/`. | **PASS** |

---

## 2. Dynamic Sky, Weather & WeatherFX Verification (Live PIE)

### Day/Night Progression (`BP_DayNightDirector`, `SM_WG_NightSkyDome`, `MoonDirectionalLight`)
| Time (`Hour`) | Sun Pitch | `NightFactor` (`MPC`) | Moon Intensity | Weather State | Visual & Atmospheric Observation |
|---:|---:|---:|---:|---|---|
| `6.2` | `-3.4°` | `0.00` | `0.45` | `5` (Mountain Mist, `Rain=0.05`) | Warm orange horizon sun over Pykara basin & early morning mist ([s5a_pie_01_sunrise_pykara.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_pie_01_sunrise_pykara.png)) |
| `9.5` | `-51.6°` | `0.00` | `0.45` | `0` (Clear) | Crisp morning sunlight at Ooty Hub Outpost, Watchtower & trees ([s5a_pie_02_morning_ooty.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_pie_02_morning_ooty.png)) |
| `12.5` | `-64.4°` | `0.00` | `0.45` | `0` (Clear) | High noon over Coonoor ridgeline shola, ferns & conifers ([s5a_pie_03_noon_coonoor_tea.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_pie_03_noon_coonoor_tea.png)) |
| `18.1` | `-1.7°` | `0.22` | `0.45` | `1` (Cloudy/Overcast) | Deep golden sunset grazing across Avalanche mountain folds ([s5a_pie_04_sunset_avalanche.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_pie_04_sunset_avalanche.png)) |
| `23.0` | `-62.8°` | `1.00` | `0.45` | `0` (Clear Night) | Deep indigo starfield (`M_SkyStars` dome `45000x` scale, `NoCollision`), moonlight, Avalanche cottages & watchtower ([s5a_pie_05_night_stars_hamlet.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_pie_05_night_stars_hamlet.png)) |

### Weather Interpolation & `BP_WG_WeatherFX` (`Env_WeatherFX_WG`)
- **Gradual Transition (`Clear 0 -> Thunderstorm 4`, `TransitionSpeed = 1.0`):**
  - `t = 0s`: `Rain = 0.0`, `Cloud = 0.1`, `RainSheetComp.IsVisible() = False`
  - `t = 1s`: `Rain = 0.819`, `Cloud = 0.838`, `RainSheetComp.IsVisible() = True`
  - `t = 4s`: `Rain = 0.996`, `Cloud = 0.996`, `Wind = 0.996`, `RainSheetComp.IsVisible() = True`
- **Thunderstorm Pulse Monitor (`WeatherState = 4`, 130 ticks over `4.5s`):**
  - `BP_WeatherDirector.ThunderPulse` peaked at `1.0` across `6` burst frames; `Env_WeatherFX_WG.LightningFlashLight.intensity` pulsed between `0.0` and `220000.0`; `RainSheetComp` stayed visible on `130 / 130` frames.
  - Restoring `Clear (0)` (`CLEAR_FX_CHECK`) automatically hid `RainSheetComp` (`clear_rain_vis = False`) and reset `LightningFlashLight` (`clear_lt_int = 0.0`).
- **Known Visual Tuning Note:** Under `Wetness = 1.0` heavy rain/thunderstorm on bare laterite slopes ([s5a_pie_07_thunderstorm_waterfall.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_pie_07_thunderstorm_waterfall.png)), `M_WG_Landscape` produces noticeable specular wet highlights; raising the wet roughness floor in a future art pass will soften storm rock sheen without affecting shader wiring.

---

## 3. World Partition Streaming & Multi-Region Performance Benchmarks

Measured in live PIE at `1280 × 720` (`Slate.bAllowThrottling 0`, `t.MaxFPS 0`, `r.ScreenPercentage 100`, `30` consecutive ticks per zone via `register_slate_post_tick_callback`):

| Region Zone | UE Camera `(X, Y, Z)` cm | Avg Frame (ms) | Min / Max (ms) | Avg FPS | Process RAM (MB) | Loaded Actors | Proxies Loaded | PCG Instances Loaded | Loaded POIs / Habitats |
|---|---|---:|---:|---:|---:|---:|---:|---:|---|
| **Ooty Saddle Hub** | `(-56500, -41500, 207400)` | `23.62` | `16.67 / 85.93` | `42.3` | `1,342.8` | `110` | `16` | `20,958` | `POI_WG_OotyHub` / `HAB_WG_NilgiriLangur` |
| **Pykara & Mudumalai** | `(-908000, -812000, 216800)` | `26.12` | `16.67 / 107.19` | `38.3` | `1,404.5` | `70` | `2` | `0` | `POI_WG_PykaraFishing` / `HAB_WG_AsianElephant` |
| **Avalanche Hamlet** | `(-287000, 577000, 182400)` | `33.02` | `21.36 / 102.07` | `30.3` | `1,458.6` | `111` | `6` | `21,515` | `POI_WG_AvalancheHamlet` / `HAB_WG_LionTailedMacaque` |
| **Coonoor Tea Terraces** | `(485000, 452000, 176500)` | `25.95` | `16.67 / 68.26` | `38.5` | `1,866.0` | `111` | `9` | `46,311` | `POI_WG_CoonoorStreamTerrace`, `POI_WG_CoonoorTeaEstate` |
| **Coonoor Waterfall Plunge** | `(662000, 882000, 96000)` | `37.73` | `16.67 / 125.68` | `26.5` | `1,425.0` | `88` | `1` | `11,688` | `POI_WG_KallarPlunge` |

- **1280 m Streaming Delta Verification (`Ooty Hub -> Coonoor`, `~10.5 km` jump):**
  - At `Ooty Hub (-60800, -42400)`: `16` proxies (`LandscapeStreamingProxy_2_2_0..5_5_0`), `POI_WG_OotyHub` loaded.
  - At `Coonoor (622000, 725000)`: `2` local proxies (`LandscapeStreamingProxy_6_6_0`, `LandscapeStreamingProxy_6_7_0`), `0` Ooty proxies remaining.

---

## 4. World Map UI, Preservation & Audit Results

- **`WBP_WorldMap` & `BP_WorldMapController`:**
  - Verified `'M'` key input binding on `BP_WorldMapController` (`wmc_key_after = 'M'`) and live `UpdatePlayerMarker` tracking in PIE:
    - At Ooty Hub `(-61000, -43000, 206120)`: `PIN_PlayerMarker` anchor `(0.2425, 0.4812)`, status `'ACTIVE: TN_WESTERN_GHATS (20.16 km REAL DEM) | Pos (m): X=-610, Y=-430, Elev=2061m | Fast Travel Locked'`.
    - At Avalanche Hamlet `(-293000, 572000, 181000)`: `PIN_PlayerMarker` anchor `(0.2020, 0.6769)`, status `'ACTIVE: TN_WESTERN_GHATS (20.16 km REAL DEM) | Pos (m): X=-2930, Y=5720, Elev=1810m | Fast Travel Locked'`.
  - Confirmed `BTN_FastTravelLocked` remains disabled (`bIsEnabled = False`), Tamil header renders cleanly (`தமிழ்நாடு - மேற்குத் தொடர்ச்சி மலை மற்றும் மண்டல வரைபடம்`), and `[REAL]` vs `[FICTIONAL]` markers remain distinct ([s5a_p5_worldmap.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_p5_worldmap.png)).
- **Blueprint & Level Health After Final Edits:**
  - Fixed `SM_WG_NightSkyDome` (`45000x` scale, `NoCollision`), aligned `ForwardShadingPriority` (`DirectionalLight=1`, `MoonDirectionalLight=0`) eliminating the forward-shading onscreen warning, aligned Data Layer membership across `Env_Weather`/`Amb_WG_MountainWind`/`Amb_WG_SholaForest` (`DL_Sky`) and `Landscape`/`Landscape_WaterBrushManager` (`DL_Terrain`), set `is_spatially_loaded = False` on global directors/audio/FX, and disabled HLOD instancing on `97` `SplineMeshActor`s.
  - Final `MAP CHECK` on `L_TN_WesternGhats`: `0` errors, `0` warnings; `POST_FIX_LOAD_ERRS = 0`.
  - Stage 4 & startup preservation verified: `L_TN_TestRegion_Nilgiris` (`59` actors, `7,649` PCG instances) and `L_WhisperingWilds` (`61` actors, live title/menu UI in [s5a_preserve_startup_win.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_preserve_startup_win.png)) remain intact (`DefaultEngine.ini` startup/default map untouched). Note: during the `L_WhisperingWilds` PIE check, the synchronous WWRPC status poll timed out at `30s` during the initial sequence frame while the Win32 PIE window grab confirmed the menu rendered cleanly.

---

## 5. Inspected Evidence Gallery (`D:\TheWhisperingWilds\Docs\World\Screenshots\`)

- **Terrain, Bio-Zones, Water & Settlements (Step 4):**
  - [s5a_p4_ooty_vista.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_p4_ooty_vista.png), [s5a_p4_pykara_lake.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_p4_pykara_lake.png), [s5a_p4_avalanche_hamlet.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_p4_avalanche_hamlet.png), [s5a_p4_coonoor_tea.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_p4_coonoor_tea.png), [s5a_p4_coonoor_waterfall.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_p4_coonoor_waterfall.png)
- **Live PIE Sky, Weather & World Map (Steps 5–6):**
  - [s5a_p5_worldmap.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_p5_worldmap.png)
  - [s5a_pie_01_sunrise_pykara.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_pie_01_sunrise_pykara.png), [s5a_pie_02_morning_ooty.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_pie_02_morning_ooty.png), [s5a_pie_03_noon_coonoor_tea.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_pie_03_noon_coonoor_tea.png), [s5a_pie_04_sunset_avalanche.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_pie_04_sunset_avalanche.png), [s5a_pie_05_night_stars_hamlet.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_pie_05_night_stars_hamlet.png)
  - [s5a_pie_06_heavy_rain_ooty.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_pie_06_heavy_rain_ooty.png), [s5a_pie_07_thunderstorm_waterfall.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_pie_07_thunderstorm_waterfall.png), [s5a_pie_08_mist_doddabetta.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_pie_08_mist_doddabetta.png)
- **Stage 4 & Startup Preservation:**
  - [s5a_preserve_nilgiris.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_preserve_nilgiris.png), [s5a_preserve_startup_win.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5a_preserve_startup_win.png)
