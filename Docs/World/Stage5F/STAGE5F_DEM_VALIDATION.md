# Stage 5F Checkpoint 1 — DEM Validation, Storage Audit & Terrain Preview (`Javadi Hills`)

**Checkpoint Status:** Completed (Branch Created, DEM Acquired & Validated, Heightmaps & Hillshade Generated & Inspected)
**Unreal Landscape Status:** **Not generated yet** (no `.umap` / `.uasset` created or modified in `Content/`)

---

## 1. Repository & Branch Protection Verified
- **Active Branch:** `stage5f-javadi-hills` (created cleanly from verified Stage 5E commit `d52e5286e4af82205b1aa82f826d99e305d17c8b`)
- **Stage 5E Integrity:** Zero earlier commits amended/rewritten; `git remote -v` empty (`0` remotes, no push); all `96` legacy untracked files and the `3` prior `Docs/World/Stage5F/` planning documents preserved intact.
- **Unreal Map & Asset Protection:** Zero `.umap` or `.uasset` modifications. Only `WorldData/Scripts/build_region_heightmap.py` was modified (by appending the `TN_JAVADI` preset entry cleanly without altering any Stages 5A–5E preset).

---

## 2. Storage, Project Size, LFS & Memory/Pagefile Assessment

### Disk & Project Tree Breakdown (`D:\TheWhisperingWilds`)
- **`D:` Drive (`exFAT`, Healthy):** `26,820,608,000 B` (~`24.98 GiB`) free / `123,053,408,256 B` total.
- **`C:` Drive (`NTFS`, Healthy):** `27,199,918,080 B` (~`25.33 GiB`) free / `254,337,347,584 B` total.
- **Physical RAM & Pagefile (`Acer One Z14-55N`):**
  - Total Physical RAM: `8,121,712 KB` (~`7.75 GiB`), free at check: `1,949,268 KB` (~`1.86 GiB`).
  - Pagefile: `C:\pagefile.sys` (`AutomaticManagedPagefile = True`), Allocated `22,008 MB` (`22,537,104 KB`), Current usage `329 MB`, Peak observed `7,922 MB`.
  - Virtual Commit Total: `30,658,816 KB` (`21,311,208 KB` free).

| Path / Map | Disk Usage | File Count |
|---|---:|---:|
| `.git` (includes `.git\lfs\objects`: `1.06 GiB` / `12,385` files) | `1.07 GiB` (`1,149,601,175 B`) | `12,440` |
| `Content` | `0.65 GiB` (`701,401,909 B`) | `11,981` |
| `Saved` | `0.42 GiB` (`446,081,727 B`) | `701` |
| `Intermediate` | `0.30 GiB` (`325,063,385 B`) | `11` |
| `WorldData` (before Stage 5F DEM/derived) | `0.30 GiB` (`317,338,184 B`) | `482` |
| `Docs` | `0.12 GiB` (`124,270,608 B`) | `237` |
| `DerivedDataCache` + `Config` | `0.002 GiB` (`2,052,637 B`) | `14` |
| **Total Project Tree** | **`2.86 GiB` (`3,065,814,077 B`)** | — |

### Existing World Partition Map Footprints
- `L_TN_KalrayanHills` (`28.22 km`): `133.90 MB` (`4,448` ExternalActors)
- `L_TN_WesternGhats` (`20.16 km`): `87.08 MB` (`458` ExternalActors)
- `L_TN_Anamalai` (`8.06 km`): `86.15 MB` (`2,306` ExternalActors)
- `L_TN_KolliHills` (`8.06 km`): `80.08 MB` (`2,554` ExternalActors)
- `L_TN_Pachaimalai` (`8.06 km`): `78.05 MB` (`1,449` ExternalActors)
- `L_TN_TestRegion_Nilgiris` (`8.06 km`): `70.12 MB` (`243` ExternalActors)
- `L_WhisperingWilds` (startup map): `0.09 MB` (`0` ExternalActors)

**Storage Budget Decision:** **PASSED.** Stage 5F requires ~`0.45–0.65 GiB` total across the `40.90 MiB` Copernicus tile, `13.0 MiB` derived heightmaps, ~`140–180 MiB` World Partition `L_TN_JavadiHills` content/ExternalActors, and mirrored Git LFS objects — well within `D:`'s `24.98 GiB` free headroom (leaving `> 24 GiB` buffer for UE saves & `22 GB` `C:\pagefile.sys` intact).

---

## 3. Source Copernicus DEM Tile Acquisition & Provenance
- **File:** `D:\TheWhisperingWilds\WorldData\DEM\Copernicus_DSM_COG_10_N12_00_E078_00_DEM.tif`
- **Source URL:** `https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N12_00_E078_00_DEM/Copernicus_DSM_COG_10_N12_00_E078_00_DEM.tif`
- **Product Classification & Licence:** **Copernicus DEM GLO-30 DSM (Digital Surface Model)** (`COP-DEM_GLO-30-DGED`) — **not** a bare-earth DTM. Elevation values represent the reflective surface and may include forest canopy, buildings, and infrastructure. Free worldwide royalty-free use with attribution to ESA / European Commission (`(c) DLR e.V. 2010-2014 and (c) Airbus DS Geo GmbH 2014-2018`).
- **Size:** `42,883,371 B` (~`40.90 MiB`)
- **SHA-256:** `11A678A641238CC970C93C6A0264F3C627C697123F904DC622004F5F672E5E8F`
- **TIFF Raster Metadata:** `3600 × 3600` pixels, `float32`, `Horizontal CRS = EPSG:4326` (`WGS 84`), resolution `0.0002777777777777778°` (~`30 m`), `NODATA = None`, `tiled = True`, `masked = 0`, `nan = 0`.
- **Grid Definition & Geotransform:** Point-oriented raster (`AREA_OR_POINT = 'Point'` / `RasterPixelIsPoint`). Pixel coordinates locate pixel centres; GDAL/rasterio exposes `Affine(0.0002777777777777778, 0.0, 77.99986111111112, 0.0, -0.0002777777777777778, 13.00013888888889)` (upper-left corner shifted by `±0.5 px` so pixel `(0, 0)` centre lies cleanly on `(13.000000° N, 78.000000° E)`).
- **Vertical Reference:** **`EGM2008` / `EPSG:3855`** orthometric geoid height (per Copernicus DEM Product Handbook; no unsupported vertical datum conversion or offset applied).
- **Tile Geographic Bounds (`EPSG:4326`):** `lon [77.999861, 78.999861] E`, `lat [12.000139, 13.000139] N`.
- **Tile Elevation Range:** `min = 128.17 m`, `max = 1338.85 m` (Yelagiri massif west of Javadi subregion at `12.59972° N, 78.66583° E`), `mean = 508.04 m`.

---

## 4. Processing Modification Rationale, Regression & Derived Outputs

### Script Modification Rationale & Regression Check (`WorldData/Scripts/build_region_heightmap.py`)
`build_region_heightmap.py` executes presets strictly from its internal `PRESETS` list via `--preset <REGION_ID>`. After testing `build_heightmap()` separately in `scratch/javadi_test/`, the `TN_JAVADI` entry (`13` lines) was appended to `PRESETS`. Regression check against `HEAD` verified `REGRESSION_PRESETS_IDENTICAL = True` across all `6` prior presets (`TN_WESTERN_GHATS`, `TN_ANAMALAI`, `TN_KOLLI_HILLS`, `TN_AGASTHYAMALAI`, `TN_PACHAIMALAI`, `TN_KALRAYAN`), and all existing `*_metadata.json` files remain untouched. Pre-existing `DEFAULT_DEM_DIR` / `DEFAULT_OUT_DIR` defaults (`D:\TheWhisperingWilds\WorldData\...`) remain on lines `31–32`; `TN_JAVADI` introduces no new hardcoded user-home paths.

### Derived Files (`WorldData/Derived/` — **Javadi Hills Playable Subregion**)
- **Subregion Scope (`28.224 km × 28.224 km`):** This window represents the selected **Javadi Hills playable subregion** (center `12.5500° N, 78.8600° E`; bounds `lon [78.730127, 78.989873] E`, `lat [12.422375, 12.677625] N`, `INSIDE_TILE = True`, `WIN_MASKED = 0`, `0` NaN) and does **not** span the entire `~80 km × 32 km` range.
- **Resampling, Lossless Packing & Scale:** Cubic `2017 × 2017` vertices (`14.0 m/quad`, `actor_scale_xy = 1400.0`, `actor_scale_z = 186.6966`, `actor_location_z_m = 686.17`, `vertical_precision = 0.01459 m`). Packed RGBA round-trip check against `height16` returned **`max_abs_diff = 0`** (`B = 0`, `A = 255`).
- **Derived Checksums:**
  - `Javadi_EasternGhats_28km_2017x2017_height16.png`: `5,511,434 B`, SHA-256 `08E310EA101479FE8D020C841BAE0586FDF306CBCBE7C9E14278CEEA7C00B660` (`filter: lfs`)
  - `Javadi_EasternGhats_28km_2017x2017_packed_rgba.png`: `6,431,554 B`, SHA-256 `7282345AF8866483C0B035E91B9DD2F7D6D8BBE0CD622753FD7A438FCF92E562` (`filter: lfs`)
  - `Javadi_EasternGhats_28km_2017x2017_hillshade.png`: `1,740,510 B`, SHA-256 `6611BA42FF845BD4181AF8FDA4DCD21F7B58F93676FE3D49CA405059156EDCCA` (`filter: lfs`)
  - `Javadi_EasternGhats_28km_2017x2017_metadata.json`: `3,192 B`, SHA-256 `D038ED452B7FE7C8B2AA06EE946FB34FA9660087CF18431F72970BD077C29272` (`filter: unspecified` text)

---

## 5. Elevation, Landmark QA & Drainage Verification

### Window Statistics & Quadrant Bounds
- **Overall Subregion DSM Relief:** `min = 208.23 m`, `max = 1164.11 m`, `relief = 955.89 m`, `mean = 629.53 m`, `max_slope = 69.39°`, `p95_slope = 30.28°`.
- **Quadrants (`height16` -> `m`):**
  - `NW`: `397.18–965.68 m` (mean `577.97 m`) · `NE`: `389.55–984.08 m` (mean `699.29 m`)
  - `SW`: `341.85–1164.11 m` (mean `708.72 m`) · `SE`: `208.23–1124.32 m` (mean `532.19 m`)

### Verified Landmarks, Raster Samples & QA Decisions

| Feature / Raster Label | Lat / Lon (`EPSG:4326`) | Source Pixel `(row, col)` / Exact `(row_f, col_f)` | Raw DSM (`ds.index` / bilinear) | Derived `h16` Sample | QA Notes & Status |
|---|---|---|---|---:|---|
| **`Kavalur_VBO_Exact`** (`12°34′29.56″ N, 78°49′13.24″ E`) | `12.574878° N, 78.820344° E` | `(1530, 2953)` / `(1530.940, 2953.740)` | `702.52 m` / `705.04 m` (`704.09 m` at `12.5748, 78.8205`) | `704.79–706.85 m` | Inside subregion; IIA approx. `12°34′ N, 78°50′ E` (`~750 m`) falls `~1.68 km` SE in a `595.61 m` hollow; campus `1 km` peaks at `727.03 m`. |
| **`Jamunamarathur`** (`12°35′50″ N, 78°53′16″ E`) | `12.597222° N, 78.887778° E` | `(1450, 3196)` / exact `(1450.500, 3196.500)` center | `703.47 m` / `703.10 m` | `703.42 m` | Inside subregion (`1 km`: `676.61–756.66 m`, `2 km`: `633.83–776.79 m`). Published `780–857 m` is a wider locality/ridge estimate, not this `30 m` centre cell. |
| **`Komutteri_Lake`** | `12.599100° N, 78.884900° E` | `(1443, 3186)` / `(1443.740, 3186.140)` | `694.99 m` / `697.90 m` | `693.05 m` | Inside subregion (`500 m`: `679.62–716.08 m`). |
| **`Beemanmadavu_Falls`** | `12.606840° N, 78.866910° E` | `(1415, 3121)` / `(1415.876, 3121.376)` | `635.37 m` / `644.19 m` | `638.88 m` | Inside subregion (`1 km` gorge drop `543.07–727.21 m`). |
| **`Candidate_SW_HighPoint`** | `12.495280° N, 78.748610° E` | `(1817, 2695)` / `(1817.492, 2695.496)` | `1,163.80 m` / `1,157.39 m` | `1,164.12 m` | **Neutral raster label (NOT Melpattu).** Window DSM peak inside SW crest; not claimed as a surveyed summit. |
| **`Melpattu` (`geographic.org` / `WII` ref)** | `12.424500° N, 78.811000° E` *(unverified gazetteer)* | `(2072, 2920)` / `(2072.300, 2920.100)` | `931.92 m` / `931.20 m` | `929.97 m` | **UNRESOLVED.** WII reports Melpattu/Thenmalai `~1,045 m`; `1 km` radius here reaches `1,044.46 m`, but exact surveyed summit point is not independently confirmed. |
| **`Amirthi_Falls_Corridor`** | `~12.7500° N, 79.0833° E` | `OUT_OF_TILE` | — | `OUT_OF_TILE` | **Offsite East (> 79° E)** outside selected subregion and `N12_00_E078_00`. |

### Empirical Watershed & Hillshade Visual Check
- **Visual Inspection (`Javadi_EasternGhats_28km_2017x2017_hillshade.png`):** Crisp NNE–SSW central structural rift valley dividing the western Kavalur–SW Peak massif from the Jamunamarathur–Komutteri plateau, flanked in the southeast by a sharp Eastern Ghats escarpment dropping cleanly onto the lower foothill plain (`208.23 m`). Zero seams or missing data on all `4` perimeter edges (`EDGE_MAX_DU16 = [743, 886, 618, 758]` along natural cliff relief only).
- **Verified Rift Saddle & Drainage Corridors (For Stage 5F Checkpoint 4):**
  - **Central Structural Divide (`row 700–1000`, `474–487 m`):** North of `~12.57° N` the rift floor drops **NNE** to `389.56 m` (`row=0, col=1057`, `12.6776° N, 78.8663° E`) and **NW** toward **Agaram/Alangayam** (`421.83 m` at `12.6771° N, 78.8055° E`).
  - South of `~12.55° N`, the rift slopes **SSW** toward **Pambar / Chengam** (`341.85 m` at `12.4234° N, 78.7743° E`).
  - Eastern and SE plateau scarps drain into incised valleys descending onto the **`208.23 m` Upper Cheyyar / Polur foothills plain** (`12.4224° N, 78.9899° E`).
