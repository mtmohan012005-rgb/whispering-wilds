# Stage 5E Baseline Audit — Kalrayan Hills (`L_TN_KalrayanHills`)

## 1. Repository & Branch Baseline
- **Project:** `D:\TheWhisperingWilds\TheWhisperingWilds.uproject`
- **Engine:** Unreal Engine `5.8.4` (`D3D11 SM5`, `r.DynamicGlobalIlluminationMethod=0`, `r.Nanite.ProjectEnabled=False`, `r.Nanite.Foliage=False`)
- **Startup Map Preserved (`Config/DefaultEngine.ini`):** `EditorStartupMap` & `GameDefaultMap` = `/Game/TheWhisperingWilds/Maps/L_WhisperingWilds.L_WhisperingWilds`
- **Stage 5E Branch:** `stage5e-kalrayan-hills`
- **Parent Checkpoint (Stage 5D):** `19623998e013e778eaba8318b4c1c24ffe0357e7` (`Complete Stage 5D Pachaimalai Hills open world expansion`)
- **Remote Policy:** Local Git repository only (`git remote -v` empty; `0` GitHub remotes, no push)
- **Preserved Legacy Files:** All `96` pre-existing excluded untracked paths (`Content/Python/init_unreal.py`, `Docs/World/TAMILINADU_WORLD_DESIGN.md`, and `94` legacy screenshots under `Docs/World/Screenshots/` not prefixed with `s5a_`, `s5b_`, `s5c_`, `s5d_`, or `s5e_`) preserved untouched (`LEGACY_96_INTACT=96`).

## 2. Storage & Hardware Environment
- **Workstation:** `Acer One Z14-55N`, `Intel(R) Core(TM) i3-N305` (8 cores / 8 logical processors), `Intel(R) UHD Graphics`, `7.75 GiB` RAM
- **Pre-Build Volume Health:**
  - `D:` (`exFAT`, external USB project drive): Healthy/OK, `29,512,040,448 B` free (`123,053,408,256 B` total)
  - `C:` (`NTFS`, local system drive): Healthy/OK, `12,988,190,720 B` free (`254,337,347,584 B` total); isolated UI atlas import staged via local `C:` scratch copy before UE save
- **Clean Process Verification:** `0` running `UnrealEditor` or `CrashReportClient` processes prior to Stage 5E start and `0` prior Stage 5A–5D map modifications (`OLDER_MAPS_TOUCHED=0`).

## 3. Verified Elevation Data Provenance
- **Source DEM Tile:** `D:\TheWhisperingWilds\WorldData\DEM\Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif`
  - **File Size:** `44,046,827 B`
  - **SHA-256:** `DCC1E8C6820F73FE81BC9121F8C308CA6BDC289A338AD9BB9A6A69A540D7692A`
  - **Coverage:** `11.0°–12.0° N`, `78.0°–79.0° E` (EGM2008 / WGS84)
- **Derived Terrain Window (`TN_KALRAYAN` in `WorldData/Scripts/build_region_heightmap.py`):**
  - **Dimensions:** `2017 × 2017` vertices (`14.0 m/quad`, `28.224 km × 28.224 km`)
  - **World Center:** `11.8250° N, 78.7150° E` (`lat 11.69738°–11.95262° N`, `lon 78.58548°–78.84452° E`)
  - **Elevation Range:** `161.39 m` to `1260.31 m` (relief `1098.93 m`, mean `613.62 m`, `max_slope=65.1°`, `p95_slope=32.14°`)
  - **Unreal Transform:** `Location=(-1411200.0, -1411200.0, 71085.1) cm`, `Scale=(1400.0, 1400.0, 214.6338)`
  - **Derived Package Checksums (`WorldData/Derived/`):**
    - `Kalrayan_EasternGhats_28km_2017x2017_height16.png` (`5,476,415 B`, SHA-256 `1F951C1FF985FD441123311D4206ABD8B22707B72EA9C6AB89A017447D8B6E20`)
    - `Kalrayan_EasternGhats_28km_2017x2017_packed_rgba.png` (`6,380,737 B`, SHA-256 `31C6DCB31B36B364C6AA2B6DC9DB25255633AE783A13358A2C828141BA1D3D5F`)
    - `T_KAL_WorldMap_Atlas.png` (`985,556 B`, SHA-256 `1640653F4A881D91335A7F12EFE1BEBC614D173DA28D8A297DC5BD9C2173D87C`)
