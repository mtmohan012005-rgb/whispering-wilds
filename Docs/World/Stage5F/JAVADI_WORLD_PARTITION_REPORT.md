# Stage 5F Checkpoint 2 — Javadi Hills World Partition & Data Layer Report

**Map:** `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills`
**ExternalActors Disk Folder:** `Content/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_JavadiHills` (`138` files, `43,506,269` bytes / `41.49 MiB`)
**ExternalObjects Disk Folder:** `Content/__ExternalObjects__/TheWhisperingWilds/Maps/L_TN_JavadiHills` (`5` files, `10,087` bytes)

---

## 1. World Partition Layout & Streaming Proxies

- **Streaming layout:** OpenWorld `8 x 8` partition grid producing **`64` `LandscapeStreamingProxy` actors**.
- **Measured proxy footprint:** Each proxy covers `352800.0 cm x 352800.0 cm` (`3.528 km x 3.528 km`), summing across `8 x 8` tiles to `28.224 km x 28.224 km` (`[-1411200.0 .. +1411200.0]` cm on X and Y).
- **Actor descriptor parity:**
  - `WorldPartitionBlueprintLibrary.get_actor_descs()` count: `138`
  - Loaded level actors count (when all descriptors pinned): `138`
  - On-disk `.uasset` count in `__ExternalActors__`: `138` (`0` missing external actor files)
- **Actor breakdown (`138` total):**
  - `Landscape`: `1` (`is_spatially_loaded = False`)
  - `LandscapeStreamingProxy`: `64` (`is_spatially_loaded = True`)
  - `WorldPartitionHLOD`: `64` (`is_spatially_loaded = False` on HLOD template instances; default layer assigned)
  - Sky/Atmosphere (`DirectionalLight`, `SkyAtmosphere`, `SkyLight`, `ExponentialHeightFog`, `VolumetricCloud`, `SM_SkySphere`): `6` (`is_spatially_loaded = False`)
  - Infrastructure (`WorldDataLayers`, `WorldPartitionMiniMap`, `PlayerStart`): `3` (`PlayerStart` placed cleanly on Jamunamarathur plateau at `+120 cm` above terrain, `is_spatially_loaded = False`)

---

## 2. HLOD Configuration

- **HLOD Layer Asset:** `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills_HLOD0_Instancing` (`1,641` bytes)
- **WorldPartition Default HLOD Layer:** `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills_HLOD0_Instancing.L_TN_JavadiHills_HLOD0_Instancing`
- **Verified HLOD Layer Settings:**
  - `layer_type`: `HLODLayerType.INSTANCING`
  - `is_spatially_loaded`: `False`
  - `cell_size`: `25600` (`256 m`)
  - `loading_range`: `51200.0` (`512 m`)
  - `parent_layer`: `None`
- **Pre-generated proxy HLOD actors:** `64` `WorldPartitionHLOD` actors present and surviving fresh reload.

---

## 3. Runtime Data Layers (`11` Registered in `WorldDataLayers`)

All `11` Data Layer assets reside in `Content/TheWhisperingWilds/World/DataLayers/`, have `DataLayerType = Runtime`, `LoadFilter = None`, and are registered as `DataLayerInstance`s inside `L_TN_JavadiHills` (`InitialRuntimeState = Activated`, `InitiallyVisible = True`, `LoadedInEditor = True`):

### Shared World Data Layers (`7`, Reused)
| Data Layer | Type | Role in `L_TN_JavadiHills` (Checkpoint 2) |
| --- | --- | --- |
| `DL_Terrain` | `Runtime` | Assigned to `1` `Landscape` + `64` `LandscapeStreamingProxy` actors (`65` actors) |
| `DL_Sky` | `Runtime` | Assigned to `6` global sky/lighting/fog actors (`is_spatially_loaded = False`) |
| `DL_Water` | `Runtime` | Registered and ready for Checkpoint 3 rivers/waterfalls/reservoir |
| `DL_Vegetation` | `Runtime` | Registered and ready for Checkpoint 4 PCG & biome layers |
| `DL_RoadsSettlements` | `Runtime` | Registered and ready for Checkpoint 3 roads, bridges, and settlements |
| `DL_Navigation` | `Runtime` | Registered for navigation/bounds systems |
| `DL_Audio` | `Runtime` | Registered for ambient soundscapes |

### Javadi Regional Data Layers (`4`, Created in Checkpoint 2)
| Data Layer | File Size (bytes) | Type | Intended Regional Coverage |
| --- | ---: | --- | --- |
| `DL_JVD_KavalurPlateau` | `1,550` | `Runtime` | Western observatory plateau (`~705 m`) & surrounding highland spurs |
| `DL_JVD_JamunamarathurValley` | `1,580` | `Runtime` | Central Jamunamarathur upland valley (`~703 m`) & settlements |
| `DL_JVD_KomutteriBasin` | `1,550` | `Runtime` | Komutteri Lake depression (`~693 m`) & upper drainage |
| `DL_JVD_CheyyarEscarpment` | `1,565` | `Runtime` | Eastern escarpment slopes & Cheyyar/Agaram outflow ridges (`~407 m`) |
