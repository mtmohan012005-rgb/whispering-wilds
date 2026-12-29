# Stage 5H — Implementation Plan (`TN_AGASTHYAMALAI`)

### Objective

Expand *The Whispering Wilds* (`D:\TheWhisperingWilds`, Unreal Engine `5.8.4`) with **Stage 5H: Agasthyamalai & Southern Western Ghats** (`TN_AGASTHYAMALAI`, `L_TN_Agasthyamalai`), building cleanly on the committed Stage 5G (`37ee8ac8`) and milestone workflow (`6b6cbd25`) architecture without altering or replacing prior maps, menus, Blueprints, or shared systems.

The goal is a geographically credible, ecologically respectful representation of the Agasthyamalai–Papanasam–Mundanthurai–Manimuthar landscape that strictly honours:
- **Real terrain** from verified Copernicus DEM GLO-30 DSM data (`N08_00_E077_00`).
- **Real-world access boundaries** (KMTR inviolate core vs regulated buffer eco-tourism, Kerala-side Agasthyakoodam peak restrictions, post-2024–2026 Manjolai estate handover & ecological restoration, and respectful non-intrusive treatment of Kani tribal settlements and Myristica swamp refugia).
- **Explicit truth labeling** (`[REAL]`, `[REAL / RESTRICTED]`, `[FICTIONAL]`).
- **Target hardware stability** (`D3D11 SM5`, `Nanite=False`, `Intel Core i3-N305`, `Intel UHD Graphics`, `7.75 GiB RAM`).

---

### Scope & Stack

- **Engine & Architecture:** Unreal Engine `5.8.4` (`"Modules": []`, Blueprint-first, zero C++, zero new backend, zero `unity/` modifications).
- **Renderer Baseline:** `D3D11 SM5`, `r.Nanite.ProjectEnabled=False`, `r.Nanite.Foliage=False`, `r.DynamicGlobalIlluminationMethod=0`, `r.Shadow.Virtual.Enable=0`.
- **Git & LFS:** Local branch `stage5h-agasthyamalai` (branched from `6b6cbd25`); milestone commits via `WorldData/Scripts/tww_git_milestone.ps1` (explicit NUL-delimited manifest, LFS kept local via `GIT_LFS_SKIP_PUSH=1`, never pushing without explicit approval).
- **Existing Systems Reused (Read-Only Shared Parents):**
  - `BP_TWW_GameInstance` (`SafeOpenLevel` / `IsVerifiedPlayableLevel`), `WBP_WorldRegionSelect`, `WBP_WorldMap`, `DA_WorldRegionRegistry`, **`DA_Region_Agasthyamalai`** (existing — reuse, do not duplicate!).
  - `BP_DayNightDirector`, `BP_WeatherDirector`, `BP_WG_WeatherFX`, `MPC_Environment`, `MI_TN_VolumetricClouds` (`3.2/5.5/340.0 km`), `M_SkyStars`, `M_PP_NightGrade`, `M_PP_Rain`.
  - `M_HeightmapDecodeToRT`, `M_WG_Landscape` (or `M_KAL_Landscape`), `M_WG_WaterfallCascade`, `NS_WG_WaterfallMist`, `MI_WG_MountainHighway`, `MI_WG_TrailRoad`.
  - `7` shared Runtime Data Layers (`DL_Terrain`, `DL_Water`, `DL_Sky`, `DL_Vegetation`, `DL_RoadsSettlements`, `DL_Navigation`, `DL_Audio`).
  - `BP_WorldPOIMarker`, `BP_WildlifeHabitatZone`, Stage 5A/5F/5G evergreen/shola/bamboo/rock/building meshes (`Nanite=False`), and looping regional `Amb_*` SoundWaves.
- **Stage 5H New Scope (`AGY` prefix):**
  - `/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai.umap` + `L_TN_Agasthyamalai_HLOD0_Instancing.uasset`
  - `/Game/TheWhisperingWilds/World/Agasthyamalai/{Materials,PCG,NetworkMeshes,LakeMeshes,Meshes}`
  - `/Game/TheWhisperingWilds/UI/T_AGY_WorldMap_Atlas`
  - `~12` new `DL_AGY_*` Runtime Data Layers (4 terrain zones + hydro/transport/settlement/POI/habitat)
  - `8` `PCG_AGY_*` biome graphs (`~16` focused volumes)
  - Terrain-conforming OSM network OBJs, reservoir/waterfall meshes, bridges, checkpost/gateway hubs, bilingual POIs, `NoCollision` wildlife habitats, `NavMeshBoundsVolume`s on public/regulated hubs only.
- **GIS Python Interpreter:** `C:\Users\mohan\Epic Games\UE_5.8\Engine\Binaries\ThirdParty\Python3\Win64\python.exe` (`rasterio`, `numpy`, `PIL`).

---

### Subtasks

#### C0 — Geographic, DEM and Architecture Preflight *(COMPLETED — Awaiting User Review)*
- Audit Git baseline (`main` @ `6b6cbd25`, Stage 5G `37ee8ac8`), LFS, `DefaultEngine.ini`, disk/RAM, UE processes, and create local `stage5h-agasthyamalai`.
- Inspect `Copernicus_DSM_COG_10_N08_00_E077_00_DEM.tif` and existing `8.064 km` derived PNGs.
- Derive recommended playable footprint (`28.224 km × 28.224 km`, `8.6300° N, 77.3300° E`, `14.00 m/quad`).
- Research & classify real, restricted, excluded, unresolved, and fictional features.
- Produce `STAGE5H_PREFLIGHT_AUDIT.md` and `STAGE5H_IMPLEMENTATION_PLAN.md`. **STOP for user review.**

#### C1 — Landscape Foundation and Streaming
- Confirm user approval on footprint (`28.224 km` at `8.6300° N, 77.3300° E` vs `32.256 km` option to include Sengaltheri).
- Fetch initial OSM Overpass extract (`© OpenStreetMap contributors`, ODbL) to resolve exact coordinates of **Karaiyar Upper Dam vs Papanasam Lower Dam**, **Agasthiyar Falls**, **Banatheertham Falls**, **Servalar Dam**, **Manimuthar Dam**, **Muthukuzhivayal**, and `SH-40`.
- Append preset `TN_AGASTHYAMALAI_KMTR` (leaving existing `TN_AGASTHYAMALAI` `8 km` preset untouched!) to `WorldData/Scripts/build_region_heightmap.py`; generate lossless `2017×2017` `height16`, `packed_rgba`, `hillshade`, and `metadata.json` (`0` masked, `0` NaN, edge seam check).
- Verify `>= 2,048 MB` free RAM before launching UE `5.8.4`.
- Create `4` `DL_AGY_*` terrain zone Runtime Data Layers and `MI_TN_Agasthyamalai_Landscape` (parent verified against `M_WG_Landscape` / `M_KAL_Landscape` exposed scalar parameters — zero master edits).
- Create `L_TN_Agasthyamalai` (`OpenWorld` template, `64` `LandscapeStreamingProxy` `8×8`, `64` HLODs, `MI_TN_VolumetricClouds` Day-1 `3.2/5.5/340.0 km`, collision enabled).
- Verify `>= 8` DEM line-trace elevation probes (peaks, dams, Papanasam, Manjolai, foothills), save cleanly (`0` dirty), cold-restart reload, `MAP CHECK: 0/0`, and inspect `8` `s5h_c1_*.png` captures.

#### C2 — Terrain Materials, Regional Biomes and Vegetation
- Calibrate `MI_TN_Agasthyamalai_Landscape` (`WaterLevelCm`, `ForestElevCm`, slope rock blending) for the `1,765 m` relief so `76°` cliffs show natural metamorphic rock without severe UV stretching.
- Author `8` ecologically distinct `PCG_AGY_*` graphs (`Nanite=False`, `set_lods`, distance-culled non-shadow undergrowth `65–115 m`, `PCGClearZone` subtraction):
  1. `PCG_AGY_WetEvergreen` (dense mid/low windward valleys & Mundanthurai–Karaiyar flanks)
  2. `PCG_AGY_MontaneShola` (stunted moss-draped high-elevation pockets `>= 1,400 m`)
  3. `PCG_AGY_MontaneGrassland` (high ridge savannahs & Agasthyakoodam slopes)
  4. `PCG_AGY_MyristicaSwamp` (sensitive low-lying/upland swamp pockets — sparse accent clusters, no heavy overdraw)
  5. `PCG_AGY_MoistDeciduous` (`400–900 m` eastern KMTR slopes)
  6. `PCG_AGY_DryScrubFoothills` (`< 350 m` rain-shadow eastern plains toward Ambasamudram/Manimuthar)
  7. `PCG_AGY_RiparianThamirabarani` (reeds, bamboo, boulders along river corridors)
  8. `PCG_AGY_RockyCliffRidges` (steep metamorphic outcrops, sparse scrub)
- Place `~16` focused non-overlapping ecosystem volumes (`1.3–2.0 km`, `0` empty) targeting `130,000–190,000` persisted instances.
- Create minimal new hero accents only if reused meshes cannot cover key silhouettes (e.g., `SM_AGY_MyristicaButtressTree_A` — `set_lods`, `Nanite=False`).
- Run cold-reload persistence check + clean-RAM `1280×720` baseline benchmark (`>= 32 FPS` target) and visually inspect `s5h_c2_*.png`.

#### C3 — Hydrology, Roads, Bridges and Trails
- Add `5` new hydro/transport Runtime Data Layers (`DL_AGY_Hydro_Rivers`, `DL_AGY_Hydro_Waterbodies`, `DL_AGY_Transport_MajorRoads`, `DL_AGY_Transport_LocalRoads`, `DL_AGY_Transport_TracksTrails`).
- Build terrain-conforming, Y-mirrored `(x, -y, z)` / `(v0, v2, v1)` chunked network OBJs from the verified OSM extract:
  - **Reservoirs / Waterbodies:** Papanasam Lower, Karaiyar Upper, Servalar, Manimuthar, Upper Kodayar (fan-triangulated lake meshes + `PCGClearZone` pads).
  - **Rivers & Waterfalls:** Thamirabarani upper stem, Servalar, Manimuthar tributary; `SM_WG_WaterfallRibbon` + `M_WG_WaterfallCascade` + `NS_WG_WaterfallMist` at **Agasthiyar Falls** & **Banatheertham Falls** (verify gorge alignment visually!).
  - **Roads & Trails:** `SH-40` (Ambasamudram–Papanasam–Karaiyar), Manimuthar–Manjolai hairpin ghat corridor, regulated Mundanthurai trails, verified OSM bridges (`SM_JVD_BridgeDeck_A`).
- Re-clear any intersecting PCG instances around lakes, roads, and bridges; verify `0` floating or buried road/water segments across cold reload; inspect `s5h_c3_*.png`.

#### C4 — Settlements, POIs, Navigation and Wildlife Habitats
- Add `3` new Runtime Data Layers (`DL_AGY_Settlements`, `DL_AGY_POIs`, `DL_AGY_WildlifeHabitats`).
- Construct respectful, geographically grounded hubs (explicitly distinguishing `[REAL]`, `[REAL / RESTRICTED]`, and `[FICTIONAL]`):
  - **Playable Public Gateways:** Papanasam lower town/falls plaza, Manimuthar dam viewpoint & checkpost, Ambasamudram edge junction signpost.
  - **Regulated Buffer Checkposts:** Mundanthurai range eco-tourism reception, Karaiyar end-of-road boat jetty/gate, Manjolai **restoration-zone** former estate approach (no thriving commercial plantation claim!).
  - **Restricted/Heritage Reference Markers Only:** Agasthyakoodam summit border vista (closed from TN side), Kani tribal heritage zone markers (no intrusive free-roam layouts), Muthukuzhivayal conservation pocket.
  - **`[FICTIONAL]` Gameplay Placements:** Ranger checkpost props, trailhead kiosks, research camp.
- Place `NavMeshBoundsVolume`s (`is_spatially_loaded = False`) strictly on public/regulated hubs & trails; place `PlayerStart` on dry, unobstructed Papanasam gateway plaza (visually verified — learn from Stage 5G underwater-AABB fix!).
- Author bilingual EN + TA `BP_WorldPOIMarker` actors (honest access & truth labels) and `NoCollision` `BP_WildlifeHabitatZone` metadata zones (Nilgiri tahr, lion-tailed macaque, tiger/leopard buffer, elephant corridor, great hornbill, amphibians — no AI spawned).
- Wire looping spatial `AmbientSound`s reusing verified `Amb_ANM_*` / `Amb_KHL_*` / `Amb_JVD_*` SoundWaves. Cold-reload + NavMesh/PIE verification + inspect `s5h_c4_*.png`.

#### C5 — Weather, Day/Night, Regional Atlas and World-Map Integration
- Attach existing shared directors (`BP_DayNightDirector`, `BP_WeatherDirector`, `BP_WG_WeatherFX`, `MoonDirectionalLight`, `SM_WG_NightSkyDome`, `PPV_Agasthyamalai_Exposure`, `WorldMapController`, global `DL_Sky` audio only). Tune SW + NE monsoon cloud/fog/mist transitions without editing shared assets.
- Generate `T_AGY_WorldMap_Atlas` (`1400×920`, DEM + OSM, SHA-256 recorded) and import via lightweight `L_WhisperingWilds` using a `C:` scratch copy.
- Update **existing** `DA_Region_Agasthyamalai` (do not duplicate!), register `L_TN_Agasthyamalai` in `BP_TWW_GameInstance.IsVerifiedPlayableLevel`, enable `BTN_Reg_AGY` in `WBP_WorldRegionSelect` (and clean up queued `ThumbOverlay` sizing + `IMG_Thumb_SHV`/`IMG_Thumb_AGY`), and extend `WBP_WorldMap.UpdatePlayerMarker` cleanly (adding Shevaroy + Agasthyamalai branches without regressing prior `6` regions; keep `BTN_FastTravelLocked` disabled).
- Visually inspect atlas, region select, world map (`M` key), and live menu launch (`BTN_WorldSelect -> BTN_Reg_AGY -> BTN_Launch`) screenshots (`s5h_c5_*.png`).

#### C6 — Playability, Performance, Regression Testing and Final Verification
- Cold-reload persistence audit (`verify_agasthyamalai_persistence.py`): `1` Landscape, `64` proxies, `64` HLODs, exact Runtime DataLayer counts, `0` empty PCG volumes, exact persisted instance count, `0` dirty packages, `MAP CHECK: 0/0`.
- Clean-RAM `1280×720` `D3D11 SM5` benchmark (`>= 1.2 GB` free RAM, Chrome closed) across `5` representative zones (Papanasam gateway, Manimuthar reservoir, Banatheertham gorge, Manjolai evergreen slope, Agasthyakoodam grassland vista). Record mean FPS, frame ms, p95, worst hitch, working set RAM.
- Multi-region regression smoke test across `L_WhisperingWilds`, `L_TN_WesternGhats`, `L_TN_ShevaroyHills`, and prior stages (zero broken references, zero new UI/BP errors).
- Update `Docs/World/Stage5H/STAGE5H_FINAL_VERIFICATION.md`, `DEVELOPMENT_PROGRESS.md`, and `CHANGELOG.md`.
- Run secret scan, LFS attribute check, `git diff --cached --check`, commit locally via `tww_git_milestone.ps1` (do **not** push without explicit user instruction).

---

### Verification Criteria

| Checkpoint | Measurable Pass / Fail Criteria |
| --- | --- |
| **C0** | Branch `stage5h-agasthyamalai` at `6b6cbd25`; `0` tracked edits; `0` `.uasset`/`.umap` changes; DEM SHA-256, CRS, resolution, nodata, and `28.224 km` footprint verified; both Stage 5H docs created; `TN_AGASTHYAMALAI` still unavailable; no push. |
| **C1** | All dam/waterfall coordinates cross-checked via OSM; lossless `2017×2017` `I;16` + `packed_rgba` (`0` masked/NaN, `0` edge cliffs); `64/64` proxies & HLODs; `MI_TN_VolumetricClouds` Day-1; `8/8` elevation probes `<= 5 cm` error; `MAP CHECK: 0/0`; cold-reload `0` dirty; `8` `s5h_c1_*.png` inspected. |
| **C2** | `8` connected `PCG_AGY_*` graphs; `~16/16` non-empty volumes; `130k–190k` persisted instances; `Nanite=False`; `>= 32.0 FPS` target in clean-RAM baseline (or documented exact bottleneck + mitigation); cold-reload verified; `s5h_c2_*.png` inspected. |
| **C3** | `5` verified lake/reservoir meshes, `2` waterfall cascades (`Agasthiyar`, `Banatheertham`), `SH-40` + Manjolai roads & bridges terrain-conforming with `(x,-y,z)` / `(v0,v2,v1)` winding; `PCGClearZone` pads cleared; `0` floating/submerged seams; `MAP CHECK: 0/0`. |
| **C4** | Real/Restricted/Fictional labels verified EN+TA; Manjolai portrayed as restoration/checkpost corridor; `NavMeshBoundsVolume`s on public/regulated hubs only; dry unobstructed `PlayerStart` verified visually; `NoCollision` habitats (`0` AI); cold-reload + PIE nav pass. |
| **C5** | Shared directors reused (`0` duplicates); `T_AGY_WorldMap_Atlas` imported cleanly; existing `DA_Region_Agasthyamalai` reused; `BTN_Reg_AGY` launches `L_TN_Agasthyamalai` live (`0` UI/BP errors); `WBP_WorldMap` renders all `8` playable maps accurately; `0` mojibake. |
| **C6** | Cold-reload persistence `100%` pass; `MAP CHECK: 0/0`; clean-RAM `1280×720` benchmark logged; multi-region regression `0` errors; `STAGE5H_FINAL_VERIFICATION.md` written; explicit LFS-verified local commit ready. |

---

### Risks and Rollback

| Risk | Likelihood / Impact | Mitigation | Rollback Procedure |
| --- | --- | --- | --- |
| **Overpass API downtime / conflicting dam coords** | Medium / High | Retry alternate Overpass mirrors; cross-check every polygon against `N08_00_E077_00` DEM elevations before C3 mesh build | Hold C3 waterbody/road placement; do not guess coordinates; keep C1/C2 commits untouched |
| **Low-end Intel UHD frame drops from dense rainforest canopy** | High / High | Focused `1.3–2.0 km` PCG pockets, tight `set_lods`, distance-culled non-shadow undergrowth, `MI_TN_VolumetricClouds` Day-1 | Profile zone-by-zone (`bench_javadi_c3b.ps1` pattern), reduce shadow-casting ISM count or density in offending pocket only |
| **Steep `76.6°` gorge cliff stretching / road clipping** | High / Medium | `14 m/quad` + Chaikin smoothing + road-bench height clamping + triplanar rock verification | Revert affected `SM_AGY_Net_*` chunk only; re-export smoothed ribbon without touching landscape |
| **`D:` USB `exFAT` I/O hiccup or `< 2 GB` RAM crash** | Medium / High | Close Chrome before launching UE (`>= 2,048 MB` gate); import atlas from `C:` scratch copy on `L_WhisperingWilds`; save small batches | Restore clean saved checkpoint packages on `stage5h-agasthyamalai`; preserve CrashReport logs; never run `git clean` or `git reset --hard` |
| **Shared asset regression (`WBP_WorldMap`, `BP_TWW_GameInstance`)** | Low / High | Single-asset saves; keep `M_WG_Landscape`, `BP_WeatherDirector`, `DefaultEngine.ini` untouched; run C6 multi-region regression | Revert only the affected Blueprint `.uasset` via `git checkout -- <path>` after closing Unreal Editor |
| **Inviolate core / cultural sensitivity error** | Low / High | Enforce explicit `[REAL / RESTRICTED]` checkposts & heritage-only Kani markers during C4 review | Remove or gate offending POI/NavMesh/building ExternalActors only and resave |
| **Full Stage 5H branch abort** | Low / Low | All Stage 5H work stays isolated on `stage5h-agasthyamalai` | Switch back to `main` (`6b6cbd25`) with Stage 5G and all prior stages completely intact (no force-push, no destructive delete) |
