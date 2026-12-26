# The Whispering Wilds — Development Progress

**Project Root:** `D:\TheWhisperingWilds` (`TheWhisperingWilds.uproject`)
**Engine:** Unreal Engine `5.8.4` (Blueprint-first, `D3D11 SM5`, `Nanite=False`)
**GitHub Repository:** `https://github.com/mtmohan012005-rgb/whispering-wilds` (branch: `main`)
**Git LFS:** `3.8.1` (`13,724` tracked LFS files / `13,737` local objects / `1.556 GB`)
**Last Updated:** `2026-12-26`

> **GitHub Sync Status:** `NOT PUSHED YET` — Remote `main` (`f6a94003`) contains an unrelated older **Unity** repository history, and local Unreal Engine Git LFS objects total **`1.556 GB`** (exceeds GitHub Free's `1 GB` default LFS quota). No push or force-push has been performed pending strategy confirmation.

---

## Completed Milestones (Local `main` History)

| Step | Feature Completed | Key Additions / Changes | Tests Performed | Git Commit ID | GitHub Push Status |
| --- | --- | --- | --- | --- | --- |
| Stage 4 | Tamil Nadu world foundation & story/evidence | `L_WhisperingWilds`, `L_TN_TestRegion_Nilgiris`, `BP_DayNightDirector`, `BP_WeatherDirector`, story docs, `s4v2_*.png` | Baseline audit, PIE, verification docs | `a5e82bb2` | NOT PUSHED (unrelated remote) |
| Stage 5A | Western Ghats & Nilgiris open world expansion | `L_TN_WesternGhats` (`20.16 km`), PCG, hydro/roads, settlements, POIs | Asset/dependency audit, verification | `f46404f4` | NOT PUSHED |
| Stage 5B | Anamalai & Valparai open world expansion | `L_TN_Anamalai` (`8.06 km`), forest PCG, waterfalls, settlements | Fresh reload, MapCheck, verification | `5fe0db60` | NOT PUSHED |
| Stage 5C | Kolli Hills & Eastern Ghats expansion | `L_TN_KolliHills` (`8.06 km`), 9 PCG graphs, 15 volumes (`93,408` inst.), atlas | Cold-reload persistence, PIE, MapCheck | `4ec2fc4c` | NOT PUSHED |
| Stage 5D | Pachaimalai Hills open world expansion | `L_TN_Pachaimalai` (`8.06 km`), biomes, hydrology, settlements, atlas | Persistence, PIE, verification | `19623998` | NOT PUSHED |
| Stage 5E | Kalrayan Hills open world expansion | `L_TN_KalrayanHills` (`28.22 km`), 64 proxies, hydro/roads, settlements, atlas | Fresh-reload persistence, MapCheck, LFS fsck | `d52e5286` | NOT PUSHED |
| Stage 5F | Javadi Hills (Jawadhu) complete expansion | `L_TN_JavadiHills` (`28.22 km`), C1–C6 (`225,730` inst., C3B `37.41 FPS`, C4 OSM, C5 villages/POIs, C6 sky/atlas) | Cold reload, perf bench, PIE nav, LFS fsck | `9c5786f4` | NOT PUSHED |
| Stage 5G C1–C2 | Shevaroy Hills / Yercaud terrain foundation | `L_TN_ShevaroyHills` (`20.16 km`, `2017×2017`, `64` proxies, `64` HLODs) | Preflight, elevation & cold-reload verify (`161/161` LFS) | `89c5d7e5` | NOT PUSHED |
| Sync (Dec 24) | Mixed Unity/UE update & intro/menu WIP | Added `BP_TWW_*`, `WBP_Settings`, `WBP_WorldRegionSelect`, Shevaroy C4 OBJs, plus legacy Unity folders (`3,499` files) | Audited Dec 26 (`0/0` compile errors, `0` mojibake) | `8774e148` | NOT PUSHED |
| Intro & Menu | Game introduction, menus, settings & world select | Fixed `is_focusable`, `ReplayFromMenu` re-attach, `ClearCaptionsOnly`, `WBP_SkipPrompt` overlap; 11 `s5g_ui_*.png`; 2 reports | Live E2E PIE Tests A–H, K1 (`L_TN_WesternGhats` + `GVAS` save), K2 (`ReturnToMainMenu`); `0` UI/BP errors | `2baca6cc` | NOT PUSHED |
| **Stage 5G C3–C6** | **Shevaroy Hills (Yercaud) playable expansion** | `8` PCG graphs, `16` volumes (`116,678` inst.), `11` network OBJs, `9` lake OBJs, `6` bridges, Kiliyur Falls ribbon, `14` bilingual POIs, `7` habitats, `7` NavMesh, sky/weather, `T_SHV_WorldMap_Atlas`, live launch enabled (`214` files, `188/188` LFS) | `MAP CHECK: 0/0`, cold reload (`274` actors, `116,678` inst., `0` dirty), live menu launch (`0` UI/BP errors) | `37ee8ac8` | NOT PUSHED |

---

## Remaining Tasks & Known Issues

1. **Resolve GitHub push strategy** (see initial setup report): unrelated Unity history on remote `main` + `1.556 GB` Git LFS storage vs GitHub Free `1 GB` quota.
2. **Next regional checkpoint (`Stage 5H`):** `TN_AGASTHYAMALAI` (Agasthyamalai & Southern Western Ghats, `8.6180° N, 77.2460° E`, DEM already sourced).
3. **Remaining planned regions:** `TN_DELTA`, `TN_PICHAVARAM`, `TN_CHETTINAD`, `TN_MAMALLAPURAM`, `TN_CHENNAI`, `TN_PASUMAI_THADAM`.
4. **Known technical items:**
   - UE 5.8 `LoadGameFromSlot` asserts/crashes on arbitrary non-`GVAS` corrupt save headers (`UnrealNames.cpp:3281`); needs a tiny C++ magic-byte pre-check.
   - Placeholder `TutorialTPP` mannequins and `bAudioPending = true` voice/music entries across `7` `DA_*` character assets; `Amb_MenuIntro_TEMP` loop.
   - `WBP_WorldRegionSelect` atlas thumbnail sizing & `IMG_Thumb_SHV`; `WBP_WorldMap.UpdatePlayerMarker` 7th branch for `L_TN_ShevaroyHills`.
   - `DA_Region_ShevaroyHills` status fields not exposed to Python `set_editor_property`.
   - `F_Tamil` source font path points at missing temp file (embedded face loads cleanly); `LS_OpeningCinematic` white title contrast over white pillars.
   - Standalone clean-RAM `1280×720` FPS benchmark for `L_TN_ShevaroyHills` (warm-editor initial tick was `14.3 FPS`).
   - `4` pre-existing untracked docs under `Docs/Development/Stage3/` preserved untouched.
