# Stage 5A Baseline Audit — The Whispering Wilds

- **Audit Date:** 2026-12-17
- **Project:** `D:\TheWhisperingWilds\TheWhisperingWilds.uproject`
- **Engine:** Unreal Engine `5.8.4` (`"EngineAssociation": "5.8"`, Blueprint-only `"Modules": []`)
- **Base Checkpoint:** Branch `stage4-world-foundation` · Commit `a5e82bb` (`Add Stage 4 story and verification evidence`, following `2f9c16e` and `2fad2ef`)
- **Stage 5A Branch:** `stage5a-western-ghats-world` (created from `a5e82bb`; zero changes to the Unity workspace; no Git remotes configured / no push to GitHub)

---

## 1. Storage, Environment & Toolchain Readiness

| Check | Observed Value | Status |
| :--- | :--- | :---: |
| Volume `D:` (`USB SanDisk 3.2Gen1`, `exFAT`) | `HealthStatus: Healthy`, `OperationalStatus: OK`, `53.49 GB` free (`53,491,924,992 B` / `123.05 GB`) | **Healthy** |
| Unreal Editor (`UE_5.8`) | `UnrealEditor.exe` launched & responsive (`WWRPC` + MCP port `8000`) | **Ready** |
| Bundled Python (`UE_5.8` Python `3.11.8`) | `rasterio 1.4.4`, `numpy 2.4.6`, `PIL 13.0.0` installed | **Ready** |
| External Asset / DEM Network Check | `copernicus-dem-30m.s3.amazonaws.com` reachable (`HTTP 200`, e.g., `N10_00_E076_00` = `45.9 MB`) | **Ready** |
| Host C++ Toolchain (`MSVC` / Windows SDK) | `vswhere.exe`: `False`; `Saved/Logs/AutoSDKInfo.txt`: `Win64 INVALID 10.0.22621.0` | **Blueprint-first** *(C++ skipped cleanly per Stage 5A scope)* |
| Installed External Packs / StarterContent | Zero external Fab/Quixel/StarterContent tree on disk; UE `5.8` plugin contents are `PCGBiomeCore/Sample`, `Water`, `WaterAdvanced`, `Volumetrics`, `Landmass` | **Procedural PBR Pipeline Required** |

---

## 2. Existing Git State & Untracked Files (Prior to Stage 5A Edits)

- Tracked working tree on `a5e82bb` was completely clean (`0` modified tracked files).
- Intentionally preserved untracked files on disk:
  - `Content/Python/init_unreal.py` (Editor Python WWRPC automation listener)
  - `Docs/World/TAMILINADU_WORLD_DESIGN.md` (superseded earlier draft left untouched)
  - Legacy Stage 4 diagnostic captures (`_ *.png`, `s4b_final_*.png`, `01_dawn_0630_clear*.png`) under `Docs/World/Screenshots/`
- Enabled `.uproject` Plugins (`10`): `ModelingToolsEditorMode`, `ModelContextProtocol`, `ToolsetRegistry`, `AllToolsets`, `MetaHuman`, `MetaHumanCharacter`, `MetaHumanSDK`, `PCG`, `Niagara`, `Water`.
- Renderer Baseline (`Config/DefaultEngine.ini`): `DefaultGraphicsRHI=DefaultGraphicsRHI_DX11`, `PCD3D_SM5`, `r.Shadow.Virtual.Enable=0`, `r.Nanite.ProjectEnabled=False`, `r.AntiAliasingMethod=2` (TAA), `r.TextureStreaming=True`, `[/Script/NavigationSystem.RecastNavMesh] RuntimeGeneration=Dynamic`, `GameDefaultMap` & `EditorStartupMap` = `/Game/TheWhisperingWilds/Maps/L_WhisperingWilds`.

---

## 3. Existing Unreal Asset Inventory (`117` Tracked Project Assets)

| Asset Type | Count | Notes |
| :--- | :---: | :--- |
| `Blueprint` | `20` | Characters (`7`), Cinematics (`3`), World Directors (`BP_DayNightDirector`, `BP_WeatherDirector`), `BP_Settlement_NilgiriOutpost`, `BP_WorldMapController`, Character/Region Schemas |
| `WidgetBlueprint` | `12` | Startup/Menu (`WBP_TitleScreen`, `WBP_MainMenu`, `WBP_CharacterGallery`, `WBP_DialogueSubtitle`, `7` captions) + `WBP_WorldMap` |
| `Material` / `MaterialInstanceConstant` / `MPC` | `17 / 11 / 1` | `M_TN_Landscape`, `MI_TN_Nilgiris_Landscape`, `M_SkyStars`, `MI_TN_VolumetricClouds`, `M_PP_Rain`, `M_PP_NightGrade`, `MPC_Environment`, `M_TN_*`, `M_Veg_Wind_TEMP` + `MI_Veg_*_TEMP` |
| `PCGGraph` | `7` | `PCG_Nilgiris_Forest`, `PCG_Nilgiris_Grassland`, `PCG_Nilgiris_GroundCover`, `PCG_Nilgiris_HighlandRock`, `PCG_Nilgiris_TeaPlantation`, plus `Temp/PCG_Test`, `Temp/PCG_ScatterTest` |
| `StaticMesh` | `9` | `8` `SM_Veg_*_TEMP` proxy meshes + `Temp/SM_ObjTest` |
| `DataLayerAsset` | `7` | `DL_Terrain`, `DL_Water`, `DL_Sky`, `DL_Vegetation`, `DL_RoadsSettlements`, `DL_Navigation`, `DL_Audio` |
| `BP_WorldRegionDefinition_C` / Registry | `10 / 1` | `DA_Region_*` (Nilgiris + 9 planned regions) indexed by `DA_WorldRegionRegistry` |
| `World` (`*.umap`) | `3` | `L_WhisperingWilds` (Startup/Cinematic), `L_TN_TestRegion_Nilgiris` (Stage 4 World Partition terrain), `Dev/L_S4C_InstancingBench` |
| `SoundWave` / `LevelSequence` / `Font*` / `Texture2D` / `HLODLayer` | `3 / 4 / 2 / 1 / 1` | `Amb_*Loop_TEMP`, 4 intro sequences, `F_Tamil` + `Font_Tamil`, `T_Nilgiris_HeightPacked`, `L_TN_TestRegion_Nilgiris_HLOD0_Instancing` |

---

## 4. Live World Inspection Summary (`L_TN_TestRegion_Nilgiris` & `L_WhisperingWilds`)

1. **`L_WhisperingWilds` (Startup Flow — Preserved Unchanged):**
   - Verified `L_WhisperingWilds` remains the active startup map (`EditorStartupMap` & `GameDefaultMap`), containing `BP_OpeningCinematic`, `BP_CharacterRevealManager`, `BP_TitleSequence`, 7 `CHAR_*` actors, `LS_OpeningCinematic`, `LS_SixCharacterReveal`, `LS_EndTitle`, and `WBP_MainMenu` -> `OpenLevel("L_TN_TestRegion_Nilgiris")`.
2. **`L_TN_TestRegion_Nilgiris` (Stage 4 World Partition Region — Preserved Intact):**
   - `2017 × 2017` Landscape (`8.064 km × 8.064 km`, `64` `LandscapeStreamingProxy` tiles, Copernicus GLO-30 `N11_00_E076_00` center `11.405° N, 76.720° E`, elevation `1,896.83–2,633.08 m`).
   - Water: `WaterZone_Nilgiris`, `WaterBodyLake_Nilgiris`, `WaterBodyRiver_Nilgiris`.
   - Navigation & Settlements: `NavMesh_Nilgiris_Valley`, Dynamic `RecastNavMesh-Default`, `76` `Road_Seg_*` strips, `Bridge_Nilgiri_*`, `Outpost_Nilgiri_Main`.
   - Environment Controllers: `BP_DayNightDirector` (`ApplyEnvironment`, `ApplySunTint`), `BP_WeatherDirector` (`0..6` state smoothing, `CloudDMI`, `WindAudio`, `ForestAudio`), `SM_NightSkyDome` (`M_SkyStars`), `VolumetricCloud`, `ExponentialHeightFog` (`Z = 222,000 cm`).

---

## 5. Key Stage 4 -> Stage 5A Gaps Identified

1. **Scale & Region Coverage:** Stage 4 implements a single `8.064 km × 8.064 km` Ooty/Doddabetta test window (`1` region out of the larger Western Ghats escarpment). Stage 5A needs a connected multi-tile Western Ghats world (`Ooty`, `Coonoor`, `Avalanche / Deep Valleys`, `Mudumalai / Shola Corridor`, mountain cliff escarpments `~385–2,633 m`) plus real DEM provenance & expanded `BP_WorldRegionDefinition` schemas covering Coonoor, Anamalai, Eastern Ghats / Kolli Hills, Cauvery River region, Agricultural/Rural Tamil Nadu, Coastal, and Chennai.
2. **Temporary Proxy Geometry & Flat Materials (`SM_Veg_*_TEMP`):** All Stage 4 foliage meshes use primitive cones/icospheres with untextured color instances (`MI_Veg_*_TEMP`), and architecture uses untextured primitive blockouts. Stage 5A must build original multi-part organic tree/bush/fern/grass/cliff/prop meshes + high-res PBR albedo/normal/roughness/opacity-mask textures under `/Game/TheWhisperingWilds/World/EnvironmentArt/` (without deleting Stage 4 `*_TEMP` assets).
3. **Waterfalls, Cliffs & Remote Settlements:** Stage 4 has a lake + small valley river; Stage 5A needs cascading Western Ghats cliff waterfalls (`Niagara` cascade + plunge pool + spatial waterfall audio), rocky escarpment cliffs, mountain hairpin roads connecting high plateaus to lower gorges, forest trails, wildlife habitat & resource POI markers (`BP_WorldPOIMarker`, `BP_WildlifeHabitatZone`), and a multi-building remote Ghats hamlet prefab.
4. **Sky, Weather & Map UI Polish:** Enhance cloud shadow casting & atmospheric look in `BP_DayNightDirector`, add true Thunderstorm lightning flash & sound pulse hooks in `BP_WeatherDirector` (fixing `BP_WeatherDirector` root/billboard MapCheck warning if appropriate), and upgrade `WBP_WorldMap` + `BP_WorldMapController` to display real expanded regional bounds, rivers, roads, landmarks, mission pins, and live player world-position tracking while keeping Fast Travel disabled.
5. **Performance & Multi-Region Streaming Benchmarks:** Validate partial proxy loading across contiguous multi-tile landscapes (`LoadingRange` tuning + foliage cull distances) and record CPU, GPU (`stat gpu` / frame timings), and memory baselines across multiple Western Ghats zones.
