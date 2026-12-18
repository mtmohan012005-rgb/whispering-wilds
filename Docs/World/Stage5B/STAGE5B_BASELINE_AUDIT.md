# Stage 5B Baseline Audit — Anamalai Open World Expansion

- **Audit Date:** 2026-12-17
- **Project:** `D:\TheWhisperingWilds\TheWhisperingWilds.uproject`
- **Engine:** Unreal Engine `5.8.4` (Blueprint-first, `"Modules": []`, Windows PC `D3D11 SM5`, `Nanite = False`, `r.DynamicGlobalIlluminationMethod = 0`, `r.AntiAliasingMethod = 2`)
- **Parent Checkpoint:** `f46404f40c4c41e7b2ab0425f4859c4e83eb42bf` (`Complete Stage 5A Western Ghats world expansion`) on `stage5a-western-ghats-world`
- **Active Branch:** `stage5b-anamalai-region` (local Git only; no remote configured; no GitHub push)

---

## 1. Repository Safety, Excluded Files & Storage Health

| Check | Observed Value | Status |
|---|---|---|
| Active Git Branch & Ancestry | `stage5b-anamalai-region` directly on `f46404f40c4c41e7b2ab0425f4859c4e83eb42bf` | **Verified** |
| Tracked Working Tree Prior to Stage 5B | `0` modified or staged tracked files | **Clean** |
| Preserved Stage 5A Untracked Exclusions | `96` untracked paths untouched (`Content/Python/init_unreal.py`, `Docs/World/TAMILINADU_WORLD_DESIGN.md`, `94` legacy non-`s5a_` screenshots; `git clean` never invoked) | **Preserved** |
| Volume `D:` Storage Health | `Healthy`, `52,497,743,872 B` (`48.89 GiB`) free | **Healthy** |
| Preserved Existing Maps | `L_WhisperingWilds` (Startup/Menu), `L_TN_TestRegion_Nilgiris` (Stage 4), `L_TN_WesternGhats` (Stage 5A) | **Untouched** |

---

## 2. Target Hardware Profile (Observed Benchmark Baseline Machine)

All Stage 5A reference timings and all Stage 5B comparison runs are measured on the same physical Windows PC at `1280 × 720` (`Slate.bAllowThrottling 0`, `t.MaxFPS 0`, `r.ScreenPercentage 100`, D3D11 SM5):

| Component | Measured Value (`Win32_*`) | Optimization Implication |
|---|---|---|
| **System Model** | `Acer Acer One Z14-55N` | Thin-and-light laptop thermal/memory envelope |
| **CPU** | `Intel(R) Core(TM) i3-N305` (`8` cores / `8` threads, `1800 MHz` base) | Game-thread Tick/PCG/Audio updates must stay light |
| **GPU** | `Intel(R) UHD Graphics` (Integrated, driver `32.0.101.7088`, `2,147,479,552 B` adapter RAM) | Fill-rate, masked leaf overdraw & VRAM pool size are primary frame limiters |
| **System Memory** | `8,316,633,088 B` (`7.75 GiB` physical RAM) | Process WorkingSet must avoid loading excessive proxy/texture footprints simultaneously |

---

## 3. Stage 5A Benchmark Reference (`L_TN_WesternGhats`)

Observed directly in [STAGE5A_VERIFICATION.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5/STAGE5A_VERIFICATION.md) on the identical hardware profile above:

| Stage 5A Zone | Avg Frame (ms) | Min / Max (ms) | Avg FPS | Process RAM (MB) | Loaded Proxies | PCG Instances | Bottleneck Observed |
|---|---:|---:|---:|---:|---:|---:|---|
| `OotyHub` | `23.62` | `16.67 / 85.93` | `42.3` | `1,342.8` | `16` | `20,958` | Tile flush spikes (`85.93 ms`) |
| `PykaraMudumalai` | `26.12` | `16.67 / 107.19` | `38.3` | `1,404.5` | `2` | `0` | Water zone + initial tile load (`107.19 ms`) |
| `AvalancheHamlet` | `33.02` | `21.36 / 102.07` | `30.3` | `1,458.6` | `6` | `21,515` | Combined dense forest + hamlet + masked groundcover |
| `CoonoorTea` | `25.95` | `16.67 / 68.26` | `38.5` | `1,866.0` | `9` | `46,311` | High PCG instance count & elevated RAM (`1,866 MB`) |
| `CoonoorFalls` | `37.73` | `16.67 / 125.68` | `26.5` | `1,425.0` | `1` | `11,688` | Cascade water transparency + storm wetness glare (`M_WG_Landscape` `0.28` wet roughness) + particle overdraw |

### Stage 5B Optimization Plan Directly Addressing Stage 5A Findings
1. **Tighter Static Mesh LOD Screen Thresholds:** Shift new Anamalai flora LOD switches earlier (`[1.0, 0.28, 0.09]` vs Stage 5A `[1.0, 0.42, 0.14]`) so mid-distance canopy trees and bamboo shed high-poly geometry sooner on `Intel UHD Graphics`.
2. **Distance-Culled Stratified PCG Spawners:** Apply explicit `StartCullDistance / EndCullDistance` bounds directly on `PCGStaticMeshSpawner` mesh descriptors (`11,000–16,000 cm` for ground undergrowth & reeds; `35,000–65,000 cm` for tropical emergents) rather than relying on `46k+` unculled close-to-mid instances.
3. **Streamlined Texture Memory & Anamalai Landscape Material (`M_ANM_Landscape`):** Use crisp `512×512` normal maps + `512–1024 px` BC-compressed albedo sheets with explicit mip streaming, and raise the wet storm roughness floor in `M_ANM_Landscape` from `0.28` to an initial baseline target of `0.44` (finalized at `0.66` with a `45%` valley-floor moss blend in the completed Stage 5B material build) to remove unrealistic wet-rock glare while staying fill-rate cheap.
4. **Scoped World Partition Loading Range (`128,000 cm` / `1.28 km` on `1.008 km` tiles):** Keep active tile sets compact (`9–12` `LandscapeStreamingProxy` tiles out of `64`) for steady RAM (`<= 1,500 MB`) and lower peak streaming stalls.

---

## 4. Verified Anamalai Source Elevation & Existing Assets

- **Source DEM Tile:** `D:\TheWhisperingWilds\WorldData\DEM\Copernicus_DSM_COG_10_N10_00_E076_00_DEM.tif` (`45,925,574 B`, `SHA-256: CE4FD32BBC9A7E6BE9048FFE45AAB042DE9A857D4C15FBB2BD2FE3741FC7D683`, `EPSG:4326`, EGM2008 vertical datum, `COP-DEM_GLO-30-DGED`, `30 m` native DSM).
- **Existing Derived Heightmap Package (`WorldData/Derived/Anamalai_Valparai_8km_2017x2017_*`):**
  - Window: Centered `10.3300° N, 76.9550° E` (`lon 76.91818°–76.99182° E`, `lat 10.29354°–10.36646° N`), **`8,064 m × 8,064 m`** (`2017 × 2017` vertices @ `4.0 m/quad`).
  - Elevation Range: **`733.33 m` to `1,650.32 m`** (`916.99 m` relief, `1,121.04 m` mean, max slope `59.52°`).
  - Landscape Import Transform (from DEM metadata): `Scale = (400.0, 400.0, 179.1002)`, `Origin = (-403200.0, -403200.0, 119182.5)` cm (`0.01399 m` Z quantization).
- **Existing Stage 5A Reusable Systems Verified Present:**
  - `BP_DayNightDirector`, `BP_WeatherDirector`, `BP_WG_WeatherFX`, `MPC_Environment`, `M_SkyStars`, `M_PP_Rain`, `M_PP_NightGrade`, `NS_WG_RainSheet`, `NS_WG_WaterfallMist`
  - `BP_WorldPOIMarker`, `BP_WildlifeHabitatZone`, `BP_WorldRegionDefinition` (`DA_Region_Anamalai`), `DA_WorldRegionRegistry`, `BP_WorldMapController`, `WBP_WorldMap`.
