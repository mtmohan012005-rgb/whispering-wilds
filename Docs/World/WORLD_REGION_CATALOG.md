# WORLD REGION CATALOG — THE WHISPERING WILDS

**Stage 4 world foundation · Unreal Engine 5.8.4 · Blueprint-only project**

This catalog is the single index of every region the game intends to ship. It is a **design
inventory**, not a claim that all regions are built. Only one region (Nilgiris test area) exists as
terrain in Stage 4. Everything else is specified, sourced and blocked where assets or data are
missing.

The visual layout is in [`world_region_layout.svg`](world_region_layout.svg) /
[`world_region_layout.png`](world_region_layout.png).

---

## 0. Truth labels used in this document

| Label | Meaning |
| --- | --- |
| **REAL** | A real place in Tamil Nadu. Coordinates, elevation and climate are taken from public reference data (see `GEOGRAPHIC_DATA_SOURCES.md`). |
| **REAL-INSPIRED** | A fictional game location built from the materials, architecture and ecology of a named real place. |
| **FICTIONAL** | Invented by the story. Never presented as real geography. |

> **Rule:** the game never claims invented terrain or settlements are real. Where a region carries
> a real name, the terrain may use real elevation data and real reference photographs; the
> *missions, characters, buildings and events placed on it* are fiction unless explicitly listed as
> real in this catalog.

---

## 1. Region index

| ID | Region | Archetype (Brief §2) | Truth | Centre (real reference) | Reference relief | Built in Stage 4? |
| --- | --- | --- | --- | --- | --- | --- |
| `TN_NILGIRIS` | Nilgiris & Western Ghats | Nilgiri & hill-country | REAL | 11.4050 N, 76.7200 E (test) | 1 897–2 633 m | **Yes — active test region** |
| `TN_AGASTHYAMALAI` | Agasthyamalai & Southern Ghats | Western Ghats & Agasthyamalai | REAL | 8.6180 N, 77.2460 E | ~300–1 866 m | No (DataAsset specified) |
| `TN_KOLLI_HILLS` | Kolli Hills (Kolli Malai) | Kolli Hills & Eastern Ghats | REAL | 11.2485 N, 78.3387 E | ~200–1 380 m | No (DataAsset specified) |
| `TN_DENSE_FORESTS` | Mudumalai / Anamalai Shola Belt | Dense forests & wildlife habitats | REAL | 11.5800 N, 76.5500 E | ~850–1 250 m | No (biome rules in Nilgiris) |
| `TN_DELTA` | Cauvery Delta & Thanjavur | Agricultural plains & villages | REAL | 10.7828 N, 79.1318 E | ~20–90 m | No (DataAsset specified) |
| `TN_PICHAVARAM` | Pichavaram Mangroves & Rivers | Rivers, reservoirs, lakes & wetlands | REAL | 11.4289 N, 79.7766 E | 0–5 m | No (lake/river proven in test region) |
| `TN_CHETTINAD` | Chettinad — Karaikudi Corridor | Rural roads & highways | REAL | 10.0661 N, 78.7800 E | ~80–110 m | No (road spline proven in test region) |
| `TN_MAMALLAPURAM` | Mamallapuram & Fishing Coast | Coastal landscapes & fishing villages | REAL | 12.6208 N, 80.1945 E | 0–25 m | No (DataAsset specified) |
| `TN_CHENNAI` | Chennai — George Town & High Court | Urban Tamil Nadu citystones | REAL | 13.0795 N, 80.2875 E | ~3–15 m | No (DataAsset specified) |
| `TN_PASUMAI_THADAM` | Pasumai Thadam (பசுமைத் தடம்) | Hidden sanctuary interior | FICTIONAL | under a Nilgiri ridge (no real coords) | fictional cave/terrace | No (DataAsset specified) |

The six chapter regions (`Chennai`, `Pichavaram`, `Delta`, `Chettinad`, `Mamallapuram`, `Nilgiris`) plus `Pasumai Thadam` form the core story arc; `Agasthyamalai`, `Kolli Hills`, and `Dense Forests / Wildlife Habitats` complete all nine geographic archetypes required for the state-scale architecture. Every entry is stored in Unreal as a `BP_WorldRegionDefinition` DataAsset (`Content/TheWhisperingWilds/World/Data/DA_Region_*`) indexed by `DA_WorldRegionRegistry`.

---

## 2. Common region data model

Every region must eventually resolve to the same structure. A region is **data**, not a hand-built
map, so that streaming, weather, audio and missions can query it.

| Field | Type (planned) | Purpose |
| --- | --- | --- |
| `RegionId` | `Name` | Stable key, e.g. `TN_NILGIRIS`. |
| `DisplayName` / `DisplayNameTa` | `Text` | English / Tamil UI. |
| `Truth` | enum `Real / RealInspired / Fictional` | Enforces the honesty rule in UI, docs and marketing. |
| `ReferenceCentre` | lat/lon + `bool hasRealCoords` | Real anchor; empty for fictional regions. |
| `ExtentKm` | float | Playable footprint. |
| `ElevationSource` | struct | DEM product, tile, licence, checksum; empty if fictional. |
| `TerrainLayers` | array `Name` | Landscape layer names (grass, rock, tea soil, sand, mud…). |
| `BiomeSet` | array `Name` | Foliage/PCG biome presets actually licensed. |
| `Climate` | struct | Mean temp range, rainfall regime, prevailing wind. |
| `SeasonSet` | enum flags | Which of the four seasons change this region. |
| `WeatherSet` | array `E_WeatherState` | Permitted weather states, with weights. |
| `Water` | array | Lakes, rivers, tanks, sea, tidal channels; Water plugin body class per entry. |
| `Flora` / `Fauna` | array | Species actually modelled or heard; no invented species. |
| `Settlements` | array | Real settlements (labelled REAL) and fictional camps (labelled FICTIONAL). |
| `POIs` | array | Discoverable places, with mission hooks. |
| `AudioBed` | struct | Ambience IDs; empty until licensed recordings exist. |
| `NPCs` | array | Character IDs from the frozen roster. |
| `Missions` | array | Chapter beats and side stories. |
| `AssetDependencies` | array | What the region still needs before it can ship. |
| `Status` | enum | `Specified / Terrain / Art / Audio / Playable`. |

---

## 3. Region detail

### 3.1 `TN_CHENNAI` — George Town & the Madras High Court

- **Truth:** REAL. The High Court, George Town street grid, Parry's Corner, the Cooum and the
  Marina are real. All chase beats, safehouses and characters are fiction.
- **Reference centre:** 13.0795 N, 80.2875 E (Madras High Court). The stage area is roughly 2 × 2 km
  around George Town.
- **Terrain:** flat coastal plain, ~3–15 m. No landscape cliff system; the verticality is
  architectural, not geological.
- **Climate:** tropical wet-and-dry; hottest Apr–Jun; NE monsoon rain Oct–Dec; sea breeze in the
  afternoon.
- **Vegetation:** street trees (rain tree, neem, gulmohar), courtyard plants, no forest.
- **Water:** Cooum and Adyar estuaries, storm drains, temple tanks, Buckingham Canal. The story
  treats the drains as the hidden layer of the water system.
- **Settlements:** George Town, Parry's Corner, Mylapore edge (REAL).
- **POIs:** High Court arches (REAL), tea kadai opposite the court gate (FICTIONAL composite),
  storm-drain outflow (REAL infrastructure, fictional route), Marina service lane (REAL).
- **Chapter role:** inciting incident; blueprint stolen; first witness Meenakshi.
- **Weather set:** Clear, Cloudy, Light Rain, Heavy Rain, Thunderstorm, Fog/Mist (rare dawn mist).
- **Audio bed (planned, not authored):** traffic wash, horns, rain on brick, tea-glass clink,
  temple bell at distance.
- **Stage 4 asset needs:** modular Indo-Saracenic facades, street props, vehicles, crowd, audio.
- **Status:** Specified.

### 3.2 `TN_PICHAVARAM` — mangroves and the delta edge

- **Truth:** REAL. Pichavaram mangrove forest (Cuddalore district) and its tidal channels are real.
  The sluice fragment, catamaran characters and puzzle beats are fiction.
- **Reference centre:** 11.4289 N, 79.7766 E. The playable area is the channel maze, ~2 × 2 km.
- **Terrain:** tidal flats and mangrove islands, 0–5 m; water level moves with tide.
- **Climate:** coastal; NE monsoon dominates; humid year-round.
- **Vegetation:** Avicennia, Rhizophora and associated mangrove genera; pneumatophores and stilt
  roots are the defining shapes.
- **Fauna:** mudskippers, fiddler crabs, kingfishers, egrets, herons; the mangrove is a nursery for
  fish and prawns.
- **Water:** tidal channels; the tide is the region's clock. Water plugin bodies with a tide-driven
  water level parameter.
- **POIs:** sluice fragment island (FICTIONAL placement), watchtower (REAL type), catamaran jetty.
- **Chapter role:** Selvam's chapter; the tide puzzle; first physical proof the blueprint is a map.
- **Weather set:** Clear, Cloudy, Light Rain, Heavy Rain, Thunderstorm, Fog/Mist (morning river fog).
- **Audio bed (planned):** water lap, mangrove insects, kingfisher, distant boat engine.
- **Stage 4 asset needs:** mangrove kit (roots, prop roots, canopy), shallow-water material, boat,
  birds, audio.
- **Status:** Specified.

### 3.3 `TN_DELTA` — Cauvery delta & Thanjavur

- **Truth:** REAL. The Cauvery delta, Thanjavur, the Brihadisvara temple and the Grand Anicut
  (Kallanai) are real. Mission NPCs and the ledger plot are fiction.
- **Reference centre:** 10.7828 N, 79.1318 E (Thanjavur). The region extends east across the delta.
- **Terrain:** very low relief, ~20–90 m; the interest is water infrastructure, not mountains.
- **Climate:** hot semi-arid to tropical; SW monsoon (Jun–Sep) and NE monsoon (Oct–Dec); the delta
  depends on the Cauvery's release schedule.
- **Vegetation:** paddy, coconut, banana, canal-bank grasses; little remaining forest.
- **Water:** Cauvery distributaries, canals, temple tanks, the Grand Anicut. Water plugin rivers and
  a functioning sluice/tank prototype are required for the chapter puzzle.
- **POIs:** Brihadisvara gopuram (REAL), bronze workshop (REAL craft, fictional family), canal bund
  walk, sluice control room (FICTIONAL), paddy field grid.
- **Chapter role:** Murugan's chapter; the system was administered, not merely built; the carved key.
- **Weather set:** Clear, Cloudy, Light Rain, Heavy Rain, Thunderstorm, Fog/Mist (winter dawn mist).
- **Audio bed (planned):** paddy wind, canal water, koel, bronze workshop, distant temple drums.
- **Stage 4 asset needs:** paddy field system, canal geometry, gopuram kit, village kit, water.
- **Status:** Specified.

### 3.4 `TN_CHETTINAD` — Karaikudi mansions

- **Truth:** REAL. Chettinad, Karaikudi, Athangudi tile work and the mansion courtyard plan are
  real. The archive family and its documents are fiction.
- **Reference centre:** 10.0661 N, 78.7800 E. Playable area ~2 × 2 km of mansion streets.
- **Terrain:** semi-arid plain, ~80–110 m; flat, with tank beds and palmyra groves.
- **Climate:** hot and dry for much of the year; NE monsoon brings the main rain.
- **Vegetation:** palmyra palm, neem, banyan, dry scrub; courtyard plants.
- **Water:** courtyard rain harvesting, village tanks (oorani), deep wells. The mansion is a water
  machine disguised as a house.
- **POIs:** mansion courtyard (REAL architectural type), Athangudi tile workshop (REAL craft),
  family archive room (FICTIONAL), tank bund.
- **Chapter role:** Velu's chapter; the archive; joinery marks read as dates.
- **Weather set:** Clear, Cloudy, Light Rain, Heavy Rain, Thunderstorm, Fog/Mist (rare).
- **Audio bed (planned):** courtyard birds, brass lamp, chisel on wood, dry wind in palmyra.
- **Stage 4 asset needs:** Chettinad facade kit, courtyard modules, tile materials, interior props.
- **Status:** Specified.

### 3.5 `TN_MAMALLAPURAM` — the shore

- **Truth:** REAL. Mamallapuram, the Shore Temple, thePancha Rathas, Arjuna's Penance and the
  working stone-carving trade are real. The second half of the key is fiction.
- **Reference centre:** 12.6208 N, 80.1945 E. Playable area ~2 × 2 km of shore, rock outcrops and
  monument precinct.
- **Terrain:** granite coastal plain, 0–25 m, with low outcrops; sea to the east.
- **Climate:** coastal; hot, humid; NE monsoon; strong shore wind.
- **Vegetation:** casuarina, palm, coastal scrub; low ground cover on rock.
- **Water:** Bay of Bengal, temple tank, rock-cut channels; the only place where tank, channel and
  sea are visible at once.
- **POIs:** Shore Temple (REAL), Pancha Rathas (REAL), sculptor's yard (REAL trade), rock-cut
  channel (REAL type), sea cave (FICTIONAL).
- **Chapter role:** Velu's second chapter; the key is a carving; the shore teaches the finale.
- **Weather set:** Clear, Cloudy, Light Rain, Heavy Rain, Thunderstorm, Fog/Mist (sea mist).
- **Audio bed (planned):** surf, shore wind, chisels, gulls, distant fishing boats.
- **Stage 4 asset needs:** granite rock kit, monument set-dressing (reference-accurate), shore
  material, sea water, audio.
- **Status:** Specified.

### 3.6 `TN_NILGIRIS` — Nilgiris & Western Ghats (Stage 4 test region)

- **Truth:** REAL terrain. The DEM is a real Copernicus DSM crop centred between Ooty and
  Doddabetta. Tea estates and settlements placed in the prototype are fictional placements on real
  terrain; the shola/tea belt is a real land-cover pattern, not a surveyed boundary.
- **Reference centre:** 11.4050 N, 76.7200 E. **Stage 4 extent: 8.064 × 8.064 km** (2016 landscape
  quads at 4 m). Real elevation range in the crop: **1 896.8–2 633.1 m** (Copernicus GLO-30).
- **Terrain:** steep highland, ridges and valleys; the Doddabetta massif is the eastern high point.
  Slope-driven rock exposure and grassland on the upper shoulders, tea on the mid slopes, shola in
  the folds.
- **Climate:** montane; SW monsoon Jun–Sep; cold nights; mist and drizzle common; frost possible in
  clear winter nights on high ground.
- **Vegetation:** shola forest patches, grasslands, tea (planted), wattle (planted/invasive). **No
  vegetation assets exist yet**; the prototype must not present placeholder vegetation as final.
- **Fauna:** Nilgiri tahr, Indian gaur, Nilgiri langur, Malabar giant squirrel, great hornbill
  (regional species list; none modelled or voiced yet).
- **Water:** hill streams, estate ponds, a prototype lake/reservoir; the sanctuary spring is
  fictional and lives under the ridge.
- **POIs:** Doddabetta high point (REAL), Ooty edge (REAL settlement, fictional mission sites), tea
  estate bungalow (FICTIONAL placement), ridge trail (FICTIONAL route), Pasumai Thadam entrance
  (FICTIONAL, hidden).
- **Chapter role:** Forest Guide and Kannan; the headwater; the final choice.
- **Weather set:** Clear, Cloudy, Light Rain, Heavy Rain, Thunderstorm, Fog/Mist, plus wind and
  mountain mist modifiers. All seven states are supported by the Stage 4 controller.
- **Audio bed (planned):** shola rain, tahr call (distant), tea-estate wind, stream, estate whistle.
- **Stage 4 status:** **Terrain prototype built** (landscape, sky, fog, clouds, day/night, weather,
  water test body). Vegetation, audio, NPCs, missions: blocked/specified.

### 3.7 `TN_PASUMAI_THADAM` — the green path

- **Truth:** FICTIONAL. No real coordinates. Do not place it on a real map as a real site.
- **Concept:** a Chola-era seed vault and water sanctuary inside a Nilgiri ridge: planted terraces,
  a stone seed library and a carved hydrological register around the inner wall.
- **Terrain:** interior cave/terrace system, not open landscape. Built as a level instance inside the
  Nilgiris region, entered in the final act.
- **Climate:** stable, cool, humid; light shafts; drip and spring water.
- **Vegetation:** heritage paddy and millet terraces (fictional cultivar display); moss and ferns.
- **Water:** the spring that feeds the delta; the final image is water leaving the cave.
- **Chapter role:** the choice — open, seal, or hand the key back.
- **Stage 4 status:** Specified only. Cannot be built until a cave/terrace kit and interior
  lighting plan exist.

### 3.8 `TN_AGASTHYAMALAI` — Agasthyamalai & Southern Western Ghats

- **Truth:** REAL massif reference (`8.6180 N, 77.2460 E`, Kalakkad-Mundanthurai edge). Camps/trails are fiction.
- **Terrain:** steep metamorphic ridges (~300–1 866 m), wet evergreen shola and Myristica swamp pockets.
- **Vegetation & Wildlife:** tropical evergreen canopy, wild cardamom, Nilgiri tahr, lion-tailed macaque, hornbill.
- **Weather set:** Heavy SW + NE monsoon overlap, mist, high wind, thunderstorm. `Asset: DA_Region_Agasthyamalai`.

### 3.9 `TN_KOLLI_HILLS` — Kolli Hills & Eastern Ghats

- **Truth:** REAL massif reference (`11.2485 N, 78.3387 E`, Namakkal district). Hairpin roads & farms are real archetypes; story camps are fiction.
- **Terrain:** faulted Eastern Ghats block (~200–1 380 m), steep 70-hairpin approach, Agaya Gangai cascade gorge.
- **Vegetation & Wildlife:** moist & dry deciduous forest, medicinal flora, slender loris, barking deer, hornbill.
- **Weather set:** Clear, Cloudy, Light Rain, Mountain Fog / Mist. `Asset: DA_Region_KolliHills`.

### 3.10 `TN_DENSE_FORESTS` — Western Ghats Forest & Wildlife Corridor

- **Truth:** REAL habitat reference (`11.5800 N, 76.5500 E`, Mudumalai–Nilgiri Foothills edge). Patrol tracks are fiction.
- **Terrain:** undulating foothills (~850–1 250 m), bamboo brakes, seasonal stream beds.
- **Vegetation & Wildlife:** moist deciduous teak/bamboo, tiger, Asian elephant, Indian gaur, spotted deer, peacock.
- **Weather set:** Dawn fog, Clear, Overcast, Monsoon Rain. `Asset: DA_Region_DenseForests`.

---

## 4. What each region still needs (honest blockers)

| Region | Terrain data | Vegetation assets | Architecture | Audio | Gameplay |
| --- | --- | --- | --- | --- | --- |
| Chennai | not acquired (flat; could be modelled) | street trees missing | missing | missing | missing |
| Pichavaram | not acquired | mangrove missing | boats missing | missing | missing |
| Delta | not acquired | paddy missing | temple/village missing | missing | missing |
| Chettinad | not acquired | palmyra/scrub missing | mansion kit missing | missing | missing |
| Mamallapuram | not acquired | coastal scrub missing | monument kit missing | missing | missing |
| Nilgiris | **acquired + imported** | missing | estate kit missing | missing | prototype pawn only |
| Pasumai Thadam | n/a (interior) | missing | cave kit missing | missing | missing |

No region is "complete". The Nilgiris is the only region with real terrain in engine.

---

## 5. Real-world references used

- Tamil Nadu geography, district boundaries and place names: Survey of India / OpenStreetMap
  (ODbL) for reference only; no OSM geometry imported in Stage 4.
- Elevation: Copernicus DEM GLO-30 (see `GEOGRAPHIC_DATA_SOURCES.md`).
- The six region descriptions follow the approved story canon in `Docs/Story/WORLD_LORE.md`.
- No claim is made that the game's compressed region layout matches real distances. The layout
  diagram is **schematic**.

---

*Last updated: Stage 4 terrain import. This catalog is updated whenever a region gains real assets.*
