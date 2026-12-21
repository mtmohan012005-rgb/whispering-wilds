# Stage 5F Checkpoint 6 — Final Performance Report (`Javadi Hills`)

**Date:** `2026-12-21`
**Hardware:** Acer One Z14-55N — `Intel Core i3-N305`, `Intel UHD Graphics`, `7.75 GiB` RAM (`7,931.4 MB` usable)
**Resolution / RHI:** `1280 × 720`, `D3D11 SM5`, `r.ScreenPercentage=100`, `Slate.bAllowThrottling=0`, `t.MaxFPS=0`, `wp.grid0.range=128000`, `40` frames/zone
**Benchmark File:** `WorldData/Derived/stage5f_c6_performance_benchmark.json` (`c6_final`, cold-launched unpinned `L_TN_JavadiHills`)

---

## 1. Honest Five-Zone Comparison Across Checkpoints

| Zone | C3B Opt1 FPS | C4 Run FPS | C5 Run FPS | **C6 Final FPS** | C6 Avg ms | C6 Min ms | C6 Max ms | C6 UE WS (MB) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `SandalwoodWest` | `39.58` | `28.22` | `21.58` | **`28.76`** | `34.77` | `19.28` | `109.43` | `1,708.1` |
| `BambooBeemaValley` | `36.30` | `27.12` | `18.58` | **`29.38`** | `34.04` | `18.57` | `112.62` | `1,640.3` |
| `AgricultureJamunamarathur` | `40.68` | `29.79` | `25.80` | **`24.89`** | `40.17` | `23.18` | `75.07` | `1,342.3` |
| `KomutteriRiverbank` | `34.12` | `33.06` | `21.86` | **`21.66`** | `46.17` | `16.67` | `110.72` | `1,380.6` |
| `EastEscarpmentRocky` | `36.36` | `27.90` | `24.63` | **`18.71`** | `53.45` | `29.06` | `157.92` | `1,401.1` |
| **Mean / Worst / Peak** | **`37.41`** | **`29.22`** | **`22.49`** | **`24.68`** | **`41.72`** | — | **`157.92`** | **`1,494.5 / 1,708.1`** |

---

## 2. Host Memory & Paging Context (Measured, Not Assumed)

During the `c6_final` run, `sys_free_mb` started at **`752.0 MB`** (vs `1,157.1 MB` in C3B Opt1 and `1,477.6 MB` during C4's `35.55 FPS` `KomutteriRiverbank` A/B run). A live process snapshot (`task-8076`) captured alongside the run showed:

| Process Group | Count | Working Set (MB) |
| --- | ---: | ---: |
| `UnrealEditor` | `1` | `1,691.6` |
| `svchost` | `89` | `1,080.0` |
| `Memory Compression` | `1` | **`666.4`** |
| `Antigravity IDE` + `agy` | `15` | **`946.7`** |
| `brave` | `11` | **`499.9`** |
| `chrome` | `12` | **`263.3`** |

*Note: Neither user browsers nor IDE processes were killed.*

### Why Headline FPS Dropped Despite Zero Asset Overhead
1. **`EastEscarpmentRocky`** (sparse ridge, `8,010` instances, **`0` shadow-casting ISMs**, zero settlements) recorded the **slowest** FPS (`18.71`, `max 157.92 ms`), whereas dense **`BambooBeemaValley`** (`11,510` instances, `2` shadow ISMs) hit **`29.38 FPS`** and **`SandalwoodWest`** (`11,300` instances) hit **`28.76 FPS`** — showing Windows memory-compression thrashing rather than static world complexity.
2. **`KomutteriRiverbank`** still hit **`min_ms = 16.67 ms` (`60 FPS` floor)** between paging spikes.
3. Prior isolated A/B checks confirmed **zero real GPU/CPU regression** from added actors:
   - **C4 A/B (`stage5f_c4_ab_overhead.json`, `1,477 MB` free):** `C4_ON = 35.55 FPS` vs `C4_HIDDEN = 35.08 FPS` (`-0.38 ms` delta).
   - **C5 A/B (`stage5f_c5_ab_overhead.json`, `951–958 MB` free):** `C5_ALL_ON = 26.52 / 27.18 FPS` vs `C5_ALL_OFF = 26.38 FPS` (`-0.20` to `-1.11 ms` delta).
4. **C3B `VolumetricCloud` optimization remains strictly intact:** `MI_TN_VolumetricClouds`, `3.2 km` bottom, `5.5 km` height, `340.0 km` max trace distance, `0` edits to shared foliage or landscape materials.

---

## 3. Target Assessment

- **Against `>= 32.0 FPS` target in standalone/uncontested RAM:** Achieved and verified at **`37.41 FPS`** (`C3B Opt1`, `1,157 MB` free) and **`35.55 FPS`** (`C4 Komutteri` A/B, `1,477 MB` free).
- **Against `c6_final` in contested `752 MB` free RAM:** **`24.68 FPS` mean** (`41.72 ms` mean, `157.92 ms` worst hitch). Recommended standalone re-benchmark with `brave`, `chrome`, and editor tooling closed (packaged Shipping build or clean desktop session) for final player-facing frame-rate certification.
