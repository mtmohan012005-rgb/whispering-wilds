using System;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Persistence;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Shared lightweight state for Phase 1F regional occupations:
    /// Mamallapuram chisel sharpness, Chettinad brass mould cleanliness, and Madurai rosewater mist hydration.
    /// Zero per-frame polling; mutated only by explicit interactions or persisted restore.
    /// </summary>
    public static class ArtisanState
    {
        private static float chiselSharpness = 1.0f;
        private static float mouldCleanliness = 1.0f;
        private static float mistHydration = 1.0f;

        public static float ChiselSharpness => chiselSharpness;
        public static float MouldCleanliness => mouldCleanliness;
        public static float MistHydration => mistHydration;

        public static event Action OnStateChanged;

        public static void ResetForTests()
        {
            chiselSharpness = 1.0f;
            mouldCleanliness = 1.0f;
            mistHydration = 1.0f;
            OnStateChanged?.Invoke();
        }

        public static void CaptureToWorldState(WorldStateData data)
        {
            if (data == null) return;
            data.artisanChiselSharpness = Mathf.Clamp01(chiselSharpness);
            data.artisanMouldCleanliness = Mathf.Clamp01(mouldCleanliness);
            data.artisanMistHydration = Mathf.Clamp01(mistHydration);
        }

        public static void RestoreFromWorldState(WorldStateData data)
        {
            if (data == null) return;
            bool legacy = data.schemaVersion < 7;
            chiselSharpness = legacy && data.artisanChiselSharpness <= 0f ? 1.0f : Mathf.Clamp01(data.artisanChiselSharpness);
            mouldCleanliness = legacy && data.artisanMouldCleanliness <= 0f ? 1.0f : Mathf.Clamp01(data.artisanMouldCleanliness);
            mistHydration = legacy && data.artisanMistHydration <= 0f ? 1.0f : Mathf.Clamp01(data.artisanMistHydration);
            OnStateChanged?.Invoke();
        }

        public static float GetToolCondition(ArtisanOccupationKind kind)
        {
            return kind switch
            {
                ArtisanOccupationKind.StoneCarver => chiselSharpness,
                ArtisanOccupationKind.ChettinadTile => mouldCleanliness,
                ArtisanOccupationKind.MaduraiGarland => mistHydration,
                _ => 1.0f
            };
        }

        public static void ConsumeToolWear(ArtisanOccupationKind kind, float amount)
        {
            if (amount <= 0f) return;
            switch (kind)
            {
                case ArtisanOccupationKind.StoneCarver:
                    chiselSharpness = Mathf.Clamp01(chiselSharpness - amount);
                    break;
                case ArtisanOccupationKind.ChettinadTile:
                    mouldCleanliness = Mathf.Clamp01(mouldCleanliness - amount);
                    break;
                case ArtisanOccupationKind.MaduraiGarland:
                    mistHydration = Mathf.Clamp01(mistHydration - amount);
                    break;
            }
            WorldPersistenceManager.Instance?.MarkDirty();
            OnStateChanged?.Invoke();
        }

        public static bool TryMaintainTool(ArtisanOccupationKind kind, out string feedback)
        {
            ArtisanContent.EnsureInitialized();
            var inv = InventoryManager.Instance;

            switch (kind)
            {
                case ArtisanOccupationKind.StoneCarver:
                {
                    ItemData whetstone = GameDataCatalog.GetItem(ArtisanContent.WhetstoneBlock);
                    if (inv != null && whetstone != null && inv.HasItem(whetstone, 1))
                    {
                        inv.RemoveItem(whetstone, 1);
                        chiselSharpness = 1.0f;
                        feedback = L("artisan.care.chisel_whetstone", "Honed your granite chisel on a fresh shore whetstone (100%).");
                    }
                    else
                    {
                        chiselSharpness = Mathf.Max(chiselSharpness, 0.55f);
                        feedback = L("artisan.care.chisel_dry", "Dressed the chisel edge manually (55%). Buy a whetstone from Sundaram for full edge.");
                    }
                    break;
                }
                case ArtisanOccupationKind.ChettinadTile:
                {
                    mouldCleanliness = 1.0f;
                    feedback = L("artisan.care.mould_cleaned", "Rinsed lime slurry off your Athangudi brass mould and wiped the frame clean (100%).");
                    break;
                }
                case ArtisanOccupationKind.MaduraiGarland:
                {
                    mistHydration = 1.0f;
                    feedback = L("artisan.care.flower_misted", "Misted fresh malli and marigold buds with chilled paneer rosewater (100%).");
                    break;
                }
                default:
                    feedback = string.Empty;
                    return false;
            }

            WorldPersistenceManager.Instance?.MarkDirty();
            OnStateChanged?.Invoke();
            return true;
        }

        public static void AdvanceDailyWear(float daysElapsed, TamilNaduSeason season, WeatherType weather)
        {
            if (daysElapsed <= 0f) return;

            float heatDrain = (season == TamilNaduSeason.Summer && weather == WeatherType.HotClear) ? 0.16f : 0.08f;
            mistHydration = Mathf.Clamp01(mistHydration - heatDrain * daysElapsed);
            OnStateChanged?.Invoke();
        }

        public static bool IsDawnMorningBloomWindow(float worldHour) => worldHour >= 4.5f && worldHour < 11.0f;

        public static bool IsRainWeather(WeatherType weather) =>
            weather == WeatherType.LightRain || weather == WeatherType.HeavyRain || weather == WeatherType.Thunderstorm;

        public static string LocalizeName(string nameEn, string nameTa)
        {
            if (LocalizationManager.Instance != null &&
                LocalizationManager.Instance.CurrentLanguage == Language.Tamil &&
                !string.IsNullOrEmpty(nameTa))
            {
                return nameTa;
            }
            return nameEn ?? string.Empty;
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
