# TAMILINADU WORLD DESIGN — THE WHISPERING WILDS

**Stage 4: world foundation · Unreal Engine 5.8.4 · Windows PC**

This is the architecture document for the open world. It states what is built, what is designed
but not built, and what is blocked. It never describes something as finished unless the
verification report (`STAGE4_VERIFICATION.md`) contains evidence for it.

Companion documents:

- [`WORLD_REGION_CATALOG.md`](WORLD_REGION_CATALOG.md) — every region, truth label, content status
- [`GEOGRAPHIC_DATA_SOURCES.md`](GEOGRAPHIC_DATA_SOURCES.md) — DEM provenance, licence, derivation
- [`world_region_layout.svg`](world_region_layout.svg) / `.png` — schematic region layout

---

## 1. Scope of Stage 4

**In scope**

- A World Partition terrain prototype on real Nilgiris elevation (Ooty / Doddabetta).
- A sky and lighting stack that can be driven at runtime.
- A day/night controller covering eight named phases.
- A weather controller with seven states and gradual transitions.
- A water body prototype.
- Streaming/data-layer architecture and a repeatable terrain import pipeline.
- Honest documentation of every gap.

**Out of scope (deliberately)**

- The whole of Tamil Nadu at playable detail. Only one 8 km × 8 km region is built.
- Gameplay, missions, NPC behaviour, save/load integration.
- Final vegetation, buildings, audio, voice.
- Fast travel (explicitly forbidden until gameplay and saves exist).
- C++ systems.

---

## 2. Build constraints that shaped the design

| Constraint | Consequence |
| --- | --- |
| Project is **Blueprint-only** (`.uproject` has `"Modules": []`, no `Source/`, no C++ toolchain installed) | Day/night and weather controllers are Blueprint actors, not `UWorldSubsystem` C++. They are level-placed singletons with an explicit "already exists?" guard. |
| Engine is **5.8.4** and must not be upgraded | All APIs used are 5.8 APIs. |
| Existing cinematic, characters, UI and startup flow must be preserved | The cinematic map `L_WhisperingWilds` is not edited in Stage 4 and remains the startup map. World content lives in separate maps. |
| `Water` plugin is **disabled by default** | Enabled explicitly in the project; verified after restart (see §8). |
| No licensed vegetation assets on disk | Foliage/PCG is architected and stubbed, **not** dressed with placeholders presented as final. |
| No audio assets | Weather audio hooks are designed but silent. |

**Why Blueprint-only matters.** A weather system is naturally a tick-light world subsystem. In
Blueprint it is still viable: the director runs on a timer (10 Hz), not per-frame, and writes to a
small set of components and a Material Parameter Collection. The trade-off is no
`UWorldSubsystem` auto-instantiation and no C++ structs — mitigated by placing the directors in
each region map. This limitation is reported, not hidden.

---

## 3. World architecture

### 3.1 Region = one persistent World Partition map

```
Project
├── Maps/
│   ├── L_WhisperingWilds              (protected cinematic map, startup)
│   ├── L_TN_TestRegion_Nilgiris        (Stage 4: World Partition, terrain, directors)
│   └── L_TN_<RegionId>                 (future regions, same recipe)
├── World/
│   ├── Data/       DA_Region_<Id>, DT_WeatherProfiles, E_WeatherState, E_DayPhase
│   ├── Directors/  BP_DayNightDirector, BP_WeatherDirector, BP_EnvironmentProbe
│   ├── Terrain/    M_TN_Landscape, MPC_Environment, MI_* layer instances
│   └── Foliage/    PCG graphs (stubbed — blocked on assets)
└── Docs/World/     this document set
```

One map per region rather than one giant map because:

- each region has its own climate, weather weights and water bodies;
- artists can iterate on one region without loading the state;
- travel between regions becomes a level transition, which fits the chapter structure and avoids
  pretending the compressed geography is continuous;
- World Partition still streams *within* a region, which is where the density is.

The game therefore has a **region graph**, not a seamless subcontinent. The layout diagram is
explicitly schematic; no distance compression is presented as real.

### 3.2 Streaming model

| Mechanism | Use | Stage 4 status |
| --- | --- | --- |
| **World Partition** | 256 m grid cells, 2-cell loading range for terrain content; landscape uses its own streaming proxies | Enabled (template map) |
| **Landscape streaming proxies** | 64 proxies over the 8 km tile, 2 km each | Present from template, rescaled |
| **Data Layers** | logical grouping below | Created in map |
| **Level Instances** | Pasumai Thadam interior, settlement blocks, set-piece encounters | Not built (no kits) |
| **HLOD layers** | distant tree/building impostors | Not built (no meshes) |
| **Level streaming (classic)** | not used inside a region | n/a |

Data layers planned for every region map:

| Data layer | Contents | Runtime |
| --- | --- | --- |
| `DL_Terrain` | landscape, terrain decals | always loaded |
| `DL_Water` | water bodies, shore decals | always loaded |
| `DL_Sky` | sky atmosphere, clouds, fog, directors | always loaded |
| `DL_Landmarks` | hero landmarks, POIs | streamed |
| `DL_Settlements` | buildings, roads, props | streamed |
| `DL_Vegetation_Hero` | hero trees, PCG volumes | streamed |
| `DL_Gameplay` | NPCs, triggers, missions | streamed |
| `DL_Audio` | ambience emitters | streamed |
| `DL_Debug` | debug shapes, probes | editor only |

Using data layers matters here because it lets a reviewer hide `DL_Vegetation_Hero` and see the
raw terrain, which is exactly how the terrain import is verified.

### 3.3 Coordinate system

- Landscape actor origin sits at world `(0, 0)`; the DEM window centre `11.4050 N, 76.7200 E`
  is world `(0, 0)`.
- World units are centimetres. 1 m = 100 uu.
- Conversion used everywhere (Python and Blueprint comments):

```
north_m = (lat - 11.4050) * 110574.0
east_m  = (lon - 76.7200) * 111320.0 * cos(11.4050 deg)
X = north_m * 100        (cm)   -- engine +X is north in this map
Y = east_m  * 100        (cm)   -- engine +Y is east
Z = 226495.2 + heightOffset * 100
```

The X/Y orientation is **verified against the DEM high point** after import, not assumed (see
`STAGE4_VERIFICATION.md`). If the check fails, the mapping is corrected in the import material,
never by rotating data.

---

## 4. Terrain pipeline

Full provenance and maths: [`GEOGRAPHIC_DATA_SOURCES.md`](GEOGRAPHIC_DATA_SOURCES.md).

```
Copernicus GLO-30 GeoTIFF (30 m, EPSG:4326)
        │  crop 8.064 km square, resample cubic → 2017×2017
        ▼
16-bit height PNG + RGBA8 packed PNG
        │  editor material: R = high byte, G = low byte → 0..1
        ▼
RGBA16f render target
        │  unreal.LandscapeProxy.landscape_import_heightmap_from_render_target()
        ▼
Landscape (2016 quads, scale XY 400 = 4 m, scale Z 143.7988 = 1:1 relief)
```

| Property | Value | Why |
| --- | --- | --- |
| Extent | 8 064 m × 8 064 m | Large enough for ridge + basin + slopes; small enough to iterate |
| Vertices | 2 017 × 2 017 | Template landscape, 2016 quads |
| Quad size | 4 m | 4× denser than source; interpolated, not measured |
| Elevation range | 1 896.8 – 2 633.1 m | Real Copernicus values in the window |
| Z scale | 143.7988 | 736.25 m relief across the RT's 0–1 range |
| Landscape material | blend of grass / rock / tea-soil / shola-floor by slope & altitude | No textures licensed yet → flat colour layers, labelled as material placeholder |

**Repeatable import.** `WorldData/Scripts/build_nilgiris_heightmap.py` plus
`WorldData/Scripts/import_heightmap.py` (editor-side) reproduce the terrain from the GeoTIFF. Any
region with a Copernicus tile can reuse both by changing the window and metadata.

**Material honesty.** Colour blend layers use engine base materials and constant colours. They are
a *terrain readability* aid, not final art. No photo textures are used.

---

## 5. Sky, atmosphere and lighting stack

| Component | Role | Key settings |
| --- | --- | --- |
| `DirectionalLight` (sun) | direct light, atmosphere sun, shadows | `bAtmosphereSunLight=true`, `bCastVolumetricShadow=true`, intensity driven 0–120 000 lux, colour temperature driven 1 800–6 500 K |
| `DirectionalLight` (moon) | fill at night | intensity 0–0.35 lux, cool temperature, no atmosphere interaction |
| `SkyAtmosphere` | physically based sky, aerial perspective | Rayleigh/Mie scales driven slightly by weather haze |
| `SkyLight` | ambient, real-time capture | `RealTimeCapture=true`, intensity driven 0.05–1.0 |
| `VolumetricCloud` | clouds | altitude layers from template; coverage via material parameter where available, otherwise extinction/altitude |
| `ExponentialHeightFog` | depth fog, mountain mist | density, height falloff, start distance, inscattering colour driven |
| `PostProcessVolume` (infinite) | exposure, bloom, colour grade | manual exposure EV100 driven; unbound so it covers streaming cells |

Lumen is on by default with DX12/SM6 (`DefaultGraphicsRHI=DX12`, `r.Shadow.Virtual.Enable=1`);
Stage 4 does not switch it off. Global illumination and reflections therefore follow the day/night
sun and sky automatically. `r.AllowStaticLighting=False` means every light is dynamic, which is
exactly what the controllers require.

---

## 6. Day/night controller

Asset: `BP_DayNightDirector` (Blueprint Actor, placed once per region map, `DL_Sky`).

### 6.1 Clock

- `TimeOfDay` float, hours, 0–24.
- `DayLengthMinutes` float (default **24** real minutes per in-game day → 1 game hour = 60 s).
- `bRunning` bool. `StartHour` default 5.5.
- Update on a 10 Hz timer; consumers read the float, nothing ticks per frame.
- `DayOfYear` int drives season multipliers (day length, sun angle bias, foliage tint target).

### 6.2 Phases

| Phase | Hours | Sun pitch | Sun intensity | Sun temp | Sky light | Fog density | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Dawn | 04:30–06:00 | −8° → 0° | 0 → 8 klx | 2 000 K | 0.05 → 0.25 | 0.06 | Dawn fog, valley mist |
| Sunrise | 06:00–07:30 | 0° → 15° | 8 → 45 klx | 2 600 K | 0.25 → 0.6 | 0.03 | Long shadows |
| Morning | 07:30–11:00 | 15° → 55° | 45 → 95 klx | 4 500 K | 0.6 → 0.9 | 0.012 | Clearest hour |
| Noon | 11:00–14:00 | 55° → 85° | 95 → 120 klx | 5 800 K | 0.9 → 1.0 | 0.008 | Minimum shadow length |
| Afternoon | 14:00–16:30 | 85° → 40° | 120 → 70 klx | 5 200 K | 0.9 | 0.01 | Builds weather |
| Sunset | 16:30–18:30 | 40° → −4° | 70 → 0 klx | 2 400 K | 0.55 → 0.12 | 0.02 | Golden hour, then dusk |
| Night | 18:30–04:30 | moon arc | 0 (moon 0.35 lx) | 9 000 K moon | 0.06 | 0.015 | Cool ambient, stars not authored |
| Dawn fog / mountain mist | 04:00–07:00, weather-dependent | — | — | — | — | 0.12 at 200 m altitude falloff | Added on top of the phase |

The eight named states the brief asks for — sunrise, morning, noon, afternoon, sunset, night,
dawn fog, mountain mist — map onto the phase table plus the weather overlay. `overcast`, `cloudy`
and `clear` are weather states, not time phases, and are handled by §7 so they can occur at any
hour.

### 6.3 Implementation shape

```
Event BeginPlay
  └─ if another BP_DayNightDirector already exists in this level → destroy self
  └─ cache references (sun, moon, sky light, sky atmosphere, fog, post process)
  └─ set timer 0.1 s → TickClock

TickClock
  └─ TimeOfDay += DeltaHours
  └─ wrap 0..24, increment DayOfYear
  └─ evaluate phase curves → set light transforms/values
  └─ push scalars into MPC_Environment (TimeOfDay, SunElevation, Wetness)
```

All numeric targets live in curves/structs on the actor so a designer can tune without editing
graphs. The clock is exposed via `GetTimeOfDay` and the phase name via `GetDayPhase`.

**Exposure.** Manual EV100 with a day/night curve (night 10 → noon 14) to avoid auto-exposure
pumping during weather transitions. This is a deliberate choice: auto-exposure would hide the
weather controller's intended visibility changes.

---

## 7. Weather controller

Asset: `BP_WeatherDirector` (Blueprint Actor, `DL_Sky`), data in `DT_WeatherProfiles`.

### 7.1 States

| State | Cloud cover | Fog density | Fog falloff | Sun mult. | Sky light mult. | Rain | Wind m/s | Wetness | Visibility |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Clear | 0.10 | 0.006 | 0.18 | 1.00 | 1.00 | 0 | 2 | 0.0 | > 10 km |
| Cloudy | 0.45 | 0.010 | 0.18 | 0.75 | 0.85 | 0 | 4 | 0.0 | 8 km |
| Overcast | 0.80 | 0.018 | 0.20 | 0.40 | 0.65 | 0 | 5 | 0.0 | 5 km |
| Light Rain | 0.80 | 0.030 | 0.22 | 0.35 | 0.60 | 0.35 | 7 | 0.6 | 3 km |
| Heavy Rain | 0.95 | 0.055 | 0.25 | 0.20 | 0.45 | 1.00 | 12 | 1.0 | 1.2 km |
| Thunderstorm | 1.00 | 0.060 | 0.25 | 0.15 | 0.35 | 1.00 | 18 | 1.0 | 0.8 km |
| Fog / Mist | 0.30 | 0.120 | 0.35 | 0.30 | 0.55 | 0 | 1 | 0.3 | 150 m |

`Wetness` is a 0–1 material parameter (roughness/specular response) and drives puddle masks and
foil age; it rises fast (rain) and dries slowly (evaporation), which is what makes rain feel
physical.

### 7.2 Transitions

- `TransitionSeconds` per state (20 s clear→cloudy, 45 s →storm, 60 s storm→clear), editable.
- On `SetWeather(NewState, bOverrideDuration)`: current values are captured, target values read
  from the data table, and a timeline (or manual lerp on the 10 Hz timer) blends every parameter.
- Weather can be **forced** (debug/mission) or **sampled** from a weighted Markov table per
  region. The Nilgiris default weights favour cloudy/light rain, matching the real montane
  climate; weights are data, not hard-coded.
- Transitions never snap the sun: sun intensity is multiplied, so day/night stays continuous.

### 7.3 Wind and seasons

- `WindDirection` (0–360°), `WindSpeed` (m/s) written to `MPC_Environment` every update.
- Gusts: low-frequency sine noise on top of base speed (±30%), so foliage would move
  non-mechanically once foliage exists.
- Seasons (SW monsoon Jun–Sep, NE monsoon Oct–Dec, dry Jan–May) adjust the weather weight table
  and the base temperature curve, not the geometry. Nilgiris gets a wetter SW season.

### 7.4 Rain and audio

- Rain intensity is a scalar. A screen-space rain post-process material reads it; if the
  post-process material cannot be authored in this pass, the rain scalar still drives fog, sky
  light, wetness and audio — and the missing visual is reported as a blocker, not faked with a
  static particle sheet.
- Thunder uses a timed event hook (`OnThunderStrike`) with no sound asset yet.
- Audio hooks: `RainIntensity`, `WindSpeed`, `Thunder` parameters on an audio component. **No
  audio assets exist**, so nothing is audible. Documented, not hidden.

---

## 8. Water

| Aspect | Design |
| --- | --- |
| Plugin | `Water` (Experimental in 5.8), enabled in the `.uproject`; requires editor restart |
| Bodies | `WaterBodyLake` for the Ooty/Emerald lake analogue, `WaterBodyRiver` spline for a hill stream |
| Zone | `WaterZone` covering the landscape so queries and depth work |
| Material | water material from the plugin, tinted for highland tea-country water |
| Gameplay | none — water is visual/audio only in Stage 4 |
| Tide | not needed in the Nilgiris; Pichavaram will need a tide parameter later |
| Blocker | if the plugin fails to load after enabling, the lake is replaced by a documented placeholder plane **labelled in-map** and the failure is reported |

Water placement uses the world conversion in §3.3 so the lake sits in a real basin in the DEM
rather than on a convenient flat spot.

---

## 9. Vegetation and PCG (blocked on assets)

The world *shape* is designed for PCG, but Stage 4 **must not** dress it with primitives and call
it vegetation.

Planned PCG graph stack (per region):

1. `PCG_TerrainScatter` — slope/altitude rules, excludes water and roads.
2. `PCG_TeaRows` — contour-following planted rows on 15–30° slopes between 1 800–2 300 m.
3. `PCG_Shola` — dense patches in folds and stream heads, above 1 900 m.
4. `PCG_Grass` — high-altitude grassland on ridges and shoulders.
5. `PCG_Rocks` — slope-exposed rock.

Rules are written as data (height/slope ranges) so they can be tuned when real assets arrive.
Status: **specified only**. Engine basic shapes are not used as stand-in vegetation because the
brief forbids placeholder vegetation as final quality. The verification screenshot therefore shows
bare terrain, which is honest.

---

## 10. Roads and settlements

- Roads: landscape splines with a road material layer, 4–6 m width, following contour lines and
  the real Ooty–Doddabetta road alignment *approximately*; the alignment is fictionalised and
  labelled as such.
- Settlements: level instances of a future modular kit. No kit exists, so no settlement is built.
- The catalog records Ooty as a REAL settlement whose in-game buildings are FICTIONAL composites.

Status: **not built** (asset blocker).

---

## 11. Navigation

- `RecastNavMesh` with **runtime generation = Dynamic** so World Partition cells and any
  procedurally placed geometry are covered.
- `NavMeshBoundsVolume` covering the playable terrain, scaled to the 8 km extent.
- Landscape is walkable by default; slope limits set to 40° so tea slopes are traversable and
  cliffs are not.
- No NPCs or animals exist yet, so navigation is verified by a `NavMeshBoundsVolume` + a
  pathfinding query from Python/console, not by observed agents.

Status: volume + settings present; agent behaviour untested because there are no agents.

---

## 12. Performance budgets

Targets for a 1080p/60 class PC (the actual machine is a development laptop; numbers are budgets,
not measured guarantees):

| Budget | Target | Notes |
| --- | --- | --- |
| Frame | 16.6 ms | With no vegetation, this is dominated by landscape + Lumen + volumetric clouds |
| GPUs | < 14 ms | Volumetric cloud tracing is the main cost |
| Draw calls | < 2 500 | Landscape is 64 proxies; no meshes yet |
| Streaming pool | 2 GB | No textures yet; the budget is reserved |
| Landscape | 64 proxies, 505² heightmap each | Template default, 4 m quads |
| HLOD | required before vegetation ships | Not built |

Mitigations already in place: dynamic (not static) lighting only, no Nanite content yet, World
Partition streaming for everything except terrain/water/sky, 10 Hz director updates instead of
per-frame tick.

---

## 13. Honesty register (what this stage does **not** prove)

| Claim | Reality |
| --- | --- |
| "Real Tamil Nadu terrain" | Only the Nilgiris test window, from a 30 m DSM. Other regions have no terrain. |
| "4 m detail" | 4 m grid, 30 m source. Interpolated. |
| "Weather system complete" | Sky/fog/light/wind/wetness driven; rain VFX and audio may be missing. |
| "Foliage" | None. Assets missing. |
| "Playable" | Only as a free-fly/third-person walk over bare terrain, if a pawn is added. |
| "Screenshots verified" | Screenshots exist; a human must look at them. This document does not claim visual sign-off. |
| "Cinematic still works" | Re-verified in PIE after Stage 4 changes; see verification report. |
| "Fast travel" | Not implemented, by instruction. |
| "C++ weather system" | Not possible in this environment; Blueprint used instead. |

---

## 14. Stage 4 deliverables

| Deliverable | Location | Status |
| --- | --- | --- |
| World design | this file | written |
| Region catalog | `WORLD_REGION_CATALOG.md` | written |
| Geographic sources | `GEOGRAPHIC_DATA_SOURCES.md` | written |
| Layout diagram | `world_region_layout.svg` / `.png` | generated |
| Terrain prototype | `L_TN_TestRegion_Nilgiris` | built from real DEM |
| Representative forest/mountain region | Nilgiris | terrain only; vegetation blocked |
| Day/night | `BP_DayNightDirector` | built |
| ≥ 3 weather states | `BP_WeatherDirector` | built (7 states) |
| World Partition verified | `L_TN_TestRegion_Nilgiris` | verified by inspection/probe |
| Cinematic + menu still work | `L_WhisperingWilds` | re-verified |
| Verification report | `STAGE4_VERIFICATION.md` | written with limits |
| Screenshots | `Docs/World/Screenshots/` | captured; human review required |

---

*Stage 4 world foundation. Numbers here are design values; the verification report records what
actually ran.*
