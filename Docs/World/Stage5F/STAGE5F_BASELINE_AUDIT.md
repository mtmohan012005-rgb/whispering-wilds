# Stage 5F Baseline Audit & Implementation Plan — Javadi Hills (`L_TN_JavadiHills`)

**Status:** Checkpoint 1 Complete (`stage5f-javadi-hills` created, Copernicus DEM acquired & derived heightmaps/hillshade validated) · Unreal Landscape **not** generated yet
**Target Region:** Javadi Hills / Jawadhu Hills (`ஜவ்வாது மலை`, `RegionId`: `TN_JAVADI`)
**Engine & Project:** Unreal Engine `5.8.4` (`D:\TheWhisperingWilds\TheWhisperingWilds.uproject`, Blueprint-only, `"Modules": []`)

---

## 1. Repository, Git, LFS & Disk Audit

| Check | Verified Finding |
|---|---|
| **Active Branch & HEAD** | `stage5f-javadi-hills` branched from verified Stage 5E commit `d52e5286e4af82205b1aa82f826d99e305d17c8b` (`Complete Stage 5E Kalrayan Hills open world expansion`) |
| **Ancestry Intact (Stages 5A–5E)** | `d52e5286` (5E Kalrayan) -> `19623998` (5D Pachaimalai) -> `4ec2fc4c` (5C Kolli Hills) -> `5fe0db60` (5B Anamalai) -> `f46404f4` (5A Western Ghats) |
| **Checkpoint 1 Disk State** | Zero Unreal `.uasset`/`.umap` modifications; `TN_JAVADI` preset added cleanly to `build_region_heightmap.py`; `Copernicus_DSM_COG_10_N12_00_E078_00_DEM.tif` + `4` `WorldData/Derived/Javadi_*` outputs + `Docs/World/Stage5F/STAGE5F_DEM_VALIDATION.md` created |
| **Preserved Legacy Files (`96`)** | Intact and untracked: `Content/Python/init_unreal.py`, `Docs/World/TAMILINADU_WORLD_DESIGN.md`, and `94` legacy non-`s5*` PNGs in `Docs/World/Screenshots/` |
| **Git Remotes** | `0` remotes configured (`git remote -v` empty; local repository only, no push) |
| **Git LFS State** | `12,261` tracked LFS files (`git lfs ls-files`), `.git\lfs\objects`: `1.06 GiB` (`12,385` files), `0` pending objects (`git lfs status`), `Git LFS fsck OK` (`exit 0`) |
| **Running Processes** | `0` `UnrealEditor` / `CrashReportClient` processes active |
| **Disk, RAM & Pagefile** | `D:` (`exFAT`, Healthy): `24.98 GiB` free (`26,820,608,000 B` / `114.60 GiB`)<br>`C:` (`NTFS`, Healthy): `25.33 GiB` free (`27,199,918,080 B` / `236.87 GiB`)<br>RAM: `7.75 GiB` (`8,121,712 KB`, `1.86 GiB` free) + `C:\pagefile.sys` (`22,008 MB` auto-managed, `7,922 MB` peak) |

---

## 2. Unreal Engine Project, Maps, Registry & World Partition Audit

### 2.1 Engine & Rendering Configuration (`Config/DefaultEngine.ini`)
- **Startup & Game Default Map (Preserved):** `/Game/TheWhisperingWilds/Maps/L_WhisperingWilds.L_WhisperingWilds` (opening cinematic & `WBP_MainMenu` intact).
- **Windows PC Renderer:** `DefaultGraphicsRHI=DefaultGraphicsRHI_DX11`, `PCD3D_SM5`, `r.AntiAliasingMethod=2` (TAA + upsampling), `r.TextureStreaming=True`, `r.DynamicGlobalIlluminationMethod=0`, `r.Nanite.ProjectEnabled=False`, `r.Nanite.Foliage=False`, `r.Shadow.Virtual.Enable=0`, `/Script/NavigationSystem.RecastNavMesh` `RuntimeGeneration=Dynamic`.
- **Enabled Core World Plugins (`TheWhisperingWilds.uproject`):** `PCG`, `Niagara`, `Water`, `ModelingToolsEditorMode`, `ModelContextProtocol`, `MetaHuman`, `MetaHumanCharacter`, `MetaHumanSDK`.

### 2.2 Existing Region Maps (`Content/TheWhisperingWilds/Maps/`)
1. `L_WhisperingWilds.umap` — Preserved startup cinematic & main menu
2. `L_TN_TestRegion_Nilgiris.umap` (+ HLOD) — Stage 4 Nilgiris prototype
3. `L_TN_WesternGhats.umap` (+ HLOD) — Stage 5A (`TN_WESTERN_GHATS` / `TN_NILGIRIS`)
4. `L_TN_Anamalai.umap` (+ HLOD) — Stage 5B (`TN_ANAMALAI`)
5. `L_TN_KolliHills.umap` (+ HLOD) — Stage 5C (`TN_KOLLI_HILLS`)
6. `L_TN_Pachaimalai.umap` (+ HLOD) — Stage 5D (`TN_PACHAIMALAI`)
7. `L_TN_KalrayanHills.umap` (+ HLOD) — Stage 5E (`TN_KALRAYAN`)

### 2.3 `DA_WorldRegionRegistry`, Region DataAssets & `WBP_WorldMap`
- **Existing Region DataAssets (`19` data files under `Content/TheWhisperingWilds/World/Data/`):**
  - Core structs/classes: `BP_WorldRegionRegistry`, `BP_WorldRegionDefinition`, `BP_WildlifeHabitatZone`, `BP_WorldPOIMarker`, `DA_WorldRegionRegistry`.
  - Playable implemented regions (`6`): `DA_Region_Nilgiris`, `DA_Region_Anamalai`, `DA_Region_KolliHills`, `DA_Region_Pachaimalai`, `DA_Region_KalrayanHills` (plus `DA_Region_CoonoorGhat`, `DA_Region_WesternGhatsEscarpment` mapped within Western Ghats).
  - Remaining specified DataAssets without dedicated maps (`8`): `DA_Region_Agasthyamalai`, `DA_Region_DenseForests`, `DA_Region_DeltaPlains`, `DA_Region_RuralHighways`, `DA_Region_WetlandsPichavaram`, `DA_Region_CoastalMamallapuram`, `DA_Region_UrbanChennai`, `DA_Region_PasumaiThadam`.
- **Javadi Hills Pre-Existing Asset Check:**
  - Inspected `Content/TheWhisperingWilds/`, `WorldData/Scripts/`, `WorldData/Derived/`, `WorldData/DEM/`, and `Docs/World/` for `Javadi`, `Jawadhu`, `TN_JAVADI`, `JVD`, `N12_00_E078`, and `N12_00_E079`.
  - **Result:** `0` existing Javadi `.umap`, `.uasset`, `.tif`, `.png`, DataAsset, or registry entries found. No duplicate `RegionId` or partial/conflicting Javadi assets exist.
- **`WBP_WorldMap` Layout Inspection (`s5e_pie_09_world_map_kalrayan_ui.png` & `upgrade_stage5e_world_map.py`):**
  - `WBP_WorldMap` displays the left local DEM map inside `Map_Frame` (`IMG_*Atlas` + dynamic region `PIN_*` text blocks toggled by `Apply*Pins`), the right Tamil Nadu state inset (`PIN_Nilgiris`, `PIN_InsetAnamalai`, `PIN_InsetKolli`, `PIN_InsetPachaimalai`, `PIN_InsetKalrayan`, plus future regional pins), `PIN_PlayerMarker` live tracking, `TXT_RegionStatus`, and disabled `BTN_FastTravelLocked` (`bIsEnabled=False`).
  - Updating for Stage 5F requires adding `TN_JAVADI` to `DA_WorldRegionRegistry`, adding `DA_Region_JavadiHills`, and extending `WBP_WorldMap`'s `UpdatePlayerMarker` (`_isJvd`, `_halfExt = 1411200.0`) and `Apply*Pins` functions (`ApplyJavadiPins`).

---

## 3. Recommended Git Branch (Created in Checkpoint 1)
New Stage 5F development branch created cleanly from verified Stage 5E commit `d52e5286e4af82205b1aa82f826d99e305d17c8b`:
```powershell
git checkout -b stage5f-javadi-hills d52e5286e4af82205b1aa82f826d99e305d17c8b
```
- Follows existing naming convention (`stage5a-western-ghats-world`, `stage5b-anamalai-region`, `stage5c-kolli-hills-region`, `stage5d-pachaimalai-region`, `stage5e-kalrayan-hills`).
- Preserves Stage 4 and Stages 5A–5E commit history intact and leaves the `96` legacy files untracked.

---

## 4. Dependencies, Risks & Mitigations

| Risk / Dependency | Impact | Mitigation for Stage 5F |
|---|---|---|
| **Copernicus DEM Tile (`N12_00_E078_00`)** *(Checkpoint 1 Resolved)* | Previously `WorldData/DEM/` only held `N08_E077`, `N10_E076`, `N11_E076`, `N11_E078`. `Copernicus_DSM_COG_10_N12_00_E078_00_DEM.tif` (`42,883,371 B`, SHA-256 `11A678...E8F`) was downloaded & verified and `TN_JAVADI` added to `build_region_heightmap.py`. | Zero NoData/NaN pixels inside crop; all downstream terrain generation must use verified `Javadi_EasternGhats_28km_2017x2017_*` derivatives. |
| **Eastern `79.0° E` Tile Boundary vs Amirthi Falls** | Kavalur Observatory (`78.8205° E`), Jamunamarathur (`78.8878° E`), Komutteri Lake (`78.8849° E`), and Beemanmadavu Falls (`~78.87° E`) sit inside `N12_00_E078_00`, whereas Amirthi (`~12.75° N, 79.08° E`) crosses into `N12_00_E079_00`, and `build_region_heightmap.py` reads 1 GeoTIFF per preset. | **Option A (Recommended):** Use a single-tile `28.224 km × 28.224 km` window centered at `12.5500° N, 78.8600° E` (`78.7301°–78.9899° E`), keeping all core plateaus strictly within `N12_00_E078_00` and honestly marking Amirthi NE as offsite beyond the eastern tile gate. **(Option B:** extend `build_region_heightmap.py` with `rasterio.merge` if a `36 km` dual-tile mosaic is desired.) |
| **External USB `D:` Drive I/O Stability (`exFAT`)** | Stage 5C experienced an `0xC0000006` editor crash during large texture import while loading a heavy World Partition map. | Follow Stage 5E's proven protocol: verify `D:` health first, import large textures (`T_JVD_WorldMap_Atlas`) while on lightweight `L_WhisperingWilds` using a local `C:` scratch copy, flush saves in controlled batches, and close/reopen `L_TN_JavadiHills` cleanly between terrain, hydro/roads, and PCG checkpoints. |
| **PCG Volume Scope & Intel UHD Frame Budget** | Stage 5D wide PCG volumes dropped Intel UHD FPS to `26.42 FPS` vs Stage 5E's focused `1.75–2.10 km` volumes (`36.78 FPS`, `205k` instances). | Use `64` World Partition `LandscapeStreamingProxy` tiles (`14.0 m/quad`, `28.224 km`) with focused `1.75–2.10 km` biome `PCGVolume`s around hubs/valleys/scarp corridors, aggressive culling, and `NoCollision` on decorative undergrowth/millet plots. |
| **`WaterBrushManager` MapCheck Warning** | Unreal `OpenWorld` template initially places `Landscape_WaterBrushManager` outside `DL_Terrain` unless explicitly fixed. | Assign `Landscape_WaterBrushManager` cleanly to `DL_Terrain` via `DataLayerEditorSubsystem` during the terrain checkpoint and confirm `MAP CHECK = 0 Errors, 0 Warnings` before hydro/PCG. |
| **`WBP_WorldMap` Inset Label Overlap & Branch Wiring** | Left of Chennai (`0.566, 0.242`) and above Kalrayan (`0.450, 0.308`) has tight northern inset space; `UpdatePlayerMarker` also adds a 5th nested `K2Node_IfThenElse` branch plus `ApplyJavadiPins` toggling across `6` maps. | Place `PIN_InsetJavadi` at non-overlapping northwest anchor `(0.458, 0.248)–(0.556, 0.272)` (and align `TXT_MapLegend` size `9.5`), verify all `then`/`else` exec pins programmatically in `BlueprintGraphEditor`, and inspect actual PIE UI screenshots of all `6` playable regions (`5A–5F` + Stage 4). |

---

## 5. Phased Stage 5F Implementation Plan

1. **Checkpoint 1 — Branch, DEM Acquisition & Heightmap Verification *(Completed)***
   - Created `stage5f-javadi-hills` from `d52e5286e4af82205b1aa82f826d99e305d17c8b`.
   - Downloaded & SHA-256 verified `Copernicus_DSM_COG_10_N12_00_E078_00_DEM.tif`; appended `TN_JAVADI` cleanly to `build_region_heightmap.py` after scratch test.
   - Generated & inspected `Javadi_EasternGhats_28km_2017x2017_{height16,packed_rgba,hillshade}.png` + `_metadata.json`; documented validation in `STAGE5F_DEM_VALIDATION.md`. *(Next: `plan_javadi_routes.py` for A* DEM-following Cheyyar/Agaram/Pambar rivers, Komutteri Lake basin, Beemanmadavu Falls scarp, Polur/Alangayam/Chengam ghat highways, trails, and zero-gap bridges.)*
2. **Checkpoint 2 — Regional Asset Generation & Isolated Texture Import**
   - Run `build_stage5f_javadi_textures.py`, `build_stage5f_javadi_meshes.py`, `build_stage5f_javadi_audio.py`, and `build_javadi_world_map_atlas.py`.
   - Open `L_WhisperingWilds` first, import `T_JVD_WorldMap_Atlas` (via `C:` scratch copy) plus Javadi regional PBR textures, multi-LOD meshes (Vainu Bappu Observatory Dome/Compound, `SM_JVD_SandalwoodTree_A`, `SM_JVD_BlueGraniteOutcrop_A`, `SM_JVD_KomutteriJetty_A`), `M_JVD_Landscape` + `MI_TN_JavadiHills_Landscape`, and `3` looping `.wav` ambience cues. Save and verify `0` dirty packages.
3. **Checkpoint 3 — Terrain, DataLayers & Fresh Reload Check**
   - Create `L_TN_JavadiHills` (`OpenWorld` template), import heightmap, assign `MI_TN_JavadiHills_Landscape`, register `7` shared DataLayers + `4` `DL_JVD_*` sub-zone layers, fix `Landscape_WaterBrushManager` -> `DL_Terrain`, bake/register HLOD (`L_TN_JavadiHills_HLOD0_Instancing`), save all `64` proxies, restart UE cleanly, and run `verify_javadi_persistence.py` (terrain checkpoint).
4. **Checkpoint 4 — Hydrology, Ghat Roads & Bridges**
   - Spawn `WaterZone_JVD`, `WaterBodyLake_JVD_Komutteri` (+ central island plateau), `WaterBodyLake_JVD_BeemaPlungePool`, watershed `WaterBodyRiver_JVD_*` corridors (upper Cheyyar, Agaram, Pambar/Beemanmadavu stream), `WaterfallRibbon_JVD_Beemanmadavu_*` + `NS_WG_WaterfallMist`, check-dam weir structures, Chaikin-smoothed ghat `SplineMeshActor` highways & forest trails, zero-gap bridges, and `PCGClearZone` exclusions. Save, close/reopen UE, and verify persistence (`MAP CHECK = 0`).
5. **Checkpoint 5 — Settlements, Navigation, POIs & Wildlife Habitats**
   - Place fictional settlement layouts anchored to real areas (`Jamunamarathur` central market/taluk bench, `Kavalur / VBO` astronomical campus, `Komutteri` lakeshore & island jetty, `Polur`, `Alangayam`, and `Chengam` ghat checkposts/outposts), reusing modular `SM_PCM_*`/`SM_KAL_*`/`SM_KHL_*` huts/stalls/shrines plus new observatory structures.
   - Add `NavMeshBoundsVolume`s, `12` `BP_WorldPOIMarker`s (explicitly labeled `REAL` vs `[FICTIONAL]`), and `7` `BP_WildlifeHabitatZone` metadata zones.
6. **Checkpoint 6 — Regional Biomes (PCG), Sky/Weather & World Map Integration**
   - Duplicate/tune `8` `PCG_JVD_*` graphs and `~16` focused `1.75–2.10 km` `PCGVolume`s (Dry Deciduous, Scrub Foothills, Sandalwood Reserve, Bamboo Valleys, Blue-Grey Granite Ridges, Riparian Streams, Tribal Orchards/Millet, Plateau Clearings).
   - Attach existing shared `BP_DayNightDirector`, `BP_WeatherDirector`, `BP_WG_WeatherFX`, night sky dome, moon directional light, PPV, and Javadi audio (zero duplicate directors).
   - Register `DA_Region_JavadiHills` (`TN_JAVADI`), update `DA_WorldRegionRegistry` & `WBP_WorldMap` (Tamil/English headers, `[REAL]`/`[FICTIONAL]` legend, `PIN_InsetJavadi`, `BTN_FastTravelLocked` remaining disabled).
7. **Checkpoint 7 — Clean Reload Persistence, PIE Suite, Benchmark & Final Pre-Commit Review**
   - Gracefully restart UE into `L_TN_JavadiHills` and verify `0` missing ExternalActors, `0` regenerated PCG instances, `0` dirty packages, `0` MapCheck warnings/errors.
   - Run full PIE suite (`NavMesh`, bridge/water collision, all weather states & day/night transitions, `M`-key `WBP_WorldMap`, `5`-zone `1280×720` Intel UHD benchmark, BFS dependency check, `EditorValidatorSubsystem`, Blueprint compilation, and live PIE preservation screenshots across `L_WhisperingWilds`, `Nilgiris`, `5A`, `5B`, `5C`, `5D`, and `5E`).
   - Author full `Docs/World/Stage5F/` verification docs and inspect all `s5f_*.png` captures before staging or committing locally.

---

## Companion Stage 5F Planning Documents
- [STAGE5F_CHECKPOINT1_CLOSEOUT.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5F/STAGE5F_CHECKPOINT1_CLOSEOUT.md)
- [STAGE5F_DEM_VALIDATION.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5F/STAGE5F_DEM_VALIDATION.md)
- [JAVADI_HILLS_GEOGRAPHIC_MANIFEST.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5F/JAVADI_HILLS_GEOGRAPHIC_MANIFEST.md)
- [JAVADI_HILLS_ASSET_REGISTER_AND_BUDGET.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5F/JAVADI_HILLS_ASSET_REGISTER_AND_BUDGET.md)
