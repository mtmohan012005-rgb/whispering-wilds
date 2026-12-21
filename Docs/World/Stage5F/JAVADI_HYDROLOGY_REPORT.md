# Javadi Hills Hydrology Report (Stage 5F Checkpoint 4)

**Date:** `2026-12-21`
**Map:** `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills`
**Data Layers:** `DL_Water` (base), `DL_JVD_Hydro_Rivers`, `DL_JVD_Hydro_Streams`, `DL_JVD_Hydro_Waterbodies` (all Runtime Data Layers)
**Material Isolation:** Uses Javadi-only `M_JVD_SimpleSurface` + `4` dedicated water instances (`MI_JVD_Water_River`, `MI_JVD_Water_Stream`, `MI_JVD_Water_DEMInferred`, `MI_JVD_Water_Lake`). Zero shared master materials modified.

---

## 1. Hydrology Network Summary

| Layer | Features | Total Length / Area | Material Instance | UE Actors |
| --- | ---: | ---: | --- | --- |
| OSM Rivers (`VERIFIED_OSM`) | `4` ways | `33.31 km` | `MI_JVD_Water_River` (`(0.02, 0.11, 0.18)`, `rgh=0.18`) | `Net_JVD_Rivers_KavalurPlateau` (`10,768` tris) |
| OSM Intermittent Streams (`VERIFIED_OSM`) | `11` ways | `59.10 km` | `MI_JVD_Water_Stream` (`(0.04, 0.16, 0.21)`, `rgh=0.20`) | `Net_JVD_StreamsOSM_{KavalurPlateau,KomutteriBasin}` (`18,944` tris) |
| DEM-Inferred Ephemeral Channels (`DEM_DERIVED_INFERRED`) | `4` channels | `18.21 km` | `MI_JVD_Water_DEMInferred` (`(0.11, 0.22, 0.26)`, `rgh=0.28`) | `Net_JVD_DEMInferred_{CheyyarEscarpment,KavalurPlateau}` (`4,664` tris) |
| Waterbodies (`VERIFIED_OSM` + `VERIFIED_LOCATION_DEM_CONTOUR`) | `4` lakes | `36.40 ha` | `MI_JVD_Water_Lake` (`(0.015, 0.085, 0.145)`, `rgh=0.16`) | `WaterBody_JVD_Lake_{387470791,387470792,531561049,Komutteri}` (`361` tris) |
| OSM Dam & Weir Structures (`VERIFIED_OSM`) | `3` ways (`+ 5` nodes in register) | `89.2 m` total crest | `MI_JVD_Bridge_Stone` | `HydroStruct_JVD_{dam,weir}_{383608646,383608647,383608648}` |

---

## 2. Design & Engineering Rationale

- **No `WaterBrushManager` edits:** Unlike earlier spline water experiments, Javadi hydrology uses lightweight pre-baked terrain-conforming mitered ribbon meshes (`5`-point cross-section with `-75 cm` underground bank skirts and `34–55 cm` surface lift) plus exact ear-clip triangulated lake polygons (`-95 cm` shoreline skirts). This avoids landscape sculpting deformation, keeps `MAP CHECK` at `0 Error(s), 0 Warning(s)`, preserves all `64` Landscape proxies untouched, and adds negligible GPU cost.
- **No `PCGClearZone` tags:** Zero `PCGClearZone` tags were applied to C4 actors, preserving all **`226,057`** persisted Checkpoint 3 PCG vegetation instances with zero unintended regeneration.
- **Water collision:** Water ribbons and lake sheets are set to `NoCollision` (`generate_overlap_events = False`) with `cast_shadow = False` to match lightweight non-blocking hydrology visuals on `i3-N305` / `Intel UHD`.
- **OBJ Import Coordinate & Winding Fix:** UE 5.8's Interchange OBJ pipeline converts right-handed OBJ `(x, y, z)` to left-handed UE `(x, -y, z)`. Both `build_stage5f_c4_network_meshes.py` and `build_stage5f_c4_meshes.py` negate `Y` and reverse triangle winding `(v0, v2, v1)` on export so imported meshes match UE world coordinates within `<= 0.1 cm` bounding-box error and maintain upward (`+Z`) normals.

---

## 3. Geographic Honesty & Known Limitations

- **Komutteri Lake (Kolappan Lake):** Verified landmark point (`12.5991° N, 78.8849° E`), but its exact polygon was not present in the Overpass water extract; shoreline geometry was derived from the local Copernicus DSM depression contour (`8.5 ha`) and classified `VERIFIED_LOCATION_DEM_CONTOUR`.
- **Bheemanmadavu Waterfalls (Beema Falls):** Recorded strictly as a verified point reference (`12.60684° N, 78.86691° E`) connected to real OSM approach road `way/274903443` (*Bheeman Falls Road*). No fabricated waterfall mesh/plume was generated.
- **Clipped edge features:** `Cheyyāru`, `Mānjonai Ār`, `Selangu Ār`, `Per Ār`, `Sallapanam Ār`, `Kovilmalai Ar`, and unnamed `way/985089300` / `way/370674450` terminate at the `28.224 × 28.224 km` map boundary. OSM reservoir `way/985089299` fell outside/clipped at the southern edge and was excluded.
- **Coarse DSM ravine saddles:** Because Copernicus GLO-30 is a `30 m` DSM resampled to `14 m` landscape quads, steep intermittent ravine bends (e.g., `Periya Ār` in `s5f_c4_06_periya_ar_beema_road.png`, `Cheyyāru` bend in `s5f_c4_01_cheyyaru_river.png`, and `DEM_Inferred_Drainage_1` in `s5f_c4_07_dem_inferred_se.png`) occasionally exhibit short shallow saddle pinches where local terrain mounds briefly intersect the smoothed downhill water line. No artificial trenching or terrain reshaping was performed.
- **DEM-derived channels:** All `4` D8-derived channels remain strictly unnamed (`DEM_Inferred_Drainage_1..4`), visually distinct (muted slate-cyan, `Roughness = 0.28`), and tagged `DEM_DERIVED_INFERRED`.
