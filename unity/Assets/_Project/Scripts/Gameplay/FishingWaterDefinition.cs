using System;
using System.Collections.Generic;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    public enum TidePhase
    {
        LowTide = 0,
        FloodTide = 1,
        HighTide = 2,
        EbbTide = 3
    }

    public enum FishingSpotStage
    {
        Idle = 0,
        WaitingForBite = 1,
        BiteHooked = 2,
        Depleted = 3
    }

    [Serializable]
    public class FishingSpotDefinition
    {
        public string spotId;
        public string englishName;
        public string tamilName;
        public int maxFishStock;
        public float replenishDays;
        public bool requiresCastNetInChannel;
        public bool stormExposed;
        public string primaryCatchId;
        public string secondaryCatchId;
        public string monsoonBonusCatchId;
    }

    /// <summary>
    /// Code-defined catalog of Pichavaram estuary & coastal water spots and catch selection
    /// driven by tidal cycle, Tamil Nadu season, weather, gear, and bait.
    /// </summary>
    public static class FishingWaterCatalog
    {
        public const string SpotEastCreek = "pichavaram_spot_east_creek";
        public const string SpotSouthChannel = "pichavaram_spot_south_channel";
        public const string SpotBoatEdge = "pichavaram_spot_boat_edge";
        public const string SpotNorthShade = "pichavaram_spot_north_shade";
        public const string SpotSandbar = "pichavaram_spot_sandbar";

        private static readonly Dictionary<string, FishingSpotDefinition> Catalog =
            new Dictionary<string, FishingSpotDefinition>(StringComparer.OrdinalIgnoreCase)
            {
                {
                    SpotEastCreek, new FishingSpotDefinition
                    {
                        spotId = SpotEastCreek,
                        englishName = "East Mangrove Creek",
                        tamilName = "கிழக்கு சதுப்புக் கால்வாய்",
                        maxFishStock = 4,
                        replenishDays = 1.0f,
                        requiresCastNetInChannel = false,
                        stormExposed = false,
                        primaryCatchId = FishermanContent.FishMullet,
                        secondaryCatchId = FishermanContent.FishPearlspot,
                        monsoonBonusCatchId = FishermanContent.FishTigerPrawn
                    }
                },
                {
                    SpotSouthChannel, new FishingSpotDefinition
                    {
                        spotId = SpotSouthChannel,
                        englishName = "Deep Channel Run",
                        tamilName = "ஆழ்கால்வாய் நீரோட்டம்",
                        maxFishStock = 3,
                        replenishDays = 1.5f,
                        requiresCastNetInChannel = true,
                        stormExposed = true,
                        primaryCatchId = FishermanContent.FishHilsa,
                        secondaryCatchId = FishermanContent.FishMullet,
                        monsoonBonusCatchId = FishermanContent.FishHilsa
                    }
                },
                {
                    SpotBoatEdge, new FishingSpotDefinition
                    {
                        spotId = SpotBoatEdge,
                        englishName = "Moored Boat Shallows",
                        tamilName = "படகு நிறுத்துமிட ஆழமற்ற நீர்",
                        maxFishStock = 4,
                        replenishDays = 1.0f,
                        requiresCastNetInChannel = false,
                        stormExposed = false,
                        primaryCatchId = FishermanContent.FishPearlspot,
                        secondaryCatchId = FishermanContent.FishTigerPrawn,
                        monsoonBonusCatchId = FishermanContent.FishHilsa
                    }
                },
                {
                    SpotNorthShade, new FishingSpotDefinition
                    {
                        spotId = SpotNorthShade,
                        englishName = "Rhizophora Root Shade",
                        tamilName = "வேர் நிழல் மடு",
                        maxFishStock = 4,
                        replenishDays = 1.0f,
                        requiresCastNetInChannel = false,
                        stormExposed = false,
                        primaryCatchId = FishermanContent.FishPearlspot,
                        secondaryCatchId = FishermanContent.FishTigerPrawn,
                        monsoonBonusCatchId = FishermanContent.FishPearlspot
                    }
                },
                {
                    SpotSandbar, new FishingSpotDefinition
                    {
                        spotId = SpotSandbar,
                        englishName = "Estuary Tidal Sandbar",
                        tamilName = "கழிமுக மணல் திட்டு",
                        maxFishStock = 3,
                        replenishDays = 1.2f,
                        requiresCastNetInChannel = false,
                        stormExposed = true,
                        primaryCatchId = FishermanContent.FishTigerPrawn,
                        secondaryCatchId = FishermanContent.FishMullet,
                        monsoonBonusCatchId = FishermanContent.FishHilsa
                    }
                }
            };

        public static FishingSpotDefinition GetDefinition(string spotId)
        {
            if (!string.IsNullOrEmpty(spotId) && Catalog.TryGetValue(spotId, out var def))
            {
                return def;
            }
            return Catalog[SpotEastCreek];
        }

        public static IEnumerable<FishingSpotDefinition> All => Catalog.Values;

        public static string ResolveCatchItemId(
            FishingSpotDefinition def,
            TidePhase tide,
            TamilNaduSeason season,
            WeatherType weather,
            string gearId,
            string baitId,
            int catchSequenceIndex)
        {
            if (def == null) return FishermanContent.FishMullet;

            bool isMonsoonOrWinter = season == TamilNaduSeason.NortheastMonsoon ||
                                     season == TamilNaduSeason.SouthwestMonsoon ||
                                     season == TamilNaduSeason.Winter;

            bool usingPrawnBait = string.Equals(baitId, FishermanContent.BaitPrawnPaste, StringComparison.OrdinalIgnoreCase);
            bool usingWormBait = string.Equals(baitId, FishermanContent.BaitEarthworm, StringComparison.OrdinalIgnoreCase);
            bool usingCastNet = string.Equals(gearId, FishermanContent.GearCastNet, StringComparison.OrdinalIgnoreCase);

            // Hilsa runs during Flood/High Tide in Monsoon/Winter, especially in Deep Channel or with prawn bait.
            if ((isMonsoonOrWinter || usingPrawnBait) &&
                (tide == TidePhase.FloodTide || tide == TidePhase.HighTide) &&
                (string.Equals(def.primaryCatchId, FishermanContent.FishHilsa, StringComparison.OrdinalIgnoreCase) ||
                 (usingPrawnBait && catchSequenceIndex % 3 == 0)))
            {
                return def.monsoonBonusCatchId ?? FishermanContent.FishHilsa;
            }

            // Tiger Prawn bites strongest with bait on Ebb/Flood tide or sandbars.
            if ((usingPrawnBait || usingWormBait) &&
                (tide == TidePhase.EbbTide || tide == TidePhase.FloodTide) &&
                (string.Equals(def.primaryCatchId, FishermanContent.FishTigerPrawn, StringComparison.OrdinalIgnoreCase) ||
                 catchSequenceIndex % 2 == 1))
            {
                return def.secondaryCatchId ?? FishermanContent.FishTigerPrawn;
            }

            // Cast net sweeps pick up active schooling Mullet or Pearlspot reliably.
            if (usingCastNet && (weather == WeatherType.LightRain || tide == TidePhase.HighTide))
            {
                return def.primaryCatchId;
            }

            // Alternate primary & secondary deterministically so sustained fishing feels varied.
            if (catchSequenceIndex % 3 == 2 && !string.IsNullOrEmpty(def.secondaryCatchId))
            {
                return def.secondaryCatchId;
            }

            return def.primaryCatchId ?? FishermanContent.FishMullet;
        }
    }
}
