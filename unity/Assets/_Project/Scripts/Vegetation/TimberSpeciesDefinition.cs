using System;
using System.Collections.Generic;
using WhisperingWilds.Gameplay;
using WhisperingWilds.World;

namespace WhisperingWilds.Vegetation
{
    public enum TimberGrowthStage
    {
        Stump = 0,
        Sapling = 1,
        YoungTree = 2,
        MatureTimber = 3
    }

    [Serializable]
    public class TimberSpeciesDefinition
    {
        public string speciesId;
        public string englishName;
        public string tamilName;
        public string logItemId;
        public int chopsRequired;
        public float regrowthDays;
        public int minYield;
        public int maxYield;
        public float minSharpnessRequired;
        public bool monsoonSensitive;
        public TamilNaduSeason preferredSeason;
    }

    /// <summary>
    /// Code-defined botanical definitions for Agasthyamalai timber species (fuelwood, bamboo, teak,
    /// and vengai), mirroring <see cref="PlantCatalog"/> so trees require zero external ScriptableObjects.
    /// </summary>
    public static class TimberSpeciesCatalog
    {
        public const string SpeciesFuelwood = "timber_fuelwood";
        public const string SpeciesBamboo = "timber_bamboo";
        public const string SpeciesTeak = "timber_teak";
        public const string SpeciesVengai = "timber_vengai";

        private static readonly Dictionary<string, TimberSpeciesDefinition> Catalog =
            new Dictionary<string, TimberSpeciesDefinition>(StringComparer.OrdinalIgnoreCase)
            {
                {
                    SpeciesFuelwood, new TimberSpeciesDefinition
                    {
                        speciesId = SpeciesFuelwood,
                        englishName = "Dry Scrub Coppice",
                        tamilName = "விறகு மரம்",
                        logItemId = WoodcutterContent.LogFuelwood,
                        chopsRequired = 2,
                        regrowthDays = 2.5f,
                        minYield = 2,
                        maxYield = 3,
                        minSharpnessRequired = 0.15f,
                        monsoonSensitive = false,
                        preferredSeason = TamilNaduSeason.Summer
                    }
                },
                {
                    SpeciesBamboo, new TimberSpeciesDefinition
                    {
                        speciesId = SpeciesBamboo,
                        englishName = "Hill Bamboo Clump",
                        tamilName = "மலை மூங்கில்",
                        logItemId = WoodcutterContent.LogBamboo,
                        chopsRequired = 3,
                        regrowthDays = 2.0f,
                        minYield = 2,
                        maxYield = 4,
                        minSharpnessRequired = 0.25f,
                        monsoonSensitive = false,
                        preferredSeason = TamilNaduSeason.SouthwestMonsoon
                    }
                },
                {
                    SpeciesTeak, new TimberSpeciesDefinition
                    {
                        speciesId = SpeciesTeak,
                        englishName = "Shola Teak",
                        tamilName = "சோலை தேக்கு",
                        logItemId = WoodcutterContent.LogTeak,
                        chopsRequired = 4,
                        regrowthDays = 5.0f,
                        minYield = 2,
                        maxYield = 3,
                        minSharpnessRequired = 0.40f,
                        monsoonSensitive = true,
                        preferredSeason = TamilNaduSeason.NortheastMonsoon
                    }
                },
                {
                    SpeciesVengai, new TimberSpeciesDefinition
                    {
                        speciesId = SpeciesVengai,
                        englishName = "Heartwood Vengai",
                        tamilName = "வேங்கை மரம்",
                        logItemId = WoodcutterContent.LogVengai,
                        chopsRequired = 6,
                        regrowthDays = 7.0f,
                        minYield = 1,
                        maxYield = 2,
                        minSharpnessRequired = 0.60f,
                        monsoonSensitive = true,
                        preferredSeason = TamilNaduSeason.Winter
                    }
                }
            };

        public static TimberSpeciesDefinition GetDefinition(string speciesId)
        {
            if (!string.IsNullOrEmpty(speciesId) && Catalog.TryGetValue(speciesId, out var def))
            {
                return def;
            }
            return Catalog[SpeciesFuelwood];
        }

        public static IEnumerable<TimberSpeciesDefinition> All => Catalog.Values;
    }
}
