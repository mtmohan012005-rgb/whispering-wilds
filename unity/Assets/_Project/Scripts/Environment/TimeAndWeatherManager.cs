using System;
using UnityEngine;
using WhisperingWilds.Loops;
using WhisperingWilds.World;

namespace WhisperingWilds.Atmosphere
{
    public enum WeatherState
    {
        Clear,
        Overcast,
        MonsoonRain,
        MistyFog
    }

    /// <summary>
    /// Master dynamic time-of-day and weather simulation manager for Tamil Nadu biomes.
    /// Drives real-time sun rotation, atmospheric lighting curves, and dynamic weather states
    /// (Monsoon Rain in Cauvery Delta, Mountain Mist in Nilgiris), directly propagating environmental
    /// moisture into active AgricultureSystem crops.
    /// </summary>
    public class TimeAndWeatherManager : MonoBehaviour
    {
        public static TimeAndWeatherManager Instance { get; private set; }

        [Header("Time Simulation")]
        [Range(0f, 24f)] public float timeOfDay = 10f; // 10:00 AM start
        [Tooltip("Real-time minutes for one full 24-hour cycle.")]
        public float dayDurationMinutes = 24f;
        public bool isTimeAdvancing = true;

        [Header("Sun & Atmosphere")]
        [SerializeField] private Light sunLight;
        [SerializeField] private Gradient sunColorGradient;
        [SerializeField] private AnimationCurve sunIntensityCurve;

        [Header("Weather Simulation")]
        public WeatherState currentWeather = WeatherState.Clear;
        [Tooltip("Millimeters of rainfall added per in-game hour during Monsoon.")]
        public float monsoonRainfallRate = 25f;

        [Header("Agricultural Moisture Link")]
        public AgricultureSystem agricultureSystem;

        private int lastRecordedHour = -1;
        private WorldTimeSystem authoritativeTime;

        public event Action<int> OnHourPassed;
        public event Action<WeatherState> OnWeatherChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Legacy adapter: when the authoritative world clock is present this manager only
            // mirrors it for sun/moisture consumers. It no longer owns a second simulation clock.
            authoritativeTime = WorldTimeSystem.Instance;
            if (authoritativeTime != null)
            {
                timeOfDay = authoritativeTime.HourOfDay;
                lastRecordedHour = authoritativeTime.WholeHour;
            }
        }

        private void Update()
        {
            if (authoritativeTime != null)
            {
                timeOfDay = authoritativeTime.HourOfDay;

                int authoritativeHour = authoritativeTime.WholeHour;
                if (authoritativeHour != lastRecordedHour)
                {
                    lastRecordedHour = authoritativeHour;
                    OnHourPassed?.Invoke(authoritativeHour);
                }

                var authoritativeWeather = WeatherSystem.Instance;
                if (authoritativeWeather != null)
                {
                    currentWeather = ToLegacyWeather(authoritativeWeather.CurrentWeather);
                }
            }
            else if (isTimeAdvancing)
            {
                // Standalone legacy/test scenes keep the original behaviour when no authoritative
                // WorldTimeSystem exists. This path is never used in the campaign.
                AdvanceTime(Time.deltaTime);
            }

            UpdateSunTransform();
            UpdateAgriculturalMoisture(Time.deltaTime);
        }

        /// <summary>
        /// Advances the simulation clock and fires hourly events.
        /// </summary>
        public void AdvanceTime(float deltaTimeSeconds)
        {
            float hoursPerSecond = 24f / (dayDurationMinutes * 60f);
            timeOfDay = (timeOfDay + deltaTimeSeconds * hoursPerSecond) % 24f;

            int currentHour = Mathf.FloorToInt(timeOfDay);
            if (currentHour != lastRecordedHour)
            {
                lastRecordedHour = currentHour;
                OnHourPassed?.Invoke(currentHour);
            }
        }

        /// <summary>
        /// Adjusts directional sunlight angle and intensity.
        /// </summary>
        public void UpdateSunTransform()
        {
            if (sunLight == null) return;

            // 0:00 = -90 deg (midnight), 6:00 = 0 deg (sunrise), 12:00 = 90 deg (noon), 18:00 = 180 deg (sunset)
            float sunAngle = (timeOfDay / 24f) * 360f - 90f;
            sunLight.transform.localRotation = Quaternion.Euler(sunAngle, 170f, 0f);

            // Light intensity curve evaluation
            if (sunIntensityCurve != null && sunIntensityCurve.length > 0)
            {
                sunLight.intensity = sunIntensityCurve.Evaluate(timeOfDay / 24f);
            }
            else
            {
                // Fallback math curve: peak at noon, 0 at night
                float normalizedHeight = Mathf.Sin((timeOfDay / 24f) * Mathf.PI);
                sunLight.intensity = Mathf.Max(0.05f, normalizedHeight * 1.5f);
            }
        }

        /// <summary>
        /// Injects rainfall moisture or evaporation directly into connected agricultural plots.
        /// </summary>
        public void UpdateAgriculturalMoisture(float deltaTimeSeconds)
        {
            if (agricultureSystem == null || agricultureSystem.activeCrop == null) return;

            float hoursDelta = (deltaTimeSeconds * 24f) / (dayDurationMinutes * 60f);

            if (currentWeather == WeatherState.MonsoonRain)
            {
                float moistureGain = monsoonRainfallRate * hoursDelta;
                agricultureSystem.activeCrop.currentWaterLevel = Mathf.Min(100f, agricultureSystem.activeCrop.currentWaterLevel + moistureGain);
            }
            else if (currentWeather == WeatherState.Clear && timeOfDay >= 11f && timeOfDay <= 15f)
            {
                // Midday evaporation
                float evaporation = 5f * hoursDelta;
                agricultureSystem.activeCrop.currentWaterLevel = Mathf.Max(0f, agricultureSystem.activeCrop.currentWaterLevel - evaporation);
            }
        }

        /// <summary>
        /// Transitions the world weather state.
        /// </summary>
        public void SetWeather(WeatherState newWeather)
        {
            // The legacy field is still updated immediately so standalone consumers and tests keep
            // their original behaviour. In a live campaign the authoritative weather state machine
            // is updated too and overwrites this mirror on the next frame.
            bool changed = currentWeather != newWeather;
            currentWeather = newWeather;
            if (changed) OnWeatherChanged?.Invoke(newWeather);

            if (WeatherSystem.Instance != null)
            {
                WeatherSystem.Instance.ChangeWeather(ToAuthoritativeWeather(newWeather));
            }
        }

        private static WeatherState ToLegacyWeather(WeatherType weather)
        {
            switch (weather)
            {
                case WeatherType.Mist:
                case WeatherType.Fog:
                    return WeatherState.MistyFog;
                case WeatherType.LightRain:
                case WeatherType.HeavyRain:
                case WeatherType.Thunderstorm:
                    return WeatherState.MonsoonRain;
                case WeatherType.PartlyCloudy:
                case WeatherType.Cloudy:
                case WeatherType.Windy:
                    return WeatherState.Overcast;
                default:
                    return WeatherState.Clear;
            }
        }

        private static WeatherType ToAuthoritativeWeather(WeatherState weather)
        {
            switch (weather)
            {
                case WeatherState.Overcast: return WeatherType.Cloudy;
                case WeatherState.MonsoonRain: return WeatherType.HeavyRain;
                case WeatherState.MistyFog: return WeatherType.Mist;
                default: return WeatherType.Clear;
            }
        }
    }
}
