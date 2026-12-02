using System.Collections.Generic;
using UnityEngine;

namespace WhisperingWilds.Gameplay
{
    public enum ArtisanOccupationKind
    {
        StoneCarver = 0,
        ChettinadTile = 1,
        MaduraiGarland = 2
    }

    public sealed class ArtisanNodeDefinition
    {
        public string nodeId;
        public string regionId;
        public ArtisanOccupationKind occupation;
        public string displayNameEn;
        public string displayNameTa;
        public string yieldItemId;
        public int yieldPerAction = 1;
        public int maxStock = 4;
        public float replenishPerDay = 1.6f;
        public string requiredToolId;
    }

    public sealed class ArtisanCuringDefinition
    {
        public string stationId;
        public string regionId;
        public ArtisanOccupationKind occupation;
        public string displayNameEn;
        public string displayNameTa;
        public string inputItemId;
        public string outputItemId;
        public float requiredDays = 0.5f;
        public bool weatherSensitive = true;
    }

    /// <summary>
    /// Static definitions for all Phase 1F artisan quarry/gathering nodes and timed curing stations.
    /// </summary>
    public static class ArtisanCatalog
    {
        // Quarry / Gathering Node IDs
        public const string NodeMamallapuramGranite1 = "mamallapuram_granite_01";
        public const string NodeMamallapuramGranite2 = "mamallapuram_granite_02";
        public const string NodeMamallapuramGranite3 = "mamallapuram_granite_03";
        public const string NodeMamallapuramGranite4 = "mamallapuram_granite_04";

        public const string NodeChettinadOxidePit = "chettinad_oxide_pit";
        public const string NodeChettinadTeakStack = "chettinad_teak_stack";

        public const string NodeMaduraiMalliCrate = "madurai_malli_crate";
        public const string NodeMaduraiMarigoldCrate = "madurai_marigold_crate";

        // Timed Curing Station IDs
        public const string CuringMamallapuramOilBed = "mamallapuram_oil_bed";
        public const string CuringChettinadWaterTank = "chettinad_water_tank";
        public const string CuringMaduraiCoolerTray = "madurai_cooler_tray";

        private static readonly Dictionary<string, ArtisanNodeDefinition> Nodes =
            new Dictionary<string, ArtisanNodeDefinition>(System.StringComparer.OrdinalIgnoreCase)
            {
                [NodeMamallapuramGranite1] = new ArtisanNodeDefinition
                {
                    nodeId = NodeMamallapuramGranite1,
                    regionId = "mamallapuram",
                    occupation = ArtisanOccupationKind.StoneCarver,
                    displayNameEn = "West Boulder Vein",
                    displayNameTa = "மேற்குக் கருங்கல் பாறை",
                    yieldItemId = ArtisanContent.RawGranite,
                    yieldPerAction = 1,
                    maxStock = 4,
                    replenishPerDay = 1.8f,
                    requiredToolId = ArtisanContent.TemperedChisel
                },
                [NodeMamallapuramGranite2] = new ArtisanNodeDefinition
                {
                    nodeId = NodeMamallapuramGranite2,
                    regionId = "mamallapuram",
                    occupation = ArtisanOccupationKind.StoneCarver,
                    displayNameEn = "South Pallava Seam",
                    displayNameTa = "தெற்குப் பல்லவ பாறைப் படிவு",
                    yieldItemId = ArtisanContent.RawGranite,
                    yieldPerAction = 1,
                    maxStock = 4,
                    replenishPerDay = 1.8f,
                    requiredToolId = ArtisanContent.TemperedChisel
                },
                [NodeMamallapuramGranite3] = new ArtisanNodeDefinition
                {
                    nodeId = NodeMamallapuramGranite3,
                    regionId = "mamallapuram",
                    occupation = ArtisanOccupationKind.StoneCarver,
                    displayNameEn = "Porch Chisel Block",
                    displayNameTa = "பட்டறை உளிப் பாறை",
                    yieldItemId = ArtisanContent.RawGranite,
                    yieldPerAction = 1,
                    maxStock = 4,
                    replenishPerDay = 1.8f,
                    requiredToolId = ArtisanContent.TemperedChisel
                },
                [NodeMamallapuramGranite4] = new ArtisanNodeDefinition
                {
                    nodeId = NodeMamallapuramGranite4,
                    regionId = "mamallapuram",
                    occupation = ArtisanOccupationKind.StoneCarver,
                    displayNameEn = "Coastal Slab Shelf",
                    displayNameTa = "கடற்கரைக் கல் பலகை",
                    yieldItemId = ArtisanContent.RawGranite,
                    yieldPerAction = 1,
                    maxStock = 4,
                    replenishPerDay = 1.8f,
                    requiredToolId = ArtisanContent.TemperedChisel
                },
                [NodeChettinadOxidePit] = new ArtisanNodeDefinition
                {
                    nodeId = NodeChettinadOxidePit,
                    regionId = "chettinad",
                    occupation = ArtisanOccupationKind.ChettinadTile,
                    displayNameEn = "Slaked Lime & Sand Pit",
                    displayNameTa = "சுண்ணாம்பு மணல் குழி",
                    yieldItemId = ArtisanContent.RiverSandLime,
                    yieldPerAction = 2,
                    maxStock = 5,
                    replenishPerDay = 2.0f,
                    requiredToolId = string.Empty
                },
                [NodeChettinadTeakStack] = new ArtisanNodeDefinition
                {
                    nodeId = NodeChettinadTeakStack,
                    regionId = "chettinad",
                    occupation = ArtisanOccupationKind.ChettinadTile,
                    displayNameEn = "Seasoned Teak Timber Stack",
                    displayNameTa = "பதப்படுத்திய தேக்கு அடுக்கு",
                    yieldItemId = ArtisanContent.TeakScrap,
                    yieldPerAction = 1,
                    maxStock = 4,
                    replenishPerDay = 1.6f,
                    requiredToolId = string.Empty
                },
                [NodeMaduraiMalliCrate] = new ArtisanNodeDefinition
                {
                    nodeId = NodeMaduraiMalliCrate,
                    regionId = "madurai",
                    occupation = ArtisanOccupationKind.MaduraiGarland,
                    displayNameEn = "Dawn Malli Flower Crate",
                    displayNameTa = "அதிகாலை மல்லிப் பூக் கூடை",
                    yieldItemId = ArtisanContent.MalliBuds,
                    yieldPerAction = 2,
                    maxStock = 6,
                    replenishPerDay = 2.5f,
                    requiredToolId = string.Empty
                },
                [NodeMaduraiMarigoldCrate] = new ArtisanNodeDefinition
                {
                    nodeId = NodeMaduraiMarigoldCrate,
                    regionId = "madurai",
                    occupation = ArtisanOccupationKind.MaduraiGarland,
                    displayNameEn = "Saffron Marigold Basket",
                    displayNameTa = "செண்டுமல்லிப் பூப் பெட்டி",
                    yieldItemId = ArtisanContent.TempleMarigold,
                    yieldPerAction = 2,
                    maxStock = 6,
                    replenishPerDay = 2.5f,
                    requiredToolId = string.Empty
                }
            };

        private static readonly Dictionary<string, ArtisanCuringDefinition> CuringStations =
            new Dictionary<string, ArtisanCuringDefinition>(System.StringComparer.OrdinalIgnoreCase)
            {
                [CuringMamallapuramOilBed] = new ArtisanCuringDefinition
                {
                    stationId = CuringMamallapuramOilBed,
                    regionId = "mamallapuram",
                    occupation = ArtisanOccupationKind.StoneCarver,
                    displayNameEn = "Sesame-Oil Seasoning Bed",
                    displayNameTa = "நல்லெண்ணெய் சிற்பப் பதன மேடை",
                    inputItemId = ArtisanContent.WetReliefSlab,
                    outputItemId = ArtisanContent.CuredNandiRelief,
                    requiredDays = 0.45f,
                    weatherSensitive = true
                },
                [CuringChettinadWaterTank] = new ArtisanCuringDefinition
                {
                    stationId = CuringChettinadWaterTank,
                    regionId = "chettinad",
                    occupation = ArtisanOccupationKind.ChettinadTile,
                    displayNameEn = "Athangudi Soak & Cure Tank",
                    displayNameTa = "ஆத்தங்குடி ஓடு ஊறல் தொட்டி",
                    inputItemId = ArtisanContent.WetAthangudiTile,
                    outputItemId = ArtisanContent.AthangudiFloralTile,
                    requiredDays = 0.50f,
                    weatherSensitive = true
                },
                [CuringMaduraiCoolerTray] = new ArtisanCuringDefinition
                {
                    stationId = CuringMaduraiCoolerTray,
                    regionId = "madurai",
                    occupation = ArtisanOccupationKind.MaduraiGarland,
                    displayNameEn = "Rosewater Kadambam Tray",
                    displayNameTa = "பன்னீர் கதம்ப மலர்த் தட்டு",
                    inputItemId = ArtisanContent.SteepedPetalBundle,
                    outputItemId = ArtisanContent.KadambamStrand,
                    requiredDays = 0.35f,
                    weatherSensitive = true
                }
            };

        public static ArtisanNodeDefinition GetNode(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) return null;
            Nodes.TryGetValue(nodeId, out var def);
            return def;
        }

        public static ArtisanCuringDefinition GetCuringStation(string stationId)
        {
            if (string.IsNullOrEmpty(stationId)) return null;
            CuringStations.TryGetValue(stationId, out var def);
            return def;
        }

        public static string NormalizeRegionId(string regionId)
        {
            if (string.IsNullOrEmpty(regionId)) return string.Empty;
            if (regionId.IndexOf("madurai", System.StringComparison.OrdinalIgnoreCase) >= 0) return "madurai";
            if (regionId.IndexOf("chettinad", System.StringComparison.OrdinalIgnoreCase) >= 0) return "chettinad";
            if (regionId.IndexOf("mamallapuram", System.StringComparison.OrdinalIgnoreCase) >= 0) return "mamallapuram";
            return regionId.ToLowerInvariant();
        }
    }
}
