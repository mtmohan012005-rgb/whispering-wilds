# Stage 5F Checkpoint 3 — Javadi Environment Asset Register

**Unreal Content Root:** `/Game/TheWhisperingWilds/World/JavadiHills/`
**Source Generators:** `WorldData/Scripts/build_stage5f_javadi_textures.py`, `build_stage5f_javadi_meshes.py`, `import_stage5f_javadi_assets.py`
**Renderer Policy:** `D3D11 SM5`, `Nanite = False` on all `7` new meshes.

---

## 1. New Javadi-Specific Multi-LOD Static Meshes (`7` `.uasset`, `644,967` B)

| Mesh Asset | File Size (B) | LODs | Tris (`LOD0 / LOD1 / LOD2`) | Bounds Z (cm) | Material Slots | Collision Config |
| --- | ---: | ---: | --- | --- | --- | --- |
| `SM_JVD_SandalwoodTree_A` | `99,634` | `3` | `234 / 110 / 88` | `-50.4 .. +856.3` | `bark`, `leaf` | Trunk blocking; `leaf` non-blocking |
| `SM_JVD_BambooCluster_A` | `105,128` | `3` | `450 / 240 / 104` | `-46.0 .. +987.8` | `culm`, `leaf` | `NoCollision` (prevents player snagging) |
| `SM_JVD_TamarindTree_A` | `101,632` | `3` | `234 / 158 / 92` | `-66.9 .. +1247.4` | `bark`, `leaf` | Trunk blocking; `leaf` non-blocking |
| `SM_JVD_ScrubBush_A` | `79,646` | `3` | `36 / 8 / 4` | `-14.5 .. +134.2` | `scrub` | `NoCollision` |
| `SM_JVD_BlueGraniteRock_A` | `91,440` | `3` | `126 / 60 / 24` | `-101.8 .. +174.3` | `rock` | `CTF_USE_COMPLEX_AS_SIMPLE` blocking (outward CCW fixed) |
| `SM_JVD_FallenLog_A` | `81,213` | `2` | `62 / 30` | `-1.3 .. +64.7` | `log` | `CTF_USE_COMPLEX_AS_SIMPLE` blocking |
| `SM_JVD_ExposedRoots_A` | `86,274` | `2` | `204 / 88` | `-24 .. +58` (`~2.8 m` span) | `bark` (reuses `MI_JVD_TamarindBark`) | `CTF_USE_COMPLEX_AS_SIMPLE` blocking |

Source OBJ & manifest footprint (`WorldData/Generated/JavadiHills/Meshes/`): `20` files, `235,144` bytes.

---

## 2. New Javadi Material Instances (`9` C3 MIs + `1` C2 Landscape MI = `10` files, `116,895` B)

Zero master materials were duplicated. All 9 Checkpoint 3 Material Instances reuse existing verified project masters:

| Material Instance | Reused Parent Master | Calibrated Scalar / Wind Settings |
| --- | --- | --- |
| `MI_JVD_SandalwoodBark` | `M_WG_OpaquePBR` | `BaseRoughness = 0.88`, `UVTile = 1.0` |
| `MI_JVD_TamarindBark` | `M_WG_OpaquePBR` | `BaseRoughness = 0.91`, `UVTile = 1.0` |
| `MI_JVD_BambooCulm` | `M_WG_OpaquePBR` | `BaseRoughness = 0.56`, `UVTile = 1.0` |
| `MI_JVD_LogBark` | `M_WG_OpaquePBR` | `BaseRoughness = 0.92`, `UVTile = 1.0` |
| `MI_JVD_BlueGranite` | `M_WG_RockCliffPBR` | `UVTile = 1.0` (reuses `T_KAL_HillTurf_Albedo` moss cap) |
| `MI_JVD_SandalwoodLeaf` | `M_WG_FoliageMasked` (`MPC_Environment` wind) | `RoughnessVal = 0.72`, `SubsurfaceMul = 0.18`, `WindAmpCm = 7.5` |
| `MI_JVD_TamarindLeaf` | `M_WG_FoliageMasked` (`MPC_Environment` wind) | `RoughnessVal = 0.74`, `SubsurfaceMul = 0.16`, `WindAmpCm = 6.2` |
| `MI_JVD_BambooLeaf` | `M_WG_FoliageMasked` (`MPC_Environment` wind) | `RoughnessVal = 0.72`, `SubsurfaceMul = 0.20`, `WindAmpCm = 12.5` |
| `MI_JVD_ScrubFoliage` | `M_WG_FoliageMasked` (`MPC_Environment` wind) | `RoughnessVal = 0.76`, `SubsurfaceMul = 0.16`, `WindAmpCm = 8.0` |

---

## 3. New Javadi Textures (`18` PNG sources = `4,318,813` B; `18` `.uasset` = `5,878,593` B)

- **Albedo/Normal PBR Pairs (`512×512`, `TC_DEFAULT` sRGB / `TC_NORMALMAP` linear):** `T_JVD_SandalwoodBark`, `T_JVD_TamarindBark`, `T_JVD_BambooCulm`, `T_JVD_BlueGranite`, `T_JVD_LogBark` (`10` files).
- **Foliage RGBA + Normal Pairs (`512×512`, dilated RGB edges for clean mipmaps):** `T_JVD_SandalwoodLeaf`, `T_JVD_TamarindLeaf` (connected bipinnate fronds + russet pods), `T_JVD_BambooLeaf`, `T_JVD_ScrubFoliage` (`8` files).

---

## 4. Reused Cross-Region Assets & Shared Wind Architecture

- **Wind & Weather Parameter Collection:** Reused `/Game/TheWhisperingWilds/World/Environment/MPC_Environment` (zero duplicate weather directors spawned). Verified `M_WG_FoliageMasked` drives `MP_WORLD_POSITION_OFFSET` via `MaterialExpressionAppendVector` with direct AssetRegistry dependency on `MPC_Environment` (`WindStrength`, `WindSpeed`).
- **Reused Meshes (`12`):** `SM_KAL_DeciduousTree_A`, `SM_KAL_TeakTree_A`, `SM_KAL_SholaTree_A`, `SM_KAL_OrchardTree_A`, `SM_KAL_ScrubAcacia_A`, `SM_KAL_MilletPlot_A`, `SM_KHL_JackfruitTree_A`, `SM_ANM_RiverBoulder_A`, `SM_ANM_RiverReed_A`, `SM_WG_GrassClump_A`, `SM_WG_Fern_A`, `SM_WG_DeadwoodSnag_A`.
- **Stage 5F Asset Footprint Added in Checkpoint 3:**
  - `Content/TheWhisperingWilds/World/JavadiHills/`: `Textures` `5.61 MiB` (`5,878,593` B) + `Meshes` `0.62 MiB` (`644,967` B) + `Materials` `0.11 MiB` (`116,895` B) + `PCG` `2.15 MiB` (`2,250,151` B) (`~8.48 MiB` total)
  - `ExternalActors` delta (`138 → 155` files): `41.49 MiB → 112.87 MiB` (`118,356,959` B, `+71.38 MiB` persisted across `226,057` instances in `14`-node `PCGSpatialNoise` graphs).
