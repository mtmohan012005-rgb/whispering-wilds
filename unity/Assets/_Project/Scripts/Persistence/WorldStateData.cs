using System;
using System.Collections.Generic;

namespace WhisperingWilds.Persistence
{
    [Serializable]
    public class SavedFarmPlotState
    {
        public string plotId;
        public string regionId;
        public string plantId;
        public int growthStage; // Cast from GrowthStage
        public float growthProgress;
        public float soilMoisture;
        public int plantedWorldDay;
        public float health;

        // Phase 1B farmer routine. Missing fields in older saves default to safe values:
        // unclaimed, unprepared, fertile, unprotected soil with a paddy seed selected.
        public string ownerId = "";
        public float soilFertility = 1f;
        public bool soilPrepared = false;
        public bool weatherProtected = false;
        public string selectedSeedItemId = "";
        public int lastTendedWorldDay = 0;
    }

    [Serializable]
    public class SavedFruitTreeState
    {
        public string treeId;
        public string plantId;
        public int cycleStage; // Cast from FruitTreeCycleStage
        public float stageProgress;
        public int lastHarvestDay;
    }

    [Serializable]
    public class SavedWildlifePopulationState
    {
        public string cellId;
        public string regionId;
        public int species; // Cast from WildlifeSpecies
        public int count;
    }

    [Serializable]
    public class SavedVendorState
    {
        public string vendorId;
        public int coinBalance;
        public List<WhisperingWilds.NPC.NPCWallet.StockLine> stockSnapshot = new List<WhisperingWilds.NPC.NPCWallet.StockLine>();
    }

    [Serializable]
    public class SavedTimberTreeState
    {
        public string treeId;
        public string regionId;
        public string speciesId;
        public int growthStage; // Cast from WhisperingWilds.Vegetation.TimberGrowthStage
        public int remainingChops;
        public float regrowthProgress;
        public bool sapTended;
        public int felledWorldDay;
    }

    [Serializable]
    public class SavedFishingSpotState
    {
        public string spotId;
        public string regionId;
        public int remainingStock;
        public float replenishProgress;
        public int catchSequence;
    }

    [Serializable]
    public class SavedCrabTrapState
    {
        public string trapId;
        public string regionId;
        public int stage; // Cast from WhisperingWilds.Gameplay.CrabTrapStage
        public float soakProgress;
        public int caughtCount;
    }

    [Serializable]
    public class SavedLivestockPenState
    {
        public string penId;
        public string regionId;
        public string speciesId;
        public float satiety = 0.45f;
        public float hydration = 0.55f;
        public float health = 0.92f;
        public float cleanliness = 0.82f;
        public float productionProgress = 0f;
        public int readyYieldCount = 0;
        public int manureReadyCount = 0;
        public bool inShed = true;
    }

    [Serializable]
    public class SavedArtisanNodeState
    {
        public string nodeId;
        public string regionId;
        public int remainingStock = 4;
        public float replenishProgress = 0f;
    }

    [Serializable]
    public class SavedArtisanCuringState
    {
        public string stationId;
        public string regionId;
        public int activeBatchCount = 0;
        public float curingProgress = 0f;
        public int readyOutputCount = 0;
        public bool shelterCovered = true;
    }

    /// <summary>
    /// Compact, highly structured snapshot of the living Tamil Nadu world state.
    /// Strictly persists logical state only, never thousands of raw GameObject transforms.
    /// </summary>
    [Serializable]
    public class WorldStateData
    {
        public int schemaVersion = 1;
        public string lastSavedTimestampUtc;
        public double totalElapsedHours = 0.0;
        public int worldYear = 2026;
        public int worldMonth = 10;
        public int worldDay = 15;
        public float worldHour = 9.0f;
        public int currentSeason = 2; // NortheastMonsoon
        public int currentWeather = 0; // WhisperingWilds.World.WeatherType; absent in older saves means Clear
        public string currentRegionId = "chennai";

        public List<SavedFarmPlotState> farmPlots = new List<SavedFarmPlotState>();
        public List<SavedFruitTreeState> fruitTrees = new List<SavedFruitTreeState>();
        public List<SavedTimberTreeState> timberTrees = new List<SavedTimberTreeState>();
        public List<SavedFishingSpotState> fishingSpots = new List<SavedFishingSpotState>();
        public List<SavedCrabTrapState> crabTraps = new List<SavedCrabTrapState>();
        public List<SavedLivestockPenState> livestockPens = new List<SavedLivestockPenState>();
        public List<SavedArtisanNodeState> artisanNodes = new List<SavedArtisanNodeState>();
        public List<SavedArtisanCuringState> artisanCuringStations = new List<SavedArtisanCuringState>();
        public List<SavedWildlifePopulationState> wildlifePopulations = new List<SavedWildlifePopulationState>();
        public List<SavedVendorState> vendors = new List<SavedVendorState>();

        /// <summary>
        /// The one-time Thanjavur starter kit must not be granted again after the seeds are used.
        /// Older saves default to false and receive the kit once on their first delta visit.
        /// </summary>
        public bool farmerStarterKitGranted = false;

        /// <summary>
        /// Phase 1C Agasthyamalai woodcutter starter kit & blade state.
        /// </summary>
        public bool woodcutterStarterKitGranted = false;
        public string woodcutterSelectedToolId = "";
        public float woodcutterAxeSharpness = 1.0f;
        public bool woodcutterResinGripActive = false;

        /// <summary>
        /// Phase 1D Pichavaram fisherman starter kit, active tackle, bait & line condition.
        /// </summary>
        public bool fishermanStarterKitGranted = false;
        public string equippedFishingGearId = "";
        public string activeFishingBaitId = "";
        public float fishingGearCondition = 1.0f;

        /// <summary>
        /// Phase 1E Thanjavur livestock starter kit & shared stone trough water level.
        /// </summary>
        public bool livestockStarterKitGranted = false;
        public float livestockTroughWaterLevel = 0.85f;

        /// <summary>
        /// Phase 1F regional artisan starter kits & tool/care condition across Mamallapuram, Chettinad, Madurai.
        /// </summary>
        public bool artisanCarverKitGranted = false;
        public bool artisanTileKitGranted = false;
        public bool artisanWeaverKitGranted = false;
        public float artisanChiselSharpness = 1.0f;
        public float artisanMouldCleanliness = 1.0f;
        public float artisanMistHydration = 1.0f;
    }
}
