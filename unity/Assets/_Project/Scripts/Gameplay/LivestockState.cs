using System;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Localization;
using WhisperingWilds.Persistence;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Shared lightweight state for the player's cattle-shed trough hydration and weather-stress checks.
    /// Zero per-frame polling; mutates only upon explicit player actions or persisted restore.
    /// </summary>
    public static class LivestockState
    {
        private static float troughWaterLevel = 0.85f;

        public static float TroughWaterLevel => troughWaterLevel;

        public static event Action OnStateChanged;

        public static void ResetForTests()
        {
            troughWaterLevel = 0.85f;
            OnStateChanged?.Invoke();
        }

        public static void RestoreSaveState(float waterLevel)
        {
            troughWaterLevel = Mathf.Clamp01(waterLevel);
            OnStateChanged?.Invoke();
        }

        public static void CaptureToWorldState(WorldStateData data)
        {
            if (data == null) return;
            data.livestockTroughWaterLevel = Mathf.Clamp01(troughWaterLevel);
        }

        public static void RestoreFromWorldState(WorldStateData data)
        {
            if (data == null) return;
            float level = data.schemaVersion < 6 && data.livestockTroughWaterLevel <= 0f ? 0.85f : data.livestockTroughWaterLevel;
            RestoreSaveState(level);
        }

        public static void RefillTrough()
        {
            troughWaterLevel = 1.0f;
            WorldPersistenceManager.Instance?.MarkDirty();
            OnStateChanged?.Invoke();
        }

        public static void ConsumeTroughWater(float amount)
        {
            if (amount <= 0f) return;
            troughWaterLevel = Mathf.Clamp01(troughWaterLevel - amount);
            OnStateChanged?.Invoke();
        }

        public static bool IsWeatherStressfulForPasture(TamilNaduSeason season, WeatherType weather)
        {
            if (weather == WeatherType.HeavyRain || weather == WeatherType.Thunderstorm) return true;
            if (season == TamilNaduSeason.Summer && weather == WeatherType.HotClear) return true;
            return false;
        }

        public static bool IsStormWeather(WeatherType weather) =>
            weather == WeatherType.HeavyRain || weather == WeatherType.Thunderstorm;

        public static string LocalizeSpeciesName(LivestockSpeciesDefinition def)
        {
            if (def == null) return string.Empty;
            if (LocalizationManager.Instance != null &&
                LocalizationManager.Instance.CurrentLanguage == Language.Tamil &&
                !string.IsNullOrEmpty(def.tamilName))
            {
                return def.tamilName;
            }
            return def.englishName;
        }

        public static string LocalizeItemName(ItemData item, string fallbackId)
        {
            if (item == null) return fallbackId ?? string.Empty;
            if (LocalizationManager.Instance != null &&
                LocalizationManager.Instance.CurrentLanguage == Language.Tamil &&
                !string.IsNullOrEmpty(item.itemNameTa))
            {
                return item.itemNameTa;
            }
            return string.IsNullOrEmpty(item.itemNameEn) ? fallbackId : item.itemNameEn;
        }

        public static string L(string key, string englishFallback, params object[] args)
        {
            string template = englishFallback;
            if (LocalizationManager.Instance != null)
            {
                string localized = LocalizationManager.Instance.Get(key);
                if (!string.IsNullOrEmpty(localized) && !localized.StartsWith(LocalizationDatabase.FallbackKeyPrefix, StringComparison.Ordinal))
                {
                    template = localized;
                }
            }
            return (args != null && args.Length > 0) ? string.Format(template, args) : template;
        }
    }
}
