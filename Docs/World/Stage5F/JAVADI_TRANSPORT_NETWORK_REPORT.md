# Javadi Hills Transport Network Report (Stage 5F Checkpoint 4)

**Date:** `2026-12-21`
**Map:** `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills`
**Data Layers:** `DL_RoadsSettlements` (base), `DL_JVD_Transport_MajorRoads`, `DL_JVD_Transport_LocalRoads`, `DL_JVD_Transport_TracksTrails` (all Runtime Data Layers)
**Material Isolation:** Uses Javadi-only `M_JVD_SimpleSurface` + `4` instances (`MI_JVD_Road_Asphalt`, `MI_JVD_Road_Gravel`, `MI_JVD_Trail_Earth`, `MI_JVD_Bridge_Stone`). Zero shared master materials modified.

---

## 1. Transport Network Summary (`411.00 km` Instantiated)

| Layer | OSM Ways | Total Length | Width Profile | Material Instance | Draw Dist | UE Batch Actors |
| --- | ---: | ---: | --- | --- | ---: | --- |
| Major Roads (`primary` / `secondary`) | `8` | `61.68 km` | `11.6 m` / `9.6 m` (`+12 cm` crown) | `MI_JVD_Road_Asphalt` | `1,600 m` | `3` (`CheyyarEscarpment`, `JamunamarathurValley`, `KavalurPlateau`) |
| Local Roads (`tertiary`: `25`, `unclassified`: `80`) | `105` | `298.76 km` | `7.2 m` / `5.7 m` (`+8 cm` crown) | `MI_JVD_Road_Gravel` | `1,100 m` | `4` (all `4` Javadi regions) |
| Tracks & Trails (`track`: `32`, `path`: `17`) | `49` | `50.56 km` | `4.3 m` / `3.0 m` (`+5 cm` crown) | `MI_JVD_Trail_Earth` | `750 m` | `3` (`CheyyarEscarpment`, `KavalurPlateau`, `KomutteriBasin`) |
| Verified Bridges (`bridge=yes`) | `24` | `551.8 m` (sum) | `SM_JVD_BridgeDeck_A` scaled to OSM span | `MI_JVD_Bridge_Stone` | default | `24` `Bridge_JVD_OSM_*` actors |

Total OSM road ways queried inside the bounding box: `857`; selected navigable network (`primary`, `secondary`, `tertiary`, key `unclassified`, `track`, `path`) totals `162` ways (`411.00 km`) + `24` separate `bridge=yes` ways (`100%` `VERIFIED_OSM`).

---

## 2. Named Major Corridors & Real-World Alignment

- **`SH215`** (*Polur – Jamunamarathur – Alangayam – Vaniyambadi Road*, `4` ways, `42.25 km`): Enters from the eastern ghat hairpins (`s5f_c4_04_sh215_ghat_hairpins.png`), climbs cleanly past Jamunamarathur & Komutteri Lake (`s5f_c4_02_komutteri_lake.png`), crosses verified `bridge=yes` way `531345106` (`s5f_c4_05_sh215_verified_bridge.png`), and descends toward Alangayam.
- **`SH122`** (*Abdullapuram – Asanampattu – Alangayam – Thirupathur Road*, `3` ways, `12.88 km`): Runs along the NW flank past Alangayam lake `way/531561049` (`s5f_c4_03_alangayam_osm_lake.png`) and verified `54.7 m` bridge `532928940`.
- **`MDR642`** (*N.C.Veeralore Road*, `1` way, `6.55 km`): Secondary corridor in the SE piedmont zone.
- **Shoreline & Lake Bund Fit:** Real-world embankment alignment was visually verified at Komutteri Lake (`s5f_c4_02`), Alangayam OSM lake `531561049` (`s5f_c4_03`), and the twin Kavalur lakes `387470791` / `387470792` (`s5f_c4_08`), confirming both the EPSG:4326-to-UE affine mapping and the OBJ Y-negation fix.

---

## 3. Collision, Normals & Winding Verification

All road batches and bridge decks use `CollisionEnabled.QUERY_AND_PHYSICS` (`BlockAll`, `CTF_USE_COMPLEX_AS_SIMPLE`). After fixing UE 5.8 Interchange OBJ Y-negation plus `(v0, v2, v1)` triangle-winding reversal:

- **Bounding-box match:** Max error across all `15` network meshes + `7` modular/lake meshes = **`0.1 cm` (`1 mm`)**.
- **9/9 downward raycasts across all `4` regions hit `Net_JVD_*` directly with upward `+Z` normals (`0.960`–`1.000`):**
  - `osm_major_22832189` (`JamunamarathurValley`): `norm_z = 0.999`, `dz = +87.4 cm`
  - `osm_major_246768764` (`KavalurPlateau`): `norm_z = 1.000`, `dz = +50.3 cm`
  - `osm_major_370673424` (`KavalurPlateau`): `norm_z = 1.000`, `dz = +39.9 cm`
  - `osm_local_274903443` (`KomutteriBasin`): `norm_z = 0.999`, `dz = +27.2 cm`
  - `osm_local_532030242` (`KavalurPlateau`): `norm_z = 1.000`, `dz = +54.7 cm`
  - `osm_local_1353560754` (`KavalurPlateau`): `norm_z = 0.990`, `dz = +55.5 cm`
  - `osm_trail_30161727` (`CheyyarEscarpment`): `norm_z = 0.960`, `dz = +108.1 cm`
  - `osm_trail_532147261` (`KavalurPlateau`): `norm_z = 0.994`, `dz = +23.5 cm`
  - `osm_trail_532928933` (`KavalurPlateau`): `norm_z = 0.999`, `dz = +33.4 cm`
- **Verified Bridge:** `Bridge_JVD_OSM_531345106` spans the exact `12.0 m` `SH215` gap cleanly with stone deck, twin parapets, and grounded abutments (`s5f_c4_05_sh215_verified_bridge.png`).

---

## 4. OSM Places & Unverified Crossings

- **`119` verified OSM place references** inside bounds (`1` town: *Alangayam*; `110` villages; `8` hamlets) recorded in `WorldData/Derived/javadi_hydro_roads.json` for future Stage 5F settlement checkpoints. No settlement actors were built in Checkpoint 4.
- **`0` fabricated bridges / culverts:** All `8` road-to-waterway intersections lacking an OSM `bridge=yes` way are explicitly tagged `UNVERIFIED_CROSSING` in `javadi_hydro_roads.json` and documented in `STAGE5F_CHECKPOINT4_SOURCE_REGISTER.md`.
- **Minor visual polish note:** `MI_JVD_Road_Asphalt` reads as light-medium grey under direct high-noon sun (`BaseColor = (0.11, 0.11, 0.12)`, `Specular = 0.28`), providing strong silhouette readability from aerial viewpoints; optional darkening can be deferred to a later look-dev pass.
- **Note on `crossings_verified_near_bridge = 0`:** OpenStreetMap splits highway ways cleanly at each `bridge=yes` way, so river/stream crossings occur directly at the `24` instantiated `Bridge_JVD_OSM_*` ways rather than registering as unsplit road-way intersections.
