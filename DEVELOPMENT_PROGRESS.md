# The Whispering Wilds — Development Progress

**Project Root:** `D:\TheWhisperingWilds` (`TheWhisperingWilds.uproject`)
**Engine:** Unreal Engine `5.8.4` (Blueprint-first, `D3D11 SM5`, `Nanite=False`)
**GitHub Repository:** `https://github.com/mtmohan012005-rgb/whispering-wilds` (Unreal branch: `unreal-main`; review branch: `stage5h-agasthyamalai`; archived Unity branch: `unity-legacy-archive`; untouched remote `main`: `f6a94003`)
**Git LFS:** `3.8.1` (`~1.77 GB` total after Stage 5H — `13,745` prior local objects = `1.565 GB` + `~211 MB` Stage 5H binaries; GitHub Free currently provides `10 GiB` storage / `10 GiB` monthly bandwidth)
**Last Updated:** `2026-12-29`

> **GitHub Sync Status:** Stages 4–5G (`a5e82bb2` → `6b6cbd25`) already reside on `origin/unreal-main` (prior pushes used `GIT_LFS_SKIP_PUSH=1`). **Stage 5H (`C0`–`C6.1`)** is complete, verified locally across `6` logical commits on `stage5h-agasthyamalai`, and awaits LFS billing/budget confirmation and explicit push approval before uploading to `refs/heads/stage5h-agasthyamalai`.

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
| Step 01 | Archive Unity `main` & sync Unreal history | Archived `f6a94003` to `unity-legacy-archive`; pushed Unreal history to `unreal-main` | `git ls-remote`, non-destructive verification | `6b6cbd25` | PUSHED TO GITHUB (`unreal-main`, LFS local) |
| Stage 5H C0–C5 | Agasthyamalai & KMTR open world build | `L_TN_Agasthyamalai` (`32.256 km`, `2017×2017`, `64` proxies, `64` HLODs, `20` DLs, `16` PCG vols / `109,574` inst.), `39` lakes, `18` nets, `6` dams, `43` bridges, `5` waterfalls, `14` bilingual POIs, `10` habitats, `6` restricted blocks, sky/weather, `T_AGY_WorldMap_Atlas` | Cold reload (`365` descs), `MAP CHECK: 0/0`, `6/6` nav, `dirty=[]` | *Local C2–C5* | READY (pending LFS billing & push approval) |
| Stage 5H C5.1 | Weather perf, Slate `M`-key & live WASAPI audio | Regional cloud/shadow/lightning optimizations (`3` ExternalActors; `0` shared edits); `3×` bench `37.10 FPS` (`8/8 PASS`); live WASAPI wind/forest/village/waterfall | A/B profiling, `24/24` runs `>= 32.71 FPS`, `MAP CHECK: 0/0`, `L_TN_ShevaroyHills` regression | *Local C5* | READY (pending LFS billing & push approval) |
| Stage 5H C6 | Playable registration, E2E & final benchmarks | `DA_Region_Agasthyamalai_KMTR`, `DA_WorldRegionRegistry` (`18` IDs), `BP_TWW_GameInstance` (`9/9` playable), `WBP_WorldRegionSelect` green `BTN_Reg_AGS`, GVAS save/continue, `3×` final bench **`48.27 FPS` (`8/8 PASS`)**, `14` shots, `3` final reports | Full E2E PIE, `6/6` nav, `M`-key map, cold reload, `MAP CHECK: 0/0`, Stage 5G regression | *Local C6* | READY (pending LFS billing & push approval) |
| Stage 5H C6.1 | Intro singleton fix & UI/atlas polish | `BP_OpeningCinematic:SpawnIntroHUD` singleton reuse (`12→22` nodes), `WBP_MainMenu` `Stage 5H` footer, `WBP_WorldMap` `STAGE 5H` header/Tamil/legend, `T_AGY_WorldMap_Atlas` playable footer | Intro/Skip/Replay ×3 (`sub=1/1, skp=1/1` on `C_0`), `9/9` regions, `L_TN_Agasthyamalai` + `L_TN_ShevaroyHills` `MAP CHECK: 0/0`, `553/553` + `63` `.obj` LFS OK | *Local C6* | READY (pending LFS billing & push approval) |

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

1. **GitHub LFS billing & upload confirmation:** Local LFS store (`1.565 GB`) + Stage 5H (`~211 MB`) totals **`~1.77 GB`**, well within GitHub Free's current **`10 GiB` storage / `10 GiB` monthly bandwidth**. Account billing/usage cannot be queried without the `user` OAuth scope — confirm headroom and budget settings before pushing without `GIT_LFS_SKIP_PUSH=1`.
2. **Remaining planned regions:** `TN_DELTA`, `TN_PICHAVARAM`, `TN_CHETTINAD`, `TN_MAMALLAPURAM`, `TN_CHENNAI`, `TN_PASUMAI_THADAM`.
3. **Known technical items:**
   - **Missing storm audio assets:** Dedicated `Rain`, `HeavyRain`, and `Thunder` SoundWaves do not yet exist under `Content/TheWhisperingWilds/` (`NOT TESTED`; wind/forest/village/waterfall verified live).
   - UE `5.8` `LoadGameFromSlot` can crash on arbitrary non-`GVAS` corrupt save bytes (`NOT TESTED`; valid GVAS save/continue works end-to-end).
   - `WBP_WorldMap` runtime `TXT_RegionStatus` still outputs `(32.26 km DEM - C5 DEV)` for Agasthyamalai.
   - Placeholder `TutorialTPP` mannequins and `bAudioPending = true` voice/music entries remain across `7` `DA_*` character assets; `Amb_MenuIntro_TEMP` loop.
   - `Docs/World/TAMILINADU_WORLD_DESIGN.md` (duplicate spelling) and root `stage4c_lod_pipeline.py` kept untouched pending review.
   - `4` pre-existing untracked docs under `Docs/Development/Stage3/` preserved untouched and excluded.
