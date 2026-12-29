# Stage 5H — C4 Agasthyamalai & KMTR Settlement, POI, Habitat & Navigation Manifest

- **Region:** `TN_AGASTHYAMALAI_KMTR` (`/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai`)
- **Playable Bounds (EPSG:4326):** `lon [77.18346125, 77.47653875] E`, `lat [8.48414293, 8.77585707] N` (`32.256 × 32.256 km`, `2017 × 2017`, `16.00 m/quad`)
- **Sources:** Cached OSM Overpass extract (`agasthyamalai_osm_extract.json`, ODbL 1.0, `SHA-256: 9CFD4FCA...37AF`, `osm_base: 2026-12-28T13:43:26Z`), Copernicus DEM GLO-30 DSM (`N08_00_E077_00`, `EGM2008`), NTCA / WII (MEE-TR) / IUCN regional biodiversity summaries.
- **Ethics & Protection Policy:** Zero Kani ancestral dwellings or sacred locations invented or exposed (`kani_exposure_hits = []`). No Malayali hut meshes reused for Agasthyamalai. Restricted KMTR core, Kerala Agasthyakoodam, and Manjolai/Upper Kodayar restoration zones contain **zero** unrestricted towns or residential hubs and are excluded from navigation (`NavArea_Null`) and fast travel (`RESTRICTED_NO_FAST_TRAVEL`).

## 1. Settlement & Public/Regulated Precinct Table (`8` Sites)

| Site | Coordinates (WGS84) | DEM Elev. | Source / OSM ID | Classification | Access Status | Real / Fictional | Meshes Reused |
|---|---|---|---|---|---|---|---|
| **Papanasam** | `8.71303° N, 77.36745° E` | `81.6–82.2 m` | OSM `node/979028532` | Small foothill village / gateway | `PUBLIC` | `[REAL]` | `SM_JVD_PublicHall_A`, `SM_JVD_HillHouse_A` (`×2`), `SM_WG_HamletCottage`, `SM_JVD_MarketShelter_A`, `SM_JVD_FenceCourtyard_A`, `SM_JVD_Signboard_A`, `SM_WG_MilestonePost` |
| **Papanasam Forest Checkpost** | `8.71280° N, 77.36621° E` | `84.8–86.9 m` | On OSM `SH-178` (`way/84158763`) | Ranger gate / checkpost | `REGULATED_KMTR_CHECKPOST` | `[FICTIONAL]` structure on `[REAL]` road | `SM_ANM_TimberStation`, `SM_WG_WatchTower`, `SM_JVD_ViewpointShelter_A`, `SM_JVD_Signboard_A` |
| **Ambasamudram** | `8.70389° N, 77.44755° E` | `70.8–70.9 m` | OSM `node/5300716562` | Foothill town gateway (compact edge) | `PUBLIC` | `[REAL]` | `SM_JVD_PublicHall_A`, `SM_JVD_MarketShelter_A`, `SM_JVD_HillHouse_A` (`×2`), `SM_JVD_Signboard_A` |
| **Vikramasingapuram** | `8.71418° N, 77.38929° E` | `85.5–85.6 m` | OSM `node/245581822` | Foothill town edge (`SH-178`) | `PUBLIC` | `[REAL]` | `SM_JVD_HillHouse_A`, `SM_JVD_MarketShelter_A`, `SM_JVD_Signboard_A`, `SM_WG_MilestonePost` |
| **Manimuthar Dam Public Precinct** | `8.65668° N, 77.41073° E` | `81.1–82.7 m` | North of OSM `way/84158773` | Visitor park / dam overlook | `REGULATED_FOREST_ENTRY` | `[REAL]` site / `[FICTIONAL]` props | `SM_PCM_EcoPavilion`, `SM_ANM_TimberStation`, `SM_JVD_ViewpointShelter_A`, `SM_WG_CairnStones`, `SM_JVD_Signboard_A` |
| **Agasthiyar Falls Approach** | `8.70448° N, 77.36430° E` | `96.6 m` | Near OSM `node/979027855` | Trailhead shelter | `REGULATED_FOREST_ENTRY` | `[REAL]` site / `[FICTIONAL]` props | `SM_JVD_ViewpointShelter_A`, `SM_WG_WoodenSignpost`, `SM_WG_CairnStones` |
| **Mundanthurai Sanctuary Gate** | `8.67981° N, 77.34542° E` | `212.9–213.0 m` | OSM `node/5300806941` | Interpretive checkpost only | `REGULATED_KMTR_CHECKPOST` | `[REAL]` site / `[FICTIONAL]` station | `SM_ANM_TimberStation`, `SM_JVD_Signboard_A` |
| **Karaiyar Upper Dam Lookout** | `8.65180° N, 77.31242° E` | `233.7–234.1 m` | East of OSM `way/84158787` | Dam overlook shelter only | `REGULATED_KMTR_CHECKPOST` | `[REAL]` site / `[FICTIONAL]` shelter | `SM_JVD_ViewpointShelter_A`, `SM_JVD_Signboard_A` |

*Totals:* `33` StaticMesh props (`20` colliding, `13` non-colliding signage/decor, `Nanite=False`), `5` warm non-shadow `PointLight` lanterns, `8` `PCGClearZone` pads (markers only; C2 PCG not regenerated), `3` spatial attenuated `AmbientSound` emitters (`Amb_JVD_VillageAmbience` ×2, `Amb_JVD_AgriMeadow` ×1).

**Restricted / Non-Populated Locations (Metadata Only — ZERO buildings spawned):** `Manjolai` / `Oothu` / `Nalumukku` (post-lease Madras HC restoration corridor), `Upper Kodayar`, `Servalar`, `Banatheertham`, `Agasthyamala Peak` (Kerala permit trail).

## 2. Bilingual `BP_WorldPOIMarker` POIs (`14` Total — `RegionId = TN_AGASTHYAMALAI_KMTR`)

| Marker ID | English Name | Tamil Name (`UTF-8`) | UE Loc `(X, Y, Z cm)` | Elev. (m) | Category | Real? | Default Disc. | Access / Fast Travel | Source |
|---|---|---|---|---:|---|---|---|---|---|
| `POI_AGY_Papanasam` | Papanasam Foothill Village `[REAL]` | பாபநாசம் கிராமம் `[உண்மை]` | `(412159.0, -918109.2, 8348.1)` | `82.2` | `Village` | Yes | Yes | `PUBLIC` | `node/979028532` |
| `POI_AGY_Checkpost` | Papanasam Forest Checkpost `[FICTIONAL]` | பாபநாசம் வனச் சோதனைச் சாவடி `[கற்பனை]` | `(398500.0, -923900.0, 8815.1)` | `86.9` | `ForestLocation` | No | No | `REGULATED_KMTR_CHECKPOST` | On `SH-178` |
| `POI_AGY_Ambasamudram` | Ambasamudram Gateway `[REAL]` | அம்பாசமுத்திரம் `[உண்மை]` | `(1293708.0, -817004.7, 7212.4)` | `70.8` | `Village` | Yes | Yes | `PUBLIC` | `node/5300716562` |
| `POI_AGY_Vikramasingapuram` | Vikramasingapuram `[REAL]` | விக்கிரமசிங்கபுரம் `[உண்மை]` | `(652507.2, -930803.1, 8680.9)` | `85.5` | `Village` | Yes | No | `PUBLIC` | `node/245581822` |
| `POI_AGY_AgasthiyarFalls` | Agasthyar Falls `[REAL]` | அகத்தியர் அருவி `[உண்மை]` | `(373393.8, -818349.3, 10965.1)` | `108.4` | `Waterfall` | Yes | No | `REGULATED_FOREST_ENTRY` | `node/979027855` (`Q24938562`) |
| `POI_AGY_ManimutharDam` | Manimuthar Dam Overlook `[REAL]` | மணிமுத்தாறு அணை காட்சி முனை `[உண்மை]` | `(888500.0, -296500.0, 8239.7)` | `81.1` | `Viewpoint` | Yes | No | `REGULATED_FOREST_ENTRY` | `way/84158773` |
| `POI_AGY_ManimutharFalls` | Manimuthar Waterfalls `[REAL]` | மணிமுத்தாறு நீர் வீழ்ச்சி `[உண்மை]` | `(905036.8, 120153.0, 11986.8)` | `118.6` | `Waterfall` | Yes | No | `REGULATED_FOREST_ENTRY` | `node/9230042853` |
| `POI_AGY_MundanthuraiGate` | Mundanthurai Sanctuary Gate `[REAL]` | முண்டந்துறை சரணாலய நுழைவாயில் `[உண்மை]` | `(169693.2, -550800.1, 21418.9)` | `212.9` | `ForestLocation` | Yes | No | `REGULATED_KMTR_CHECKPOST` | `node/5300806941` |
| `POI_AGY_KaraiyarDamView` | Karaiyar Upper Dam Lookout `[REAL]` | காரையாறு மேல் அணை காட்சி முனை `[உண்மை]` | `(-194000.0, -246500.0, 23501.5)` | `233.7` | `Viewpoint` | Yes | No | `REGULATED_KMTR_CHECKPOST` | `way/84158787` |
| `POI_AGY_Banatheertham` | Banatheertham Falls `[REAL] [RESTRICTED]` | பாணதீர்த்தம் அருவி `[தடை]` | `(-234329.1, 34374.1, 28448.5)` | `283.2` | `Waterfall` | Yes | No | `RESTRICTED_KMTR_CORE` / `NO_FAST_TRAVEL` | `node/979028118` |
| `POI_AGY_ServalarValley` | Servalar Valley `[REAL] [RESTRICTED]` | சேர்வலாறு பள்ளத்தாக்கு `[தடை]` | `(-422139.2, -719223.0, 24529.5)` | `244.0` | `Lake` | Yes | No | `RESTRICTED_KMTR_CORE` / `NO_FAST_TRAVEL` | `way/84158768` |
| `POI_AGY_UpperKodayar` | Upper Kodayar Reservoir `[REAL] [RESTRICTED]` | மேல் கோதையாறு நீர்த்தேக்கம் `[தடை]` | `(612005.4, 1374514.0, 131679.0)` | `1315.5` | `Lake` | Yes | No | `RESTRICTED_KMTR_RESTORATION` / `NO_FAST_TRAVEL` | `rel/17746777` |
| `POI_AGY_ManjolaiCorridor` | Manjolai Corridor `[REAL] [RESTRICTED]` | மாஞ்சோலை மறுசீரமைப்பு மண்டலம் `[தடை]` | `(838918.5, 661700.2, 94595.9)` | `944.7` | `Viewpoint` | Yes | No | `RESTRICTED_KMTR_RESTORATION` / `NO_FAST_TRAVEL` | `node/9517533433` |
| `POI_AGY_AgasthyamalaPeak` | Agasthyamala Peak `[REAL] [RESTRICTED]` | அகத்தியமலைச் சிகரம் `[கேரள அனுமதி]` | `(-926482.0, 154803.6, 181762.5)` | `1816.3` | `Peak` | Yes | No | `RESTRICTED_KERALA_PERMIT` / `NO_FAST_TRAVEL` | `node/7801544838` |

## 3. Wildlife Habitat Metadata Zones (`10` `BP_WildlifeHabitatZone`, `8/8` Biomes, **NO AI Spawned**)

Generalized guild records based on NTCA, WII MEE-TR, and regional KMTR biodiversity literature. **Zero population counts fabricated; zero sensitive herd/den/nest coordinates exposed; `NoCollision` on all sphere components; `extra_ai_chars = []`.**

| Habitat ID | Biome Category | Tamil Label (`UTF-8`) | UE Loc `(X, Y, Z cm)` | Radius (m) | Generalized Species Guild |
|---|---|---|---|---:|---|
| `HAB_AGY_EvergreenRainforest_W` | `EvergreenRainforest` | பசுமைமாறா மழைக்காடு உயிரினங்கள் | `(-720000, 260000, 118805.2)` | `260` | Lion-tailed Macaque, Great Hornbill, Nilgiri Langur *(generalized)* |
| `HAB_AGY_EvergreenRainforest_S` | `EvergreenRainforest` | தென் மேற்குத்தொடர்ச்சி பசுமைக்காடு | `(180000, 1280000, 134094.8)` | `240` | Southern wet evergreen canopy endemics |
| `HAB_AGY_SemiEvergreen` | `SemiEvergreen` | காட்டெருமை / மலை அணில் | `(120000, 340000, 110311.3)` | `240` | Indian Gaur, Malabar Giant Squirrel *(generalized)* |
| `HAB_AGY_MoistDeciduous_N` | `MoistDeciduous` | கடமான் / புள்ளிமான் | `(-80000, -880000, 57047.9)` | `240` | Sambar Deer, Spotted Deer (Chital), Wild Boar |
| `HAB_AGY_MoistDeciduous_E` | `MoistDeciduous` | புள்ளிமான் / குல்லாய் குரங்கு | `(1080000, -40000, 17985.3)` | `220` | Spotted Deer, Bonnet Macaque (foothill buffer) |
| `HAB_AGY_SholaForest` | `SholaForest` | சோலைக்காடு பறவைகள் / கேளையாடு | `(160000, 760000, 128326.2)` | `220` | Shola endemic avifauna, Barking Deer |
| `HAB_AGY_MontaneGrassland` | `MontaneGrassland` | வரையாடு / மலைப் பறவைகள் | `(435000, 935000, 124696.2)` | `220` | Nilgiri Tahr, montane raptors *(generalized range)* |
| `HAB_AGY_BambooCane` | `BambooCane` | மூங்கில் காடு வழித்தடம் | `(-220000, 360000, 62690.5)` | `220` | Bamboo/Ochlandra seasonal ungulate corridor |
| `HAB_AGY_RiparianForest` | `RiparianForest` | ஆற்றங்கரைப் பறவைகள் | `(760000, -680000, 7643.4)` | `180` | Waterbirds & riverine guild (Thamirabarani basin) |
| `HAB_AGY_RockyMountain` | `RockyMountain` | பாறைச் சிகர வல்லூறு / வரையாடு | `(-640000, -60000, 85919.2)` | `220` | Escarpment raptors & rocky-slope Tahr habitat |

*Pairwise overlaps:* **`[]` (`0` overlaps between habitats, settlements, or dams).**

## 4. Navigation Architecture (`RecastNavMesh-Default`, `agent_max_slope = 35.0°`)

- **Accessible `NavMeshBoundsVolume` (`5`, `is_spatially_loaded = False`, `DL_Navigation`):**
  1. `NavMesh_AGY_Papanasam` (`260 × 200 × 90 m` — covers Papanasam village, Checkpost approach, and `SH-178` bridge `way/548711522`)
  2. `NavMesh_AGY_Ambasamudram` (`220 × 180 × 70 m`)
  3. `NavMesh_AGY_Vikramasingapuram` (`180 × 160 × 70 m`)
  4. `NavMesh_AGY_ManimutharPublic` (`200 × 160 × 80 m` — strictly north of Manimutharu Dam wall)
  5. `NavMesh_AGY_AgasthiyarFalls` (`140 × 140 × 80 m`)
- **Exclusion `NavModifierVolume` (`6`, `AreaClass = NavArea_Null`, `DL_Navigation`):**
  1. `NavBlock_AGY_Manimuthar_Reservoir` (`3.6 × 4.2 km`, trimmed north edge `Y = -265,000` strictly south of dam & public precinct)
  2. `NavBlock_AGY_Karaiyar_Core` (`5.8 × 5.0 km`, `RESTRICTED_KMTR_CORE`)
  3. `NavBlock_AGY_Servalar_Core` (`3.2 × 2.2 km`, `RESTRICTED_KMTR_CORE`)
  4. `NavBlock_AGY_Manjolai_Restoration` (`5.6 × 4.8 km`, `RESTRICTED_KMTR_RESTORATION`)
  5. `NavBlock_AGY_UpperKodayar` (`6.2 × 4.2 km`, `RESTRICTED_KMTR_RESTORATION`)
  6. `NavBlock_AGY_Agasthyamala_Peak` (`2.4 × 2.4 km`, `RESTRICTED_KERALA_PERMIT`)

## 5. New Runtime DataLayers (`+3` → `20` Total on `L_TN_Agasthyamalai`)

- `DL_AGY_Settlements` (`Content/TheWhisperingWilds/World/DataLayers/DL_AGY_Settlements.uasset`)
- `DL_AGY_POIs` (`Content/TheWhisperingWilds/World/DataLayers/DL_AGY_POIs.uasset`)
- `DL_AGY_WildlifeHabitats` (`Content/TheWhisperingWilds/World/DataLayers/DL_AGY_WildlifeHabitats.uasset`)

*(All existing `SM_JVD_*`, `SM_ANM_*`, `SM_PCM_*`, `SM_WG_*` meshes and `Amb_JVD_*` SoundWaves were reused directly without duplicating binary meshes in Git LFS.)*
