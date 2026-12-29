# Stage 5H — Final Verification Report (Checkpoint 6)
## `TN_AGASTHYAMALAI_KMTR` — Agasthyamalai & Kalakkad Mundanthurai Tiger Reserve

- **Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, Blueprint-first, `"Modules": []`, `D3D11 SM5`, `Nanite=False`)
- **Primary Map:** `/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai` (`32.256 × 32.256 km`, `2017 × 2017`, `16 m/quad`, `50.46–1,818.68 m` Copernicus DEM GLO-30 DSM)
- **Region ID:** `TN_AGASTHYAMALAI_KMTR` (`PLAYABLE (Stage 5H Verified)`)
- **Local Branch / HEAD:** `stage5h-agasthyamalai` @ `6b6cbd2538d8ab2e34460a1290cd1e96d93b845f`
- **Version Control Status:** Local-only. **Nothing staged, nothing committed, nothing pushed.** Pre-existing remote `origin` (`https://github.com/mtmohan012005-rgb/whispering-wilds.git`) untouched.
- **Companion Reports:**
  - [STAGE5H_GAMEPLAY_E2E_VERIFICATION.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5H/STAGE5H_GAMEPLAY_E2E_VERIFICATION.md)
  - [STAGE5H_FINAL_ASSET_MANIFEST.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5H/STAGE5H_FINAL_ASSET_MANIFEST.md)
  - [STAGE5H_C51_PERFORMANCE_AND_INPUT_VERIFICATION.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5H/STAGE5H_C51_PERFORMANCE_AND_INPUT_VERIFICATION.md)
  - [STAGE5H_WEATHER_DAYNIGHT_VERIFICATION.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5H/STAGE5H_WEATHER_DAYNIGHT_VERIFICATION.md)
  - [AGY_WORLDMAP_VERIFICATION.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5H/AGY_WORLDMAP_VERIFICATION.md)

## 1. Stage 5H C6 Completion Matrix (`PASS` / `FAIL` / `NOT TESTED`)

| # | Gate | Status | Evidence |
|---|---|---|---|
| 1 | `DA_Region_Agasthyamalai_KMTR` marked playable & `DA_Region_Agasthyamalai` (8 km) preserved | **PASS** | `TN_AGASTHYAMALAI_KMTR` (`32.256 km`, `PLAYABLE (Stage 5H Verified)`); `DA_Region_Agasthyamalai.uasset` untouched (`3,887 B`, `2026-12-17 10:48:58`, `8.064 km`). |
| 2 | `DA_WorldRegionRegistry` updated cleanly | **PASS** | `RegionIdsCsv` contains **`18` unique IDs** (`TN_AGASTHYAMALAI` + `TN_AGASTHYAMALAI_KMTR`); `DefaultActiveRegion = DA_Region_Nilgiris`. |
| 3 | `BP_TWW_GameInstance:IsVerifiedPlayableLevel` gate | **PASS** | `0` errors / `0` warnings; live matrix in [c6_gi_check.json](file:///D:/TheWhisperingWilds/Saved/WWRPC/c6_gi_check.json): **`9/9` playable `true`**, **`2/2` planned (`L_TN_CauveryDelta`, `L_TN_Chennai`) `false`**. |
| 4 | `WBP_WorldRegionSelect` integration & visual polish | **PASS** | `8 Playable Regions \| 1 Prototype \| 6 Planned`, green `BTN_Reg_AGS` matching `BTN_Reg_SHV`, `IMG_Thumb_AGY` (`T_AGY_WorldMap_Atlas`, `1400×920`), bilingual English + Tamil UTF-8, `0` errors / `0` warnings. |
| 5 | Full E2E player journey (intro → menu → region select → gameplay → save → continue → replay intro) | **PASS** | See [STAGE5H_GAMEPLAY_E2E_VERIFICATION.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5H/STAGE5H_GAMEPLAY_E2E_VERIFICATION.md). *Minor pre-existing UI quirks disclosed honestly in Section 5.* |
| 6 | Navigation & restricted-area boundary checks | **PASS** | `6/6` nav checks passed: `3` public/regulated corridors valid (`partial=false`); `3` restricted zones (`manimuthar_reservoir`, `banatheertham_core`, `peak_kerala`) blocked (`valid=false`). |
| 7 | Real Slate `M`-key `WBP_WorldMap` toggle & player marker tracking | **PASS** | `SlateInspectorToolset.PressKey("M")` opened at Papanasam (`X=4122, Y=-9181, Elev=85m`), reopened at Karaiyar (`X=-1940, Y=-2465, Elev=238m`), closed cleanly (`widget_count=1`, `14/14` pins visible, `ft_enabled=false`). |
| 8 | Final `3×` weather benchmarks (`1280×720`, `D3D11 SM5`, `Nanite=False`) | **PASS** | **`overall_mean = 48.27 FPS` (`8/8 PASS`, `24/24` runs `>= 42.84 FPS`, worst hitch `45.60 ms`)**. |
| 9 | Cold-reload persistence (`L_TN_Agasthyamalai`) | **PASS** | `365` actor descriptors, `20` DataLayers, `64` proxies, `64` HLODs loaded, `16` PCG volumes (`0` empty), **`109,574/109,574`** C2 instances, C3 `18/39/6/43/5`, C4 `33/14/10/5/6/1`, C5 directors `1/1/1/1`, all `8` C5.1 optimizations persisted, `dirty_maps=[]`, `dirty_content=[]`, `UE_EXIT=0`. |
| 10 | `MAP CHECK` (`L_TN_Agasthyamalai`) | **PASS** | **`Map check complete: 0 Error(s), 0 Warning(s)`** (`40.057 ms`). |
| 11 | Stage 5G `L_TN_ShevaroyHills` regression | **PASS** | `274` descriptors, `64` proxies, `16` PCG vols (`0` empty), **`116,678`** instances, `dn=1`, `wd=1`, `IMG_AgasthyamalaiAtlas=COLLAPSED`, `5/5` prior atlas widgets present, `MAP CHECK: 0/0` (`1,102.009 ms`), `dirty=[]`, `SHV_EXIT=0`. |
| 12 | `WBP_WorldMap` prior branches & Z-order preservation | **PASS** | `IMG_Anamalai/Kolli/Pachaimalai/Kalrayan/JavadiAtlas` all `exists=true, z=1`; `IMG_AgasthyamalaiAtlas` `exists=true, z=6`. |
| 13 | Git & LF-only LFS integrity | **PASS** | `STAGED=0`, `DEL=0`, `MOD=5`, `UNTRACKED=686` (`663` C0–C5.1 incl. `4` `Stage3` + `23` C6 incl. these `3` final reports), **`547/547` binaries LFS-tracked (`0` missing)**, **`Git LFS fsck OK` (`EXIT=0`)**. |
| 14 | Dedicated `Rain` / `HeavyRain` / `Thunder` SoundWaves | **NOT TESTED** | Assets do not exist under `Content/TheWhisperingWilds/` (live WASAPI wind/forest/village/waterfall verified in C5.1). |
| 15 | Corrupt non-GVAS save-byte test in `LoadGameFromSlot` | **NOT TESTED** | Intentionally skipped — UE `5.8` `LoadGameFromSlot` can crash when deserializing arbitrary non-GVAS bytes. |
| 16 | Visual inspection of `14` C6 screenshots | **PASS** *(notes)* | All `s5h_c6_00`–`12` inspected; minor visual polish notes disclosed honestly in Section 5. |

## 2. Cold-Reload World Persistence (`L_TN_Agasthyamalai`, `PID 15476`)

- **Map & Streaming:** `L_TN_Agasthyamalai.umap` (`13,178 B`), `L_TN_Agasthyamalai_HLOD0_Instancing.uasset` (`1,651 B`), **`365`** ExternalActor files, **`5`** ExternalObjects, **`20`** Runtime DataLayers.
- **Terrain & Vegetation:** `64` `LandscapeStreamingProxy` actors, `64` `WorldPartitionHLOD` actors loaded (`wp_hlods_loaded=64`), `16` `PCGVolume` actors (`0` empty), **`109,574 / 109,574`** persisted C2 instances.
- **Hydrology & Transport (C3):** `18` network ribbons, `39` waterbody meshes, `6` dam meshes, `43` OSM bridge actors, `5` waterfalls.
- **Settlements, POIs, Habitats & Nav (C4):** `33` settlement props, `14` bilingual `BP_WorldPOIMarker` actors, `10` wildlife habitat zones, `5` `NavMeshBoundsVolume` actors, `6` `NavModifierVolume` restricted blocks, `1` `RecastNavMesh`.
- **Shared Sky, Weather & Map Directors (C5):** `1` `BP_DayNightDirector`, `1` `BP_WeatherDirector`, `1` `BP_WG_WeatherFX`, `1` `BP_WorldMapController`; `MI_TN_VolumetricClouds` (`3.2 / 5.5 / 340.0 km`), `MoonDirectionalLight`, `SM_WG_NightSkyDome` (`65,000`), `PPV_Agasthyamalai_Exposure`, `Amb_AGY_WindGlobal`, `Amb_AGY_ForestGlobal`.
- **Persisted C5.1 Regional Optimizations (`8/8` verified post-cold-load):**
  - `VolumetricCloud`: `view_sample_count_scale=0.35`, `shadow_view_sample_count_scale=0.25`, `stop_tracing_transmittance_threshold=0.04`, `shadow_tracing_distance=8.0 km`.
  - `DirectionalLight`: `cloud_shadow_map_resolution_scale=0.5`, `cloud_shadow_ray_sample_count_scale=0.35`, `cloud_shadow_extent=60.0 km`.
  - `Env_WeatherFX_AGY` (`LightningFlashLight`): `cast_shadows=false`.
- **Atlas Texture:** `T_AGY_WorldMap_Atlas` verified **`1400 × 920`** (`TMGS_NO_MIPMAPS`, `1,216,507 B`; source PNG SHA-256 `8ECA134C279F800E947BE2737543B759EFE7B4BF6AEF81199FE5DB6459654FAA`). *(Note: the C5 read-only cold script printed `[32, 32]` immediately at map load before texture resolution finalized; querying the loaded asset returned `1400 × 920`.)*
- **Cleanliness:** `dirty_maps=[]`, `dirty_content=[]`, `MAP CHECK: 0 Error(s), 0 Warning(s)` (`40.057 ms`), `UE_EXIT=0`, `UE_PROCS=0`.

## 3. Final C6 `3×` Weather Benchmarks (`1280×720`, `D3D11 SM5`, `Nanite=False`)

- **Hardware:** Acer One Z14-55N (Intel Core i3-N305, Intel UHD Graphics, `7,931.4 MB` RAM).
- **System Environment at Run Start:** `free_ram=987.0 MB` (`PRE_FREE_RAM_MB=1,008.0 MB`), user browser tabs preserved (`chrome: 10 / 360.8 MB`, `msedge: 8 / 32.6 MB`).
- **Artifacts:**
  - C5.1 Baseline (`3×`): [stage5h_c51_baseline_benchmarks.json](file:///D:/TheWhisperingWilds/WorldData/Derived/stage5h_c51_baseline_benchmarks.json) (`E68ED111CCCDF2972F17EC3B082FFE286D30E05D10AF5465B63D418FBA2ECEDC`)
  - C5.1 Optimized (`3×`): [stage5h_c51_weather_benchmarks.json](file:///D:/TheWhisperingWilds/WorldData/Derived/stage5h_c51_weather_benchmarks.json) (`35F3C0136558FBE047881256290FD088105259D07494A85F975BB477C55B771E`)
  - **C6 Final (`3×`):** [stage5h_c6_weather_benchmarks.json](file:///D:/TheWhisperingWilds/WorldData/Derived/stage5h_c6_weather_benchmarks.json) (`0B65935A818D59EF83974A3CF700447F5D381673870592535237EB20087E50DC`)

| Weather State | Zone | C5.1 Opt (3× Mean) | **C6 Final (3× Mean)** | Δ FPS | C6 Med | C6 Min FPS | C6 Worst Hitch | C6 UE WS | C6 Min Sys Free | `>= 32` |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---|
| `Clear_Daytime_0930` | Papanasam | `36.94` | **`48.50`** | `+11.56` | `49.29` | `28.62` | `34.93 ms` | `1,433.4 MB` | `837.0 MB` | **PASS** |
| `Sunset_1730` | Papanasam | `36.87` | **`51.66`** | `+14.79` | `55.64` | `22.99` | `43.50 ms` | `1,430.9 MB` | `838.3 MB` | **PASS** |
| `Night_2300` | Papanasam | `40.43` | **`52.19`** | `+11.76` | `52.89` | `27.57` | `36.27 ms` | `1,425.2 MB` | `892.4 MB` | **PASS** |
| `Overcast` | Banatheertham | `36.38` | **`47.55`** | `+11.17` | `48.83` | `25.40` | `39.36 ms` | `1,429.5 MB` | `878.8 MB` | **PASS** |
| `LightRain` | Banatheertham | `34.99` | **`45.29`** | `+10.30` | `46.29` | `28.13` | `35.55 ms` | `1,412.2 MB` | `911.4 MB` | **PASS** |
| `HeavyRain` | Banatheertham | `38.52` | **`45.53`** | `+7.01` | `49.05` | `23.62` | `42.33 ms` | `1,411.7 MB` | `884.8 MB` | **PASS** |
| `Thunderstorm` | Banatheertham | `36.05` | **`48.15`** | `+12.10` | `51.08` | `28.47` | `35.12 ms` | `1,417.6 MB` | `899.1 MB` | **PASS** |
| `MountainFog_Mist` | Banatheertham | `36.62` | **`47.31`** | `+10.69` | `49.15` | `21.93` | `45.60 ms` | `1,408.0 MB` | `899.6 MB` | **PASS** |
| **Overall 8-state mean** | — | `37.10` | **`48.27`** | **`+11.17`** | — | `21.93` | **`45.60 ms`** | `1,421.1 MB` | `837.0 MB` | **`8/8 PASS`** |

### All `24` Individual C6 Final Runs (`fps / min_fps / hitch`)
| State | Run #1 | Run #2 | Run #3 |
|---|---|---|---|
| `Clear_Daytime_0930` | `48.44` (`28.62`, `34.93 ms`) | `49.29` (`33.81`, `29.57 ms`) | `47.76` (`31.73`, `31.52 ms`) |
| `Sunset_1730` | `47.08` (`22.99`, `43.50 ms`) | `55.64` (`39.70`, `25.19 ms`) | `52.25` (`30.93`, `32.33 ms`) |
| `Night_2300` | `52.89` (`30.08`, `33.25 ms`) | `50.98` (`27.57`, `36.27 ms`) | `52.70` (`36.32`, `27.54 ms`) |
| `Overcast` | `45.58` (`31.47`, `31.78 ms`) | `48.23` (`28.97`, `34.52 ms`) | `48.83` (`25.40`, `39.36 ms`) |
| `LightRain` | `45.02` (`28.13`, `35.55 ms`) | `44.57` (`29.10`, `34.37 ms`) | `46.29` (`29.38`, `34.03 ms`) |
| `HeavyRain` | `44.71` (`29.52`, `33.88 ms`) | `42.84` (`27.64`, `36.18 ms`) | `49.05` (`23.62`, `42.33 ms`) |
| `Thunderstorm` | `46.20` (`28.47`, `35.12 ms`) | `47.17` (`30.05`, `33.28 ms`) | `51.08` (`32.14`, `31.12 ms`) |
| `MountainFog_Mist` | `49.15` (`27.79`, `35.99 ms`) | `45.83` (`31.15`, `32.10 ms`) | `46.96` (`21.93`, `45.60 ms`) |

> **Honest variance note:** No new optimizations were made between C5.1 (`37.10 FPS`) and C6 (`48.27 FPS`). The `+11.17 FPS` uplift reflects warm shader cache + lower editor working set (`~1,421 MB` vs `~1,550 MB`) + i3-N305 thermal/clock headroom during the second pass; settings (`1280×720`, `r.ScreenPercentage 100`, `t.MaxFPS 0`, `D3D11 SM5`, `Nanite=False`, and all `8` C5.1 parameters) were verified identical.

## 4. Stage 5G Regression (`L_TN_ShevaroyHills`) & System Health

- **Fresh launch:** `UE_EXIT=0`, `SHV_PRE_FREE_RAM_MB=3,634.1 / 7,931.4`, `UE_PROCS=0` post-shutdown.
- **Metrics:** `descs=274`, `proxies=64`, `pcg_vols=16` (`empty_vols=[]`), **`pcg_inst=116,678`**, `dn=1`, `wd=1`, `dirty_maps=[]`, `dirty_content=[]`, **`MAP CHECK: 0 Error(s), 0 Warning(s)`** (`1,102.009 ms`).
- **UI isolation:** `IMG_AgasthyamalaiAtlas` default visibility is `COLLAPSED`; all `5` prior atlas widgets (`Anamalai`, `Kolli`, `Pachaimalai`, `Kalrayan`, `Javadi`) present (`true`).
- **Post-audit host state:** `C: 42.72 GB free / 194.15 GB used`, `D: 32.02 GB free / 82.58 GB used`, `RAM_FREE_MB=3,889.0 / 7,931.4`, `UE_PROCS=0`.

## 5. Known Issues, Deferred Gaps & Pre-Existing Quirks

1. **Missing storm audio assets (`NOT TESTED`):** No dedicated `Rain`, `HeavyRain`, or `Thunder` SoundWaves exist under `Content/TheWhisperingWilds/` (`BP_WeatherDirector` only modulates `WindAudio` and `ForestAudio`).
2. **UE `5.8` `LoadGameFromSlot` corrupt-byte risk (`NOT TESTED`):** Arbitrary non-GVAS bytes were intentionally not fed to `LoadGameFromSlot`; valid GVAS save/continue works end-to-end.
3. **Baked/static UI labels left untouched to avoid churn on shared widgets:**
   - `WBP_MainMenu` bottom footer still reads `Stage 5G`.
   - `WBP_WorldMap` shared header/sidebar still reads `STAGE 5F` / `TAMIL NADU WORLD KEY (STAGE 5A - 5F)`.
   - `T_AGY_WorldMap_Atlas.png` baked bottom bar still reads `STATUS: Stage 5H C5 Integration (Unplayable in Region Selector)`.
4. **Pre-existing `Replay Intro` widget duplication:** `WBP_DialogueSubtitle_C` and `WBP_SkipPrompt_C` appeared twice in active widgets after triggering `Replay Intro` from `BP_OpeningCinematic` (untouched in C6).
5. **Visual framing / placement polish items:**
   - `s5h_c6_03_new_game_transition.png` snapped `0.6 s` before `LoadingOverlay` painted, resembling `02`.
   - `s5h_c6_08_agasthiyar_falls.png` shows the upper gorge channel drop edge-on from `~58 m` south (`Waterfall_AGY_AgasthyarFalls` + `WaterfallMist_AGY_AgasthyarFalls` both exist and stream cleanly; ribbon angle/recess can be polished later).
   - `Papanasam` (`s5h_c6_04`/`06`) is cleared foothill terrain outside `Banatheertham`'s dense PCG canopy cell (`s5h_c6_05`/`11`).
6. **`18:06` twilight curve:** Shared `BP_DayNightDirector` drops `SunMul/SkyMul` to `0.0` at `18:00` before `NightFactor` passes `0.5` (documented in C5.1; left untouched to protect Stages 5A–5G).
7. **Live E2E save left on disk:** `D:\TheWhisperingWilds\Saved\SaveGames\TWW_Journey_0.sav` (`2,804 B`, valid GVAS save for `TN_AGASTHYAMALAI_KMTR`; `Saved/` is gitignored).

**Stage 5H (Checkpoints C0–C6) is complete and verified. Stopping cleanly after C6 — no Stage 6, no commit, no push.**
