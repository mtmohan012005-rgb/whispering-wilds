# Stage 5A Environment Asset Register

**Project:** The Whispering Wilds (Unreal Engine 5.8.4, Blueprint-first, D3D11 SM5 target)
**Asset Root:** `/Game/TheWhisperingWilds/World/EnvironmentArt/` (+ `/Game/TheWhisperingWilds/World/Terrain/MI_TN_WesternGhats_Landscape`)
**Total Stage 5A Environment Assets:** `69` under `EnvironmentArt/` (`28` PNG textures, `5` master materials, `15` material instances, `19` Static Meshes, `2` Niagara Systems) + `1` Landscape Material Instance (`MI_TN_WesternGhats_Landscape`)
**Preservation Policy:** Stage 4 `SM_Veg_*_TEMP` assets under `/Game/TheWhisperingWilds/World/Vegetation/Meshes/` and `BP_Settlement_NilgiriOutpost` under `/Game/TheWhisperingWilds/World/Prefabs/` remain **untouched and preserved** so `L_TN_TestRegion_Nilgiris` continues loading with zero broken references.

---

## 1. Authoring Pipeline & Technical Standards

All Stage 5A environment assets were deterministically generated inside the workspace (`WorldData/Scripts/`) and imported into UE 5.8.4 via `WorldData/Scripts/import_stage5a_env_assets.py`:

| Script | Responsibility | Output Location |
|---|---|---|
| `WorldData/Scripts/build_stage5a_env_textures.py` | Procedural Voronoi/FBM tileable PBR albedo + normal maps (`1024x1024`) and alpha-masked botanical foliage RGBA + normal sheets (`512x512`–`1024x1024`) | `WorldData/Generated/EnvironmentArt/Textures/` (`28` PNGs) |
| `WorldData/Scripts/build_stage5a_env_meshes.py` | Branching trunk/canopy trees, crossed leaf cards, stratified granite cliffs, and architectural kit OBJs with UVs, vertex normals, and multi-LOD tiers | `WorldData/Generated/EnvironmentArt/Meshes/` (`env_meshes_manifest.json` + LOD OBJs) |
| `WorldData/Scripts/import_stage5a_env_assets.py` | UE import, `TC_Normalmap` (`sRGB=False`) configuration, Master Material graph construction, `MI_WG_*` instancing, explicit LOD import, Nanite disablement, and per-section collision setup | `/Game/TheWhisperingWilds/World/EnvironmentArt/` |
| `WorldData/Scripts/build_stage5a_road_meshes.py` & `import_stage5a_road_water_assets.py` | Spline ribbon OBJs (`RoadSegment`, `TrailSegment`, `WaterfallRibbon`), animated translucent `M_WG_WaterfallCascade`, `MI_WG_MountainHighway`, and Niagara VFX templates (`NS_WG_WaterfallMist`, `NS_WG_RainSheet`) | `/Game/TheWhisperingWilds/World/EnvironmentArt/` |

> **Honest Scope Disclosure:** These `SM_WG_*` assets are custom-generated multi-LOD procedural geometry with bespoke PBR diffuse/normal/alpha sheets built specifically to replace flat solid-color Stage 4 `*_TEMP` blocks in `L_TN_WesternGhats`. They meet Stage 5A's biome differentiation, silhouette, shader, wind/wetness, and LOD budgeting requirements while remaining modular for future hero photogrammetry or Nanite art upgrades.

---

## 2. Master Materials & Material Instances

| Master Material | Shader Nodes | Shading Model & Features | Instances Driven |
|---|---|---|---|
| `M_WG_FoliageMasked` | `49` | `BLEND_MASKED` (`0.35` clip), Two-Sided Foliage SSS, UV-masked wind sway via `MPC_Environment.WindStrength` | `MI_WG_SholaLeaf`, `MI_WG_PineNeedles`, `MI_WG_TeaLeaves`, `MI_WG_FernFrond`, `MI_WG_GrassCard` |
| `M_WG_OpaquePBR` | `25` | Tiled Albedo/Normal + `MPC_Environment.Wetness` darkening (`0.65x`) & wet roughness (`0.25`) | `MI_WG_SholaBark`, `MI_WG_ConiferBark`, `MI_WG_AgedTimber`, `MI_WG_TerracottaTile`, `MI_WG_HamletPlaster`, `MI_WG_StoneWall`, `MI_WG_TrailRoad`, `MI_WG_MountainHighway` |
| `M_WG_WaterfallCascade` | `20` | `BLEND_TRANSLUCENT`, Two-Sided, `Panner` downward scrolling cascade foam + `Vertex`/UV edge fade + subtle emissive glow | Direct material on `SM_WG_WaterfallRibbon` |
| `M_WG_RockCliffPBR` | `23` | `VertexNormalWS.Z` slope mask (`>0.58`) blending granite cliff faces into highland moss tops + normal map | `MI_WG_GraniteCliff`, `MI_WG_MossyRock` |
| `M_WG_Landscape` | `41` | World XY dual-scale detail (`0.0014`) + macro (`0.00018`) grass blend, `ForestElevCm` altitude soil transition, `VertexNormalWS.Z` cliff rock exposure (`<0.86`), `WaterLevelCm` wet shoreline band, `MPC_Environment.Wetness` roughness modulation | `/Game/TheWhisperingWilds/World/Terrain/MI_TN_WesternGhats_Landscape` (`WaterLevelCm=76500`, `ForestElevCm=112000`) |

All `28` imported textures exist under `/Game/TheWhisperingWilds/World/EnvironmentArt/Textures/`:
- Foliage RGBA + Normal pairs (`10`): `T_WG_SholaLeaf`, `T_WG_PineNeedles`, `T_WG_TeaLeaves`, `T_WG_FernFrond`, `T_WG_GrassCard`.
- Surface Albedo + Normal pairs (`18`): `T_WG_SholaBark`, `T_WG_ConiferBark`, `T_WG_GraniteCliff`, `T_WG_MossyRock`, `T_WG_MeadowTurf`, `T_WG_SoilTrail`, `T_WG_AgedTimber`, `T_WG_TerracottaTile`, `T_WG_HamletPlaster`.

---

## 3. Production Multi-LOD Static Mesh Inventory

Verified directly in Unreal Engine `5.8.4` (`audit_stage5a_env.py`):

| Asset Name | Category | LODs | Tris (`LOD0..LODn`) | Bounds `X × Y × Z` (cm) | Nanite | LOD0 Collision Sections | Replaces Stage 4 Proxy |
|---|---|---:|---|---|---|---|---|
| `SM_WG_SholaTree_A` | Broadleaf Tree | 3 | `1228 / 352 / 224` | `1468.2 × 1351.2 × 1602.6` | No | `[True (bark), False (leaf)]` | `SM_Veg_Broadleaf_TEMP` |
| `SM_WG_SholaTree_B` | Broadleaf Tree | 3 | `1228 / 352 / 224` | `1320.4 × 1291.0 × 1360.1` | No | `[True (bark), False (leaf)]` | `SM_Veg_Broadleaf_TEMP` |
| `SM_WG_Conifer_A` | Montane Conifer | 3 | `852 / 312 / 164` | `897.7 × 917.6 × 1693.5` | No | `[True (bark), False (leaf)]` | `SM_Veg_Conifer_TEMP` |
| `SM_WG_TeaBush_A` | Plantation Shrub | 3 | `258 / 96 / 48` | `216.2 × 224.9 × 196.6` | No | `[True (bark), False (leaf)]` | `SM_Veg_Shrub_TEMP` |
| `SM_WG_Fern_A` | Understory Fern | 3 | `144 / 84 / 48` | `261.3 × 237.7 × 43.6` | No | `[False (leaf)]` (pass-through) | `SM_Veg_Fern_TEMP` |
| `SM_WG_GrassClump_A` | Montane Grass | 3 | `216 / 120 / 72` | `100.3 × 114.7 × 99.7` | No | `[False (leaf)]` (pass-through) | `SM_Veg_Grass_TEMP` |
| `SM_WG_CliffOutcrop_A` | Granite Cliff | 3 | `408 / 116 / 116` | `1652.4 × 1111.5 × 1297.8` | No | `[True (rock)]` | `SM_Veg_Rock_TEMP` |
| `SM_WG_Boulder_A` | Mossy Boulder | 3 | `176 / 48 / 48` | `473.4 × 332.6 × 209.1` | No | `[True (rock)]` | `SM_Veg_Rock_TEMP` |
| `SM_WG_FallenLog_A` | Forest Debris | 2 | `58 / 30` | `504.8 × 122.7 × 88.4` | No | `[True (bark)]` | `SM_Veg_Log_TEMP` |
| `SM_WG_DeadwoodSnag_A` | Deadwood Snag | 2 | `62 / 34` | `250.8 × 164.6 × 903.4` | No | `[True (bark)]` | `SM_Veg_Snag_TEMP` |
| `SM_WG_MilestonePost` | Highway Prop | 2 | `24 / 24` | `52.0 × 28.0 × 127.5` | No | `[True, True]` | Stage 4 inline cube proxy |
| `SM_WG_WoodenSignpost` | Trail Marker | 2 | `36 / 36` | `151.6 × 42.8 × 250.0` | No | `[True]` | New Stage 5A asset |
| `SM_WG_CairnStones` | Trail Cairn | 2 | `184 / 184` | `118.3 × 111.8 × 121.5` | No | `[True]` | New Stage 5A asset |
| `SM_WG_TimberBridge` | River Crossing | 2 | `180 / 180` | `1420.0 × 500.0 × 427.5` | No | `[True, True]` | Stage 4 inline bridge plank |
| `SM_WG_HamletCottage` | Ghats Dwelling | 2 | `120 / 120` | `720.0 × 620.0 × 560.0` | No | `[True, True, True, True]` | `BP_Settlement_NilgiriOutpost` cubes |
| `SM_WG_WatchTower` | Ranger Lookout | 2 | `180 / 180` | `440.0 × 440.0 × 749.0` | No | `[True, True, True]` | Stage 4 lookout cube tower |
| `SM_WG_RoadSegment` | Highway Spline Strip | 1 | `40` | `200.0 × 900.0 × 284.0` (with `-260cm` side skirts) | No | `[True]` (`BlockAll`) | New Stage 5A spline road |
| `SM_WG_TrailSegment` | Forest Trail Strip | 1 | `40` | `200.0 × 420.0 × 174.0` (with `-160cm` side skirts) | No | `[True]` (`BlockAll`) | New Stage 5A spline trail |
| `SM_WG_WaterfallRibbon` | Cascade Water Ribbon | 1 | `60` | `200.0 × 3940.0 × 720.0` | No | `[False]` (non-blocking FX) | New Stage 5A waterfall |

---

## 3B. Niagara VFX Assets

- `/Game/TheWhisperingWilds/World/EnvironmentArt/VFX/NS_WG_WaterfallMist` — instantiated at Coonoor Waterfall Crest and Kallar Plunge Pool.
- `/Game/TheWhisperingWilds/World/EnvironmentArt/VFX/NS_WG_RainSheet` — weather system rain particle template.

---

## 4. Verification Summary

- Confirmed via `audit_stage5a_env.py` and `import_stage5a_road_water_assets.py`: all 69 Stage 5A EnvironmentArt assets (`28` textures, `5` master materials, `15` instances, `19` meshes, `2` Niagara systems) plus `MI_TN_WesternGhats_Landscape` exist and compiled cleanly, Nanite `False` across all meshes, `SM_WG_Fern_A` / `SM_WG_GrassClump_A` / `SM_WG_WaterfallRibbon` configured non-blocking, and `SM_WG_RoadSegment` / `SM_WG_TrailSegment` / `SM_WG_TimberBridge` / tree trunks retain solid collision.
