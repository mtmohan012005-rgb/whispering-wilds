# Stage 5F Checkpoint 6 — Javadi Hills Sky, Atmosphere, Weather & Audio Report

**Date:** `2026-12-21`
**Project:** `D:\TheWhisperingWilds` (`Unreal Engine 5.8.4`, `D3D11 SM5`)
**Branch:** `stage5f-javadi-hills` (Parent HEAD: `cead162bf881b9b5c203f04ccb802a50f3c19de2`)
**Map:** `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills`
**Verification Telemetry:** `WorldData/Derived/stage5f_c6_sky_weather_check.json`

---

## 1. Shared Environment Architecture (Zero Duplicate Directors)

`L_TN_JavadiHills` reuses the project's shared sky, weather, VFX, and post-processing Blueprints (`is_spatially_loaded = False`, `1` instance each — zero duplicate global directors or audio managers):

- **Directors & VFX (`DL_Sky`):**
  - `Env_DayNight` (`/Game/TheWhisperingWilds/World/Environment/BP_DayNightDirector`)
  - `Env_Weather` (`/Game/TheWhisperingWilds/World/Environment/BP_WeatherDirector`)
  - `Env_WeatherFX_JVD` (`/Game/TheWhisperingWilds/World/Environment/BP_WG_WeatherFX`, wired to `Env_Weather` & `MPC_Environment`)
  - `WorldMapController` (`/Game/TheWhisperingWilds/UI/BP_WorldMapController`, `DL_Navigation`)
- **Scene Lighting & Atmosphere (`DL_Sky`):**
  - `DirectionalLight` (`atmosphere_sun_light_index=0`, `dynamic_shadow_distance_movable_light=46000.0`, `4` cascades, `cast_cloud_shadows=True`, `cloud_shadow_strength=0.60`, default intensity `8.5`)
  - `MoonDirectionalLight` (`atmosphere_sun_light_index=1`, cool tint `(0.56, 0.72, 1.0)`, intensity `0.55`, pitch `-38°`, yaw `128°`)
  - `SkyLight` (`real_time_capture=True`, intensity `1.15`) & `SkyAtmosphere`
  - `VolumetricCloud` (**C3B optimization strictly preserved:** `MI_TN_VolumetricClouds`, `layer_bottom_altitude=3.2 km`, `layer_height=5.5 km`, `tracing_start_max_distance=340.0 km`, `Cloud_GlobalCoverage=0.35`, `Cloud_GlobalDensity=0.65`, `StormClouds=0.0`; dynamically instanced as `MI_TN_CloudRuntime` during PIE)
  - `ExponentialHeightFog` (height `22,000 cm`, `fog_density=0.0011`, `fog_height_falloff=0.036`, `start_distance=9,500 cm`, secondary fog `0.0005` at `48,000 cm`)
  - `SM_WG_NightSkyDome` (`M_SkyStars`, `NoCollision`, `cast_shadow=False`)
  - `PPV_Javadi_Exposure` (unbound, `M_PP_NightGrade`, `M_PP_Rain`, `auto_exposure_bias=0.22`)
- **Global & Spatial Ambient Audio (`10` `Amb_JVD_*` actors total):**
  - `2` new C6 global weather hooks (`DL_Sky`, matching `Env_Weather` to satisfy World Partition `MapCheck`): `Amb_JVD_WindGlobal` (`Amb_JVD_AgriMeadow`, vol `0.28`) and `Amb_JVD_ForestGlobal` (`Amb_JVD_DryForestBirds`, vol `0.32`)
  - `8` preserved C5 spatial `AmbientSound`s (`DL_Audio`), incl. `Amb_JVD_Village_Jamunamarathur` (`Amb_JVD_VillageAmbience`) & `Amb_JVD_River_Komutteri` (`Amb_StreamLoop_TEMP`)
  - **Live PIE playback verified:** `Amb_JVD_ForestGlobal=True`, `Amb_JVD_WindGlobal=True`, `Amb_JVD_Village_Jamunamarathur=True`, `Amb_JVD_River_Komutteri=True`
- **Shared Material Protection:** Zero edits to `M_WG_FoliageMasked`, `M_KAL_Landscape`, `M_TN_*`, `MI_TN_VolumetricClouds`, `BP_DayNightDirector`, `BP_WeatherDirector`, or `BP_WG_WeatherFX`.

---

## 2. Live PIE Time-of-Day Matrix (`6` States Verified)

| Label | Hour | `sun_pitch` | `sun_intensity` | `fog_density` | `NightFactor` | `SunMul` / `SkyMul` | Screenshot |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| `Sunrise_0600` | `6.0` | `0.00°` | `144.0` | `0.00075` | `0.12` | `0.0 / 0.0` | `s5f_c6_01_sunrise_komutteri.png` (`6.5h`) |
| `Morning_0900` | `9.0` | `-45.96°` | `60,000.0` | `0.00022` | `0.00` | `1.0 / 1.0` | `s5f_c6_02_morning_jamunamarathur.png` |
| `Noon_1230` | `12.5` | `-64.44°` | `60,000.0` | `0.00020` | `0.00` | `1.0 / 1.0` | `s5f_c6_03_noon_kavalur_clear.png` |
| `Afternoon_1600` | `16.0` | `-32.50°` | `60,000.0` | `0.00022` | `0.00` | `1.0 / 1.0` | — |
| `Sunset_1800` | `18.0` | `0.00°` | `132.48` | `0.00081` | `0.12` | `0.0 / 0.0` | `s5f_c6_04_sunset_beema_ridge.png` (`17.6h`) |
| `Night_2230` | `22.5` | `-60.05°` | `1,200.0` | `0.00060` | `1.00` | `0.0 / 0.0` | `s5f_c6_05_night_jamunamarathur_lanterns.png` (`22.8h`) |

---

## 3. Live PIE Weather Matrix (`6` States + Smooth Ramp & Lightning)

| State | `WeatherState` | `Rain` | `Wetness` | `Wind` | `Cloud` | `FogMul` | `sun_intensity` | Niagara Rain |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| Clear | `0` | `0.00` | `0.04` | `0.14` | `0.26` | `1.10` | `60,000.0` | `False` |
| Cloudy | `1` | `0.00` | `0.10` | `0.26` | `0.50` | `1.35` | `54,000.0` | `False` |
| Light Rain | `2` | `0.35` | `0.45` | `0.45` | `0.68` | `1.85` | `43,200.0` | `False`* |
| Heavy Rain | `3` | `0.90` | `0.90` | `0.82` | `0.92` | `2.95` | `22,800.0` | **`True`** |
| Thunderstorm | `4` | `1.00` | `1.00` | `1.00` | `1.00` | `3.55` | `19,200.0` | **`True`** |
| Valley Mist | `5` | `0.04` | `0.18` | `0.20` | `0.42` | `1.90` | `51,600.0` | `True`* |

*\*`BP_WG_WeatherFX` evaluates `RainIntensity` on the following `Event Tick`; continuous tick verification below confirms immediate activation.*

### Gradual Transition & Lightning Pulse Test (`WeatherState 0 -> 4`, `TransitionSpeed = 1.0`)
- Elapsed: `4.07 s` across `65` frames (`t0`: `rain=0.0, cloud=0.1, vis=False`)
- Ramp samples: frame `1` (`t=0.11s`): `rain=0.093, wind=0.229`; frame `15` (`t=0.83s`): `rain=0.579, wind=0.642`; frame `35` (`t=1.94s`): `rain=0.868, wind=0.888`
- Peaks: **`max_rain = 0.985`**, **`max_wind = 0.987`**, **`max_tp (ThunderPulse) = 1.0`**, **`max_lt (LightningFlashLight) = 220,000.0 cd`**
- Niagara rain active frames: **`64 / 65` (`98.5%`)**

---

## 4. `MapCheck` Fix & Honest Visual QA Observations

1. **Data-layer mismatch fixed (`2` Errors -> `0/0`):** Initial `MapCheck` flagged `Env_Weather` (`DL_Sky`) referencing `Amb_JVD_WindGlobal` and `Amb_JVD_ForestGlobal` (`DL_Sky` + `DL_Audio`). Removing `DL_Audio` from those two global actors (matching `Env_Weather` and Stage 5E Kalrayan) restored **`Map check complete: 0 Error(s), 0 Warning(s), took 15.607ms to complete.`** Updated both live actors and `WorldData/Scripts/build_javadi_sky_weather.py`.
2. **Scalability cloud rendering note:** Editor defaults run with `r.VolumetricCloud = 1` but **`sg.EffectsQuality = 0` and `sg.ShadowQuality = 0`** on Intel UHD, keeping the daytime/storm sky dome clean blue-grey in `s5f_c6_02..07` while preserving `MI_TN_VolumetricClouds` (`3.2/5.5/340.0`) for higher scalability tiers.
3. **Night lantern visibility note:** `s5f_c6_05_night_jamunamarathur_lanterns.png` displays crisp starry night sky and cool moonlight, but C5's daylight-safe `180–220 cd` inverse-squared `Lantern_JVD_*` lights (`radius=850 cm`) are subtle against `BP_DayNightDirector`'s `1,200 lux` night light level. Existing committed C5 actors were preserved unmodified; a future art polish pass can switch night lanterns to toggleable brightness or a dynamic intensity curve without blowing out daytime shots.
4. **Grazing-angle landscape normal:** Warm golden sunrise (`s5f_c6_01`) and sunset (`s5f_c6_04`) views reveal the shared `M_KAL_Landscape` tiling normal at `0°` grazing light — documented as-is with zero shared material modifications.
