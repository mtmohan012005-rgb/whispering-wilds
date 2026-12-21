# Stage 5F Checkpoint 2 — Javadi Hills Landscape Material Report

**Selected Master Material (Reused, Not Duplicated):**
`/Game/TheWhisperingWilds/World/KalrayanHills/Materials/M_KAL_Landscape.M_KAL_Landscape`

**Javadi Material Instance Created:**
`/Game/TheWhisperingWilds/World/JavadiHills/Materials/MI_TN_JavadiHills_Landscape.MI_TN_JavadiHills_Landscape` (`8,232` bytes on disk)

---

## 1. Master Material Comparison & Selection Rationale

All four existing landscape master materials in the project were inspected on disk and via UE Material Editing API before selecting a parent for Javadi Hills:

| Master Material | Expressions | Tunable Scalar Parameters | Underlying Textures / Scale Design | Selection Decision |
| --- | ---: | --- | --- | --- |
| `M_TN_Landscape` | `14` | `WaterLevelCm` only | `0` textures (untextured baseline ramp) | Rejected — lacks surface textures/normal detail |
| `M_ANM_Landscape` | `94` | `ForestElevCm`, `WaterLevelCm` | `T_ANM_WetGneiss`, `T_ANM_HumusLoam`, `T_ANM_GrassHillsTurf` (`0.0014` `8km` scale) | Rejected — heavier shader cost + wet rainforest palette |
| `M_PCM_Landscape` | `76` | `ForestElevCm`, `WaterLevelCm` | `T_PCM_GraniteGneiss`, `T_PCM_ValleyLoam`, `T_PCM_EmeraldTurf` (`0.0014` `8km` scale) | Rejected — higher expression count than `M_KAL_Landscape` |
| `M_KAL_Landscape` | **`51`** | `ForestElevCm`, `WaterLevelCm` | `T_KAL_ClayLoam_Albedo`, `T_KAL_HillTurf_Albedo`, `T_KAL_Charnockite_Albedo/Normal` | **Selected** — lightest textured master (`51` expr), tuned for `28.224 km` (`14 m/quad`) Eastern Ghats relief, roughness clamped `>= 0.68` for Intel UHD |

No master material was duplicated.

---

## 2. Javadi Instance Calibration (`MI_TN_JavadiHills_Landscape`)

| Parameter | Kalrayan Reference (`MI_TN_KalrayanHills_Landscape`) | Javadi Value (`MI_TN_JavadiHills_Landscape`) | Terrain & Surface Justification (`208.23–1164.11 m` relief) |
| --- | ---: | ---: | --- |
| `WaterLevelCm` | `18600.0` | **`22000.0`** (`220.0 m`) | Matches lowest Javadi valley exits (`208.23 m`), exposing rocky Charnockite riverbank/channel aprons along foothill corridors |
| `ForestElevCm` | `25500.0` | **`46000.0`** (`460.0 m`) | Places warm red-brown clay loam (`T_KAL_ClayLoam_Albedo`) across lower foothill plains, Cheyyar outflow valleys (`407.20 m`), and ravines while blending upland plateaus (`639–1164 m`) into Eastern Ghats hill turf (`T_KAL_HillTurf_Albedo`) |

- **Slope-based rock exposure:** Inherited `VertexNormalWS.Z < 0.78` blend exposes `T_KAL_Charnockite_Albedo` and `T_KAL_Charnockite_Normal` along steep Javadi escarpments, canyon walls, and ridge breaks.
- **Material assignment parity:** Assigned on the main `Landscape` actor and verified persistent on all `64` `LandscapeStreamingProxy` actors after fresh editor restart.
- **Visual verification (`Docs/World/Screenshots/s5f_c2_*.png`):** Confirmed crisp multi-elevation separation (olive-green upland turf on plateaus, red-brown clay loam on valleys/outflows, Charnockite rocky transition on steep escarpments, zero proxy seams or shader errors).
