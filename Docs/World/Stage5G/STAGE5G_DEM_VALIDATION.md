# Stage 5G Checkpoint 1 — Copernicus DEM Validation (`Shevaroy Hills / Yercaud`)

**Date:** `2026-12-21`
**Branch:** `stage5g-shevaroy-hills` (Parent: `9c5786f461b709b180cdab7f273c8981efb2a0aa`)
**Region Preset:** `TN_SHEVAROY` (`WorldData/Scripts/build_region_heightmap.py`)
**Proposed Map:** `/Game/TheWhisperingWilds/Maps/L_TN_ShevaroyHills` *(NOT created yet)*

---

## 1. Existing Source DEM Inspection (No Redownload)

| Property | Verified Value |
| --- | --- |
| File Path | `D:\TheWhisperingWilds\WorldData\DEM\Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif` |
| Product | `Copernicus DEM GLO-30 Public (COP-DEM_GLO-30-DGED)` |
| Surface Classification | **DSM (Digital Surface Model)** — includes canopy, buildings, and superstructures; **not** a bare-earth DTM |
| File Size | `44,046,827` bytes |
| SHA-256 | `DCC1E8C6820F73FE81BC9121F8C308CA6BDC289A338AD9BB9A6A69A540D7692A` |
| Horizontal CRS | `EPSG:4326` (WGS84) |
| Vertical Datum | `EGM2008` (`EPSG:3855`) |
| Grid Orientation Tag | `AREA_OR_POINT = Point` |
| Dimensions & Type | `3600 × 3600`, `float32`, `nodata = None` |
| Native Resolution | `0.0002777778°` (~`30 m`) |
| Tile Bounds | `77.999861° E – 78.999861° E`, `11.000139° N – 12.000139° N` |
| Source URL | `https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N11_00_E078_00_DEM/Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif` |
| Licence / Attribution | Free, worldwide, royalty-free w/ attribution: `(c) DLR e.V. 2010-2014 and (c) Airbus DS Geo GmbH 2014-2018, provided under COPERNICUS by the European Union and ESA.` |
| Tile Sharing | Same verified tile reused by Stages `5C` (Kolli Hills), `5D` (Pachaimalai), and `5E` (Kalrayan Hills) |

---

## 2. Approved Playable Window Containment & Integrity

- **Approved Extent:** **`20.160 km × 20.160 km`** *(Manjavadi Pass intentionally excluded; boundary not enlarged)*
- **Center:** `11.7950° N, 78.2200° E`
- **Requested / Crop Bounds (`EPSG:4326`):** `78.127497° E – 78.312503° E`, `11.703839° N – 11.886161° N`
- **Containment:** Fully inside `N11_00_E078_00` (`13.91 km` east of west edge `78.00° E`; `12.60 km` south of north edge `12.00° N`; `29.75 km` clear west of Stage 5E Kalrayan `78.58548° E`)
- **NoData / Masked / NaN:** `masked = 0`, `nan = 0` (`boundless=False` verified in audit; `0` invalid samples in `build_region_heightmap.py`)

---

## 3. Elevation, Slope, Vertical Transform & Lossless Verification

| Metric | Value |
| --- | --- |
| Output Resolution | `2017 × 2017` vertices (`2016 × 2016` quads) |
| Resampling | `cubic` (`rasterio 1.4.4 / numpy 2.4.6`) |
| Orientation | North-up (row `0` = north) |
| Horizontal Quad Size | **`10.000 m`** (`actor_scale_xy = 1000.0`) |
| Elevation Min / Max / Mean | `305.09 m` / `1,641.90 m` / `784.01 m` |
| Total Vertical Relief | `1,336.81 m` |
| Slope (`p95` / `max`) | `33.98°` / `66.43°` |
| `actor_scale_z` (`100 * relief / 512`) | **`261.0960`** |
| `actor_location_z_m` (`(min+max)/2`) | **`973.491 m`** (`97,349.1 cm`) |
| 16-bit Vertical Precision | `0.02040 m` (`2.04 cm`) |
| Quadrants (min / max / mean m) | `NW`: `326.59 / 1,627.81 / 801.10` · `NE`: `484.21 / 1,641.90 / 1,115.93`<br>`SW`: `305.09 / 1,469.52 / 559.76` · `SE`: `309.86 / 1,477.26 / 659.38` |

### Edge & Boundary Seam Check (Official `height16.png` Decoded)
| Edge | Min (m) | Max (m) | Mean (m) | Max Along-Edge Step (m) | Outer 1-px Jump (m) |
| --- | ---: | ---: | ---: | ---: | ---: |
| North (`row 0`) | `370.5` | `1,346.7` | `803.2` | `9.87` | `8.59` |
| South (`row 2016`) | `305.1` | `481.2` | `344.9` | `7.75` | `6.94` |
| West (`col 0`) | `315.3` | `417.2` | `350.4` | `4.88` | `7.02` |
| East (`col 2016`) | `381.4` | `1,194.4` | `742.1` | `9.77` | `7.81` |

*Zero padding cliffs or tile seams.*

---

## 4. Scratch-First Test & Official Derived Outputs (`SHA-256` Verified)

Generated first in scratch (`shevaroy_hm_test/`), verified `LOSSLESS_MATCH = True` (`(R<<8)|G == height16` for `100%` of pixels, `B = 0`, `A = 255`, `I;16 uint16` mode, `L` hillshade `90–254`), then generated officially into `WorldData/Derived/` with **exact matching SHA-256 checksums**:

| File (`WorldData/Derived/`) | Size (B) | SHA-256 |
| --- | ---: | --- |
| `Shevaroy_EasternGhats_20km_2017x2017_height16.png` | `5,126,250` | `8E212C9D2DAA950F8D378B9352A694E8478C08809000C7E8D621C7DBD2400C98` |
| `Shevaroy_EasternGhats_20km_2017x2017_packed_rgba.png` | `5,877,781` | `A0D125C5EC8A333254A3355DBFF3A2F8878C00D06BBB4EF6C10580ED6CFC852` |
| `Shevaroy_EasternGhats_20km_2017x2017_hillshade.png` | `1,559,544` | `C9B1E6FECD9994D8747EA1181D1455DBAFE685AE1592369B608C0665FA618765` |
| `Shevaroy_EasternGhats_20km_2017x2017_metadata.json` | `3,210` | `C746259FD66DFC182958C922120241350946B41420F0A50D2754442596D1D79B` |

*All `7` prior presets in `build_region_heightmap.py` (`TN_WESTERN_GHATS`, `TN_ANAMALAI`, `TN_KOLLI_HILLS`, `TN_AGASTHYAMALAI`, `TN_PACHAIMALAI`, `TN_KALRAYAN`, `TN_JAVADI`) were preserved untouched; `TN_SHEVAROY` was appended as preset `#8`.*
