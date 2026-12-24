using System;
using System.Collections.Generic;
using WhisperingWilds.Core;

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

    [Serializable]
    public class SavedCookingHearthState
    {
        public string hearthId;
        public string regionId;
        public float fuelLevel = 0.45f;
        public int stage = 0; // CookingHearthStage: Idle, Cooking, Ready, Burned
        public string activeRecipeId = "";
        public int activeBatchCount = 0;
        public float cookProgress = 0f;
        public float simmerOvercookHours = 0f;
        public int tendedScore = 0;
        public int pendingQuality = 1; // CulinaryQuality
        public bool shelterCovered = true;
    }

    [Serializable]
    public class SavedCookingPrepState
    {
        public string prepId;
        public string regionId;
        public string selectedRecipeId = "";
        public int stepProgress = 0; // 0..3
        public int readyBatchCount = 0;
        public float cleanliness = 1.0f;
    }

    [Serializable]
    public class SavedCookedBatchEntry
    {
        public string itemId;
        public int quality = 1; // CulinaryQuality
        public float freshness = 1.0f;
        public int count = 1;
    }

    [Serializable]
    public class SavedStoredFoodEntry
    {
        public string storageId;
        public string itemId;
        public int quality = 1;
        public float freshness = 1.0f;
        public int count = 1;
    }

    [Serializable]
    public class SavedPlayerShopSlot
    {
        public string itemId = "";
        public int quantity = 0;
        public int unitPrice = 0;
        public int pricingTier = 1; // MarketCatalog PricingTier (Fair = 1)
        public int culinaryQuality = 1; // CulinaryQuality
        public float freshness = 1.0f;
        public int listedDay = 0;
        public string regionId = "chennai";
    }

    [Serializable]
    public class SavedPlayerShopState
    {
        public bool shopOwned = false;
        public string shopName = "";
        public int shopTier = 0; // ShopTier.StreetBasket
        public int reputation = 0;
        public int pendingRevenueCoins = 0;
        public int lifetimeSalesCount = 0;
        public int lifetimeRevenueCoins = 0;
        public int dailyTransactionCount = 0;
        public List<SavedPlayerShopSlot> stallSlots = new List<SavedPlayerShopSlot>();
        public List<string> fulfilledOrderIds = new List<string>();
        public List<string> activeOrderIds = new List<string>();
        public List<string> recentCustomerLogs = new List<string>();
    }

    [Serializable]
    public class SavedNpcSocialRecord
    {
        public string npcId = "";
        public int lastGreetDayKey = -1;
        public int lastGiftDayKey = -1;
        public int giftsGivenCount = 0;
        public int socialConversationsCount = 0;
        public int npcToNpcChatsCount = 0;
        public string lastGiftItemId = "";
    }

    [Serializable]
    public class SavedNpcTrustEntry
    {
        public string npcId = "";
        public int trust = 0;
    }

    [Serializable]
    public class SavedFactionAffinityEntry
    {
        public string factionId = "";
        public int affinity = 0;
    }

    [Serializable]
    public class SavedFriendEntry
    {
        public string handle = "";
        public string displayName = "";
        public string lastSeenRegionId = "chennai";
        public long addedUtcMs = 0;
    }

    [Serializable]
    public class SavedNpcSocietyAgentState
    {
        public string npcId = "";
        public string regionId = "chennai";
        public int occupation = 6; // NPCOccupation
        public int coins = 220;
        public int maxCoins = 2500;
        public float hunger = 82f;
        public float energy = 90f;
        public int currentActivity = 0; // NPCState
        public int lastWorkWorldDay = 0;
        public int dailyProductionCount = 0;
        public int dailyMealsEaten = 0;
        public int lastEvaluatedHour = -1;
        public string statusNoteEn = "";
        public string statusNoteTa = "";
        public List<WhisperingWilds.NPC.NPCWallet.StockLine> stockLines = new List<WhisperingWilds.NPC.NPCWallet.StockLine>();
    }

    [Serializable]
    public class SavedNpcSocietyTransaction
    {
        public string txId = "";
        public int worldDay = 1;
        public int hour = 9;
        public string regionId = "chennai";
        public string buyerId = "";
        public string sellerId = "";
        public string itemId = "";
        public int quantity = 1;
        public int unitPrice = 1;
        public int totalCoins = 1;
        public string reason = "";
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
        public List<SavedCookingHearthState> cookingHearths = new List<SavedCookingHearthState>();
        public List<SavedCookingPrepState> cookingPrepStations = new List<SavedCookingPrepState>();
        public List<SavedCookedBatchEntry> carriedFoodBatches = new List<SavedCookedBatchEntry>();
        public List<SavedStoredFoodEntry> storedFoodEntries = new List<SavedStoredFoodEntry>();
        public List<SavedWildlifePopulationState> wildlifePopulations = new List<SavedWildlifePopulationState>();
        public List<SavedVendorState> vendors = new List<SavedVendorState>();

        /// <summary>
        /// The one-time Thanjavur starter kit must not be granted again after the seeds are used.
        /// Older saves default to false and receive the kit once on their first delta visit.
        /// </summary>
        public bool farmerStarterKitGranted = false;

        /// <summary>
        /// Phase 1C Agasthyamalai woodcutter starter kit &amp; blade state.
        /// </summary>
        public bool woodcutterStarterKitGranted = false;
        public string woodcutterSelectedToolId = "";
        public float woodcutterAxeSharpness = 1.0f;
        public bool woodcutterResinGripActive = false;

        /// <summary>
        /// Phase 1D Pichavaram fisherman starter kit, active tackle, bait &amp; line condition.
        /// </summary>
        public bool fishermanStarterKitGranted = false;
        public string equippedFishingGearId = "";
        public string activeFishingBaitId = "";
        public float fishingGearCondition = 1.0f;

        /// <summary>
        /// Phase 1E Thanjavur livestock starter kit &amp; shared stone trough water level.
        /// </summary>
        public bool livestockStarterKitGranted = false;
        public float livestockTroughWaterLevel = 0.85f;

        /// <summary>
        /// Phase 1F regional artisan starter kits &amp; tool/care condition across Mamallapuram, Chettinad, Madurai.
        /// </summary>
        public bool artisanCarverKitGranted = false;
        public bool artisanTileKitGranted = false;
        public bool artisanWeaverKitGranted = false;
        public float artisanChiselSharpness = 1.0f;
        public float artisanMouldCleanliness = 1.0f;
        public float artisanMistHydration = 1.0f;

        /// <summary>
        /// Phase 2 Cooking starter kit, quality/freshness batches, and player survival vitals.
        /// </summary>
        public bool cookingStarterKitGranted = false;
        public float playerEnergy = 100f;
        public float playerHunger = 88f;
        public float playerHydration = 90f;
        public float playerWarmthSeconds = 0f;

        /// <summary>
        /// Phase 3 Player-owned Santhai shop ledger, stocked stall slots, reputation &amp; wholesale trade contracts.
        /// </summary>
        public SavedPlayerShopState playerShop = new SavedPlayerShopState();

        /// <summary>
        /// Phase 4 NPC social records, relationship trust scores, faction affinities &amp; community buzz.
        /// </summary>
        public List<SavedNpcSocialRecord> npcSocialRecords = new List<SavedNpcSocialRecord>();
        public List<SavedNpcTrustEntry> npcTrustScores = new List<SavedNpcTrustEntry>();
        public List<SavedFactionAffinityEntry> factionAffinities = new List<SavedFactionAffinityEntry>();
        public List<SavedNPCMemory> npcMemories = new List<SavedNPCMemory>();
        public List<string> appliedDialogueChoiceIds = new List<string>();
        public List<string> npcSocialFeed = new List<string>();

        /// <summary>
        /// Phase 5 Multiplayer chat preferences and persistent co-op explorer friends roster.
        /// </summary>
        public int preferredChatChannel = 0;
        public List<SavedFriendEntry> savedFriends = new List<SavedFriendEntry>();

        /// <summary>
        /// Phase 6 Living NPC society bounded wallets, needs/vitals, schedules &amp; deduplicated transaction ledger.
        /// </summary>
        public List<SavedNpcSocietyAgentState> npcSocietyAgents = new List<SavedNpcSocietyAgentState>();
        public List<SavedNpcSocietyTransaction> npcSocietyTransactions = new List<SavedNpcSocietyTransaction>();
        public List<string> processedNpcTransactionIds = new List<string>();
    }
}
