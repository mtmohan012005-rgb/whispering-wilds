using System;
using System.Collections.Generic;
using WhisperingWilds.World;

namespace WhisperingWilds.Online
{
    /// <summary>
    /// Client-side projection of the room-authoritative co-op world state.
    /// Parsed from <c>joinedSuccess.worldState</c> and every
    /// <c>worldStateUpdated</c> broadcast. The server remains the only writer of
    /// clock, weather and puzzle state.
    /// </summary>
    public sealed class RoomWorldStateSnapshot
    {
        private static readonly Dictionary<string, WeatherType> WeatherById =
            new Dictionary<string, WeatherType>(StringComparer.OrdinalIgnoreCase)
            {
                { "clear", WeatherType.Clear },
                { "partly_cloudy", WeatherType.PartlyCloudy },
                { "partlycloudy", WeatherType.PartlyCloudy },
                { "cloudy", WeatherType.Cloudy },
                { "light_rain", WeatherType.LightRain },
                { "lightrain", WeatherType.LightRain },
                { "heavy_rain", WeatherType.HeavyRain },
                { "heavyrain", WeatherType.HeavyRain },
                { "thunderstorm", WeatherType.Thunderstorm },
                { "mist", WeatherType.Mist },
                { "fog", WeatherType.Fog },
                { "windy", WeatherType.Windy },
                { "hot_clear", WeatherType.HotClear },
                { "hotclear", WeatherType.HotClear },
                { "cool_clear", WeatherType.CoolClear },
                { "coolclear", WeatherType.CoolClear }
            };

        public float TimeOfDayMinutes { get; private set; } = 360f;
        public int WorldDay { get; private set; } = 1;
        public string Weather { get; private set; } = "clear";
        public long Revision { get; private set; }
        public int Seed { get; private set; }
        public float HourOfDay => TimeOfDayMinutes / 60f;

        public readonly List<string> UnlockedRegions = new List<string>();
        public readonly Dictionary<string, object> Mechanisms = new Dictionary<string, object>();
        public readonly Dictionary<string, object> NpcSociety = new Dictionary<string, object>();

        public static RoomWorldStateSnapshot FromDictionary(Dictionary<string, object> state)
        {
            var snapshot = new RoomWorldStateSnapshot();
            if (state == null) return snapshot;

            double minutes = MiniJson.GetNumber(state, "timeOfDayMinutes", 360d);
            if (double.IsNaN(minutes) || double.IsInfinity(minutes)) minutes = 360d;
            snapshot.TimeOfDayMinutes = (float)(((minutes % 1440d) + 1440d) % 1440d);

            snapshot.WorldDay = Math.Max(1, (int)MiniJson.GetNumber(state, "worldDay", 1d));
            snapshot.Revision = (long)MiniJson.GetNumber(state, "revision", 0d);
            snapshot.Seed = (int)MiniJson.GetNumber(state, "seed", 0d);

            string weather = MiniJson.GetString(state, "weather", "clear");
            snapshot.Weather = string.IsNullOrEmpty(weather) ? "clear" : weather.Trim().ToLowerInvariant();

            if (state.TryGetValue("unlockedRegions", out object regionsValue))
            {
                List<object> regions = MiniJson.AsArray(regionsValue);
                if (regions != null)
                {
                    foreach (object region in regions)
                    {
                        string id = region as string;
                        if (!string.IsNullOrEmpty(id)) snapshot.UnlockedRegions.Add(id);
                    }
                }
            }

            if (state.TryGetValue("mechanisms", out object mechanismsValue))
            {
                Dictionary<string, object> mechanisms = MiniJson.AsObject(mechanismsValue);
                if (mechanisms != null)
                {
                    foreach (KeyValuePair<string, object> pair in mechanisms)
                    {
                        snapshot.Mechanisms[pair.Key] = pair.Value;
                    }
                }
            }

            if (state.TryGetValue("npcSociety", out object npcSocietyValue))
            {
                Dictionary<string, object> npcSociety = MiniJson.AsObject(npcSocietyValue);
                if (npcSociety != null)
                {
                    foreach (KeyValuePair<string, object> pair in npcSociety)
                    {
                        snapshot.NpcSociety[pair.Key] = pair.Value;
                    }
                }
            }

            return snapshot;
        }

        public bool TryGetWeather(out WeatherType weather)
        {
            return WeatherById.TryGetValue(Weather ?? string.Empty, out weather);
        }

        public Dictionary<string, object> GetMechanismState(string mechanismId)
        {
            if (string.IsNullOrEmpty(mechanismId)) return null;
            return Mechanisms.TryGetValue(mechanismId, out object value)
                ? MiniJson.AsObject(value)
                : null;
        }

        public static string ToServerWeatherId(WeatherType weather)
        {
            switch (weather)
            {
                case WeatherType.PartlyCloudy: return "partly_cloudy";
                case WeatherType.Cloudy: return "cloudy";
                case WeatherType.LightRain: return "light_rain";
                case WeatherType.HeavyRain: return "heavy_rain";
                case WeatherType.Thunderstorm: return "thunderstorm";
                case WeatherType.Mist: return "mist";
                case WeatherType.Fog: return "fog";
                case WeatherType.Windy: return "windy";
                case WeatherType.HotClear: return "hot_clear";
                case WeatherType.CoolClear: return "cool_clear";
                default: return "clear";
            }
        }
    }
}
