# Stage 5F — Checkpoint 1 Closeout Report (`Javadi Hills`)

**Closeout Verdict:** `COMPLETE — STOPPED BEFORE CHECKPOINT 2 (NO UNREAL ASSETS MODIFIED)`

---

## 1. Repository Baseline & Integrity
- **Branch:** `stage5f-javadi-hills`
- **Verified Parent Baseline (`HEAD`):** `d52e5286e4af82205b1aa82f826d99e305d17c8b` (`Complete Stage 5E Kalrayan Hills open world expansion`; unchanged, no commit/amend/reset/clean performed).
- **Remotes:** `0` (`git remote -v` empty; nothing pushed).
- **Unreal `.uasset` / `.umap` Confirmation:** **Zero** `.uasset` or `.umap` files created, opened, or modified (`STAGED = 0`, `MOD = WorldData/Scripts/build_region_heightmap.py` only).
- **Preserved Legacy Files (`96`):** Untouched and untracked (`Content/Python/init_unreal.py`, `Docs/World/TAMILINADU_WORLD_DESIGN.md`, and `94` legacy PNG screenshots under `Docs/World/Screenshots/`).

---

## 2. Copernicus DEM Provenance & DSM Classification
- **Product:** **Copernicus DEM GLO-30 DSM (Digital Surface Model)** (`COP-DEM_GLO-30-DGED`, 2021 AWS Open Data release) — **not** a bare-earth DTM; heights capture canopy, buildings, and surface structures atop terrain.
- **Licence & Attribution:** Royalty-free with attribution: `(c) DLR e.V. 2010-2014 and (c) Airbus DS Geo GmbH 2014-2018, provided under COPERNICUS by the European Union and ESA.`
- **File Path:** `D:\TheWhisperingWilds\WorldData\DEM\Copernicus_DSM_COG_10_N12_00_E078_00_DEM.tif`
- **Source URL:** `https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N12_00_E078_00_DEM/Copernicus_DSM_COG_10_N12_00_E078_00_DEM.tif`
- **File Size / Complete SHA-256:** `42,883,371 B` / `11A678A641238CC970C93C6A0264F3C627C697123F904DC622004F5F672E5E8F`
- **Horizontal CRS:** `EPSG:4326` (`WGS 84`, angular units in degrees).
- **Vertical Reference:** **`EGM2008` / `EPSG:3855`** orthometric geoid height (no unsupported vertical offset or datum conversion applied).
- **Raster Geometry & Resolution:** `3600 × 3600` pixels, `float32`, `tiled = True`, `NODATA = None` (`0` masked, `0` NaN), resolution `0.0002777777777777778°` (~`30 m`), point-oriented grid (`AREA_OR_POINT = 'Point'` / `RasterPixelIsPoint`; `Affine(0.0002777777777777778, 0.0, 77.99986111111112, 0.0, -0.0002777777777777778, 13.00013888888889)`).
- **Tile Coverage & Relief:** `lon [77.999861, 78.999861] E`, `lat [12.000139, 13.000139] N`; `min = 128.17 m`, `max = 1338.85 m`, `mean = 508.04 m`.

---

## 3. Selected Geographic Coverage (`Javadi Hills Playable Subregion`)
- **Classification:** The `28.224 km × 28.224 km` window is explicitly scoped as the selected **Javadi Hills playable subregion** (it does **not** cover the entire ~`80 km × 32 km` mountain range).
- **Subregion Center & Bounds:** Center `12.5500° N, 78.8600° E` -> bounds `lon [78.730127, 78.989873] E`, `lat [12.422375, 12.677625] N` (`INSIDE_TILE = True`, `WIN_MASKED = 0`).
- **Subregion DSM Relief:** `min = 208.23 m`, `max = 1164.11 m`, `relief = 955.89 m`, `mean = 629.53 m`, `max_slope = 69.39°`, `p95_slope = 30.28°`.
- **Offsite Classification:** **Amirthi Falls** (`~12.7500° N, 79.0833° E`) lies east of `79.0° E` (`OUT_OF_TILE`) and remains explicitly offsite under this playable subregion boundary.

---

## 4. Landmark Coordinate, Elevation & Sampling QA

- **Raster Indexing & Geotransform Verification:** Verified `ds.index(lon, lat)` and `(~ds.transform) * (lon, lat)` on exact `(lon, lat)` order. Because GDAL/rasterio encodes `RasterPixelIsPoint` by offsetting the dataset UL corner `-0.5 px` (`77.999861° E, 13.000139° N`), pixel centres lie exactly on integer grid points (`e.g., 12.597222° N, 78.887778° E -> row_f=1450.500, col_f=3196.500`). Zero half-pixel shift bug exists in `build_region_heightmap.py`.
- **Kavalur Observatory (`VBO`):**
  - Official IIA summary page gives rounded `12°34′ N, 78°50′ E` (`12.566667° N, 78.833333° E`) and `~750 m` (Wikipedia notes `~725 m`). At `12.566667° N, 78.833333° E`, Copernicus DSM reads `595.61 m` (`1.68 km` SE in an adjacent hollow).
  - At the precise Vainu Bappu Observatory site (`12°34′29.56″ N, 78°49′13.24″ E` = `12.574878° N, 78.820344° E`), `tif_row_f = 1530.940, col_f = 2953.740`: `ds.index` = `(1530, 2953)` (`702.52 m`), nearest centre `(1531, 2954)` / `(12.5748, 78.8205)` = `704.09 m`, bilinear = `705.04 m`, derived `height16` = `704.79–706.85 m`, and `1 km` radius peaks at `727.03 m`. The `~20–45 m` delta vs `~725–750 m` reflects rounded IIA campus/dome altitude vs a `30 m` Copernicus DSM cell; **no artificial offset applied**.
- **Jamunamarathur (`12°35′50″ N, 78°53′16″ E` = `12.597222° N, 78.887778° E`):**
  - Raw pixel centre `(1450, 3196)` reads `703.47 m` (`bilinear = 703.10 m`, derived `height16 = 703.42 m`), with `500 m` = `685.03–720.64 m`, `1 km` = `676.61–756.66 m`, `2 km` = `633.83–776.79 m`. Published `780–857 m` represents a general town/plateau locality estimate across surrounding higher ridges rather than this single `30 m` intersection pixel; retained unmodified.
- **Melpattu Decision & Evidence:**
  - The prior label `Melpattu_Sector_Est` at `12.49528° N, 78.74861° E` (`1,163.80 m` raw DSM / `1,164.12 m` `height16` max) is **renamed to `Candidate_SW_HighPoint`** (measured raster high point only — **not** claimed as a surveyed Melpattu summit).
  - The Wildlife Institute of India (`WII`) Javvadhu Hills report identifies Melpattu on the Thenmalai hills at `~1,045 m`; secondary gazetteer `geographic.org` lists Melpattu (`Chengam taluk`) at `12.4245° N, 78.8110° E` (`~10.4 km` SE of `Candidate_SW_HighPoint`), where Copernicus DSM samples `931.92 m` and rises to **`1,044.46 m`** within `1 km` (`834.81–1,044.46 m`). The `1,338.85 m` broader tile maximum (`12.59972° N, 78.66583° E`) lies outside our `78.7301° E` boundary on the Yelagiri massif.
  - **Status:** Linking Melpattu / Thenmalai `~1,045 m` to a single verified summit coordinate remains **UNRESOLVED**.

---

## 5. Heightmap Script, Round-Trip & Regression Verification
- **Diff Reviewed (`WorldData/Scripts/build_region_heightmap.py`):** Only `1` addition (`13`-line `TN_JAVADI` dict appended to `PRESETS`, `center_lat=12.5500, center_lon=78.8600, side_m=28224.0, res=2017`). Pre-existing `DEFAULT_DEM_DIR` / `DEFAULT_OUT_DIR` paths on lines `31–32` untouched; no user-home paths added.
- **Regression Check:** `REGRESSION_PRESETS_IDENTICAL = True` (`6` HEAD presets bit-for-bit identical to `PRESETS[:-1]`; existing derived `*_metadata.json` files unchanged and validated).
- **Round-Trip Verification:** `Javadi_EasternGhats_28km_2017x2017_packed_rgba.png` reconstructs `height16.png` bit-exactly (`max_abs_diff = 0`, `B = 0`, `A = 255`); UE transform `scale_xy = 1400.0`, `scale_z = 186.6966`, `actor_location_z_m = 686.17`, `vertical_precision = 0.01459 m`.
- **Complete Output Checksums (`WorldData/Derived/`):**
  - `Javadi_EasternGhats_28km_2017x2017_height16.png` (`5,511,434 B`): `08E310EA101479FE8D020C841BAE0586FDF306CBCBE7C9E14278CEEA7C00B660`
  - `Javadi_EasternGhats_28km_2017x2017_packed_rgba.png` (`6,431,554 B`): `7282345AF8866483C0B035E91B9DD2F7D6D8BBE0CD622753FD7A438FCF92E562`
  - `Javadi_EasternGhats_28km_2017x2017_hillshade.png` (`1,740,510 B`): `6611BA42FF845BD4181AF8FDA4DCD21F7B58F93676FE3D49CA405059156EDCCA`
  - `Javadi_EasternGhats_28km_2017x2017_metadata.json` (`3,192 B`): `D038ED452B7FE7C8B2AA06EE946FB34FA9660087CF18431F72970BD077C29272`

---

## 6. Git, LFS & File Inventory

- **`git diff --check`:** Passed (`exit 0`). **`git lfs fsck`:** Passed (`Git LFS fsck OK`). **`git lfs status`:** `0` staged/unstaged objects (nothing staged or committed).
- **`git check-attr filter` & LFS Decision:** Existing [.gitattributes](file:///D:/TheWhisperingWilds/.gitattributes) rules already map `*.tif` and `*.png` to `filter: lfs` (matching all `4` tracked `WorldData/DEM/*.tif` tiles in HEAD). **Decision:** Keep existing `.gitattributes` rules; store `Copernicus_DSM_COG_10_N12_00_E078_00_DEM.tif` and the `3` derived PNGs via existing LFS patterns without adding broad LFS rules.

| Category | Exact Paths | Tracking / LFS Plan |
|---|---|---|
| **Expected Stage 5F Modified (`1`)** | `WorldData/Scripts/build_region_heightmap.py` | Git text (`filter: unspecified`) |
| **Expected Stage 5F New Binary (`4`)** | `WorldData/DEM/Copernicus_DSM_COG_10_N12_00_E078_00_DEM.tif`<br>`WorldData/Derived/Javadi_EasternGhats_28km_2017x2017_height16.png`<br>`WorldData/Derived/Javadi_EasternGhats_28km_2017x2017_packed_rgba.png`<br>`WorldData/Derived/Javadi_EasternGhats_28km_2017x2017_hillshade.png` | Git LFS (`filter: lfs` via existing `*.tif`/`*.png`) |
| **Expected Stage 5F New Text (`6`)** | `WorldData/Derived/Javadi_EasternGhats_28km_2017x2017_metadata.json`<br>`Docs/World/Stage5F/STAGE5F_BASELINE_AUDIT.md`<br>`Docs/World/Stage5F/JAVADI_HILLS_GEOGRAPHIC_MANIFEST.md`<br>`Docs/World/Stage5F/JAVADI_HILLS_ASSET_REGISTER_AND_BUDGET.md`<br>`Docs/World/Stage5F/STAGE5F_DEM_VALIDATION.md`<br>`Docs/World/Stage5F/STAGE5F_CHECKPOINT1_CLOSEOUT.md` | Git text (`filter: unspecified`) |
| **Intentionally Excluded Legacy (`96`)** | `Content/Python/init_unreal.py`, `Docs/World/TAMILINADU_WORLD_DESIGN.md`, `94` legacy non-`s5*` PNGs in `Docs/World/Screenshots/` | Preserved untracked (never stage/delete) |
| **Generated Python Cache (`1` unexpected/cache)** | `WorldData/Scripts/__pycache__/build_region_heightmap.cpython-311.pyc` | Generated during Python import; exclude from future staging (not deleted during read-only closeout) |

---

## 7. Unresolved Questions (Clearly Marked)
1. **Melpattu / Thenmalai Exact Surveyed Summit Coordinate:** Remains **UNRESOLVED** across conflicting sources (`~1,045 m` WII Thenmalai vs `12.4245° N, 78.8110° E` `geographic.org` where `1 km` peaks at `1,044.46 m` vs `1,163.80 m` DSM sample `Candidate_SW_HighPoint` at `12.49528° N, 78.74861° E`).
2. **Kavalur & Jamunamarathur Campus/Settlement Datum Offset:** Exact reason for IIA (`~750 m`) / Wikipedia (`~725 m` VBO, `780–857 m` Jamunamarathur) vs `~703–705 m` Copernicus DSM cell samples at those nominal coordinates remains **UNRESOLVED** without field GPS/bench-mark survey sheets (raw DSM values retained unmodified).
3. **Checkpoint 2 Scope Options:** Whether to remain on Single-Tile Option A (`N12_00_E078_00`, Amirthi offsite east) or extend `build_region_heightmap.py` for multi-tile merge (`N12_00_E078_00` + `N12_00_E079_00`) prior to Checkpoint 2 route/terrain planning awaits review.
