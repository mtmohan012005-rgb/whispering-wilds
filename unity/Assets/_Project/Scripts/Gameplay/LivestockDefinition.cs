using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhisperingWilds.Gameplay
{
    public enum LivestockSpeciesKind
    {
        KangayamCow = 0,
        MurrahBuffalo = 1,
        KodiyaduGoat = 2,
        CountryHen = 3
    }

    [Serializable]
    public class LivestockSpeciesDefinition
    {
        public string speciesId;
        public LivestockSpeciesKind kind;
        public string englishName;
        public string tamilName;
        public string feedItemId;
        public bool requiresMilkPail;
        public string primaryProductId;
        public int yieldPerHarvest;
        public bool producesManure;
        public float productionDays;
        public float dailyHungerDrain;
        public float dailyThirstDrain;
        public float rainVulnerability;
        public float heatVulnerability;
    }

    /// <summary>
    /// Authoritative definitions for the four village livestock pens anchored around
    /// Thanjavur Delta's cattle shed.
    /// </summary>
    public static class LivestockCatalog
    {
        public const string PenKangayamCow = "delta_pen_kangayam_cow";
        public const string PenMurrahBuffalo = "delta_pen_murrah_buffalo";
        public const string PenKodiyaduGoat = "delta_pen_kodiyadu_goat";
        public const string PenCountryHenCoop = "delta_pen_country_hens";

        public const string SpeciesCow = "livestock_kangayam_cow";
        public const string SpeciesBuffalo = "livestock_murrah_buffalo";
        public const string SpeciesGoat = "livestock_kodi_goat";
        public const string SpeciesHen = "livestock_country_hen";

        private static readonly Dictionary<string, LivestockSpeciesDefinition> Definitions =
            new Dictionary<string, LivestockSpeciesDefinition>(StringComparer.OrdinalIgnoreCase)
            {
                {
                    SpeciesCow, new LivestockSpeciesDefinition
                    {
                        speciesId = SpeciesCow,
                        kind = LivestockSpeciesKind.KangayamCow,
                        englishName = "Kangayam Cow",
                        tamilName = "காங்கேயம் பசு",
                        feedItemId = LivestockContent.FodderBundle,
                        requiresMilkPail = true,
                        primaryProductId = LivestockContent.FreshMilk,
                        yieldPerHarvest = 2,
                        producesManure = true,
                        productionDays = 0.65f,
                        dailyHungerDrain = 0.55f,
                        dailyThirstDrain = 0.65f,
                        rainVulnerability = 1.0f,
                        heatVulnerability = 0.8f
                    }
                },
                {
                    SpeciesBuffalo, new LivestockSpeciesDefinition
                    {
                        speciesId = SpeciesBuffalo,
                        kind = LivestockSpeciesKind.MurrahBuffalo,
                        englishName = "Dairy Buffalo",
                        tamilName = "எருமை மாடு",
                        feedItemId = LivestockContent.FodderBundle,
                        requiresMilkPail = true,
                        primaryProductId = LivestockContent.BuffaloMilk,
                        yieldPerHarvest = 2,
                        producesManure = true,
                        productionDays = 0.75f,
                        dailyHungerDrain = 0.65f,
                        dailyThirstDrain = 0.85f,
                        rainVulnerability = 0.55f,
                        heatVulnerability = 1.45f
                    }
                },
                {
                    SpeciesGoat, new LivestockSpeciesDefinition
                    {
                        speciesId = SpeciesGoat,
                        kind = LivestockSpeciesKind.KodiyaduGoat,
                        englishName = "Kodiyadu Goats",
                        tamilName = "கொடியாடு மந்தை",
                        feedItemId = LivestockContent.FodderBundle,
                        requiresMilkPail = true,
                        primaryProductId = LivestockContent.GoatMilk,
                        yieldPerHarvest = 2,
                        producesManure = true,
                        productionDays = 0.60f,
                        dailyHungerDrain = 0.45f,
                        dailyThirstDrain = 0.55f,
                        rainVulnerability = 1.15f,
                        heatVulnerability = 0.6f
                    }
                },
                {
                    SpeciesHen, new LivestockSpeciesDefinition
                    {
                        speciesId = SpeciesHen,
                        kind = LivestockSpeciesKind.CountryHen,
                        englishName = "Siruvidai Hen Coop",
                        tamilName = "சிறுவிடை கோழிப்பண்ணை",
                        feedItemId = LivestockContent.PoultryGrain,
                        requiresMilkPail = false,
                        primaryProductId = LivestockContent.CountryEggs,
                        yieldPerHarvest = 3,
                        producesManure = false,
                        productionDays = 0.50f,
                        dailyHungerDrain = 0.50f,
                        dailyThirstDrain = 0.50f,
                        rainVulnerability = 1.25f,
                        heatVulnerability = 0.8f
                    }
                }
            };

        public static LivestockSpeciesDefinition GetSpecies(string speciesId)
        {
            if (!string.IsNullOrEmpty(speciesId) && Definitions.TryGetValue(speciesId, out var def))
            {
                return def;
            }
            return Definitions[SpeciesCow];
        }

        public static string DefaultSpeciesForPen(string penId)
        {
            if (string.IsNullOrEmpty(penId)) return SpeciesCow;
            if (penId.IndexOf("buffalo", StringComparison.OrdinalIgnoreCase) >= 0) return SpeciesBuffalo;
            if (penId.IndexOf("goat", StringComparison.OrdinalIgnoreCase) >= 0) return SpeciesGoat;
            if (penId.IndexOf("hen", StringComparison.OrdinalIgnoreCase) >= 0) return SpeciesHen;
            return SpeciesCow;
        }
    }
}
