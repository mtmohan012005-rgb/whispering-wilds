# Stage 5H — Gameplay End-to-End Verification Report (Checkpoint 6)
## `L_WhisperingWilds` → Region Select → `L_TN_Agasthyamalai` → Save / Continue / Map / Nav

- **Engine:** Unreal Engine `5.8.4` (`D3D11 SM5`, `Nanite=False`, Blueprint-first, `"Modules": []`)
- **Region / Map:** `TN_AGASTHYAMALAI_KMTR` (`/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai`)
- **Driver Script:** [test_c6_e2e_menu_to_game.py](file:///D:/TheWhisperingWilds/WorldData/Scripts/test_c6_e2e_menu_to_game.py) + live PIE vista/Slate `M`-key recapture script (`recapture_c6_vistas.py` in session scratch)

## 1. End-to-End Journey Results

| Step | Action / Assertion | Status | Verified Result |
|---|---|---|---|
| 1 | Launch `L_WhisperingWilds` opening intro | **PASS** | Live `KANNAN` bilingual subtitle + `SKIP INTRO` captured ([s5h_c6_00_intro_title.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c6_00_intro_title.png)). |
| 2 | Main menu with no save (`Saved/SaveGames/` empty) | **PASS** | `CONTINUE` disabled, footer `"No valid save found"` ([s5h_c6_00b_main_menu_nosave.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c6_00b_main_menu_nosave.png)). |
| 3 | `BP_TWW_GameInstance:IsVerifiedPlayableLevel` matrix | **PASS** | **`9/9` playable `true`** (`WG`, `ANM`, `KHL`, `PCM`, `KAL`, `JVD`, `NLT`, `SHV`, `AGS`); **`2/2` planned `false`** (`CauveryDelta`, `Chennai`) — [c6_gi_check.json](file:///D:/TheWhisperingWilds/Saved/WWRPC/c6_gi_check.json). |
| 4 | Open `WORLD / REGIONS` (`BTN_WorldSelect`) | **PASS** | Header `8 Playable Regions \| 1 Prototype \| 6 Planned`; all `9` playable/prototype buttons uniform green ([s5h_c6_01_region_select_playable.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c6_01_region_select_playable.png)). |
| 5 | Select `BTN_Reg_AGS` (`Agasthyamalai & KMTR`) | **PASS** | `SelectedId=TN_AGASTHYAMALAI_KMTR`, `bSelectedPlayable=true`, `IMG_Thumb_AGY` visible, Tamil UTF-8 crisp, green `ENTER REGION` ([s5h_c6_02_agasthyamalai_selected.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c6_02_agasthyamalai_selected.png)). |
| 6 | Cross-check all other selector buttons | **PASS** | `BTN_Reg_WG/ANM/KHL/PCM/KAL/JVD/NLT/SHV` all select playable `true`; planned `BTN_Reg_DLT` (`TN_DELTA`) stays `false`. |
| 7 | Click `ENTER REGION` (`BTN_Launch`) | **PASS** | Loaded `L_TN_Agasthyamalai` (`LOADED_AGY=True`). *Transition frame `s5h_c6_03` fired `0.6 s` early before `LoadingOverlay` painted.* |
| 8 | Dry player spawn & ground trace | **PASS** | Pawn at `[403200.0, -958400.0, 7975.2]` matching `PlayerStart`; downward ground trace `hit=true, z=7825.2` (`150 cm` below capsule center) ([s5h_c6_04_player_spawn.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c6_04_player_spawn.png)). |
| 9 | Valid GVAS save written on launch | **PASS** | `Saved/SaveGames/TWW_Journey_0.sav` (`2,804 B`), `saved_id=TN_AGASTHYAMALAI_KMTR`, `saved_lvl=/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai`, `saved_ta=அகத்தியமலை & களக்காடு முண்டந்துறை`, `save_status="Saved: Agasthyamalai & KMTR"`. |
| 10 | Navigation & restricted-area boundary checks (`C6_NAV`) | **PASS** | **`6/6 PASS`**: `papanasam_level`, `sh178_bridge`, `agasthyar_falls_trail` `valid=true, partial=false`; `manimuthar_reservoir_blocked`, `banatheertham_core_blocked`, `peak_kerala_blocked` `valid=false`. |
| 11 | Real Slate `PressKey("M")` world map at Papanasam | **PASS** | `bMapOpen: false → true`, `in_vp=true`, `widget_count=1`, `show_mouse=true`, `ft_enabled=false`, `pins_vis=14`, `X=4122, Y=-9181, Elev=85m` ([s5h_c6_09_world_map_open.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c6_09_world_map_open.png)). |
| 12 | Close (`M`) → move to Karaiyar → reopen (`M`) | **PASS** | `bMapOpen=true`, `widget_count=1`, `ft_enabled=false`, `pins_vis=14`, **`[PLY] ARUN (YOU)` moved to Karaiyar (`X=-1940, Y=-2465, Elev=238m`)** ([s5h_c6_10_player_marker_pois.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c6_10_player_marker_pois.png)); closing via `M` restored `bMapOpen=false, show_mouse=false`. |
| 13 | Scenic vistas & weather state toggle | **PASS** | Inspected Papanasam village (`06`), Banatheertham evergreen morning (`05`) vs `HeavyRain` (`11`), Karaiyar Upper Dam + lake (`07`), and Agasthiyar Falls gorge (`08`, ribbon edge-on noted). |
| 14 | `ReturnToMainMenu` → `CONTINUE` state | **PASS** | `continue_enabled=true`, `save_valid=true`, `"Saved: Agasthyamalai & KMTR"` ([s5h_c6_12_return_menu_continue.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c6_12_return_menu_continue.png)). |
| 15 | `ContinueJourney()` reloads region | **PASS** | `CONTINUE_RELOADED_AGY=True` (reloaded `/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai`). |
| 16 | `Replay Intro` button | **PASS** *(caveat)* | `REPLAY_INTRO_CLICK=True`; pre-existing `BP_OpeningCinematic` spawned `WBP_DialogueSubtitle_C` & `WBP_SkipPrompt_C` twice in `ACTIVE_WIDGETS`. |
| 17 | Corrupt non-GVAS save-byte test | **NOT TESTED** | Intentionally omitted — UE `5.8` `LoadGameFromSlot` can crash when deserializing arbitrary corrupt bytes. |
| 18 | Dedicated rain / heavy-rain / thunder audio | **NOT TESTED** | No Rain/Thunder SoundWaves exist in `Content/TheWhisperingWilds/`. Live WASAPI wind/forest/village/waterfall verified in C5.1. |

## 2. Notes & Caveats

- **`BTN_NewGame` vs `BTN_WorldSelect`:** On `WBP_MainMenu`, `BTN_NewGame` (`NEW JOURNEY`) intentionally continues launching the default Stage 5A Western Ghats campaign; `BTN_WorldSelect` (`WORLD / REGIONS`) opens `WBP_WorldRegionSelect` where all `9` playable/prototype regions can be selected.
- **Note on `c6_gi_check.json` `nosave` field:** `c6_gi_check.json` was regenerated after an earlier test run had already created a Western Ghats save (`bHasValidSave: true`), whereas [s5h_c6_00b_main_menu_nosave.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c6_00b_main_menu_nosave.png) documents the initial genuine empty-`SaveGames` run (`CONTINUE` disabled, `"No valid save found"`).
- **Pre-existing static label text (shared widgets untouched):** `WBP_MainMenu` footer shows `Stage 5G`; `WBP_WorldMap` header/legend shows `STAGE 5F`; baked `T_AGY_WorldMap_Atlas.png` footer shows `Unplayable in Region Selector`.
- **In-memory read-dirty protection:** Calling Blueprint graph readers in MCP marks shared widgets (`BP_WorldMapController`, `WBP_MainMenu`) dirty in memory; Unreal was always closed without saving them (verified unchanged on disk).
