# The Whispering Wilds — Introduction, Menus, World Selection & E2E Verification Report

**Date:** `2026-12-26`
**Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, Blueprint-first, `D3D11 SM5`)
**Branch:** `main`
**Baseline Commit:** `8774e14817e6de7d0e9a5d1179b345d372d0dc0f`
**Status:** **PASSED (`0` UI / Blueprint runtime errors across live PIE verification)**
**Preserved Untracked:** `Docs/Development/Stage3/*.md` (untouched, excluded from commit)
**Remotes / Pushes:** Not pushed (`origin` URL contains a pre-existing missing `/` typo — untouched)

---

## 1. Introduction Completion Summary

| Component | Verification & Behavior |
| --- | --- |
| `L_WhisperingWilds` | Preserved as `EditorStartupMap` and `GameDefaultMap`; `Config/DefaultEngine.ini` `GameInstanceClass` restored to `/Game/TheWhisperingWilds/Core/BP_TWW_GameInstance.BP_TWW_GameInstance_C` (verified committed value). |
| `BP_OpeningCinematic` | `11` graphs (`EventGraph`, `StopTimersAndPlayer`, `CleanupIntroWidgets`, `ClearCaptionsOnly` **NEW**, `EnsureIntroAudio`, `SpawnIntroHUD`, `PlayOpeningSeq`, `SpawnEndTitleCard`, `BuildAndShowMainMenu`, `SafeRemoveWidget`, `SetSubtitle`), all **`0` errors / `0` warnings**. |
| Active Sequence Flow | `LS_OpeningCinematic` (~5.1 s) -> `LS_SixCharacterReveal` (8.5 s, `ShowCaption_0..6` at `0.333..5.583 s`) -> `LS_EndTitle` (6.0 s) -> `WBP_TitleScreen` (5.0 s auto-advance or click `BTN_Advance`) -> `WBP_MainMenu`. |
| `WBP_SkipPrompt` | Moved to **top-right corner** (`Anchor (1,0)`, `Offsets (-354, 24, 330, 68)`) — zero overlap with `WBP_DialogueSubtitle`. `is_focusable = True`. |
| `WBP_TitleScreen` | Bilingual title card + click/Enter/Space advance (`BTN_Advance`). `is_focusable = True`. |
| `Amb_MenuIntro_TEMP` | Plays live over `WASAPI` during intro (`audio_playing: true`). Temporary ambience loop; voices/music remain `bAudioPending = true`. |
| Return-to-Menu Fast Path | `ReturnToMainMenu` sets `bSkipIntroOnReturn = True`, reloads `L_WhisperingWilds`, clears the flag, and presents `WBP_MainMenu` directly. |

### Bugs Found & Fixed During Live E2E Verification (`2026-12-26`)
1. **`InputMode:UIOnly - Attempting to focus Non-Focusable widget SObjectWidget`:** Fixed by setting `is_focusable = True` on `WBP_MainMenu`, `WBP_SkipPrompt`, and `WBP_TitleScreen` CDOs (`0` occurrences after fix).
2. **`ReplayFromMenu` blank-screen bug:** `StartIntroSequence` removed `MenuWidget` from viewport without nulling the reference, and `BuildAndShowMainMenu`'s `Is Valid` branch skipped `AddToViewport`. Fixed by splicing `Widget:IsInViewport` -> `Branch (False)` -> `AddToViewport(MenuWidget, 20)` into `BuildAndShowMainMenu` (`7/7` pins linked, `0/0` errors/warnings, saved & verified live).
3. **`ShowCaption_0..6` stacking overflow:** Reveal character cards stacked vertically in the top-left corner (`ARUN` + `MURUGAN`), which would overflow `1280×720` with all 7 characters. Fixed by adding `ClearCaptionsOnly` (using `ForEachLoop` -> `SafeRemoveWidget` -> `Array_Clear`) and splicing it into all 7 `ShowCaption_0..6` branches (`caption_count == 1` verified live).
4. **`WBP_SkipPrompt` overlap:** Repositioned from bottom-right `(1,1)` to top-right `(1,0)`, clearing `WBP_DialogueSubtitle` completely.

---

## 2. Main Menu, Gallery, Settings & Save UI Summary

| Asset | Key Features Verified | Status |
| --- | --- | --- |
| `WBP_MainMenu` | `7` bilingual buttons (`Continue`, `New Journey`, `World / Regions`, `Characters`, `Settings`, `Replay Intro`, `Quit`), `ApplyLanguageVisibility`, `RefreshMenuState`, dynamic save status footer. | **PASS** |
| `WBP_CharacterGallery` | Scrollable cards for all `7` characters (`Arun`..`Kannan`), Tamil UTF-8 `திரும்பு` (`e0aea4e0aebfe0aeb0e0af81e0aeaee0af8de0aeaae0af81`) verified, placeholder disclosure footer (`TutorialTPP` mannequins, voices pending). | **PASS** |
| `WBP_Settings` | `10` bilingual rows (`Resolution`, `Window Mode`, `Graphics Preset`, `View Distance`, `Shadows`, `Effects`, `Master Volume`, `Music/Ambience`, `Language`, `Mouse Sensitivity`), `24` wired `OnClicked` events, `20` `RefreshUI` calls, `TWW_Settings_0.sav` persistence & `Reset Defaults` verified live. | **PASS** |
| `WBP_LoadingScreen` | Verified `SetLoadingState` + `BTN_ErrorBack` graph intact (`0/0` errs/warns). | **PASS (Graph)** |
| `BP_TWW_GameInstance` | `14` graphs (`0/0` errs/warns), `SafeOpenLevel` allowlist (`7` verified maps), `CreateNewJourneySave`, `ReturnToMainMenu`, `LoadAndApplySettings`, `SaveSettings`, `RefreshSaveStatus`. | **PASS** |

---

## 3. World & Map Selection Integration Summary

- **`DA_WorldRegionRegistry`:** `17` region entries (`TN_NILGIRIS`..`TN_JAVADI` + `TN_SHEVAROY`).
- **`WBP_WorldRegionSelect`:** `15` selectable region buttons:
  - `6` **PLAYABLE** (`Western Ghats`, `Anamalai`, `Kolli Hills`, `Pachaimalai`, `Kalrayan Hills`, `Javadi Hills`) — `BTN_Launch` enabled, atlas thumbnail visible.
  - `1` **PROTOTYPE** (`Nilgiris Stage 4 Prototype`) — enabled.
  - `1` **IN DEVELOPMENT** (`Shevaroy Hills / Yercaud`, C1–C2 terrain only) — `BTN_Launch` **DISABLED** (`UNAVAILABLE`).
  - `7` **PLANNED / UNAVAILABLE** (`Agasthyamalai`, `Cauvery Delta`, `Pichavaram`, `Chettinad`, `Mamallapuram`, `Chennai`, `Pasumai Thadam`) — `BTN_Launch` **DISABLED**.
- **`WBP_WorldMap`:** `6` playable atlases wired; `BTN_FastTravelLocked` remains disabled.
- **Mojibake Scan:** `0` mojibake strings across all UI widgets and DataAssets.

---

## 4. End-to-End Live PIE Test Matrix (`2026-12-26`)

| Test | Scenario | Result | Evidence |
| --- | --- | --- | --- |
| **A** | Fresh PIE opening cinematic, `BP_TWW_GameInstance_C`, subtitle, skip prompt, audio | **PASS** (`audio_playing: true`) | `s5g_ui_01_intro_opening.png` |
| **B** | Reveal phase (`ShowCaption_*` single card, no stacking) | **PASS** (`caption_count: 1`, `WBP_Caption_Murugan_C`) | `s5g_ui_02_intro_reveal.png` |
| **C** | Title screen displayed + real `BTN_Advance` click advances to Main Menu | **PASS** (`titleClicked=True`) | `s5g_ui_03_title_screen.png` |
| **D** | Main Menu no-save state (`BTN_Continue` disabled, `BTN_NewGame` enabled, `mm_focusable: true`) | **PASS** | `s5g_ui_04_main_menu_nosave.png` |
| **E** | Real `BTN_ReplayIntro` -> real `BTN_Skip` click clears intro & restores `WBP_MainMenu` | **PASS** | `task-9014` log |
| **F** | Real `BTN_CharacterGallery` click -> bilingual cards + Tamil `திரும்பு` -> `BTN_Back` | **PASS** | `s5g_ui_05_character_gallery.png` |
| **G** | Real `BTN_Settings` clicks (`55%` / `40%` / `English Only` -> `TWW_Settings_0.sav` -> reload -> `English Only` Main Menu -> `Reset`) | **PASS** (`0.85`, `LanguageMode=0` restored) | `s5g_ui_06_settings.png`, `s5g_ui_06b_main_menu_english_only.png` |
| **H** | Real `BTN_WorldSelect` -> `BTN_Reg_JVD` enabled + `BTN_Reg_SHV` & `BTN_Reg_CHN` disabled | **PASS** | `s5g_ui_07_region_select_playable.png`, `s5g_ui_08_region_select_shevaroy_disabled.png` |
| **K1** | Real `BTN_NewGame` -> writes valid `GVAS` `TWW_Journey_0.sav` (`2,780` bytes) -> loads `L_TN_WesternGhats` live (`82` actors loaded) | **PASS** | `s5g_ui_11_westernghats_live.png`, `e2e_test_k_results.json` |
| **K2** | `ReturnToMainMenu` -> skips intro -> `WBP_MainMenu` with `BTN_Continue` **ENABLED** (`Saved: Western Ghats & Nilgiris`), `bSkipIntroOnReturn` cleared | **PASS** (`NEW_UI_OR_BP_ERRORS=0`) | `s5g_ui_10_main_menu_with_save.png` |
| **I1** | Corrupt non-`GVAS` `TWW_Journey_0.sav` (`"CORR..."` bytes) | **ENGINE CAVEAT (Documented)** — see §5 | `TheWhisperingWilds.log` (`UnrealNames.cpp:3281`) |

---

## 5. Known Issues & Honest Disclosures

1. **UE 5.8 `LoadGameFromSlot` corrupt non-`GVAS` crash (Engine Caveat):** Writing arbitrary garbage bytes (`"CORRUPTED_GARBAGE_BYTES"`) to `TWW_Journey_0.sav` triggers `Assertion failed: FName's 1023 max length exceeded. Got 1381125954 characters [UnrealNames.cpp:3281]` (`1381125954 = 0x52524F43 = "CORR"`). UE 5.8 Blueprints have no built-in raw file/magic-byte validator (`file_libs` confirmed only `SaveGame` / `AsyncActionHandleSaveGame` / `LocalPlayerSaveGame`). A small C++ `GVAS` magic-header pre-check helper is recommended in a future C++ hardening pass. Test `.sav` was deleted afterward.
2. **UE 5.8 `PythonScriptPlugin` `call_method` string-arg marshalling:** Calling `BP_TWW_GameInstance` Blueprint functions with Python `tuple` string arguments triggered the same `UnrealNames` assertion during testing; real Blueprint button clicks passed with `0` errors.
3. **`WBP_WorldRegionSelect` atlas thumbnail size:** `IMG_Thumb_JVD` inside `ThumbOverlay` renders very small in the detail card (scheduled to be resized cleanly during Stage 5G C6 alongside the Shevaroy atlas integration).
4. **Placeholder content:** All `7` characters use `TutorialTPP` mannequins; `bAudioPending = true` on all `7` `DA_*` character assets; `Amb_MenuIntro_TEMP` is a temporary forest ambience loop.
5. **`F_Tamil` temp source path:** Embedded font face loads cleanly in PIE, but its original imported source path references `C:/Users/mohan/AppData/Local/Temp/opencode/NirmalaTamil.ttf` (packaging hygiene cleanup note).
6. **`LS_OpeningCinematic` white-on-white title contrast:** White opening 3D text partially overlaps bright white pillars in `s5g_ui_01_intro_opening.png`.
7. **`origin` remote URL typo:** Pre-existing `https://github.commtmohan012005-rgb/whispering-wilds.git` (missing `/` after `.com`) — untouched; no push performed.
8. **`Docs/Development/Stage3/`:** `4` pre-existing untracked files preserved untouched outside commit scope.
