# Stage 5F Checkpoint 3B — Foliage & Rendering Optimization Report

**Date:** `2026-12-21`
**Target:** `≥ 32.0 FPS` mean at `1280 × 720` (`D3D11 SM5`, `Acer One Z14-55N`, `i3-N305`, `Intel UHD Graphics`) without reducing forest density, clearings, exposed roots, rocky ridges, or biome identity.
**Result Achieved:** **`37.41 FPS` mean (`26.84 ms`, `+18.40 FPS` / `+96.8%` vs `19.01 FPS` baseline; beats Stage 5E Kalrayan's `36.78 FPS`)**

---

## 1. Optimization Applied (Single Reversible Package)

| Field | Before (C3 Baseline) | After (C3B Optimization #1) |
| --- | --- | --- |
| Modified Asset (Javadi-only) | `/Game/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_JavadiHills/B/65/N2PBSHNS6F10ETJZ9D9WH3` (`VolumetricCloud`) | Same single actor package |
| `material` | `/Engine/EngineSky/VolumetricClouds/m_SimpleVolumetricCloud_Inst` | `/Game/TheWhisperingWilds/World/Environment/MI_TN_VolumetricClouds` *(reused Stage 5A–5E standard)* |
| `layer_bottom_altitude` (km) | `5.0` | `3.2` |
| `layer_height` (km) | `10.0` | `5.5` |
| `tracing_start_max_distance` (km) | `350.0` | `340.0` |
| `tracing_max_distance` (km) | `50.0` | `50.0` *(unchanged)* |
| `view_sample_count_scale` | `1.0` | `1.0` *(unchanged)* |
| `shadow_view_sample_count_scale` | `1.0` | `1.0` *(unchanged)* |
| `stop_tracing_transmittance_threshold` | `0.005` | `0.005` *(unchanged)* |

- **Zero shared assets modified:** `M_WG_FoliageMasked` (`31` referencers across `6` regions), `MI_TN_VolumetricClouds`, `M_KAL_Landscape`, `Config/DefaultEngine.ini`, and all Stage 5A–5E maps/assets remain completely untouched.
- **Reversibility:** Restoring the `4` actor properties above (`m_SimpleVolumetricCloud_Inst`, `5.0`, `10.0`, `350.0`) reverts this change completely in one package save.

---

## 2. Five-Zone Before vs. After Benchmark (`stage5f_c3b_baseline.json` vs. `stage5f_c3b_opt1_clouds.json`)

Exact same cameras, `1280 × 720`, `D3D11 SM5`, `40` frames/zone, `r.ScreenPercentage = 100`, `wp.grid0.range = 128000`, unpinned fresh boot (`RobloxPlayerBeta` closed, `chrome` `~293–322 MB`):

| Zone | PCG Inst | Baseline FPS / ms | Opt #1 FPS / ms | Delta FPS / ms | Baseline → Opt #1 Min/Max (ms) | Mem (MB) |
| --- | ---: | ---: | ---: | ---: | --- | ---: |
| `SandalwoodWest` | `11,300` | `17.62` / `56.76` | **`39.58` / `25.27`** | **`+21.96` (`2.25×`)** | `30.41/88.03` → `16.67/92.95` | `1,641.7 → 1,455.6` |
| `BambooBeemaValley` | `11,544` | `17.03` / `58.73` | **`36.30` / `27.55`** | **`+19.27` (`2.13×`)** | `37.54/79.95` → `16.67/82.35` | `1,740.9 → 1,498.1` |
| `AgricultureJamunamarathur` | `13,144` | `23.40` / `42.73` | **`40.68` / `24.58`** | **`+17.28` (`1.74×`)** | `16.69/108.67` → `16.68/92.04` | `1,768.2 → 1,298.8` |
| `KomutteriRiverbank` | `14,757` | `16.97` / `58.94` | **`34.12` / `29.31`** | **`+17.15` (`2.01×`)** | `48.16/81.04` → `18.91/81.94` | `1,774.4 → 1,304.3` |
| `EastEscarpmentRocky` | `8,010` | `20.05` / `49.87` | **`36.36` / `27.50`** | **`+16.31` (`1.81×`)** | `21.32/72.33` → `18.17/91.32` | `1,781.4 → 1,313.6` |
| **5-Zone Mean / Peak** | `11,751` avg | **`19.01` / `53.41`** | **`37.41` / `26.84`** | **`+18.40` (`+96.8%`)** | worst `108.67 → 92.95 ms` | **`1,741.3/1,781.4 → 1,374.1/1,498.1`** |

- **RAM improvement:** `-367.2 MB` mean working set (`-283.3 MB` peak), because `MI_TN_VolumetricClouds` skips the heavier default cloud layer trace allocation/buffer footprint.
- **Stage 5E reference:** Beats Kalrayan's `36.78 FPS` (`+0.63 FPS`).

---

## 3. Candidate Changes Evaluated & Intentionally NOT Applied

| Candidate Optimization | Measured Delta (Post-Opt1) | Decision & Reason |
| --- | --- | --- |
| Modify `M_WG_FoliageMasked` shader | Not needed (`< 1.6 ms` total forest cost) | **Skipped:** `31` referencers across all `6` regions; modifying risks cross-region regressions with negligible gain |
| Disable / reduce PCG foliage shadow flags | `-0.51 ms` (`ShowFlag.DynamicShadows 0`) | **Skipped:** Already near-free at `r.ShadowQuality = 0`; preserves shadow metadata for higher scalability presets |
| Push `LOD1/LOD2` screen sizes earlier | `-0.43 ms` (`r.StaticMeshLODDistanceScale 2`) | **Skipped:** `SM_JVD_*` meshes are already ultra-lean (`234/110/88` tris); pushing LODs earlier would hurt canopy silhouette for `< 0.5 ms` |
| Reduce PCG instance counts / clearings | Not needed | **Skipped:** All `226,057` instances, `6,852` exposed roots, and Perlin2D clearings preserved intact |
| Tune `ExponentialHeightFog` (`density=0.0436`, `start=0`) | `-2.13 ms` (`ShowFlag.Fog 0`) | **Deferred to Checkpoint 4 (sky/weather):** Keep atmospheric tuning aligned with `BP_DayNightDirector` / `BP_WeatherDirector` (Stage 5E uses `density=0.0012`, `start_distance=9500.0`) |
| `m_SimpleVolumetricCloud_Inst` tuned (`h=4.0`, `vs=0.35`, `tm=25`) | `34.49 FPS` (`29.00 ms`) | **Not saved (alternative documented):** Preserved puffy clouds (`s5f_c3b_cloudtest_simple_tuned.png`), but `MI_TN_VolumetricClouds` matches Stages 5A–5E (`37.41 FPS` mean, ready for `BP_WeatherDirector`) |

---

## 4. Visual-Quality Comparison (`s5f_c3b_base_01..07.png` vs. `s5f_c3b_opt1_01..07.png`)

All `7` matched `1280 × 720` viewpoint pairs were visually inspected side by side:
- **Foliage, canopies, clearings, roots & rocky ridges:** Identical density, heights, olive-emerald shading, Perlin2D clearing boundary (`_02_bamboo`), flush exposed roots (`_06_roots_closeup`), elevated grove sweep (`_07_elev_sandalwood`), and solid granite escarpment boulders (`_05_rocky_ridge`). Zero pop-in, zero missing foliage detail, zero material artifacts.
- **Sky appearance trade-off (documented transparently):** Baseline `m_SimpleVolumetricCloud_Inst` showed dense puffy white clouds overhead; `MI_TN_VolumetricClouds` at its default `Cloud_GlobalCoverage = 0.35` / `Cloud_GlobalDensity = 0.65` renders a clear dry-season Tamil Nadu sky (consistent with Stages 5A–5E clear weather). Checkpoint 4 will wire `BP_WeatherDirector` to raise `Cloud_GlobalCoverage` and `StormClouds` dynamically during overcast/monsoon states — and our live `Cloud_GlobalCoverage = 0.60` test confirmed **`37.07 FPS`** headroom under heavier cloud coverage.
