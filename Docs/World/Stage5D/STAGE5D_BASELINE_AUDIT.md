# Stage 5D Baseline Audit — Pachaimalai Hills Open World Expansion

- **Audit Date:** 2026-12-20
- **Project:** `D:\TheWhisperingWilds\TheWhisperingWilds.uproject`
- **Engine:** Unreal Engine `5.8.4` (`"Modules": []`, Blueprint-first, Windows PC `D3D11 SM5`, `Nanite = False`, `r.DynamicGlobalIlluminationMethod = 0`)
- **Parent Checkpoint:** `4ec2fc4c03beabeb7a526b7c5d3e124bcc010ad7` (`Complete Stage 5C Kolli Hills open world expansion`, 2026-12-20 00:01:05 +0530) on `stage5c-kolli-hills-region`
- **Active Branch:** `stage5d-pachaimalai-region` (local Git repository only; `git remote -v` is empty; zero GitHub push)

---

## 1. Repository Protection, Legacy Exclusions & Storage Health

| Check | Verified Evidence | Status |
|---|---|---|
| Active Git Branch & Parent | `stage5d-pachaimalai-region` branched directly from `4ec2fc4c03beabeb7a526b7c5d3e124bcc010ad7` | **Verified** |
| Pre-Stage 5D Working Tree | `0` modified tracked files, `0` staged changes before modifications began | **Clean** |
| Preserved Untracked Legacy Exclusions | All `96` intentionally excluded paths untouched (`Content/Python/init_unreal.py`, `Docs/World/TAMILINADU_WORLD_DESIGN.md`, `94` non-`s5a_`/`s5b_`/`s5c_`/`s5d_` legacy PNGs; `git clean` & `git reset --hard` never used) | **Preserved** |
| Volume `D:` Storage Health | `exFAT` (Removable), `HealthStatus: Healthy`, `OperationalStatus: OK`, `30,998,790,144 B` free before Stage 5D (`30,024,794,112 B` remaining after completion out of `123,053,408,256 B`) | **Healthy** |
| Volume `C:` Storage Health | `NTFS` (Fixed), `HealthStatus: Healthy`, `OperationalStatus: OK`, `13,034,434,560 B` remaining after completion (`254,337,347,584 B` total) | **Healthy** |
| Startup Config & Preserved Maps | `Config/DefaultEngine.ini` keeps `L_WhisperingWilds` as `EditorStartupMap` & `GameDefaultMap`; `L_TN_TestRegion_Nilgiris`, `L_TN_WesternGhats`, `L_TN_Anamalai`, and `L_TN_KolliHills` preserved untouched | **Preserved** |

---

## 2. Verified Copernicus DEM Provenance & Topography

- **Source DEM Tile Reused:** `D:\TheWhisperingWilds\WorldData\DEM\Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif`
  - **File Size & Hash:** `44,046,827 B`, `SHA-256: DCC1E8C6820F73FE81BC9121F8C308CA6BDC289A338AD9BB9A6A69A540D7692A`
  - **Product & CRS:** `Copernicus DEM GLO-30 Public (COP-DEM_GLO-30-DGED)`, `EPSG:4326`, EGM2008 vertical datum, `30 m` native DSM (`3600 × 3600` float32), treated explicitly as a terrain surrogate.
  - **Attribution:** *(c) DLR e.V. 2010-2014 and (c) Airbus DS Geo GmbH 2014-2018, provided under COPERNICUS by the European Union and ESA.*
- **Derived Pachaimalai Window (`WorldData/Scripts/build_region_heightmap.py` -> `TN_PACHAIMALAI` preset):**
  - **Window Center & Extent:** `11.3200° N, 78.6000° E` (`lon 78.563061°–78.636939° E`, `lat 11.283536°–11.356464° N`), `8,064 m × 8,064 m`, resampled cubically via `rasterio 1.4.4 / numpy 2.4.6` to `2017 × 2017` vertices (`4.0 m/quad`).
  - **District & Real Reference Coverage:** Spans the Eastern Ghats massif plateau bordering Tiruchirappalli (Turaiyur / Uppiliyapuram escarpment) and Salem districts, directly enclosing the Top Sengattupatti real reference coordinate (`11.30704° N, 78.58738° E` -> UE `-137760, 143320, 78059.1 cm` / `780.6 m`).
  - **Elevation Range:** `225.23 m` (NE foothills) to `1,066.91 m` (NW summit), `841.68 m` relief, `710.55 m` mean, `max_slope = 64.23°`, `p95_slope = 36.07°`.
  - **Quadrant Breakdown:** NW (`656.57–1,066.91 m`), NE (`225.23–823.26 m`), SW (`287.42–980.49 m`), SE (`348.77–980.30 m`).
  - **Seasonal Climate Basis:** Subtropical Eastern Ghats upland plateau experiencing warm dry-to-moist deciduous pre-monsoon hills (`< 500 m` foothills) and dominant **Northeast Monsoon (`Oct–Dec`)** rainfall feeding seasonal hill cascades and foothill watersheds dividing Cauvery and Swetha Nadi / Vellar-Palar drainage basins.

---

## 3. Derived Files & Reproducibility Checksums

| File under `WorldData/Derived/` | Bytes | Verified SHA-256 |
|---|---:|---|
| `Pachaimalai_EasternGhats_8km_2017x2017_height16.png` | `4,369,983` | `2C14232FD28384CF4310046E734BE70E8BA3A105502B2C98A09F364D499CD64B` |
| `Pachaimalai_EasternGhats_8km_2017x2017_packed_rgba.png` | `4,970,427` | `DF6A20E613E75F487EAE6D4EB16AA6B53B9861B6A5BA533CCDE2C274B2F85212` |
| `Pachaimalai_EasternGhats_8km_2017x2017_hillshade.png` | `984,600` | `78D501BAE64AF5E9662A79D99682738B207DDF13015F60DA7488410E80AC7AF2` |
| `Pachaimalai_EasternGhats_8km_2017x2017_metadata.json` | `3,167` | `38988532D29334F5994F29D6A79CD2E4E36E2C8F6D36DE6ADA553F490703F65D` |
| `pachaimalai_routes.json` | `68,451` | `DE3C7E632089291F7056F7CD53CC2829379E51BD2344AA8CBE8EDD97F5A7917A` |
| `T_PCM_WorldMap_Atlas.png` | `631,039` | `11845FF2C90D01BC5A4C7BE66E8E4749FE1619C2C54698D06AB281A2B6861172` |

---

## 4. Stage 5C Reference Benchmark Baseline

- **Reference Hardware (`Acer One Z14-55N` @ `1280 × 720`):** `Intel Core i3-N305` (8 cores / 8 logical), `Intel UHD Graphics` (`Driver 32.0.101.7088`), `7.75 GiB` RAM, D3D11 SM5, `Nanite = False`.
- **Stage 5C Reference (`L_TN_KolliHills`):** Post-polish `31.68 FPS` mean (`31.94 ms`, peak RAM `1,054.2 MB`, max hitch `400.0 ms`); initial unthrottled run `37.80 FPS`.
- **Stage 5D Constraints:** Maintain compact 3-LOD meshes (`4–234` tris), dynamic shadows limited strictly to primary canopy trees, `NoCollision` on dense crops/scrub/ribbons, Chaikin-smoothed `SplineMeshActor` corridors (`ld_max_draw_distance` `420–650 m`), and honest hardware-scoped reporting.
