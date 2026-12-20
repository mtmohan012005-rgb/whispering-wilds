# Kalrayan Hills Sky, Atmosphere & Dynamic Weather Report

## 1. Shared Director Architecture (No Duplicate Controllers)
`L_TN_KalrayanHills` reuses the project's shared sky/weather Blueprint architecture without duplicating global controllers:
- `Env_DayNight` (`/Game/TheWhisperingWilds/World/Environment/BP_DayNightDirector`)
- `Env_Weather` (`/Game/TheWhisperingWilds/World/Environment/BP_WeatherDirector`)
- `Env_WeatherFX_KAL` (`/Game/TheWhisperingWilds/World/Environment/BP_WG_WeatherFX`, wired to `Env_Weather` and `MPC_Environment`)
- Scene Atmosphere (`DL_Sky`, `is_spatially_loaded = False`): `DirectionalLight` (intensity `8.5`, `dynamic_shadow_distance_movable_light=46000`, `4` cascades, `cast_cloud_shadows=True`, `cloud_shadow_strength=0.65`), `SkyLight` (`real_time_capture=True`, `intensity=1.15`), `SkyAtmosphere`, `VolumetricCloud` (`MI_TN_VolumetricClouds`, layer `3.2–8.7 km`), `ExponentialHeightFog` (`density=0.0012`, `height_falloff=0.036`, `start_distance=9500`, secondary height fog offset `46000`), `MoonDirectionalLight` (`atmosphere_sun_light_index=1`, cool moonlight `0.55`), `SM_WG_NightSkyDome` (`M_SkyStars`), and unbound `PPV_Kalrayan_Exposure` (`M_PP_NightGrade`, `M_PP_Rain`, `auto_exposure_bias=0.22`).
- Global Regional Ambience (`DL_Sky`): `Amb_KAL_WindGlobal` (`Amb_KAL_RidgeMonsoonWind`) and `Amb_KAL_ForestGlobal` (`Amb_KAL_ForestBreeze`) — both verified actively playing in PIE (`{'Amb_KAL_ForestGlobal': True, 'Amb_KAL_WindGlobal': True}`).

## 2. Live PIE Verification Matrix (All Times of Day & 6 Weather States)

| Scenario Verified in PIE | Time (Hr) | WeatherState | `RainIntensity` (`MPC`) | `Wetness` (`MPC`) | `NightFactor` (`MPC`) | Notes / Screenshot |
|---|---|---|---|---|---|---|
| Morning Vellimalai Village | `9.0` | `0` (Clear) | `0.0` | `0.05` | `0.0` | `s5e_pie_01_morning_vellimalai_village.png` |
| Morning Mist / Sunrise over Gomukhi Dam | `7.8` | `5` (Mist) | `0.04` | `0.18` | `0.0` | `fogMul=1.85`, `s5e_pie_02_sunrise_gomukhi_dam.png` |
| Noon Clear at Karumandurai Orchards | `11.8` | `0` (Clear) | `0.0` | `0.05` | `0.0` | `s5e_pie_03_noon_karumandurai_orchards.png` |
| Heavy Monsoon at Periyar Falls Gorge | `13.8` | `3` (Heavy Rain) | `0.90` | `0.90` | `0.0` | `fogMul=3.0`, wet ground & Niagara streaks (`s5e_pie_04`) |
| Afternoon Overcast at Chinna Hamlet | `15.0` | `1` (Cloudy) | `0.0` | `0.10` | `0.0` | `s5e_pie_05_afternoon_chinna_hamlet.png` |
| Sunset at Periya Overlook (1170 m) | `17.2` | `1` (Cloudy) | `0.0` | `0.06` | `0.0` | Low warm sun & crest shadows (`s5e_pie_06`) |
| Thunderstorm & Lightning at Manimuktha Bridge | `14.5` | `4` (Storm) | `1.0` | `1.0` | `0.0` | `fogMul=3.6`, wet surfaces (`s5e_pie_07`) |
| Light Rain Check | `10.2` | `2` (Light Rain) | `0.35` | `0.45` | `0.0` | Niagara rain visible (`rain_vis=True`) |
| Night Stars, Moonlight & Village Lanterns | `23.0` | `0` (Clear) | `0.0` | `0.0` | `1.0` | Warm amber point lights (`s5e_pie_08`) |

## 3. Gradual Transition & Lightning Verification
Setting `TransitionSpeed = 1.0` from Clear (`WeatherState = 0`, `rain = 0.0`, `cloud = 0.1`, `vis = False`) to Thunderstorm (`WeatherState = 4`) across a continuous `4.0 s` PIE tick monitor (`137` frames in `verify_stage5e_pie_suite.ps1` `task-5818`) produced smooth ramp-up and active storm lightning:
- **`max_rain`: `0.984`**
- **`max_tp` (`ThunderPulse`): `1.0`**
- **`max_lt` (Lightning `PointLight` peak): `220,000.0`**
- **Niagara active frames: `136 / 137`** (`99.3%` during storm ramp)
