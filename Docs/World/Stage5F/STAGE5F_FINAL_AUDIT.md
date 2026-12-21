# Stage 5F — Final Audit (`Javadi Hills`, Checkpoints 1–6)

**Date:** `2026-12-21`
**Project:** `D:\TheWhisperingWilds` (`Unreal Engine 5.8.4`, Blueprint-only, `"Modules": []`, `D3D11 SM5`)
**Branch:** `stage5f-javadi-hills`
**Committed Ancestry:**
- `cead162b` — `Complete Stage 5F Checkpoint 5 Javadi settlements and habitats` (current `HEAD`)
- `04a54b18` — `Complete Stage 5F Checkpoint 4 Javadi hydrology and transport network`
- `9e83371a` — `Complete Stage 5F Checkpoint 3B Javadi performance optimization`
- `f716f5ac` — `Complete Stage 5F Javadi Hills forest and PCG foundation`
- `d52e5286` — `Complete Stage 5E Kalrayan Hills open world expansion`
- `19623998` — Stage 5D Pachaimalai | `4ec2fc4c` — Stage 5C Kolli Hills | `5fe0db60` — Stage 5B Anamalai | `f46404f4` — Stage 5A Western Ghats

---

## 1. Multi-Region Read-Only Regression Sweep (`8 / 8` Maps Loaded Cleanly)

All `7` prior maps were opened strictly read-only (`verify_stage5f_multi_region_regression.py`, zero saves) alongside cold-relaunched `L_TN_JavadiHills`:

| Map | WP? | Actors / Descs | `load_ok` | Dirty (M/C) | `MAP CHECK` Result |
| --- | :---: | ---: | :---: | :---: | --- |
| `L_WhisperingWilds` | No | `41` | `True` | `0 / 0` | `0 Error(s), 0 Warning(s)` (`4.282 ms`) |
| `L_TN_TestRegion_Nilgiris` | Yes | `243` | `True` | `0 / 0` | `0 Error(s), 1 Warning(s)` (`214.025 ms`)* |
| `L_TN_WesternGhats` | Yes | `458` | `True` | `0 / 0` | `0 Error(s), 0 Warning(s)` (`28.095 ms`) |
| `L_TN_Anamalai` | Yes | `2,306` | `True` | `0 / 0` | `0 Error(s), 0 Warning(s)` (`50.332 ms`) |
| `L_TN_KolliHills` | Yes | `2,554` | `True` | `0 / 0` | `0 Error(s), 0 Warning(s)` (`40.639 ms`) |
| `L_TN_Pachaimalai` | Yes | `1,449` | `True` | `0 / 0` | `0 Error(s), 0 Warning(s)` (`38.240 ms`) |
| `L_TN_KalrayanHills` | Yes | `4,448` | `True` | `0 / 0` | `0 Error(s), 0 Warning(s)` (`87.083 ms`) |
| **`L_TN_JavadiHills`** | **Yes** | **`315`** | **`True`** | **`0 / 0`** | **`0 Error(s), 0 Warning(s)` (`15.607 ms`)** |

*\*Pre-existing Stage 4 Nilgiris warning: `BP_WeatherDirector_C_... Static mesh actor has NULL StaticMesh property` (untouched by Stage 5F; plus two benign runtime sync notices on `LandscapeStreamingProxy_1_7_0`/`1_4_0`).*

---

## 2. Repository, Storage, Startup Config & Security Audit

- **Startup & Default Maps (`Config/DefaultEngine.ini`):** `EditorStartupMap` and `GameDefaultMap` strictly remain `/Game/TheWhisperingWilds/Maps/L_WhisperingWilds.L_WhisperingWilds` (unmodified).
- **Pre-existing Font Note:** Editor log records existing `Font_Tamil` face referencing `C:/Users/mohan/AppData/Local/Temp/opencode/NirmalaTamil.ttf` (pre-existing asset from earlier stages; untouched).
- **Drives & LFS Footprint:**
  - `D:` (`exFAT`, `Healthy`): **`43.26 GB` free** / `114.60 GB`
  - `C:` (`NTFS`, `Healthy`): **`55.58 GB` free** / `236.87 GB`
  - `.git/lfs/objects`: **`1.33 GiB`**
- **Git Remotes:** Empty (`git remote -v` — local repository only; **zero GitHub push**).
- **Unreal Shutdown:** `UE_REMAINING = 0`, `LogExit: Exiting.` confirmed.
- **Excluded Untracked Files Preserved (`102`):**
  - `96` legacy untracked paths (`Content/Python/init_unreal.py`, `Docs/World/TAMILINADU_WORLD_DESIGN.md`, `94` legacy PNGs)
  - `6` `WorldData/Scripts/__pycache__/*.pyc` (`5` prior + `1` newly generated when Python imported `verify_stage5f_multi_region_regression.py`)

---

## 3. Known Minor Limitations (Transparently Logged)

1. **`sg.EffectsQuality = 0` / `sg.ShadowQuality = 0`:** Editor scalability keeps volumetric clouds flat on Intel UHD screenshots while `MI_TN_VolumetricClouds` (`3.2/5.5/340.0`) remains properly wired for higher scalability tiers.
2. **Night Lantern Candela:** `Lantern_JVD_*` (`180–220 cd`, `use_inverse_squared_falloff=True`) are safe in daylight but subtle next to `BP_DayNightDirector`'s `1,200 lux` night light.
3. **Synthetic `M` Key Focus:** Automated Win32 `PostMessage` did not trigger focused Slate input in PIE; `WorldMapController.ToggleWorldMap` opened/closed cleanly and updated player markers live.
4. **Host-RAM Benchmark Variance:** `c6_final` ran with `752 MB` free RAM (`brave` + `chrome` + IDE active), reporting `24.68 FPS` mean vs `37.41 FPS` in C3B Opt1 (`1,157 MB` free).
5. **Pre-existing Nilgiris Warning:** Stage 4 prototype warning noted above; not modified to protect committed Stage 4 history.
