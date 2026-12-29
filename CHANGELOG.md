# Changelog — The Whispering Wilds (Unreal Engine 5.8.4)

All notable completed milestones on branch `unreal-main` / `stage5h-agasthyamalai` in `D:\TheWhisperingWilds`.

## [Stage 5H — Agasthyamalai & KMTR Open World Expansion (C0–C6.1)] - 2026-12-29
### Added
- **Geographic & Landscape Foundation (C0–C1):** `TN_AGASTHYAMALAI_KMTR` preset (`32.256 × 32.256 km`, `2017×2017`, `16 m/quad`, `50.46–1,818.68 m`, Copernicus DEM GLO-30 DSM `N08_E077`) in `build_region_heightmap.py` (preserving `8 km` `TN_AGASTHYAMALAI`); `L_TN_Agasthyamalai.umap`, `64` `LandscapeStreamingProxy` actors, `64` HLODs, `365` ExternalActors, `5` ExternalObjects.
- **Biomes & Vegetation (C2):** `8` regional PCG biome graphs and `16` focused volumes (`109,574` persisted instances, `0` empty volumes).
- **Hydrology & Transportation (C3):** `39` OSM waterbody `.obj` meshes, `18` network ribbons, `6` dams, `43` OSM bridges, and `5` waterfalls (with Niagara mist on Agasthyar Falls).
- **Settlements, POIs, Habitats & Sky/Weather (C4–C5):** `33` settlement props, `14` bilingual `BP_WorldPOIMarker` POIs (zero Kani ancestral dwellings exposed), `10` wildlife habitat zones, `5` `NavMeshBoundsVolume`s, `6` restricted-area nav blocks, shared `BP_DayNightDirector` / `BP_WeatherDirector` / `BP_WG_WeatherFX` / `BP_WorldMapController`, and `T_AGY_WorldMap_Atlas` (`1400×920`).
- **Playable Integration & Final E2E (C6):** Enabled `TN_AGASTHYAMALAI_KMTR` in `DA_Region_Agasthyamalai_KMTR`, `DA_WorldRegionRegistry` (`18` unique IDs), `BP_TWW_GameInstance:IsVerifiedPlayableLevel` (`9/9` playable, `2/2` planned locked), and `WBP_WorldRegionSelect` (`8 Playable Regions | 1 Prototype | 6 Planned`, green `BTN_Reg_AGS`). Full E2E GVAS save/continue, `6/6` nav checks, real Slate `M`-key world map tracking, `14` screenshots, and `3` final verification reports.
### Improved
- **Weather Performance (C5.1):** Regional-only `VolumetricCloud` / `DirectionalLight` cloud-shadow / `LightningFlashLight` optimizations (`3` ExternalActors; zero shared blueprint edits) raised `3×` `1280×720` `D3D11 SM5` benchmarks from `36.00` (`6/8 PASS`) to `37.10 FPS` (`8/8 PASS`) in C5.1, and **`48.27 FPS` (`8/8 PASS`, `24/24` runs `>= 42.84 FPS`, worst hitch `45.60 ms`)** in the final C6 run.
- **Live WASAPI Audio (C5.1):** Verified wind (`0.286→1.0` storm), forest (`1.0→0.35` ducked), village (`0.34`), and waterfall (`0.55`) audio live (`dups=0`). *Dedicated `Rain`, `HeavyRain`, and `Thunder` SoundWaves are NOT yet authored and remain pending.*
### Fixed
- **UI Branding & `Replay Intro` Singleton Fix (C6.1):** Updated `T_AGY_WorldMap_Atlas` footer from `Unplayable in Region Selector` to green `STATUS: Stage 5H — Playable in Region Selector`; updated `WBP_WorldMap` header/Tamil subtitle/legend to `STAGE 5H` (`8` playable regions); updated `WBP_MainMenu` footer from `Stage 5G` to `Stage 5H — Tamil Nadu Open World`; patched `BP_OpeningCinematic:SpawnIntroHUD` (`12→22` nodes) to reuse singleton `WBP_DialogueSubtitle_C_0` and `WBP_SkipPrompt_C_0` across repeated replays (`sub=1/1, skp=1/1`).
### Verified
- `L_TN_Agasthyamalai` cold reload (`MAP CHECK: 0/0`, `dirty=[]`) and Stage 5G `L_TN_ShevaroyHills` regression (`274/64/16/116,678`, `IMG_AgasthyamalaiAtlas=COLLAPSED`, `MAP CHECK: 0/0`, `dirty=[]`).
- Note: UE `5.8` `LoadGameFromSlot` corrupt non-GVAS byte test remains `NOT TESTED` (deserialization crash risk).

## [Step 01 — GitHub Archive & `unreal-main` Sync] - 2026-12-26
### Added
- Archived GitHub Unity `main` (`f6a94003`) non-destructively to `unity-legacy-archive`.
- Pushed Unreal Engine 5.8.4 history (`Stage 4` → `Step 00` `6341b801`) to `unreal-main` (`21.33 MB` Git pack, no force-push, no history rewrite).
### Changed
- Updated `WorldData/Scripts/tww_git_milestone.ps1` to target `unreal-main` and keep Git LFS objects local (`GIT_LFS_SKIP_PUSH=1`) by default to stay within GitHub Free's `1 GB` LFS quota.
- Updated `DEVELOPMENT_PROGRESS.md` with exact LFS breakdown and verified push status.

## [Step 00 — Local Git Milestone Setup] - 2026-12-26 (`6341b801`)
### Added
- `DEVELOPMENT_PROGRESS.md`, `CHANGELOG.md`, and `WorldData/Scripts/tww_git_milestone.ps1` for safe, milestone-based Git & GitHub backup workflow.
### Changed
- Hardened `.gitignore` with full Unreal Engine 5 generated/cache, IDE, crash, log, backup, and secret-file exclusions while preserving `.uproject`, `Config/`, `Content/`, `Source/`, `Plugins/`, `WorldData/`, and `Docs/`.
- Fixed `origin` remote URL typo (`https://github.commtmohan012005-rgb/whispering-wilds.git` → `https://github.com/mtmohan012005-rgb/whispering-wilds.git`). No push executed pending history/LFS strategy approval.

## [Stage 5G C3–C6 — Shevaroy Hills Playable] - 2026-12-26 (`37ee8ac8`)
### Added
- `8` Shevaroy PCG biome graphs (`12/12` connected nodes/edges) and `16` focused non-overlapping volumes (`116,678` persisted instances after Yercaud town and Yercaud Lake clear zones).
- `8` new Runtime Data Layers (`19` total in `L_TN_ShevaroyHills`), `11` terrain-conforming OSM network OBJs (`225,624` tris), `9` OSM lake OBJs (incl. Yercaud Lake `rel/3458277`), `6` verified OSM bridges, and Kiliyur Falls ribbon + cascade material + spatial audio.
- Yercaud, Servarayan Temple/Cave approach, Salem View / Lady's Seat, Manjakuttai, Karadiyur, Kuppanur, Danishpet, plus `[FICTIONAL]` coffee estate & lookout tower; `7` `NavMeshBoundsVolume`s, `14` bilingual POIs, `7` `NoCollision` wildlife habitats, `5` spatial `AmbientSound`s.
- Shared sky/weather directors, `T_SHV_WorldMap_Atlas` (`1400×920`), `STAGE5G_FINAL_VERIFICATION.md`, and `7` `s5g_shv_*.png` screenshots.
### Changed
- Moved `PlayerStart` out of Yercaud Lake's AABB onto dry Yercaud plaza (fixed dark horizon band in PIE).
- Relocated `PCG_SHV_Grass_NEPlateau` from `816.7 m` to a `1,496.6 m` crest (`9,193` instances).
- Enabled `L_TN_ShevaroyHills` in `BP_TWW_GameInstance.IsVerifiedPlayableLevel` and `WBP_WorldRegionSelect` (`7 Playable Regions | 1 Prototype | 7 Planned / Unavailable`, green `PLAYABLE (Stage 5G)` button).

## [Intro, Menus & World Selection Integration] - 2026-12-26 (`2baca6cc`)
### Fixed
- Enabled `is_focusable = True` on `WBP_MainMenu`, `WBP_SkipPrompt`, and `WBP_TitleScreen` (`0` `InputMode:UIOnly` errors).
- Fixed `ReplayFromMenu` blank-screen bug by splicing `Widget:IsInViewport` → `Branch (False)` → `AddToViewport(MenuWidget, 20)` in `BP_OpeningCinematic.BuildAndShowMainMenu`.
- Added `ClearCaptionsOnly` to `BP_OpeningCinematic` and spliced into `ShowCaption_0..6` so reveal cards replace cleanly without overflowing `1280×720`.
- Moved `WBP_SkipPrompt.BTN_Skip` to top-right corner (`Anchor (1,0)`), eliminating overlap with `WBP_DialogueSubtitle`.
### Added
- `INTRO_MENU_UI_WORLD_VERIFICATION.md`, `e2e_test_k_results.json`, and `11` verified `s5g_ui_*.png` PIE screenshots.

## [Stage 5G C1–C2 — Shevaroy Hills Terrain Foundation] - 2026-12-22 (`89c5d7e5`)
- Added `L_TN_ShevaroyHills` (`20.160 km × 20.160 km`, Copernicus GLO-30 DSM, `64` proxies, `64` HLODs, `MI_TN_ShevaroyHills_Landscape`).

## [Stage 5F — Javadi Hills] (`9c5786f4`)
- Completed C1–C6 (`28.224 km`, `225,730` PCG instances, C3B `37.41 FPS` mean, OSM hydro/roads, settlements, POIs, habitats, sky/weather, `T_JVD_WorldMap_Atlas`).

## [Stages 5A–5E & Stage 4] (`a5e82bb2`..`d52e5286`)
- Completed Nilgiris Stage 4 foundation (`a5e82bb2`), Western Ghats (`f46404f4`), Anamalai (`5fe0db60`), Kolli Hills (`4ec2fc4c`), Pachaimalai (`19623998`), and Kalrayan Hills (`d52e5286`).
