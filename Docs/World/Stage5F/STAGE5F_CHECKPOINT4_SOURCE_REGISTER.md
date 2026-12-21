# Stage 5F Checkpoint 4 — Geographic Source Register

**Date:** `2026-12-21`
**Region:** Javadi Hills (`L_TN_JavadiHills`)
**Playable Bounds (EPSG:4326 / WGS84):** Lat `12.422375–12.677625° N`, Lon `78.730127–78.989873° E` (`28.224 × 28.224 km`, center `12.5500° N, 78.8600° E`)
**Machine-Readable Register:** `WorldData/Derived/javadi_geographic_source_register.json` (`109` entries)

---

## 1. Primary Datasets & Attribution

| Source | Dataset / Reference | Date / Edition | Licence / Attribution |
| --- | --- | --- | --- |
| OpenStreetMap (Overpass API) | `https://overpass-api.de/api/interpreter` (water + road queries within bbox) | `2026-12-21T01:58:15Z` | Map data (c) OpenStreetMap contributors, available under the Open Database Licence (ODbL). `https://www.openstreetmap.org/copyright` |
| Copernicus DEM GLO-30 DSM | `Copernicus_DSM_COG_10_N12_00_E078_00_DEM.tif` (`2017 × 2017` derived height16, EGM2008 / EPSG:3855) | `COP-DEM_GLO-30-DGED` | (c) DLR e.V. 2010–2014 and (c) Airbus DS Geo GmbH 2014–2018, provided under COPERNICUS by the European Union and ESA. |
| TN IAMWARM | Cheyyar sub-basin reference: `https://iamwarm.gov.in/` | Web ref `2026-12-21` | Regional watershed context |
| ISRO / NRSC Bhuvan WBIS | `https://bhuvan-wbis.nrsc.gov.in/` | Web ref `2026-12-21` | Waterbody cross-reference context |
| District & Reference Sources | `https://tiruvannamalai.nic.in/`, `https://en.wikipedia.org/wiki/Jawadhu_Hills`, `https://en.wikipedia.org/wiki/Jamunamarathur` | Web ref `2026-12-21` | Named landmark context |

*(Raw Overpass API JSON snapshots were kept outside the repository in session scratch storage during processing; the derived reproducible JSONs and overview PNG are committed under `WorldData/Derived/`.)*

---

## 2. Classification Breakdown (`109` Source Register Entries)

| Classification | Count | Meaning |
| --- | ---: | --- |
| `VERIFIED_OSM` | `103` | Geometry sourced directly from OpenStreetMap Overpass ways/nodes inside the playable bbox |
| `DEM_DERIVED_INFERRED` | `4` | Unnamed ephemeral drainage channels inferred via D8 flow accumulation on a `112 m` Copernicus DSM grid |
| `VERIFIED_LOCATION_DEM_CONTOUR` | `1` | Komutteri Lake (`12.5991° N, 78.8849° E`): verified landmark location, shoreline contoured from Copernicus DSM |
| `VERIFIED_LOCATION_POINT` | `1` | Bheemanmadavu Waterfalls / Beema Falls (`12.60684° N, 78.86691° E`): point reference linked to OSM approach road `way/274903443` (no invented waterfall geometry) |

**No fictional rivers, lakes, waterfalls, bridges, culverts, or settlements were invented.**

---

## 3. Verified & Derived Hydrology Entries

### 3.1 OSM Rivers (`4` ways, `33.31 km`)

| Name | OSM Way | Length (m) | Approx. Lat, Lon | Clipped at Edge | Origin | Confidence |
| --- | --- | ---: | --- | --- | --- | --- |
| `Cheyyāru` | `way/531561046` | `14,442.9` | `12.46381, 78.78100` | Yes | `VERIFIED_OSM` | HIGH |
| `Morjonai Ār` | `way/531561048` | `8,560.9` | `12.54492, 78.82421` | No | `VERIFIED_OSM` | HIGH |
| *(unnamed river)* | `way/985089300` | `5,604.2` | `12.44183, 78.75510` | Yes | `VERIFIED_OSM` | HIGH |
| `Madel Ār` | `way/531561047` | `4,706.5` | `12.52402, 78.83529` | No | `VERIFIED_OSM` | HIGH |

### 3.2 OSM Intermittent Streams (`11` ways, `59.10 km`)

| Name | OSM Way | Length (m) | Approx. Lat, Lon | Clipped at Edge | Origin |
| --- | --- | ---: | --- | --- | --- |
| `Mānjonai Ār` | `way/370675177` | `11,590.2` | `12.57297, 78.76314` | Yes | `VERIFIED_OSM` |
| `Periya Ār` | `way/531327827` | `11,211.7` | `12.60975, 78.88658` | No | `VERIFIED_OSM` |
| `Per Ār` | `way/529802092` | `7,297.8` | `12.65056, 78.97846` | Yes | `VERIFIED_OSM` |
| `Mamarathūr Ār` | `way/530882965` | `7,041.9` | `12.63957, 78.86265` | No | `VERIFIED_OSM` |
| `Selangu Ār` | `way/529802090` | `6,429.5` | `12.60299, 78.97492` | Yes | `VERIFIED_OSM` |
| *(unnamed stream)* | `way/531327823` | `6,190.7` | `12.62741, 78.90956` | No | `VERIFIED_OSM` |
| `Kovilmalai Ar` | `way/530882961` | `3,754.1` | `12.66847, 78.88228` | Yes | `VERIFIED_OSM` |
| `Sallapanam Ār` | `way/530878532` | `3,387.3` | `12.66956, 78.85778` | Yes | `VERIFIED_OSM` |
| *(unnamed stream)* | `way/530878531` | `1,980.7` | `12.65050, 78.84969` | No | `VERIFIED_OSM` |
| *(unnamed stream)* | `way/530878530` | `177.7` | `12.66055, 78.85124` | No | `VERIFIED_OSM` |
| *(unnamed stream)* | `way/370674450` | `34.1` | `12.50807, 78.73029` | Yes | `VERIFIED_OSM` |

### 3.3 DEM-Derived Ephemeral Drainage Channels (`4`, `18.21 km`)

| Label | Length (m) | Approx. Lat, Lon | Source | Confidence |
| --- | ---: | --- | --- | --- |
| `DEM_Inferred_Drainage_1` | `6,099.1` | `12.48011, 78.93627` | Copernicus GLO-30 DSM (D8 flow, `112 m` grid) | `INFERRED` |
| `DEM_Inferred_Drainage_2` | `4,208.5` | `12.50138, 78.92700` | Copernicus GLO-30 DSM (D8 flow, `112 m` grid) | `INFERRED` |
| `DEM_Inferred_Drainage_3` | `4,279.9` | `12.65939, 78.76620` | Copernicus GLO-30 DSM (D8 flow, `112 m` grid) | `INFERRED` |
| `DEM_Inferred_Drainage_4` | `3,617.8` | `12.54696, 78.75074` | Copernicus GLO-30 DSM (D8 flow, `112 m` grid) | `INFERRED` |

### 3.4 Waterbodies (`4` instantiated) & Hydro Structures (`8` OSM entries)

- **Waterbodies:**
  - `osm_water_387470791` *(unnamed lake)*: `3.39 ha`, `12.59139, 78.80878`, `VERIFIED_OSM`
  - `osm_water_387470792` *(unnamed lake)*: `8.63 ha`, `12.58429, 78.81275`, `VERIFIED_OSM`
  - `osm_water_531561049` *(unnamed lake, Alangayam/SW area)*: `15.88 ha`, `12.63095, 78.74544`, `VERIFIED_OSM`
  - `Komutteri Lake (Kolappan Lake)`: `8.50 ha`, `12.59910, 78.88490`, `VERIFIED_LOCATION_DEM_CONTOUR`
  - *(Note: OSM reservoir `way/985089299` lies outside/clipped past the southern edge and was excluded from mesh placement.)*
- **Hydro Structures (`3` ways spawned in UE + `5` node markers recorded in register):**
  - Ways: dam `way/383608646` (`25.6 m`), weir `way/383608647` (`38.1 m`), dam `way/383608648` (`25.5 m`)
  - Nodes: weirs `node/5154108342`, `node/5157804487`, `node/5170897904`, `node/5170898529`; dam `node/5170898285`

---

## 4. Major Roads, Bridges & Unverified Crossings

- **Major Roads (`8` OSM ways, `61.68 km`):**
  - `SH215` (*Polur – Jamunamarathur – Alangayam – Vaniyambadi Road*, `primary`): `way/22832189` (`18,888.7 m`), `way/173567289` (`16,914.3 m`), `way/531968594` (`3,906.6 m`), `way/246768764` (`2,542.5 m`)
  - `SH122` (*Abdullapuram – Asanampattu – Alangayam – Thirupathur Road*, `primary`): `way/370673442` (`8,572.2 m`), `way/370673424` (`3,752.9 m`), `way/532928941` (`553.4 m`)
  - `MDR642` (*N.C.Veeralore Road*, `secondary`): `way/307073672` (`6,546.0 m`)
- **Verified OSM Bridges (`24` `bridge=yes` ways instantiated):** `3` `primary` (`SH215` `531345106` `12.0 m`, `SH215` `531968590` `12.0 m`, `SH122` `532928940` `54.7 m`), `4` `tertiary`, `16` `unclassified`, `1` `residential`. Full coordinates and OSM IDs are stored in `WorldData/Derived/javadi_hydro_roads.json` and `javadi_geographic_source_register.json`.
- **Flagged Unverified Crossings (`8` intersections — NO fabricated bridges built):** `osm_local_307073658` & `osm_local_1311010381` (`DEM_Inferred_Drainage_1`), `osm_local_1353607664` & `osm_local_1353607687` (×2, `Mānjonai Ār`), `osm_local_1353607698` (`DEM_Inferred_Drainage_4`), `osm_local_1396198117` (`Per Ār` & `Selangu Ār`).
