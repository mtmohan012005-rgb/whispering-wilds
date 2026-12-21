# Stage 5F Checkpoint 6 — Javadi Hills World Map Integration Report

**Date:** `2026-12-21`
**Project:** `D:\TheWhisperingWilds` (`Unreal Engine 5.8.4`, `D3D11 SM5`)
**Branch:** `stage5f-javadi-hills` (Parent HEAD: `cead162bf881b9b5c203f04ccb802a50f3c19de2`)
**Live UI Capture:** `Docs/World/Screenshots/s5f_c6_08_world_map_javadi_ui.png` (`576,368` B)

---

## 1. Regional Atlas & Data Registry Integration

- **Atlas Source (`WorldData/Scripts/build_javadi_world_map_atlas.py`):**
  - File: `WorldData/Derived/T_JVD_WorldMap_Atlas.png` (`1,060,993` B)
  - SHA-256: `13225D25159E007257C0ED0B7A57235EC5F51BECB6B5C75EB6D0C86A3107045C`
  - Imported to `/Game/TheWhisperingWilds/UI/T_JVD_WorldMap_Atlas` (`TC_EDITOR_ICON`, `sRGB=True`, `TMGS_NO_MIPMAPS`)
  - Contents: Copernicus GLO-30 hillshade + elevation tint, OSM verified rivers/streams (`Cheyyāru`, `Periya Ār`, etc.), dashed DEM-inferred channels, `4` lakes (`Komutteri Lake`, twin Kavalur lakes, Alangayam lake), `SH215`/`SH122`/`MDR642` roads/trails, bridge ticks, `REAL` dots vs `FICTIONAL` diamonds, and Tamil Nadu state inset highlighting all `6` playable regions.
- **Region DataAsset (`/Game/TheWhisperingWilds/World/Data/DA_Region_JavadiHills`):**
  - `RegionId`: `TN_JAVADI`
  - `DisplayName`: `Javadi Hills` | `DisplayNameTa`: `ஜவ்வாது மலை`
  - `TruthClassification`: `REAL` | `bHasRealCoords`: `True`
  - Reference: `12.550° N, 78.860° E`, extent `28.224 km`, elevation `208.23–1,164.11 m`, source `Copernicus_DSM_COG_10_N12_00_E078_00_DEM`
  - `WorldLevelPath`: `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills`
  - `ConnectedRegionsCsv`: `TN_KALRAYAN,TN_PACHAIMALAI,TN_KOLLI_HILLS`
- **World Region Registry (`/Game/TheWhisperingWilds/World/Data/DA_WorldRegionRegistry`):**
  - Appended `TN_JAVADI` (no duplicate IDs; all `15` prior entries preserved intact):
  - `TN_NILGIRIS,TN_COONOOR_GHAT,TN_WG_AVALANCHE,TN_DENSE_FORESTS,TN_ANAMALAI,TN_AGASTHYAMALAI,TN_KOLLI_HILLS,TN_PACHAIMALAI,TN_DELTA,TN_PICHAVARAM,TN_CHETTINAD,TN_MAMALLAPURAM,TN_CHENNAI,TN_PASUMAI_THADAM,TN_KALRAYAN,TN_JAVADI`

---

## 2. `WBP_WorldMap` Upgrade (6 Playable Regions + Bilingual Labels)

Executed via `WorldData/Scripts/upgrade_stage5f_world_map.py` (UMGToolSet + BlueprintTools + WWRPC):

- **Added Widgets:** `IMG_JavadiAtlas` (`ZOrder=1`), `PIN_InsetJavadi` (`[*] JAVADI 12.6N` at `(0.458, 0.224)–(0.564, 0.248)`), and `8` Javadi map pins (`ZOrder=5`):
  - `PIN_JVD_Alangayam` — `[S] Alangayam Town (REAL)` (`(0.108, 0.308)–(0.268, 0.332)`)
  - `PIN_JVD_Kavalur` — `[O] Kavalur / Kavalanur (REAL)` (`(0.140, 0.432)–(0.313, 0.456)`)
  - `PIN_JVD_BeemaFalls` — `[W] Beema Falls & Ridge [R/FICT]` (`(0.208, 0.334)–(0.395, 0.358)`)
  - `PIN_JVD_KomutteriLake` — `[L] Komutteri Lake (REAL/DEM)` (`(0.284, 0.402)–(0.456, 0.426)`)
  - `PIN_JVD_Jamunamarathur` — `[S] Jamunamarathur HQ (REAL)` (`(0.278, 0.458)–(0.448, 0.482)`)
  - `PIN_JVD_Patrakadu` — `[F] Patrakadu Range (REAL)` (`(0.306, 0.514)–(0.454, 0.538)`)
  - `PIN_JVD_CheyyaruRiver` — `[W] Cheyyaru River (REAL OSM)` (`(0.125, 0.675)–(0.305, 0.699)`)
  - `PIN_JVD_CheyyarFarm` — `[A] Cheyyar Farmstead [FICTIONAL]` (`(0.272, 0.668)–(0.458, 0.692)`)
- **Bilingual Headers & Legend:**
  - English: `TAMIL NADU - WESTERN & EASTERN GHATS ATLAS (STAGE 5F)`
  - Tamil (`Font_Tamil`): `தமிழ்நாடு - மேற்கு & கிழக்குத் தொடர்ச்சி மலை (ஜவ்வாது மலை)`
  - Legend lists all `6` playable regions (`Western Ghats`, `Anamalai`, `Kolli Hills`, `Pachaimalai`, `Kalrayan Hills`, `Javadi Hills`), live player marker, and explicit `[REAL]` / `[FICTIONAL]` keys.
- **Blueprint Logic (`Apply*Pins` + 5-Branch `UpdatePlayerMarker`):**
  - Added `ApplyJavadiPins`; updated all `6` `Apply*Pins` functions (`Javadi`, `Kalrayan`, `Pachaimalai`, `Kolli`, `Anamalai`, `WG`) to toggle visibility cleanly across atlases & pins.
  - Rewired `UpdatePlayerMarker` across `5` `K2Node_IfThenElse` branches (`txt_jvd`, `jvd_then/else`, `kal_then/else`, `pcm_then/else`, `khl_then/else`, `anm_then/else_wg` — all `11/11` exec connections `True`, `_halfExt = 1411200.0` cm for `TN_JAVADI` & `TN_KALRAYAN`).
  - `PIN_PlayerMarker` raised to `ZOrder=6`.
  - **`BTN_FastTravelLocked` strictly remains disabled (`bIsEnabled = False`).**
  - Final compile: **`tot_errs = 0, tot_warns = 0, saved = True`**.

---

## 3. Live PIE Verification & Visual Pin-Margin Polish

Verified inside `L_TN_JavadiHills` PIE (`WorldData/Derived/stage5f_c6_sky_weather_check.json`):

| Check | Observed Value | Result |
| --- | --- | --- |
| Atlas visibility in Javadi | `IMG_JavadiAtlas = VISIBLE`; `Kalrayan`, `Pachaimalai`, `Kolli`, `Anamalai = COLLAPSED` | PASS |
| Javadi pins visible | `PIN_JVD_*` all `VISIBLE` | PASS |
| Player marker at Jamunamarathur (`3154, -5136, 725 m`) | `[0.2924, 0.3781]` | PASS |
| Player marker moved to Kavalur (`-4659, -3485, 705 m`) | `[0.1951, 0.4156]` (dynamic update verified) | PASS |
| Status bar text | `ACTIVE: TN_JAVADI (28.22 km REAL DEM) \| Pos (m): X=3154, Y=-5136, Elev=725m \| Fast Travel Locked` | PASS |
| Fast travel disabled | `ft_enabled = False` | PASS |
| Map open & close | `in_viewport = True`, `closed_cleanly = True` via `WorldMapController.ToggleWorldMap` | PASS |
| Synthetic `M` key note | `opened_by_m = False` via unfocused Win32 `PostMessage`; interactive `ToggleWorldMap` verified (`BP_WorldMapController` unchanged) | NOTE |

After inspecting the first UI capture, `PIN_InsetJavadi`, `PIN_JVD_Alangayam`, `PIN_JVD_Kavalur`, `PIN_JVD_BeemaFalls`, `PIN_JVD_KomutteriLake`, `PIN_JVD_Jamunamarathur`, and `PIN_JVD_Patrakadu` were nudged inside the frame border with cleaner vertical spacing, recompiled, saved (`WBP_WorldMap.uasset`), and re-verified in the final `s5f_c6_08_world_map_javadi_ui.png` screenshot.

---

## 4. Existing UI & Startup Widgets Regression Check

All `5` core UI widgets loaded and checked via `BlueprintGraphEditor` (`verify_javadi_c6_persistence.py`):
- `WBP_WorldMap`: `errs=0, warns=0`
- `WBP_MainMenu`: `errs=0, warns=0`
- `WBP_CharacterGallery`: `errs=0, warns=0`
- `WBP_TitleScreen`: `errs=0, warns=0`
- `WBP_DialogueSubtitle`: `errs=0, warns=0`
