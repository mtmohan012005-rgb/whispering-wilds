using System;
using System.Collections.Generic;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Economy;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Localization;
using WhisperingWilds.Online;
using WhisperingWilds.Persistence;
using WhisperingWilds.Vegetation;
using WhisperingWilds.World;

namespace WhisperingWilds.NPC
{
    /// <summary>
    /// Phase 6 Living NPC Society governor:
    /// Drives daily life, bounded villager wallets/stock, real occupation tasks on world interactables,
    /// market shopping from NPC vendors &amp; player Santhai stalls, weather/season/regional schedule rules,
    /// deduplicated multiplayer transaction sync, and Schema v12 persistence.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NPCSocietyManager : MonoBehaviour
    {
        public static NPCSocietyManager Instance { get; private set; }

        public const int MaxDailyProductionPerNpc = 4;
        public const int MaxRecentTransactions = 50;
        public const int MaxProcessedTxHistory = 200;
        public const int MaxTransactionsPerHour = 3;

        [Serializable]
        public sealed class NPCSocietyAgentState
        {
            public string npcId;
            public string regionId = "chennai";
            public NPCOccupation occupation = NPCOccupation.Resident;
            public NPCWallet Wallet;
            public float hunger = 82f;
            public float energy = 90f;
            public NPCState currentActivity = NPCState.Idle;
            public int lastWorkWorldDay;
            public int dailyProductionCount;
            public int dailyMealsEaten;
            public int lastEvaluatedHour = -1;
            public string statusNoteEn = "";
            public string statusNoteTa = "";
        }

        [Serializable]
        public sealed class NPCSocietyTransactionRecord
        {
            public string txId;
            public int worldDay;
            public int hour;
            public string regionId;
            public string buyerId;
            public string sellerId;
            public string itemId;
            public int quantity;
            public int unitPrice;
            public int totalCoins;
            public string reason;
        }

        private readonly Dictionary<string, NPCSocietyAgentState> agents =
            new Dictionary<string, NPCSocietyAgentState>(StringComparer.OrdinalIgnoreCase);

        private readonly List<NPCSocietyTransactionRecord> recentTransactions =
            new List<NPCSocietyTransactionRecord>();

        private readonly HashSet<string> processedTxIds =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private readonly Queue<string> processedTxOrder = new Queue<string>();

        private bool subscribedToClock;
        private bool subscribedToWeather;
        private bool subscribedToRealtime;
        private int txSequenceCounter;
        private int lastSimulatedDayKey = -1;

        public IReadOnlyDictionary<string, NPCSocietyAgentState> Agents => agents;
        public IReadOnlyList<NPCSocietyTransactionRecord> RecentTransactions => recentTransactions;
        public int ProcessedTransactionCount => processedTxIds.Count;

        public event Action OnSocietyStateChanged;
        public event Action<NPCSocietyTransactionRecord> OnTransactionRecorded;

        public static NPCSocietyManager EnsureInstance()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<NPCSocietyManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var go = new GameObject("NPCSocietyManager");
            if (Application.isPlaying) DontDestroyOnLoad(go);
            Instance = go.AddComponent<NPCSocietyManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
            NPCSocialCatalog.EnsureInitialized();
            GameplayContentRegistry.EnsureAllInitialized();
        }

        private void OnEnable() => SubscribeAll();
        private void OnDisable() => UnsubscribeAll();

        private void Start()
        {
            NPCSocialCatalog.EnsureInitialized();
            GameplayContentRegistry.EnsureAllInitialized();
            SubscribeAll();
        }

        private void OnDestroy()
        {
            UnsubscribeAll();
            if (Instance == this) Instance = null;
        }

        private void SubscribeAll()
        {
            if (!subscribedToClock && WorldTimeSystem.Instance != null)
            {
                subscribedToClock = true;
                WorldTimeSystem.Instance.OnHourChanged += HandleHourChanged;
                WorldTimeSystem.Instance.OnDayChanged += HandleDayChanged;
                WorldTimeSystem.Instance.OnWorldTimeAdvanced += HandleWorldTimeAdvanced;
            }
            if (!subscribedToWeather && WeatherSystem.Instance != null)
            {
                subscribedToWeather = true;
                WeatherSystem.Instance.OnWeatherChanged += HandleWeatherChanged;
            }
            if (!subscribedToRealtime && RealtimeManager.Instance != null)
            {
                subscribedToRealtime = true;
                RealtimeManager.Instance.OnWorldStateUpdated += HandleWorldStateUpdated;
                RealtimeManager.Instance.OnNpcSocietyUpdated += HandleServerNpcSocietyUpdated;
                RealtimeManager.Instance.OnNpcTransactionApplied += HandleServerNpcTransactionApplied;
            }
        }

        private void UnsubscribeAll()
        {
            if (subscribedToClock && WorldTimeSystem.Instance != null)
            {
                subscribedToClock = false;
                WorldTimeSystem.Instance.OnHourChanged -= HandleHourChanged;
                WorldTimeSystem.Instance.OnDayChanged -= HandleDayChanged;
                WorldTimeSystem.Instance.OnWorldTimeAdvanced -= HandleWorldTimeAdvanced;
            }
            if (subscribedToWeather && WeatherSystem.Instance != null)
            {
                subscribedToWeather = false;
                WeatherSystem.Instance.OnWeatherChanged -= HandleWeatherChanged;
            }
            if (subscribedToRealtime && RealtimeManager.Instance != null)
            {
                subscribedToRealtime = false;
                RealtimeManager.Instance.OnWorldStateUpdated -= HandleWorldStateUpdated;
                RealtimeManager.Instance.OnNpcSocietyUpdated -= HandleServerNpcSocietyUpdated;
                RealtimeManager.Instance.OnNpcTransactionApplied -= HandleServerNpcTransactionApplied;
            }
        }

        public NPCSocietyAgentState GetAgent(string npcId)
        {
            if (string.IsNullOrWhiteSpace(npcId)) return null;
            agents.TryGetValue(npcId.Trim().ToLowerInvariant(), out var agent);
            return agent;
        }

        public NPCSocietyAgentState GetOrRegisterAgent(string npcId, NPCOccupation occupation, string regionId)
        {
            string cleanId = string.IsNullOrWhiteSpace(npcId) ? "resident" : npcId.Trim().ToLowerInvariant();
            string cleanRegion = MarketCatalog.NormalizeRegionId(string.IsNullOrWhiteSpace(regionId) ? ResolveDefaultRegionId() : regionId);

            if (agents.TryGetValue(cleanId, out var existing))
            {
                if (occupation != NPCOccupation.Resident && existing.occupation == NPCOccupation.Resident)
                {
                    existing.occupation = occupation;
                }
                if (!string.IsNullOrEmpty(regionId))
                {
                    existing.regionId = cleanRegion;
                }
                return existing;
            }

            bool isMerchantOrCook = NPCSocialCatalog.IsMerchantOccupation(occupation) || occupation == NPCOccupation.Cook;
            int startCoins = isMerchantOrCook ? 420 : 220;
            int maxCoins = isMerchantOrCook ? 3500 : 2500;

            var wallet = new NPCWallet(cleanId, startCoins, maxCoins);
            if (isMerchantOrCook)
            {
                SeedBoundedStarterMerchantStock(wallet, occupation, cleanRegion);
            }

            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            NPCSocialCatalog.GetStateActivitySummary(NPCState.Idle, occupation, weather, out string noteEn, out string noteTa);

            var state = new NPCSocietyAgentState
            {
                npcId = cleanId,
                regionId = cleanRegion,
                occupation = occupation,
                Wallet = wallet,
                hunger = 82f,
                energy = 90f,
                currentActivity = NPCState.Idle,
                lastWorkWorldDay = GetCurrentWorldDayKey(),
                dailyProductionCount = 0,
                dailyMealsEaten = 0,
                lastEvaluatedHour = -1,
                statusNoteEn = noteEn,
                statusNoteTa = noteTa
            };

            agents[cleanId] = state;
            return state;
        }

        public void EnsureRegionRosterRegistered(string regionId)
        {
            string cleanRegion = MarketCatalog.NormalizeRegionId(string.IsNullOrWhiteSpace(regionId) ? ResolveDefaultRegionId() : regionId);
            var roster = NPCSocialCatalog.GetRegionalRoster(cleanRegion);
            if (roster == null) return;
            for (int i = 0; i < roster.Count; i++)
            {
                var tmpl = roster[i];
                if (tmpl == null || string.IsNullOrWhiteSpace(tmpl.npcId)) continue;
                GetOrRegisterAgent(tmpl.npcId, tmpl.occupation, cleanRegion);
            }
        }

        private static void EnsureStarterStock(NPCWallet wallet, string itemId, int targetMinCount, int maxCap)
        {
            if (wallet == null || string.IsNullOrEmpty(itemId) || targetMinCount <= 0) return;
            int current = wallet.GetStock(itemId);
            if (current < targetMinCount)
            {
                wallet.AddStockPublic(itemId, targetMinCount - current, maxCap);
            }
        }

        private static void SeedBoundedStarterMerchantStock(NPCWallet wallet, NPCOccupation occupation, string regionId)
        {
            if (wallet == null) return;
            if (occupation == NPCOccupation.Cook)
            {
                EnsureStarterStock(wallet, CookingContent.DishIdliSambar, 4, 12);
                EnsureStarterStock(wallet, CookingContent.DishCurdRice, 4, 12);
                EnsureStarterStock(wallet, CookingContent.DishMasalaChai, 4, 12);
                return;
            }

            EnsureStarterStock(wallet, CookingContent.DishMasalaChai, 4, 12);
            EnsureStarterStock(wallet, CookingContent.DishIdliSambar, 3, 12);
            EnsureStarterStock(wallet, FarmContent.ProduceRice, 4, 12);
            EnsureStarterStock(wallet, FarmContent.ProduceBanana, 4, 12);

            switch (MarketCatalog.NormalizeRegionId(regionId))
            {
                case "madurai":
                    EnsureStarterStock(wallet, ArtisanContent.MalliGarland, 4, 12);
                    break;
                case "chettinad":
                    EnsureStarterStock(wallet, ArtisanContent.AthangudiFloralTile, 3, 12);
                    break;
                case "nilgiris":
                    EnsureStarterStock(wallet, FarmContent.ProduceTea, 4, 12);
                    break;
                case "mamallapuram":
                    EnsureStarterStock(wallet, ArtisanContent.StoneLamp, 2, 12);
                    break;
                case "pichavaram":
                    EnsureStarterStock(wallet, FishermanContent.FishPearlspot, 3, 12);
                    break;
                default:
                    EnsureStarterStock(wallet, LivestockContent.FreshMilk, 3, 12);
                    break;
            }
        }

        public void RecordNpcScheduleState(NPCCharacter npc, NPCState activityState)
        {
            if (npc == null || string.IsNullOrWhiteSpace(npc.NpcId)) return;
            string regionId = ResolveDefaultRegionId();
            var agent = GetOrRegisterAgent(npc.NpcId, npc.Occupation, regionId);
            agent.currentActivity = activityState;

            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            NPCSocialCatalog.GetStateActivitySummary(activityState, npc.Occupation, weather, out string en, out string ta);
            agent.statusNoteEn = en;
            agent.statusNoteTa = ta;

            if (RealtimeManager.Instance != null && RealtimeManager.Instance.IsConnected)
            {
                RealtimeManager.Instance.SendSyncNpcSchedule(
                    agent.npcId,
                    agent.regionId,
                    agent.occupation.ToString(),
                    activityState.ToString(),
                    agent.Wallet.CoinBalance,
                    agent.Wallet.MaxCoins);
            }
        }

        private void HandleHourChanged(int newHour)
        {
            AdvanceSimulationHour(newHour, ResolveDefaultRegionId());
        }

        private void HandleDayChanged(int day, int month, int year)
        {
            RolloverNewDay();
        }

        private void HandleWorldTimeAdvanced(double elapsedHours)
        {
            if (elapsedHours <= 0.05) return;
            int steps = Mathf.Clamp(Mathf.FloorToInt((float)elapsedHours), 1, 24);
            int currentHour = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.WholeHour : 9;
            string regionId = ResolveDefaultRegionId();

            for (int i = 0; i < steps; i++)
            {
                int simulatedHour = (currentHour - steps + 1 + i + 240) % 24;
                AdvanceSimulationHour(simulatedHour, regionId);
            }
        }

        private void HandleWeatherChanged(WeatherType newWeather)
        {
            int hour = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.WholeHour : 9;
            TamilNaduSeason season = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.CurrentSeason : TamilNaduSeason.NortheastMonsoon;

            foreach (var kv in agents)
            {
                var agent = kv.Value;
                if (agent == null) continue;
                agent.currentActivity = NPCSocialCatalog.ResolveContextualScheduleState(
                    agent.occupation, hour, newWeather, season, agent.regionId, false);
                NPCSocialCatalog.GetStateActivitySummary(agent.currentActivity, agent.occupation, newWeather, out string en, out string ta);
                agent.statusNoteEn = en;
                agent.statusNoteTa = ta;
            }
            OnSocietyStateChanged?.Invoke();
        }

        public void RolloverNewDay()
        {
            int dayKey = GetCurrentWorldDayKey();
            lastSimulatedDayKey = dayKey;

            foreach (var kv in agents)
            {
                var agent = kv.Value;
                if (agent == null || agent.Wallet == null) continue;
                agent.Wallet.BeginNewDay();
                agent.dailyProductionCount = 0;
                agent.dailyMealsEaten = 0;
                agent.lastWorkWorldDay = dayKey;

                if (NPCSocialCatalog.IsMerchantOccupation(agent.occupation) || agent.occupation == NPCOccupation.Cook)
                {
                    SeedBoundedStarterMerchantStock(agent.Wallet, agent.occupation, agent.regionId);
                }
            }

            OnSocietyStateChanged?.Invoke();
        }

        public int AdvanceSimulationHour(int hour, string regionId = null)
        {
            int h = ((hour % 24) + 24) % 24;
            string cleanRegion = MarketCatalog.NormalizeRegionId(string.IsNullOrWhiteSpace(regionId) ? ResolveDefaultRegionId() : regionId);
            int dayKey = GetCurrentWorldDayKey();

            if (lastSimulatedDayKey > 0 && lastSimulatedDayKey != dayKey)
            {
                RolloverNewDay();
            }
            lastSimulatedDayKey = dayKey;

            if (agents.Count == 0)
            {
                EnsureRegionRosterRegistered(cleanRegion);
            }

            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            TamilNaduSeason season = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.CurrentSeason : TamilNaduSeason.NortheastMonsoon;

            int txDone = 0;
            var snapshotList = new List<NPCSocietyAgentState>(agents.Values);
            for (int i = 0; i < snapshotList.Count; i++)
            {
                var agent = snapshotList[i];
                if (agent == null || agent.Wallet == null) continue;

                agent.lastEvaluatedHour = h;
                NPCState resolved = NPCSocialCatalog.ResolveContextualScheduleState(
                    agent.occupation, h, weather, season, agent.regionId, false);
                agent.currentActivity = resolved;
                NPCSocialCatalog.GetStateActivitySummary(resolved, agent.occupation, weather, out string en, out string ta);
                agent.statusNoteEn = en;
                agent.statusNoteTa = ta;

                // Daily vitals progression
                if (resolved == NPCState.Sleeping || resolved == NPCState.Resting)
                {
                    agent.energy = Mathf.Clamp(agent.energy + 14f, 0f, 100f);
                    agent.hunger = Mathf.Clamp(agent.hunger - 2f, 0f, 100f);
                }
                else if (resolved == NPCState.Working || resolved == NPCState.Serving || resolved == NPCState.Shopping)
                {
                    agent.energy = Mathf.Clamp(agent.energy - 6f, 0f, 100f);
                    agent.hunger = Mathf.Clamp(agent.hunger - 7f, 0f, 100f);
                }
                else
                {
                    agent.energy = Mathf.Clamp(agent.energy + 3f, 0f, 100f);
                    agent.hunger = Mathf.Clamp(agent.hunger - 4f, 0f, 100f);
                }

                // Meal & hunger consumption from carried food
                if ((resolved == NPCState.Eating || agent.hunger < 55f) && agent.dailyMealsEaten < 3)
                {
                    if (!TryConsumeCarriedMeal(agent))
                    {
                        if (txDone < MaxTransactionsPerHour && TryNpcShopForNeeds(agent, h, dayKey, forceFoodNeed: true))
                        {
                            txDone++;
                            TryConsumeCarriedMeal(agent);
                        }
                    }
                }

                if (txDone >= MaxTransactionsPerHour) continue;

                // Scheduled shopping errand or supply refill
                if (resolved == NPCState.Shopping && string.Equals(agent.regionId, cleanRegion, StringComparison.OrdinalIgnoreCase))
                {
                    if (TryNpcShopForNeeds(agent, h, dayKey, forceFoodNeed: false))
                    {
                        txDone++;
                        continue;
                    }
                }

                // Producers sell excess stock once threshold exceeded
                if (!NPCSocialCatalog.IsMerchantOccupation(agent.occupation) && agent.Wallet.TotalStock >= 3)
                {
                    if (TryProducerSellSurplus(agent, h, dayKey))
                    {
                        txDone++;
                    }
                }
            }

            if (txDone > 0)
            {
                WorldPersistenceManager.Instance?.MarkDirty();
            }
            OnSocietyStateChanged?.Invoke();
            return txDone;
        }

        private static bool TryConsumeCarriedMeal(NPCSocietyAgentState agent)
        {
            if (agent?.Wallet == null) return false;
            string[] meals =
            {
                CookingContent.DishIdliSambar,
                CookingContent.DishCurdRice,
                CookingContent.DishVenPongal,
                CookingContent.DishThanjavurMeal,
                CookingContent.DishMasalaChai,
                FarmContent.ProduceBanana
            };

            for (int i = 0; i < meals.Length; i++)
            {
                string id = meals[i];
                if (agent.Wallet.GetStock(id) > 0)
                {
                    agent.Wallet.RemoveStockPublic(id, 1);
                    agent.hunger = Mathf.Clamp(agent.hunger + 35f, 0f, 100f);
                    agent.energy = Mathf.Clamp(agent.energy + 10f, 0f, 100f);
                    agent.dailyMealsEaten++;
                    return true;
                }
            }
            return false;
        }

        public bool TryExecuteOccupationTask(NPCCharacter npc)
        {
            return TryExecuteOccupationTask(npc, null, null, null, null, null, null, out _);
        }

        public bool TryExecuteOccupationTask(
            NPCCharacter npc,
            FarmPlot cachedPlot,
            TimberTreeInstance cachedTree,
            FishingSpotInteractable cachedSpot,
            LivestockPenInteractable cachedPen,
            ArtisanStationInteractable cachedArtisan,
            CookingHearthInteractable cachedHearth,
            out string producedItemId)
        {
            producedItemId = null;
            if (npc == null || string.IsNullOrWhiteSpace(npc.NpcId)) return false;

            string regionId = ResolveDefaultRegionId();
            var agent = GetOrRegisterAgent(npc.NpcId, npc.Occupation, regionId);
            int dayKey = GetCurrentWorldDayKey();
            if (agent.lastWorkWorldDay != dayKey)
            {
                agent.Wallet.BeginNewDay();
                agent.dailyProductionCount = 0;
                agent.dailyMealsEaten = 0;
                agent.lastWorkWorldDay = dayKey;
            }

            if (agent.dailyProductionCount >= MaxDailyProductionPerNpc)
            {
                return false;
            }

            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            if (NPCSocialCatalog.IsSevereStorm(weather) &&
                npc.Occupation != NPCOccupation.Shopkeeper &&
                npc.Occupation != NPCOccupation.MarketSeller &&
                npc.Occupation != NPCOccupation.Cook)
            {
                return false;
            }

            bool didWork = false;
            int producedQty = 0;

            switch (npc.Occupation)
            {
                case NPCOccupation.Farmer:
                    if (cachedPlot != null && !cachedPlot.IsClaimedByPlayer)
                    {
                        didWork = cachedPlot.NPCPerformFarmTending(out producedItemId, out producedQty);
                    }
                    break;

                case NPCOccupation.Woodcutter:
                    if (cachedTree != null)
                    {
                        didWork = cachedTree.NPCPerformForestryWork(out producedItemId, out producedQty);
                    }
                    break;

                case NPCOccupation.Fisherman:
                    if (cachedSpot != null)
                    {
                        didWork = cachedSpot.NPCPerformFishingWork(out producedItemId, out producedQty);
                    }
                    break;

                case NPCOccupation.LivestockFarmer:
                    if (cachedPen != null)
                    {
                        didWork = cachedPen.NPCPerformHusbandryWork(weather, out producedItemId, out producedQty);
                    }
                    break;

                case NPCOccupation.CraftWorker:
                    if (cachedArtisan != null)
                    {
                        didWork = cachedArtisan.NPCPerformArtisanWork(weather, out producedItemId, out producedQty);
                    }
                    break;

                case NPCOccupation.Cook:
                    if (cachedHearth != null && cachedHearth.Stage == CookingHearthStage.Idle && cachedHearth.ActiveBatchCount == 0)
                    {
                        didWork = cachedHearth.NPCPerformCookingWork(weather, CookingContent.DishIdliSambar, out producedItemId, out producedQty);
                    }
                    break;

                case NPCOccupation.Shopkeeper:
                case NPCOccupation.MarketSeller:
                    string supplyId = string.Equals(agent.regionId, "madurai", StringComparison.OrdinalIgnoreCase)
                        ? ArtisanContent.MalliGarland
                        : (npc.Occupation == NPCOccupation.Shopkeeper ? CookingContent.DishMasalaChai : FarmContent.ProduceRice);
                    int granted = agent.Wallet.Restock(supplyId, 1, 12, MaxDailyProductionPerNpc);
                    if (granted > 0)
                    {
                        producedItemId = supplyId;
                        producedQty = granted;
                        didWork = true;
                    }
                    break;
            }

            if (!didWork) return false;

            if (!string.IsNullOrEmpty(producedItemId) && producedQty > 0 &&
                npc.Occupation != NPCOccupation.Shopkeeper && npc.Occupation != NPCOccupation.MarketSeller)
            {
                agent.Wallet.AddStockPublic(producedItemId, producedQty, 12);
            }

            agent.dailyProductionCount++;
            agent.energy = Mathf.Clamp(agent.energy - 4f, 0f, 100f);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnSocietyStateChanged?.Invoke();
            return true;
        }

        public bool TryNpcShopForNeeds(NPCSocietyAgentState buyer, int hour, int worldDay, bool forceFoodNeed = false)
        {
            if (buyer == null || buyer.Wallet == null || buyer.Wallet.CoinBalance < 5) return false;

            string region = string.IsNullOrEmpty(buyer.regionId) ? ResolveDefaultRegionId() : buyer.regionId;
            var time = WorldTimeSystem.Instance;
            TamilNaduSeason season = time != null ? time.CurrentSeason : TamilNaduSeason.NortheastMonsoon;
            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;

            // 1. Check player-owned Santhai stall first when shopping in the active region
            var market = MarketEconomyManager.Instance;
            if (market != null && market.ShopOwned && market.StallSlots.Count > 0)
            {
                string buyerDisplay = buyer.npcId;
                var profile = NPCSocialCatalog.GetProfile(buyer.npcId);
                if (profile != null)
                {
                    bool tamil = LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil;
                    buyerDisplay = tamil && !string.IsNullOrEmpty(profile.displayNameTa) ? profile.displayNameTa : profile.displayNameEn;
                }

                if (market.TryFulfillNpcBuyerPurchase(
                    buyer.npcId,
                    buyerDisplay,
                    buyer.Wallet,
                    region,
                    out string stallItemId,
                    out int stallQty,
                    out int stallUnitPrice,
                    out int stallTotal))
                {
                    string txId = NextTxId(buyer.npcId, "player_stall", worldDay, hour);
                    return TryRecordOrApplyTransaction(
                        txId, buyer.npcId, "player_stall", stallItemId, stallQty, stallUnitPrice,
                        region, "santhai_stall_purchase", out _, walletsAlreadyAdjusted: true);
                }
            }

            string[] desiredItems = forceFoodNeed || buyer.hunger < 65f
                ? new[] { CookingContent.DishIdliSambar, CookingContent.DishCurdRice, CookingContent.DishMasalaChai, FarmContent.ProduceBanana, FarmContent.ProduceRice }
                : new[] { CookingContent.DishMasalaChai, FarmContent.ProduceRice, LivestockContent.FreshMilk, FarmContent.ProduceBanana, ArtisanContent.MalliGarland };

            // 2. Check regional merchant NPCs / Cook agents with stock
            foreach (var kv in agents)
            {
                var seller = kv.Value;
                if (seller == null || seller == buyer || seller.Wallet == null) continue;
                if (!NPCSocialCatalog.IsMerchantOccupation(seller.occupation) && seller.occupation != NPCOccupation.Cook) continue;
                if (!string.Equals(seller.regionId, region, StringComparison.OrdinalIgnoreCase)) continue;

                for (int i = 0; i < desiredItems.Length; i++)
                {
                    string itemId = desiredItems[i];
                    if (seller.Wallet.GetStock(itemId) <= 0) continue;

                    int unitPrice = MarketCatalog.ComputeDynamicMarketUnitPrice(
                        itemId, region, season, weather, worldDay, CulinaryQuality.Home, 1f, PricingTier.Fair);
                    if (unitPrice <= 0) unitPrice = 10;

                    if (buyer.Wallet.CoinBalance < unitPrice) continue;
                    if (seller.Wallet.CoinBalance + unitPrice > seller.Wallet.MaxCoins) continue;

                    string txId = NextTxId(buyer.npcId, seller.npcId, worldDay, hour);
                    if (TryRecordOrApplyTransaction(
                        txId, buyer.npcId, seller.npcId, itemId, 1, unitPrice,
                        region, forceFoodNeed ? "meal_purchase" : "daily_supply_purchase", out _, walletsAlreadyAdjusted: false))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool TryProducerSellSurplus(NPCSocietyAgentState seller, int hour, int worldDay)
        {
            if (seller?.Wallet == null) return false;
            var snapshot = seller.Wallet.SnapshotStock();
            if (snapshot.Count == 0) return false;

            string surplusItemId = null;
            int qtyToSell = 0;
            for (int i = 0; i < snapshot.Count; i++)
            {
                var line = snapshot[i];
                if (string.IsNullOrEmpty(line.itemId) || line.count <= 1) continue;
                // Keep 1 meal item if hungry
                if (seller.hunger < 65f && CookingContent.IsCookedDish(line.itemId)) continue;
                surplusItemId = line.itemId;
                qtyToSell = Mathf.Min(2, line.count - 1);
                break;
            }

            if (string.IsNullOrEmpty(surplusItemId) || qtyToSell <= 0) return false;

            string region = string.IsNullOrEmpty(seller.regionId) ? ResolveDefaultRegionId() : seller.regionId;
            var time = WorldTimeSystem.Instance;
            TamilNaduSeason season = time != null ? time.CurrentSeason : TamilNaduSeason.NortheastMonsoon;
            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;

            int unitPrice = Mathf.Max(5, MarketCatalog.ComputeDynamicMarketUnitPrice(
                surplusItemId, region, season, weather, worldDay, CulinaryQuality.Home, 1f, PricingTier.Fair) - 2);

            // Sell to a local Shopkeeper / MarketSeller with coin headroom
            foreach (var kv in agents)
            {
                var merchant = kv.Value;
                if (merchant == null || merchant == seller || merchant.Wallet == null) continue;
                if (!NPCSocialCatalog.IsMerchantOccupation(merchant.occupation)) continue;
                if (!string.Equals(merchant.regionId, region, StringComparison.OrdinalIgnoreCase)) continue;

                int total = unitPrice * qtyToSell;
                if (merchant.Wallet.CoinBalance < total) continue;
                if (seller.Wallet.CoinBalance + total > seller.Wallet.MaxCoins) continue;

                string txId = NextTxId(merchant.npcId, seller.npcId, worldDay, hour);
                return TryRecordOrApplyTransaction(
                    txId, merchant.npcId, seller.npcId, surplusItemId, qtyToSell, unitPrice,
                    region, "producer_wholesale", out _, walletsAlreadyAdjusted: false);
            }

            return false;
        }

        public bool TryRecordOrApplyTransaction(
            string txId,
            string buyerId,
            string sellerId,
            string itemId,
            int quantity,
            int unitPrice,
            string regionId,
            string reason,
            out string failReason,
            bool walletsAlreadyAdjusted = false)
        {
            failReason = string.Empty;
            if (string.IsNullOrWhiteSpace(txId))
            {
                failReason = "INVALID_TX_ID";
                return false;
            }
            string cleanTxId = txId.Trim();
            if (processedTxIds.Contains(cleanTxId))
            {
                failReason = "DUPLICATE_TX";
                return false;
            }
            if (string.IsNullOrWhiteSpace(buyerId) || string.IsNullOrWhiteSpace(sellerId) || string.Equals(buyerId, sellerId, StringComparison.OrdinalIgnoreCase))
            {
                failReason = "INVALID_PARTIES";
                return false;
            }
            if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0 || unitPrice <= 0)
            {
                failReason = "INVALID_OFFER";
                return false;
            }

            string cleanRegion = MarketCatalog.NormalizeRegionId(regionId);
            var offer = new TradeOffer(itemId, quantity, unitPrice);
            agents.TryGetValue(buyerId, out var buyerAgent);
            agents.TryGetValue(sellerId, out var sellerAgent);

            Dictionary<string, object> sellerSeedStock = null;
            if (!walletsAlreadyAdjusted)
            {
                if (buyerAgent?.Wallet != null && !buyerAgent.Wallet.CanBuy(offer))
                {
                    failReason = "INSUFFICIENT_FUNDS";
                    return false;
                }
                if (sellerAgent?.Wallet != null)
                {
                    if (!sellerAgent.Wallet.CanSell(offer))
                    {
                        failReason = "INSUFFICIENT_STOCK";
                        return false;
                    }
                    if (sellerAgent.Wallet.CoinBalance + offer.Total > sellerAgent.Wallet.MaxCoins)
                    {
                        failReason = "COIN_CAP_EXCEEDED";
                        return false;
                    }
                    sellerSeedStock = new Dictionary<string, object> { { itemId, sellerAgent.Wallet.GetStock(itemId) } };
                }

                if (buyerAgent?.Wallet != null)
                {
                    var buyRes = buyerAgent.Wallet.Buy(offer);
                    if (!buyRes.success)
                    {
                        failReason = buyRes.reason ?? "INSUFFICIENT_FUNDS";
                        return false;
                    }
                }
                if (sellerAgent?.Wallet != null)
                {
                    var sellRes = sellerAgent.Wallet.Sell(offer);
                    if (!sellRes.success)
                    {
                        // Rollback buyer
                        if (buyerAgent?.Wallet != null)
                        {
                            buyerAgent.Wallet.RemoveStockPublic(itemId, quantity);
                            buyerAgent.Wallet.AddCoins(offer.Total);
                        }
                        failReason = sellRes.reason ?? "INSUFFICIENT_STOCK";
                        return false;
                    }
                }
            }

            int day = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.Day : 1;
            int hour = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.WholeHour : 9;

            var record = new NPCSocietyTransactionRecord
            {
                txId = cleanTxId,
                worldDay = day,
                hour = hour,
                regionId = cleanRegion,
                buyerId = buyerId,
                sellerId = sellerId,
                itemId = itemId,
                quantity = quantity,
                unitPrice = unitPrice,
                totalCoins = offer.Total,
                reason = string.IsNullOrEmpty(reason) ? "market_purchase" : reason
            };

            RegisterTransactionRecord(record);

            if (RealtimeManager.Instance != null && RealtimeManager.Instance.IsConnected)
            {
                RealtimeManager.Instance.SendNpcTransaction(
                    cleanTxId,
                    buyerId,
                    sellerId,
                    itemId,
                    quantity,
                    unitPrice,
                    cleanRegion,
                    record.reason,
                    buyerAgent?.Wallet != null ? buyerAgent.Wallet.CoinBalance + offer.Total : 220,
                    buyerAgent?.Wallet != null ? buyerAgent.Wallet.MaxCoins : 2500,
                    sellerAgent?.Wallet != null ? sellerAgent.Wallet.CoinBalance - offer.Total : 420,
                    sellerAgent?.Wallet != null ? sellerAgent.Wallet.MaxCoins : 3500,
                    sellerSeedStock);
            }

            return true;
        }

        private void RegisterTransactionRecord(NPCSocietyTransactionRecord record)
        {
            if (record == null || string.IsNullOrEmpty(record.txId)) return;
            if (!processedTxIds.Add(record.txId)) return;

            processedTxOrder.Enqueue(record.txId);
            while (processedTxOrder.Count > MaxProcessedTxHistory)
            {
                string evicted = processedTxOrder.Dequeue();
                processedTxIds.Remove(evicted);
            }

            recentTransactions.Insert(0, record);
            if (recentTransactions.Count > MaxRecentTransactions)
            {
                recentTransactions.RemoveRange(MaxRecentTransactions, recentTransactions.Count - MaxRecentTransactions);
            }

            OnTransactionRecorded?.Invoke(record);
            OnSocietyStateChanged?.Invoke();
        }

        private void HandleWorldStateUpdated(RoomWorldStateSnapshot snapshot)
        {
            if (snapshot?.NpcSociety != null && snapshot.NpcSociety.Count > 0)
            {
                ApplyServerSocietyPayload(snapshot.NpcSociety);
            }
        }

        private void HandleServerNpcSocietyUpdated(Dictionary<string, object> payload)
        {
            ApplyServerSocietyPayload(payload);
        }

        private void HandleServerNpcTransactionApplied(Dictionary<string, object> payload)
        {
            if (payload == null) return;
            string txId = MiniJson.GetString(payload, "txId", "");
            if (string.IsNullOrEmpty(txId) || processedTxIds.Contains(txId)) return;

            var rec = new NPCSocietyTransactionRecord
            {
                txId = txId,
                worldDay = Mathf.Max(1, (int)MiniJson.GetNumber(payload, "worldDay", 1)),
                hour = Mathf.Clamp((int)MiniJson.GetNumber(payload, "hour", 9), 0, 23),
                regionId = MarketCatalog.NormalizeRegionId(MiniJson.GetString(payload, "regionId", "chennai")),
                buyerId = MiniJson.GetString(payload, "buyerId", ""),
                sellerId = MiniJson.GetString(payload, "sellerId", ""),
                itemId = MiniJson.GetString(payload, "itemId", ""),
                quantity = Mathf.Max(1, (int)MiniJson.GetNumber(payload, "quantity", 1)),
                unitPrice = Mathf.Max(1, (int)MiniJson.GetNumber(payload, "unitPrice", 1)),
                totalCoins = Mathf.Max(1, (int)MiniJson.GetNumber(payload, "totalCoins", 1)),
                reason = MiniJson.GetString(payload, "reason", "market_purchase")
            };
            RegisterTransactionRecord(rec);
        }

        public void ApplyServerSocietyPayload(Dictionary<string, object> payload)
        {
            if (payload == null) return;

            if (payload.TryGetValue("npcs", out object npcsObj))
            {
                var npcsMap = MiniJson.AsObject(npcsObj);
                if (npcsMap != null)
                {
                    foreach (var kv in npcsMap)
                    {
                        var agentDict = MiniJson.AsObject(kv.Value);
                        if (agentDict == null) continue;

                        string region = MarketCatalog.NormalizeRegionId(MiniJson.GetString(agentDict, "regionId", "chennai"));
                        string occStr = MiniJson.GetString(agentDict, "occupation", "Resident");
                        NPCOccupation occ = Enum.TryParse(occStr, true, out NPCOccupation parsedOcc) ? parsedOcc : NPCOccupation.Resident;
                        string actStr = MiniJson.GetString(agentDict, "activity", "Idle");
                        NPCState act = Enum.TryParse(actStr, true, out NPCState parsedAct) ? parsedAct : NPCState.Idle;

                        var agent = GetOrRegisterAgent(kv.Key, occ, region);
                        agent.occupation = occ;
                        agent.regionId = region;
                        agent.currentActivity = act;

                        int coins = (int)MiniJson.GetNumber(agentDict, "coins", agent.Wallet.CoinBalance);
                        int maxCoins = (int)MiniJson.GetNumber(agentDict, "maxCoins", agent.Wallet.MaxCoins);

                        var stockList = new List<NPCWallet.StockLine>();
                        if (agentDict.TryGetValue("stock", out object stockObj))
                        {
                            var stockMap = MiniJson.AsObject(stockObj);
                            if (stockMap != null)
                            {
                                foreach (var sPair in stockMap)
                                {
                                    int q = (int)MiniJson.GetNumber(stockMap, sPair.Key, 0);
                                    if (q > 0)
                                    {
                                        stockList.Add(new NPCWallet.StockLine { itemId = sPair.Key, count = q, maxCount = 50 });
                                    }
                                }
                            }
                        }

                        agent.Wallet.RestoreSnapshot(coins, stockList, maxCoins);
                    }
                }
            }

            if (payload.TryGetValue("recentTransactions", out object txListObj))
            {
                var txList = MiniJson.AsArray(txListObj);
                if (txList != null)
                {
                    for (int i = 0; i < txList.Count; i++)
                    {
                        var txDict = MiniJson.AsObject(txList[i]);
                        if (txDict != null) HandleServerNpcTransactionApplied(txDict);
                    }
                }
            }

            OnSocietyStateChanged?.Invoke();
        }

        public void CaptureToWorldState(WorldStateData data)
        {
            if (data == null) return;
            data.npcSocietyAgents = new List<SavedNpcSocietyAgentState>(agents.Count);
            foreach (var kv in agents)
            {
                var a = kv.Value;
                if (a == null) continue;
                data.npcSocietyAgents.Add(new SavedNpcSocietyAgentState
                {
                    npcId = a.npcId,
                    regionId = a.regionId,
                    occupation = (int)a.occupation,
                    coins = a.Wallet != null ? a.Wallet.CoinBalance : 220,
                    maxCoins = a.Wallet != null ? a.Wallet.MaxCoins : 2500,
                    hunger = a.hunger,
                    energy = a.energy,
                    currentActivity = (int)a.currentActivity,
                    lastWorkWorldDay = a.lastWorkWorldDay,
                    dailyProductionCount = a.dailyProductionCount,
                    dailyMealsEaten = a.dailyMealsEaten,
                    lastEvaluatedHour = a.lastEvaluatedHour,
                    statusNoteEn = a.statusNoteEn ?? string.Empty,
                    statusNoteTa = a.statusNoteTa ?? string.Empty,
                    stockLines = a.Wallet != null ? a.Wallet.SnapshotStock() : new List<NPCWallet.StockLine>()
                });
            }

            data.npcSocietyTransactions = new List<SavedNpcSocietyTransaction>(recentTransactions.Count);
            for (int i = 0; i < recentTransactions.Count && i < MaxRecentTransactions; i++)
            {
                var t = recentTransactions[i];
                if (t == null) continue;
                data.npcSocietyTransactions.Add(new SavedNpcSocietyTransaction
                {
                    txId = t.txId,
                    worldDay = t.worldDay,
                    hour = t.hour,
                    regionId = t.regionId,
                    buyerId = t.buyerId,
                    sellerId = t.sellerId,
                    itemId = t.itemId,
                    quantity = t.quantity,
                    unitPrice = t.unitPrice,
                    totalCoins = t.totalCoins,
                    reason = t.reason
                });
            }

            data.processedNpcTransactionIds = new List<string>(processedTxIds);
        }

        public void RestoreFromWorldState(WorldStateData data)
        {
            agents.Clear();
            recentTransactions.Clear();
            processedTxIds.Clear();
            processedTxOrder.Clear();

            if (data == null || data.schemaVersion < 12)
            {
                OnSocietyStateChanged?.Invoke();
                return;
            }

            if (data.npcSocietyAgents != null)
            {
                for (int i = 0; i < data.npcSocietyAgents.Count; i++)
                {
                    var saved = data.npcSocietyAgents[i];
                    if (saved == null || string.IsNullOrWhiteSpace(saved.npcId)) continue;

                    NPCOccupation occ = Enum.IsDefined(typeof(NPCOccupation), saved.occupation)
                        ? (NPCOccupation)saved.occupation
                        : NPCOccupation.Resident;
                    NPCState act = Enum.IsDefined(typeof(NPCState), saved.currentActivity)
                        ? (NPCState)saved.currentActivity
                        : NPCState.Idle;

                    int maxC = Mathf.Clamp(saved.maxCoins, 100, 50000);
                    var wallet = new NPCWallet(saved.npcId, saved.coins, maxC);
                    wallet.RestoreSnapshot(saved.coins, saved.stockLines, maxC);

                    agents[saved.npcId] = new NPCSocietyAgentState
                    {
                        npcId = saved.npcId,
                        regionId = MarketCatalog.NormalizeRegionId(saved.regionId),
                        occupation = occ,
                        Wallet = wallet,
                        hunger = Mathf.Clamp(saved.hunger, 0f, 100f),
                        energy = Mathf.Clamp(saved.energy, 0f, 100f),
                        currentActivity = act,
                        lastWorkWorldDay = Mathf.Max(0, saved.lastWorkWorldDay),
                        dailyProductionCount = Mathf.Clamp(saved.dailyProductionCount, 0, MaxDailyProductionPerNpc),
                        dailyMealsEaten = Mathf.Max(0, saved.dailyMealsEaten),
                        lastEvaluatedHour = saved.lastEvaluatedHour,
                        statusNoteEn = saved.statusNoteEn ?? string.Empty,
                        statusNoteTa = saved.statusNoteTa ?? string.Empty
                    };
                }
            }

            if (data.npcSocietyTransactions != null)
            {
                for (int i = 0; i < data.npcSocietyTransactions.Count && i < MaxRecentTransactions; i++)
                {
                    var t = data.npcSocietyTransactions[i];
                    if (t == null || string.IsNullOrWhiteSpace(t.txId)) continue;
                    recentTransactions.Add(new NPCSocietyTransactionRecord
                    {
                        txId = t.txId,
                        worldDay = Mathf.Max(1, t.worldDay),
                        hour = Mathf.Clamp(t.hour, 0, 23),
                        regionId = MarketCatalog.NormalizeRegionId(t.regionId),
                        buyerId = t.buyerId ?? "",
                        sellerId = t.sellerId ?? "",
                        itemId = t.itemId ?? "",
                        quantity = Mathf.Max(1, t.quantity),
                        unitPrice = Mathf.Max(1, t.unitPrice),
                        totalCoins = Mathf.Max(1, t.totalCoins),
                        reason = t.reason ?? ""
                    });
                }
            }

            if (data.processedNpcTransactionIds != null)
            {
                for (int i = 0; i < data.processedNpcTransactionIds.Count && i < MaxProcessedTxHistory; i++)
                {
                    string id = data.processedNpcTransactionIds[i];
                    if (!string.IsNullOrWhiteSpace(id) && processedTxIds.Add(id))
                    {
                        processedTxOrder.Enqueue(id);
                    }
                }
            }

            OnSocietyStateChanged?.Invoke();
        }

        public void ResetForTests()
        {
            agents.Clear();
            recentTransactions.Clear();
            processedTxIds.Clear();
            processedTxOrder.Clear();
            txSequenceCounter = 0;
            lastSimulatedDayKey = -1;
            OnSocietyStateChanged?.Invoke();
        }

        public int GetTotalCirculatingNpcCoins()
        {
            int sum = 0;
            foreach (var kv in agents)
            {
                if (kv.Value?.Wallet != null) sum += kv.Value.Wallet.CoinBalance;
            }
            return sum;
        }

        private string NextTxId(string buyerId, string sellerId, int worldDay, int hour)
        {
            txSequenceCounter++;
            return $"npc_{worldDay}_{hour}_{buyerId}_{sellerId}_{txSequenceCounter}";
        }

        private static int GetCurrentWorldDayKey()
        {
            var time = WorldTimeSystem.Instance;
            if (time != null)
            {
                return (time.Year * 10000) + (time.Month * 100) + time.Day;
            }
            return 20261015;
        }

        private static string ResolveDefaultRegionId()
        {
            string sceneRegion = NPCRoutineBootstrap.ResolveActiveRegionId();
            if (!string.IsNullOrEmpty(sceneRegion)) return MarketCatalog.NormalizeRegionId(sceneRegion);
            if (RegionalSceneManager.Instance != null && !string.IsNullOrEmpty(RegionalSceneManager.Instance.ActiveRegionId))
            {
                return MarketCatalog.NormalizeRegionId(RegionalSceneManager.Instance.ActiveRegionId);
            }
            return "chennai";
        }
    }
}
