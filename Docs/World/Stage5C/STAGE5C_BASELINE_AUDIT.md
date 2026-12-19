# Stage 5C Baseline Audit — Kolli Hills & Eastern Ghats Open World Expansion

- **Audit Date:** 2026-12-18
- **Project:** `D:\TheWhisperingWilds\TheWhisperingWilds.uproject`
- **Engine:** Unreal Engine `5.8.4` (Blueprint-first, `"Modules": []`, Windows PC `D3D11 SM5`, `Nanite = False`, `r.DynamicGlobalIlluminationMethod = 0`)
- **Parent Checkpoint:** `5fe0db60c605128504d55dfc01d48ea4df2b698d` (`Complete Stage 5B Anamalai open world expansion`) on `stage5b-anamalai-region`
- **Active Branch:** `stage5c-kolli-hills-region` (local Git only; no remote configured; no GitHub push)

---

## 1. Repository Safety, Excluded Files & Storage Health

| Check | Observed Value | Status |
|---|---|---|
| Active Git Branch & Ancestry | `stage5c-kolli-hills-region` created cleanly from `5fe0db60c605128504d55dfc01d48ea4df2b698d` | **Verified** |
| Pre-Branch Working Tree | `0` modified tracked, `0` staged | **Clean** |
| Preserved Untracked Exclusions | All `96` Stage 5A excluded paths untouched (`Content/Python/init_unreal.py`, `Docs/World/TAMILINADU_WORLD_DESIGN.md`, `94` non-`s5b_` legacy screenshots; `git clean` & `git reset --hard` never used) | **Preserved** |
| Volume `D:` Storage Health | `exFAT`, `Healthy` / `OperationalStatus: OK`, `Volume - D: is NOT Dirty` after reboot (`39,986,397,184 B` free prior to world-map integration; read-only `chkdsk D:` recorded `0 KB` in bad sectors) | **Healthy** |
| Preserved Existing Maps | `L_WhisperingWilds`, `L_TN_TestRegion_Nilgiris`, `L_TN_WesternGhats`, `L_TN_Anamalai` | **Intouched / Preserved** |

---

## 2. Verified Kolli Hills Elevation Provenance & Topography

- **Source DEM Tile:** `D:\TheWhisperingWilds\WorldData\DEM\Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif` (`44,046,827 B`, `SHA-256: DCC1E8C6820F73FE81BC9121F8C308CA6BDC289A338AD9BB9A6A69A540D7692A`, `EPSG:4326`, EGM2008 vertical datum, `COP-DEM_GLO-30-DGED`, `30 m` native DSM).
- **Attribution:** *(c) DLR e.V. 2010-2014 and (c) Airbus DS Geo GmbH 2014-2018, provided under COPERNICUS by the European Union and ESA.*
- **Derived Window Package (`WorldData/Derived/KolliHills_EasternGhats_8km_2017x2017_*`):**
  - Window: Centered **`11.2485° N, 78.3387° E`** (`lon 78.30177°–78.37563° E`, `lat 11.21204°–11.28496° N`), **`8,064 m × 8,064 m`** (`2017 × 2017` vertices @ `4.0 m/quad` cubic resampling).
  - Elevation Statistics: **`506.84 m` to `1,338.27 m`** (`831.43 m` relief, `1,121.71 m` mean, `max_slope = 71.45°`, `p95_slope = 33.04°`).
  - Landscape Import Transform: `Scale = (400.0, 400.0, 162.3892)`, `Origin = (-403200.0, -403200.0, 92255.4)` cm (`0.01269 m` Z quantization).
  - Regional Relief Structure Observed in DEM:
    - **NW Gorge Amphitheater:** Deep dendritic rock canyon plunging from `~1,002–1,173 m` plateau rim to `506.84–643 m` floor (`NW min 506.84 m`).
    - **Western Escarpment (`31°+` slopes):** Steep red-charnockite escarpment rising from `~731 m` foothill gate (`(-380800, 70400)`) onto gentle terrain benches (`918–1,111 m`).
    - **Central Undulating Plateau:** Flat fertile basin around `(-68800, 36800)` (`1,080.5 m`, `0.58–0.7°` slope) ideal for rural hill village & market infrastructure, surrounded by terraced valleys for agroforestry.
    - **Eastern Agricultural Valley Sink:** Natural closed depression centered near `(345600, -57600)` at **`976.9 m`** (`988–1,047 m` perimeter rim), suitable for an agricultural check-dam pond without flooding cliffs.
    - **Southern & NE Montane Crests:** High shola pockets and wind-swept ridges rising to **`1,338.27 m`**.

---

## 3. Existing Shared Architecture & Stage 5B Reference Benchmark

- **Existing DataAsset & UI:** `DA_Region_KolliHills.uasset` (`3,784 B`), `DA_WorldRegionRegistry.uasset`, `F_Tamil.uasset`, `Font_Tamil.uasset`, `WBP_WorldMap.uasset`, and `BP_WorldMapController.uasset` are already present and will be extended without breaking Stage 5A/5B regions or unlocking `BTN_FastTravelLocked`.
- **Stage 5B Reference Performance Baseline (`Acer One Z14-55N`, `Intel Core i3-N305`, `Intel UHD Graphics`, `7.75 GiB` RAM, `1280 × 720`):**
  - Stage 5B Mean: **`35.28 FPS`** (`28.72 ms`), Peak RAM **`1,160.5 MB`** (Mean `869.1 MB`), Max Hitch `115.58 ms`.
  - Stage 5C Optimization Targets: Keep custom foliage/crop triangle counts ultra-compact (`4–234 tris` across 3 LODs with earlier `[1.0, 0.24, 0.07]` switch distances), disable cast shadows on all shrubs/coffee bushes/crops/grass/scrub, enforce strict PCG culling bands (`65–115 m` ground crops/scrub, `130–240 m` boulders/cliffs, `220–360 m` canopy trees), and keep waterfall emitter overdraw tight to meet or surpass `35.28 FPS` on identical hardware.
