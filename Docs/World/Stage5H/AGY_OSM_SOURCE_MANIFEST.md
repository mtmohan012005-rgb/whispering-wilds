# Stage 5H — C3 Agasthyamalai & KMTR OpenStreetMap Source Manifest

**Region:** `TN_AGASTHYAMALAI_KMTR` (`/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai`)
**Playable Bounds (EPSG:4326):** `lon [77.18346125, 77.47653875] E`, `lat [8.48414293, 8.77585707] N` (`32.256 × 32.256 km`, `2017 × 2017`, `16.00 m/quad`)
**License & Attribution:** **ODbL 1.0** — `© OpenStreetMap contributors` ([https://www.openstreetmap.org/copyright](https://www.openstreetmap.org/copyright))
**Elevation Cross-Check:** Copernicus DEM GLO-30 DSM (`N08_00_E077_00`, `EGM2008`, `SHA-256: 3A2B6EF731804315D6437EBADC051E3239DD8E62BF3D0674BC38C9FCB562463D`)

## 1. Cached Overpass Extract Provenance

| Field | Value |
|---|---|
| Cached Extract | `D:\TheWhisperingWilds\WorldData\Derived\agasthyamalai_osm_extract.json` (`2,421,645` B serialized) |
| Raw Response Size | `2,961,909` bytes |
| Raw Response SHA-256 | `9CFD4FCA199A5D7B5F83AB32A66270ADA8AB48A1B5152E731ACAC12F06AC37AF` |
| Endpoint | `https://overpass-api.de/api/interpreter` (single polite POST, no retries/parallelism) |
| Extraction Timestamp (UTC) | `2026-12-28T13:44:23.094334+00:00` |
| OSM Base Timestamp | `2026-12-28T13:43:26Z` |
| Query Bbox `(S, W, N, E)` | `(8.464, 77.163, 8.796, 77.497)` (~`0.02°` buffer around approved world bounds) |
| Elements Returned | `1,255` (`132` nodes, `1,115` ways, `8` relations) |
| Derived JSON | `D:\TheWhisperingWilds\WorldData\Derived\agasthyamalai_hydro_roads.json` |
| Overview Plot | `D:\TheWhisperingWilds\WorldData\Derived\agasthyamalai_hydro_roads_overview.png` |

## 2. Overpass Filter Query

```text
[out:json][timeout:120][maxsize:134217728];
(
  way["waterway"~"^(river|stream|drain|canal|dam|weir)$"](8.464,77.163,8.796,77.497);
  node["waterway"~"^(waterfall|dam|weir)$"](8.464,77.163,8.796,77.497);
  way["natural"="water"](8.464,77.163,8.796,77.497);
  relation["natural"="water"](8.464,77.163,8.796,77.497);
  way["landuse"="reservoir"](8.464,77.163,8.796,77.497);
  relation["landuse"="reservoir"](8.464,77.163,8.796,77.497);
  way["highway"~"^(trunk|primary|secondary|tertiary|unclassified|service|track|path|footway|bridleway|steps)$"](8.464,77.163,8.796,77.497);
  node["highway"="crossing"](8.464,77.163,8.796,77.497);
  node["barrier"~"^(gate|lift_gate|check_point|toll_booth)$"](8.464,77.163,8.796,77.497);
  node["place"~"^(town|village|hamlet|locality|suburb|isolated_dwelling)$"](8.464,77.163,8.796,77.497);
  node["tourism"~"^(viewpoint|attraction)$"](8.464,77.163,8.796,77.497);
  node["natural"="peak"](8.464,77.163,8.796,77.497);
  node["man_made"="dam"](8.464,77.163,8.796,77.497);
  way["man_made"="dam"](8.464,77.163,8.796,77.497);
);
out geom;
```

## 3. Resolved Geographic Verification Table

| Name | Coordinates (WGS84) | DEM Elev. | Source | OSM ID | Confidence | Access Classification |
|---|---|---|---|---|---|---|
| **Karaiyar Upper Dam** (*Papanasam Upper Dam*) | `8.65071° N, 77.31150° E` | `244.9 m` (wall `236.8–291.2 m`) | OSM + DEM | `way/84158787` | HIGH (`[REAL]`) | `REGULATED_KMTR_CHECKPOST` |
| **Papanasam–Karaiyar Reservoir** | `8.64446° N, 77.30651° E` | `med 243.0 m` (`242.6–267.1 m`, `557.39 ha`, 2 holes) | OSM + DEM | `rel/7910017` *(deduped outer `way/553812526`)* | HIGH (`[REAL]`) | `REGULATED_KMTR_CHECKPOST` / KMTR buffer |
| **Papanasam Lower Dam** (*Diversion Weir*) | `8.69708° N, 77.35791° E` | `191.4 m` (`192.4–193.6 m`) | OSM + DEM + Wikimapia (`8.70056, 77.35611`) | `way/1033000561` | HIGH (`[REAL]`) | `REGULATED_KMTR_CHECKPOST` |
| **Papanasam Lower Reservoir** | `8.68968° N, 77.35736° E` | `med 193.5 m` (`55.37 ha`) | OSM + DEM | `way/84158755` *(unnamed)* | HIGH (`[REAL]`) | `REGULATED_KMTR_CHECKPOST` |
| **Servalar Dam** | `8.68941° N, 77.30440° E` | `241.6 m` (`257.1–271.9 m` rim) | OSM + DEM | `way/548711530` *(unnamed)* | HIGH (`[REAL]`) | `RESTRICTED_KMTR_CORE` |
| **Servalar Reservoir** (`Selvaralu Dam`) | `8.69500° N, 77.29173° E` | `med 244.0 m` (`123.77 ha`) | OSM + DEM | `way/84158768` | HIGH (`[REAL]`) | `RESTRICTED_KMTR_CORE` |
| **Manimutharu Dam** | `8.65513° N, 77.41074° E` | `116.1 m` (`83.0–116.9 m`) | OSM + DEM | `way/84158773` | HIGH (`[REAL]`) | `REGULATED_FOREST_ENTRY` |
| **Manimutharu Reservoir** | `8.63702° N, 77.40484° E` | `med 96.5 m` (`771.71 ha`, 2 holes) | OSM + DEM | `rel/1911164` | HIGH (`[REAL]`) | `REGULATED_FOREST_ENTRY` |
| **Kodayar - I Dam** (*Upper Kodayar*) | `8.52197° N, 77.35956° E` | `1,315.6 m` (`1,315.5–1,326.2 m`) | OSM + DEM | `way/204957247` | HIGH (`[REAL]`) | `RESTRICTED_KMTR_RESTORATION` |
| **Kodayar Dam Reservoir** (*Upper Kodayar*) | `8.50568° N, 77.38561° E` | `med 1,315.5 m` (`782.44 ha`, 1 hole) | OSM + DEM | `rel/17746777` | HIGH (`[REAL]`) | `RESTRICTED_KMTR_RESTORATION` |
| **Chinna Kuttiyar Dam / Reservoir** | `8.52470° N, 77.35471° E` | `1,263.1 m` / `med 1,263.0 m` (`9.55 ha`) | OSM + DEM | `way/204957249` / `way/1332818292` | HIGH (`[REAL]`) | `RESTRICTED_KMTR_RESTORATION` |
| **Neyyar Reservoir** *(clipped SW edge)* | `8.53937° N, 77.17894° E` | `med 81.0 m` (`271.22 ha` in bounds, 6 holes) | OSM + DEM | `rel/8810577` | HIGH (`[REAL]`, Kerala) | `KERALA_CROSS_BORDER` |
| **Pechiparai Reservoir** *(clipped S edge)* | `8.47038° N, 77.31337° E` | `med 79.4 m` (`57.00 ha` in bounds) | OSM + DEM | `rel/7848060` | HIGH (`[REAL]`) | `PUBLIC` / `REGULATED` |
| **Agasthyar Falls** (`அகத்தியர் அருவி`) | `8.70401° N, 77.36393° E` | `108.4 m` | OSM (`Q24938562`) + DEM | `node/979027855` | HIGH (`[REAL]`) | `REGULATED_FOREST_ENTRY` |
| **Banatheertham Falls** | `8.62689° N, 77.30871° E` | `283.0 m` | OSM + DEM | `node/979028118` | HIGH (`[REAL]`) | `RESTRICTED_KMTR_CORE` *(boat across Karaiyar)* |
| **Manimuthar Waterfalls** (`மணிமுத்தாறு நீர் வீழ்ச்சி`) | `8.61913° N, 77.41223° E` | `118.6 m` | OSM + DEM | `node/9230042853` | HIGH (`[REAL]`) | `REGULATED_FOREST_ENTRY` |
| **Nisha Falls** | `8.66198° N, 77.40329° E` | `100.0 m` | OSM + DEM | `node/8229891717` | MEDIUM (`[UNVERIFIED]` prominence) | `REGULATED_FOREST_ENTRY` |
| **Anakulam Waterfalls** | `8.50595° N, 77.20136° E` | `114.9 m` | OSM + DEM | `node/11345335206` | HIGH (`[REAL]`, Amboori, Kerala) | `KERALA_CROSS_BORDER` |
| **Thamirabharani River** | Outflow `8.6806° N, 77.3489° E` east | `195.4 m -> ~51 m` | OSM + DEM | `way/47444179` (+ `way/84158780`) | HIGH (`[REAL]`) | `PUBLIC` (foothills) / `REGULATED` (upper) |
| **Manimuthar River** | `8.4879° N, 77.4672° E -> 8.6845° N, 77.4345° E` | `1,408.0 m -> 61.8 m` | OSM + DEM | `way/829826396` | HIGH (`[REAL]`) | `RESTRICTED` (upper) / `PUBLIC` (lower) |
| **Gadananathi River** *(northern edge)* | `8.7879° N, 77.3500° E -> 8.7280° N, 77.4954° E` | foothills | OSM + DEM | `way/548703720`, `way/796513105` | HIGH (`[REAL]`) | `PUBLIC` |
| **Neyyar River** *(SW Kerala)* | `8.5354° N, 77.2308° E` west | `103.0 m -> ~81 m` | OSM + DEM | `way/1416370974` | HIGH (`[REAL]`, Kerala) | `KERALA_CROSS_BORDER` |
| **SH-40** *(Ambasamudram foothills corridor)* | E–W foothills plain (`15` ways, `7` bridges) | `~60–85 m` | OSM + DEM | e.g. `way/96184334`, `way/96184308` | HIGH (`[REAL]`) | `PUBLIC` |
| **SH-178** *(Ambasamudram – Papanasam – Upper Dam)* | `9` ways, `4` bridges | `~81–261 m` | OSM + DEM | `way/22836612`, `84158763`, `84158756`, `548711513` | HIGH (`[REAL]`) | `PUBLIC` east of Papanasam / `REGULATED_KMTR_CHECKPOST` west |
| **Manjolai / Oothu / Nalumukku / Upper Kodayar road** | `tertiary`/`unclassified` hairpin climb | `~120–1,361 m` | OSM + DEM | e.g. `way/1512066108–129`, `548176490` (bridge) | HIGH (`[REAL]`) | **`RESTRICTED_KMTR_RESTORATION`** *(BBTCL lease ended 2024; HC restoration order)* |
| **Athirumala / Bonacaud trails** | Western crest, Kerala side | `~1,000–1,816 m` | OSM + DEM | `way/327796565`, `327796571`, `327810139` | HIGH (`[REAL]`, Kerala) | `RESTRICTED_KERALA_PERMIT` |
| **Agasthyamala Peak** *(true summit)* | `8.61600° N, 77.24582° E` | `1,816.3 m` (`ele=1868`) | OSM + DEM | `node/7801544838` | HIGH (`[REAL]`) | `RESTRICTED_KERALA_PERMIT` *(no public TN entry)* |
| **Muthukuzhivayal** *(plateau swamp)* | `8.4926° N, 77.3803° E` | `1,319.3 m` | Web ref *(not in OSM)* | — | MEDIUM (`[REAL / NON-OSM]`) | `RESTRICTED_KMTR_CORE` |
| **Kuthiraivetti** *(FRH / grassland)* | `8.5946° N, 77.3591° E` | `1,158.3 m` | Web ref *(not in OSM)* | — | MEDIUM (`[REAL / NON-OSM]`) | `RESTRICTED_KMTR_RESTORATION` |

## 4. Resolved Ambiguities & Rejected Data

1. **Karaiyar Upper Dam vs. Papanasam Lower Dam (Wikipedia conflation RESOLVED):** Wikipedia's `Papanasam Dam` article gives `8.71194° N, 77.39306° E`, which samples only **`87.4 m`** (foothill plain east of Papanasam) — **REJECTED**. Verified OSM + carved Copernicus DEM basin place **Karaiyar Upper Dam** at `8.65071° N, 77.31150° E` (`way/84158787`, `244.9 m`) and **Papanasam Lower Dam** at `8.69708° N, 77.35791° E` (`way/1033000561`, `191.4 m`).
2. **Duplicate reservoir polygon deduplicated:** `way/553812526` (`Papansam-Karaiyar Reservoir`) is the `outer` ring member of multipolygon `rel/7910017` (which also contains 2 `inner` island rings). Only `rel/7910017` was meshed.
3. **Sloping riverbed polygons excluded from flat lake meshes:** OSM `water=river` polygons (e.g., `way/1078660051`, spanning `51.3–69.2 m`) were excluded from flat horizontal water planes so they do not bury upstream or float downstream; rivers render as continuous downhill terrain-conforming ribbons.
4. **Muthukuzhivayal rejected blogspot coordinate:** Old blogspot coordinate `8.3900° N, 77.3700° E` falls outside world bounds and previously sampled `~181.7 m` — **REJECTED**. Web-referenced swamp coordinate `8.4926° N, 77.3803° E` samples **`1,319.3 m`** on the DEM, matching Upper Kodayar's plateau (`1,315.5 m`).
5. **Agasthyakoodam mislocated OSM pin:** `node/13621219202` (`8.61670° N, 77.23330° E`, `1,018.0 m`) sits `~1.3 km` west of the summit ridge; `node/7801544838` (`1,816.3 m`) is the true summit.
6. **SH-40 vs. SH-178:** `SH-40` is the public **foothills** corridor through Ambasamudram; **`SH-178`** (`Ambasamudram - Papanasam - Upper Dam Road`) is the mountain ghat access road to Lower/Upper Dam (regulated past Papanasam checkpost).
7. **Access & Heritage Protections:** KMTR core (`895.00 km²`), Kerala Agasthyakoodam seasonal permit trail, Manjolai/Oothu/Nalumukku/Upper Kodayar post-lease ecological restoration corridor (BBTCL lease ended 2024; Madras HC restoration order), and Kani settlements are tagged `[RESTRICTED]`/`[REGULATED]` and never exposed as unrestricted public player routes.
8. **Excluded non-target waterbodies:** `50` OSM water polygons were excluded (`sloping_riverbed_polygon`, `outside_bounds` such as `rel/8491561` Peppara Reservoir in Kerala, or tiny `<2,500 m²` ponds).
