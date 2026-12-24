# The Whispering Wilds — Progress Report (Intro, Menus, World Selection & Stage 5G)

**Date:** `2026-12-22`
**Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, Blueprint-only, `D3D11 SM5`)
**Branch:** `stage5g-shevaroy-hills`
**Committed Baseline HEAD:** `89c5d7e566a72a864bcf15667003bb174d1ee494` (`Complete Stage 5G Shevaroy Hills terrain foundation`)
**Excluded Untracked Preserved:** `104` (`8` `WorldData/Scripts/__pycache__/*.pyc` + `96` legacy untracked files)
**Remotes / Pushes:** `0` (local Git only; no remote configured, nothing pushed)

---

## 1. Completed & Saved Assets on Disk (Before Server Restart)

| Category | Asset | Status |
| --- | --- | --- |
| **Mojibake Fix (`UTF-8` via `\uXXXX`)** | `Content/TheWhisperingWilds/UI/WBP_CharacterGallery.uasset` (`BTN_Back_TextTA` -> `திரும்பு`) | Modified & Saved |
| **Mojibake Fix (`UTF-8` via `\uXXXX`)** | `Content/TheWhisperingWilds/World/Data/DA_Region_Anamalai.uasset` | Modified & Saved |
| **Mojibake Fix (`UTF-8` via `\uXXXX`)** | `Content/TheWhisperingWilds/World/Data/DA_Region_CoonoorGhat.uasset` | Modified & Saved |
| **Mojibake Fix (`UTF-8` via `\uXXXX`)** | `Content/TheWhisperingWilds/World/Data/DA_Region_WesternGhatsEscarpment.uasset` | Modified & Saved |
| **Region Registry** | `Content/TheWhisperingWilds/World/Data/DA_Region_ShevaroyHills.uasset` (`TN_SHEVAROY`, `In Development (Terrain Foundation C1-C2)`) | Created & Saved |
| **Region Registry** | `Content/TheWhisperingWilds/World/Data/DA_WorldRegionRegistry.uasset` (`TN_SHEVAROY` appended) | Modified & Saved |
| **Audio Mix** | `SC_TWW_Master`, `SC_TWW_Music`, `SC_TWW_SFX`, `SM_TWW_Mix`, `Amb_MenuIntro_TEMP` (loops `Amb_ForestLoop_TEMP` copy on `SC_TWW_Music`; original untouched) | Created & Saved |
| **Core Save / Settings** | `BP_TWW_SaveGame`, `BP_TWW_SettingsSave` (`SaveVersion=1`, `SettingsVersion=1`) | Created & Saved |
| **Core GameInstance** | `BP_TWW_GameInstance` (settings persist/apply, `GameUserSettings`, `SoundMix` overrides, save validation, `SafeOpenLevel` allowlist, `ContinueJourney`, `ReturnToMainMenu`, `ReceiveInit`, `HandleTravelError`) | Compiled (`errs: {}`) & Saved |
| **Intro UI** | `WBP_SkipPrompt` (styled, compiled, saved; click wire pending `batch4b`) | Created & Saved |
| **Loading / Error UI** | `WBP_LoadingScreen` (`SetLoadingState`, styled, compiled, saved) | Created & Saved |
| **Settings UI** | `WBP_Settings` (widget tree, helper funcs, bindings saved on disk; `errs: {}`; re-verify EventGraph + styling after UE relaunch) | On Disk (Verify Style) |

---

## 2. Key Technical Findings & Root Causes

1. **Root cause of legacy Tamil mojibake (`à®...`):** `WorldData/Scripts/wrpc_atomic.ps1` reads `-CodeFile` via PowerShell 5.1 `Get-Content -Raw` without `-Encoding UTF8`, decoding UTF-8 scripts as Windows-1252. All new Tamil updates use pure-ASCII Python `\uXXXX` escapes (100% immune to codepage issues).
2. **`F_Tamil` font portability:** Logs confirm `F_Tamil` successfully adds its font face even though `C:/Users/mohan/AppData/Local/Temp/opencode/NirmalaTamil.ttf` no longer exists on disk (asset data embedded; source path remains a pre-existing packaging cleanup note).
3. **`LS_MainCharacterIntroduction`:** Legacy unused `20 fps` sequence; preserved untouched. Active intro runs `LS_OpeningCinematic` -> `LS_SixCharacterReveal` -> `LS_EndTitle` (all `24 fps`).
4. **Placeholder disclosure:** No voice recordings or bespoke music exist (`bAudioPending = true` on all `7` `DA_*` character assets). Characters use `TutorialTPP` mannequins (`Tutorial_Idle` / `Tutorial_Walk_Fwd`). `Amb_MenuIntro_TEMP` is a temporary forest ambience loop.
5. **Fast travel & progression:** `BTN_FastTravelLocked` remains disabled. Save slots record region checkpoint metadata only (quests/inventory not yet implemented).

---

## 3. Queued Immediately Behind Strict `2,048 MB` RAM Preflight Gate

After the server restart, host RAM stands at **`1,177.6–1,555.1 MB` free** (`7,931.4 MB` total; Chrome ~`802.6 MB`, Antigravity IDE ~`1,458 MB`, `MsMpEng` `318.1 MB`). Per mandatory safety rules, **Unreal Editor was NOT launched below `2,048 MB`**.

Drive health after restart:
- `D:` (`exFAT`): **Healthy**, **`64.87 GB` free**
- `C:` (`NTFS`): **Healthy**, **`57.88 GB` free**
- `UE_PROCS`: **`0`**

All five batch scripts passed `py_compile` (`exit 0`) and are ready to run the instant free RAM clears `2,048 MB`:
1. Relaunch UE `5.8.4` (`IsDaemon`) into `L_WhisperingWilds`.
2. Re-verify `WBP_Settings` EventGraph & styling (`batch3_build_settings_ui.py` style pass).
3. Complete `WBP_RegionSelect` (`batch3b_build_region_select.py`: 15 regions, 6-atlas `Overlay` thumbnail switcher, `BTN_Launch` disabled for `Shevaroy` & `7` planned regions).
4. Upgrade `WBP_MainMenu`, `WBP_TitleScreen`, `WBP_CharacterGallery` (`batch4a_upgrade_mainmenu_gallery_title.py`).
5. Upgrade `BP_OpeningCinematic` + wire `WBP_SkipPrompt`, `WBP_TitleScreen`, `WBP_MainMenu.BTN_ReplayIntro` (`batch4b_upgrade_opening_cinematic.py`).
6. Point `Config/DefaultEngine.ini` `GameInstanceClass` to `/Game/TheWhisperingWilds/Core/BP_TWW_GameInstance.BP_TWW_GameInstance_C` (keeping `L_WhisperingWilds` as startup/default map and `D3D11 SM5` unchanged).
7. Execute Phase 4 end-to-end PIE verification (full intro, skip, replay, return-to-menu, settings persistence, save/continue/corrupt save, missing map, Tamil + English screenshots).
8. Validate & locally commit Phase 5 (`Complete game introduction, menus and world selection integration`).
9. Resume Phase 6 Stage 5G Shevaroy Hills Checkpoints 3–6 (OSM data fetch underway in parallel now without UE!).
