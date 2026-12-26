# The Whispering Wilds — Development Progress

**Project Root:** `D:\TheWhisperingWilds` (`TheWhisperingWilds.uproject`)
**Engine:** Unreal Engine `5.8.4` (Blueprint-first, `D3D11 SM5`, `Nanite=False`)
**GitHub Repository:** `https://github.com/mtmohan012005-rgb/whispering-wilds` (Unreal branch: `unreal-main`; archived Unity branch: `unity-legacy-archive`; untouched remote `main`: `f6a94003`)
**Git LFS:** `3.8.1` (`13,724` tracked LFS files / `13,737` local objects / `1.556 GB` — **kept local** via `GIT_LFS_SKIP_PUSH=1` to stay within GitHub Free's `1 GB` LFS quota)
**Last Updated:** `2026-12-26`

> **GitHub Sync Status:** `PUSHED TO GITHUB (unreal-main, LFS kept local)` — Unity `main` (`f6a94003`) was archived non-destructively to `unity-legacy-archive`. All Unreal Engine commits (`Stage 4` through `Step 00` `6341b801`+) are pushed to `unreal-main` with zero force-push and zero history rewrite. All `13,737` LFS binary objects remain safely stored locally on `D:\TheWhisperingWilds\.git\lfs\objects` (`1.556 GB`).

---

## Completed Milestones (Local `main` → GitHub `unreal-main`)

| Step | Feature Completed | Key Additions / Changes | Tests Performed | Git Commit ID | GitHub Push Status |
| --- | --- | --- | --- | --- | --- |
| Stage 4 | Tamil Nadu world foundation & story/evidence | `L_WhisperingWilds`, `L_TN_TestRegion_Nilgiris`, `BP_DayNightDirector`, `BP_WeatherDirector`, story docs, `s4v2_*.png` | Baseline audit, PIE, verification docs | `a5e82bb2` | PUSHED TO GITHUB (`unreal-main`, LFS local) |
| Stage 5A | Western Ghats & Nilgiris open world expansion | `L_TN_WesternGhats` (`20.16 km`), PCG, hydro/roads, settlements, POIs | Asset/dependency audit, verification | `f46404f4` | PUSHED TO GITHUB (`unreal-main`, LFS local) |
| Stage 5B | Anamalai & Valparai open world expansion | `L_TN_Anamalai` (`8.06 km`), forest PCG, waterfalls, settlements | Fresh reload, MapCheck, verification | `5fe0db60` | PUSHED TO GITHUB (`unreal-main`, LFS local) |
| Stage 5C | Kolli Hills & Eastern Ghats expansion | `L_TN_KolliHills` (`8.06 km`), 9 PCG graphs, 15 volumes (`93,408` inst.), atlas | Cold-reload persistence, PIE, MapCheck | `4ec2fc4c` | PUSHED TO GITHUB (`unreal-main`, LFS local) |
| Stage 5D | Pachaimalai Hills open world expansion | `L_TN_Pachaimalai` (`8.06 km`), biomes, hydrology, settlements, atlas | Persistence, PIE, verification | `19623998` | PUSHED TO GITHUB (`unreal-main`, LFS local) |
| Stage 5E | Kalrayan Hills open world expansion | `L_TN_KalrayanHills` (`28.22 km`), 64 proxies, hydro/roads, settlements, atlas | Fresh-reload persistence, MapCheck, LFS fsck | `d52e5286` | PUSHED TO GITHUB (`unreal-main`, LFS local) |
| Stage 5F | Javadi Hills (Jawadhu) complete expansion | `L_TN_JavadiHills` (`28.22 km`), C1–C6 (`225,730` inst., C3B `37.41 FPS`, C4 OSM, C5 villages/POIs, C6 sky/atlas) | Cold reload, perf bench, PIE nav, LFS fsck | `9c5786f4` | PUSHED TO GITHUB (`unreal-main`, LFS local) |
| Stage 5G C1–C2 | Shevaroy Hills / Yercaud terrain foundation | `L_TN_ShevaroyHills` (`20.16 km`, `2017×2017`, `64` proxies, `64` HLODs) | Preflight, elevation & cold-reload verify (`161/161` LFS) | `89c5d7e5` | PUSHED TO GITHUB (`unreal-main`, LFS local) |
| Sync (Dec 24) | Mixed Unity/UE update & intro/menu WIP | Added `BP_TWW_*`, `WBP_Settings`, `WBP_WorldRegionSelect`, Shevaroy C4 OBJs, plus legacy Unity folders (`3,499` files) | Audited Dec 26 (`0/0` compile errors, `0` mojibake) | `8774e148` | PUSHED TO GITHUB (`unreal-main`, LFS local) |
| Intro & Menu | Game introduction, menus, settings & world select | Fixed `is_focusable`, `ReplayFromMenu` re-attach, `ClearCaptionsOnly`, `WBP_SkipPrompt` overlap; 11 `s5g_ui_*.png`; 2 reports | Live E2E PIE Tests A–H, K1 (`L_TN_WesternGhats` + `GVAS` save), K2 (`ReturnToMainMenu`); `0` UI/BP errors | `2baca6cc` | PUSHED TO GITHUB (`unreal-main`, LFS local) |
| Stage 5G C3–C6 | Shevaroy Hills (Yercaud) playable expansion | `8` PCG graphs, `16` volumes (`116,678` inst.), `11` network OBJs, `9` lake OBJs, `6` bridges, Kiliyur Falls ribbon, `14` bilingual POIs, `7` habitats, `7` NavMesh, sky/weather, `T_SHV_WorldMap_Atlas`, live launch enabled (`214` files, `188/188` LFS) | `MAP CHECK: 0/0`, cold reload (`274` actors, `116,678` inst., `0` dirty), live menu launch (`0` UI/BP errors) | `37ee8ac8` | PUSHED TO GITHUB (`unreal-main`, LFS local) |
| Step 00 | Git workflow, `.gitignore`, progress log & changelog | `.gitignore`, `DEVELOPMENT_PROGRESS.md`, `CHANGELOG.md`, `tww_git_milestone.ps1`, fixed `origin` typo | `git ls-remote`, secret scan, whitespace check | `6341b801` | PUSHED TO GITHUB (`unreal-main`, LFS local) |

### LFS Breakdown Measured (`2026-12-26`, `HEAD` = `13,724` files / `1,592.2 MB`)
- `Content/__ExternalActors__`: `730.0 MB` (`12,047` files)
- `Docs/World`: `211.1 MB` (`289` files)
- `WorldData/DEM` (raw Copernicus `.tif`): `205.2 MB` (`5` files)
- `Content/TheWhisperingWilds`: `159.6 MB` (`651` files)
- `WorldData/Derived` (intermediate PNGs): `114.7 MB` (`40` files)
- `WorldData/Generated`: `81.2 MB` (`434` files)
- `unity` + `assets` + `artifacts` + `reports`: `90.3 MB` (`218` files)
- Because `Content/` `.uasset`/`.umap` alone total `889.7 MB` (89% of GitHub Free's `1 GB` allowance), all LFS objects are kept local until a larger LFS storage tier or separate binary backup target is configured.

---

## Remaining Tasks & Known Issues

1. **Optional external binary backup:** Back up `D:\TheWhisperingWilds\.git\lfs\objects` (`1.556 GB`) separately (e.g., second drive or cloud object storage) since GitHub Free LFS cannot hold it safely.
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
