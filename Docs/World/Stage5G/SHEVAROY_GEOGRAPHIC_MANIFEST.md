# Stage 5G Checkpoint 1 — Shevaroy Hills Geographic Manifest

**Date:** `2026-12-21`
**Region ID:** `TN_SHEVAROY` (`சேர்வராயன் மலை / ஏற்காடு`)
**Bounds (`20.160 km`):** `11.703839°–11.886161° N`, `78.127497°–78.312503° E`
**OSM Snapshot Base:** `2026-12-21T15:18:08Z` (`https://overpass-api.de/api/interpreter`, Nominatim & OSM API `v0.6`, **ODbL** — `© OpenStreetMap contributors`)

---

## 1. Classification Key
- **`REAL`:** Verified real-world feature corroborated by OpenStreetMap ID/timestamp, authoritative institution, or multi-source agreement **and** consistent with `N11_00_E078_00` DEM topography.
- **`APPROX-REAL`:** Real named place with credible secondary coordinates, awaiting exact OSM/Survey of India polygon verification before Checkpoint 4/5 placement.
- **`DEM_DERIVED_INFERRED`:** Ridge extremum, saddle, or drainage path computed from `Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif` without claiming it is an official named river or surveyed summit.
- **`FICTIONAL`:** Future gameplay outposts, styled vernacular buildings, trails, or mission hubs (none created yet).

---

## 2. Verified & Resolved Landmark Register (Cross-Checked on `N11_E078` DEM)

| Feature | Class | Source & ID / Timestamp | Lat, Lon (`WGS84`) | DEM Point (m) | 600 m Box Relief (m) | Resolution / Notes |
| --- | --- | --- | --- | ---: | ---: | --- |
| **Yercaud (Town)** | `REAL` | OSM `node/245598638` (`place=town`) | `11.78521, 78.20754` | `1,357.64` | `48.9` (`1,340.7–1,389.6`) | Primary hill-station hub |
| **Yercaud Bus Stand** | `REAL` | OSM `node/354952665` | `11.77677, 78.20913` | `1,412.27` | `99.9` (`1,362.9–1,462.8`) | Upper southern town bench |
| **Yercaud Lake** | `REAL` | OSM `relation/3458277` (`natural=water`, `water=lake`, `ts=2017-03-25T07:28:09Z`) | **`11.78327, 78.21047`** | **`1,347.00`** | `55.2` (`1,333.0–1,388.2`) | **Resolved!** Supersedes rejected Wikipedia `11.7794, 78.2034` (`1,422.07 m`, ~`850 m` SW on ridge) |
| **Kiliyur (Killiyur) Falls** | `REAL` | OSM `node/6881503985` (`name:en='Kiliyur Falls'`, `waterway=waterfall`, `ts=2019-10-15T11:55:00Z`) | **`11.79060, 78.19709`** | **`1,280.86`** | **`254.2`** (`1,142.1–1,396.3`) | **Resolved!** Directly NW downstream of Yercaud Lake (`1,347 m`)! Supersedes rejected Wikipedia `11.7667, 78.2333` (`1,329.25 m`, ~`4.7 km` SE near Pagoda Pt) & prior `11.7612, 78.2125` approx |
| **Lady's Seat** | `REAL` | OSM `way/278149398` (`tourism=viewpoint`) | `11.77049, 78.19808` | `1,371.79` | `248.3` (`1,180.3–1,428.6`) | Dramatic SW cliff rim overlooking `SH-188` |
| **Pagoda Point** | `REAL` | OSM `way/278156043` (`tourism=viewpoint`) | `11.76632, 78.23903` | `1,365.88` | `152.0` (`1,222.0–1,374.0`) | SE escarpment viewpoint |
| **Anna Park** | `REAL` | OSM `way/381681331` (`leisure=park`) | `11.78470, 78.21155` | `1,355.85` | `75.4` (`1,314.6–1,390.0`) | Adjacent NE bank of Yercaud Lake |
| **Rose Garden** | `REAL` | OSM `way/1328608907` (`leisure=park`) | `11.77402, 78.20115` | `1,425.42` | `137.9` (`1,307.4–1,445.3`) | Near Lady's Seat road |
| **Silk Farm** | `REAL` | OSM `way/1328608908` (`leisure=park`) | `11.77318, 78.20021` | `1,414.52` | `142.4` (`1,301.8–1,444.2`) | Adjacent to Rose Garden |
| **National Orchidarium (BSI NOEG)** | `REAL` | BGCI registry (`18.4 ha`, est. `1963`, BSI Southern Circle) | **`11.77479, 78.20970`** | `1,420.03` | `87.9` (`1,374.9–1,462.8`) | Distinct scientific facility ~`2.9 km` S of Botanical Garden public section; verify exact fence polygon in C5 |
| **Botanical Garden (Public/Themed)** | `APPROX-REAL` | Wikimapia / Wikimedia Commons (`11°48'01"N, 78°12'52"E`) | **`11.80060, 78.21440`** | `1,435.72` | `159.7` (`1,322.4–1,482.1`) | Distinct from BSI Orchidarium in coordinates; verify exact boundary polygon in OSM before C5 |
| **Servarayan / Shevaroy Temple** | `APPROX-REAL` | Geoview (`11°48'54"N, 78°13'04"E`) | **`11.81510, 78.21770`** | **`1,611.75`** | `169.2` (`1,458.7–1,627.9`) | Matches summit crest (~`1,620 m`). **Rejected** Wikipedia `11.83333, 78.26667` (`852.35 m`, east slope). Confirm exact OSM temple node in C5 |
| **Solaikaradu (Shevaroy Peak)** | `APPROX-REAL` | Geoview (`Solaikaradu`) | `11.83140, 78.23080` | `1,603.58` | `104.9` (`1,524.6–1,629.5`) | ~`560 m` east of DEM maximum pixel |
| **`DEM_Max_Pixel_Massif`** | `DEM_DERIVED_INFERRED` | `N11_00_E078_00` raster peak | `11.83097, 78.22569` | **`1,641.00`** | `131.0` (`1,510.0–1,641.0`) | `+21 m` above cited `1,620 m` peak (likely DSM canopy/mast/EGM2008 offset — **not** claimed as surveyed summit) |
| **Karadiyur View Point** | `APPROX-REAL` | Wikimedia Commons | `11.83875, 78.18961` | `1,186.41` | `276.2` (`921.4–1,197.6`) | Dramatic NW rim cliff |
| **Nagalur PHC** | `REAL` | OSM `node/7262595407` | `11.82428, 78.21259` | `1,366.83` | `152.5` (`1,298.1–1,450.6`) | Verified Nagalur plateau landmark (`MDR282` nearby) |
| **Kuppanur** | `REAL` | OSM `node/10153875436` (`place=village`) | `11.74278, 78.28452` | `374.57` | `14.7` (`368.9–383.6`) | SE foothill approach — **inside `20.160 km`!** |
| **Nagaramalai** | `REAL` | OSM `node/11468684023` (`natural=peak`) | `11.71127, 78.14346` | `538.07` | `140.3` (`422.9–563.2`) | SW foothill outlier peak |
| **Yercaud Hills (OSM peak)** | `REAL` | OSM `node/11468684024` (`natural=peak`) | `11.78837, 78.23954` | `1,429.93` | `146.3` (`1,287.4–1,433.7`) | Central-east plateau summit |

---

## 3. Verified Road Corridors Inside `20.160 km` (`OSM ref`)

- **`SH-188` Salem Junction – Yercaud Road (`primary`):** `way/1471525805`, `way/1230261745`, `way/28562322`, `way/278148907` — climbs SW escarpment through iconic hairpin switchbacks past Lady's Seat to Yercaud.
- **`SH-188` Yercaud – Kuppanur Road (`primary`):** `way/278159633` — eastern valley ghat descent connecting down toward Kuppanur (`11.74278, 78.28452`).
- **`MDR563` Yercaud Loop Road (`secondary`):** `way/32507019` (`11.83944, 78.23097`).
- **`MDR561` Yercaud – Vaniyar Road (`secondary`):** `way/962976989`, `way/1222679895`.
- **`MDR282` Nagalur – Puthur Road (`secondary`):** `way/964524151`.
- **`Yercaud–Pagoda Point Road` (`primary`/`secondary`):** `way/381686913`, `way/1455949374`, `way/1454368533`, `way/1454368532`, `way/278156046`.

---

## 4. Explicitly Unresolved / Unregistered / Excluded Features

- **`Kaveri Peak` — UNREGISTERED / UNRESOLVED:** Prior approximate coordinate (`11.8100, 78.2500`) samples **`949.97 m`** (eastern flank, NOT a peak). Do **not** register or place a peak POI until an authoritative Survey of India / OSM peak node is verified.
- **`Bear's Cave` — UNRESOLVED:** Located on private coffee estate land; no authoritative public pin verified in OSM.
- **`Kottachedu Teak Forest` — UNRESOLVED:** Documented northeast of Yercaud toward Vaniyar; exact forest-entry coordinate awaits full C4 OSM query.
- **Named River Centerlines (`Thirumanimutharu`, `Vaniyar`, `Vashishta Nadi`):** Exact vector centerlines inside `20.160 km` have not yet been pulled (`Overpass` returned `502` on the secondary waterway query). Do **not** label any DEM-derived flow channel as a verified named river!
- **Offsite (Excluded by Approved `20.160 km` Boundary):** `Manjavadi Pass` (`11.8940° N, 78.3480° E`) and `Salem City` (`11.6643° N, 78.1460° E`).
- **Rejected Legacy Coordinates:** Wikipedia `Yercaud Lake` (`11.7794, 78.2034`), Wikipedia `Kiliyur Falls` (`11.7667, 78.2333`), and Wikipedia `Servarayan Temple` (`11.83333, 78.26667`).
