using System;
using System.IO;
using UnityEngine;
using WhisperingWilds.Core;
using WhisperingWilds.Economy;
using WhisperingWilds.NPC;
using WhisperingWilds.World;
using WhisperingWilds.Vegetation;
using WhisperingWilds.Wildlife;
using WhisperingWilds.Online;

namespace WhisperingWilds.Persistence
{
    /// <summary>
    /// Central governor for world-state persistence and offline simulation catch-up.
    /// Checkpoints world calendar, weather, agricultural crops, fruit trees, vendor ledgers, and logical wildlife
    /// to local JSON and forwards snapshots to the Firebase persistence backend.
    /// </summary>
    [DisallowMultipleComponent]
    public class WorldPersistenceManager : MonoBehaviour
    {
        public static WorldPersistenceManager Instance { get; private set; }

        private const string WorldSaveFileName = "whispering_wilds_world_state.json";
        // v2 adds the Phase 1B farmer routine fields and the one-time starter-kit marker.
        // v3 adds vendor coin/stock persistence.
        // v4 adds Phase 1C woodcutter timber trees, blade sharpness/resin state, and starter-kit marker.
        // v5 adds Phase 1D fisherman fishing spots, crab traps, gear/bait condition, and starter-kit marker.
        // v6 adds Phase 1E livestock pens, trough water level, and starter-kit marker.
        // v7 adds Phase 1F regional artisan resource nodes, timed curing stations, tool wear & starter kits.
        // v8 adds Phase 2 cooking hearths, prep stations, carried food quality/freshness, cool-pot storage & player vitals.
        // v9 adds Phase 3 player Santhai shop ledger, stocked stall slots, reputation & wholesale trade contracts.
        // v10 adds Phase 4 NPC daily social records, relationship trust scores, faction affinities & village chatter.
        // v11 adds Phase 5 multiplayer chat channel preference and persistent explorer friends roster.
        // v12 adds Phase 6 living NPC society bounded wallets, schedules, vitals, and deduplicated town ledger.
        // Older v1-v11 files remain loadable safely.
        private const int CurrentWorldSchemaVersion = 12;

        /// <summary>
        /// Test-only path override. Production always uses <see cref="SaveSystem.SaveDirectory"/>,
        /// which can itself be redirected before startup with -wwSaveDir / WW_SAVE_DIR.
        /// </summary>
        public static string WorldSaveFilePathOverride { get; set; }

        /// <summary>
        /// Shares <see cref="SaveSystem.SaveDirectory"/> so a QA run that redirects the save
        /// directory also redirects world state, instead of leaving a modified world-state file
        /// behind in the player's real save folder.
        /// </summary>
        public static string WorldSaveFilePath => !string.IsNullOrWhiteSpace(WorldSaveFilePathOverride)
            ? WorldSaveFilePathOverride
            : Path.Combine(SaveSystem.SaveDirectory, WorldSaveFileName);

        [Header("Persistence Status")]
        [SerializeField] private bool isDirty = false;
        [SerializeField] private string lastSavedTime = "Never";
        [SerializeField] private int savedPlotsCount = 0;

        public bool IsDirty => isDirty;
        public bool HasLoadedWorldState { get; private set; }

        private WorldStateData activeWorldState = new WorldStateData();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // Destroy only the duplicate component. Destroy(gameObject) here would take
                // every sibling manager on the shared '--- MANAGERS ---' object with it.
                Destroy(this);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            LoadAndApplyWorldState();

            if (WorldTimeSystem.Instance != null)
            {
                WorldTimeSystem.Instance.OnDayChanged += HandleDayRollover;
            }

            if (RegionalSceneManager.Instance != null)
            {
                RegionalSceneManager.Instance.OnRegionLoadStarted += HandleRegionDeparting;
            }
        }

        private void OnDestroy()
        {
            if (WorldTimeSystem.Instance != null)
            {
                WorldTimeSystem.Instance.OnDayChanged -= HandleDayRollover;
            }

            if (RegionalSceneManager.Instance != null)
            {
                RegionalSceneManager.Instance.OnRegionLoadStarted -= HandleRegionDeparting;
            }

            if (Instance == this) Instance = null;
        }

        public void MarkDirty()
        {
            isDirty = true;
        }

        /// <summary>True when Arumugam's one-time starter kit has already been issued.</summary>
        public bool IsFarmerStarterKitGranted => activeWorldState != null && activeWorldState.farmerStarterKitGranted;

        /// <summary>Records the starter kit in the authoritative world checkpoint.</summary>
        public void MarkFarmerStarterKitGranted()
        {
            if (activeWorldState == null) activeWorldState = new WorldStateData();
            activeWorldState.farmerStarterKitGranted = true;
            MarkDirty();
        }

        /// <summary>True when Maruthan's one-time woodcutter starter kit has already been issued.</summary>
        public bool IsWoodcutterStarterKitGranted => activeWorldState != null && activeWorldState.woodcutterStarterKitGranted;

        /// <summary>Records the woodcutter starter kit in the authoritative world checkpoint.</summary>
        public void MarkWoodcutterStarterKitGranted()
        {
            if (activeWorldState == null) activeWorldState = new WorldStateData();
            activeWorldState.woodcutterStarterKitGranted = true;
            MarkDirty();
        }

        /// <summary>True when Mani's one-time fisherman starter kit has already been issued.</summary>
        public bool IsFishermanStarterKitGranted => activeWorldState != null && activeWorldState.fishermanStarterKitGranted;

        /// <summary>Records the fisherman starter kit in the authoritative world checkpoint.</summary>
        public void MarkFishermanStarterKitGranted()
        {
            if (activeWorldState == null) activeWorldState = new WorldStateData();
            activeWorldState.fishermanStarterKitGranted = true;
            MarkDirty();
        }

        /// <summary>True when Kalaiyarasi's one-time livestock starter kit has already been issued.</summary>
        public bool IsLivestockStarterKitGranted => activeWorldState != null && activeWorldState.livestockStarterKitGranted;

        /// <summary>Records the livestock starter kit in the authoritative world checkpoint.</summary>
        public void MarkLivestockStarterKitGranted()
        {
            if (activeWorldState == null) activeWorldState = new WorldStateData();
            activeWorldState.livestockStarterKitGranted = true;
            MarkDirty();
        }

        public bool IsArtisanCarverKitGranted => activeWorldState != null && activeWorldState.artisanCarverKitGranted;
        public void MarkArtisanCarverKitGranted()
        {
            if (activeWorldState == null) activeWorldState = new WorldStateData();
            activeWorldState.artisanCarverKitGranted = true;
            MarkDirty();
        }

        public bool IsArtisanTileKitGranted => activeWorldState != null && activeWorldState.artisanTileKitGranted;
        public void MarkArtisanTileKitGranted()
        {
            if (activeWorldState == null) activeWorldState = new WorldStateData();
            activeWorldState.artisanTileKitGranted = true;
            MarkDirty();
        }

        public bool IsArtisanWeaverKitGranted => activeWorldState != null && activeWorldState.artisanWeaverKitGranted;
        public void MarkArtisanWeaverKitGranted()
        {
            if (activeWorldState == null) activeWorldState = new WorldStateData();
            activeWorldState.artisanWeaverKitGranted = true;
            MarkDirty();
        }

        public bool IsCookingStarterKitGranted => activeWorldState != null && activeWorldState.cookingStarterKitGranted;
        public void MarkCookingStarterKitGranted()
        {
            if (activeWorldState == null) activeWorldState = new WorldStateData();
            activeWorldState.cookingStarterKitGranted = true;
            MarkDirty();
        }

        private void HandleDayRollover(int day, int month, int year)
        {
            // Daily automated checkpoint
            SaveWorldState();
        }

        private void HandleRegionDeparting(string departingRegionId)
        {
            // Checkpoint before transitioning scenes so outgoing-scene crops are captured.
            SaveWorldState();
        }

        /// <summary>
        /// Re-applies cached logical state after an arriving region has discovered its scene
        /// objects. The authoritative clock is deliberately not touched during scene travel.
        /// </summary>
        public void ApplyCachedStateToCurrentScene()
        {
            if (activeWorldState == null) return;

            if (VegetationManager.Instance != null)
            {
                VegetationManager.Instance.ApplyPersistedBotanicalState(
                    activeWorldState.farmPlots,
                    activeWorldState.fruitTrees,
                    activeWorldState.timberTrees,
                    activeWorldState.fishingSpots,
                    activeWorldState.crabTraps,
                    activeWorldState.livestockPens,
                    activeWorldState.artisanNodes,
                    activeWorldState.artisanCuringStations,
                    activeWorldState.cookingHearths,
                    activeWorldState.cookingPrepStations);
            }

            ApplyPersistedVendors(activeWorldState.vendors);

            if (WildlifeManager.Instance != null)
            {
                WildlifeManager.Instance.RestoreLogicalPopulationState(activeWorldState.wildlifePopulations);
            }

            if (RegionalClimateSystem.Instance != null)
            {
                RegionalClimateSystem.Instance.EvaluateAtmosphere();
            }

            if (NPCScheduleManager.Instance != null)
            {
                NPCScheduleManager.Instance.ForceEvaluateAllSchedules();
            }
        }

        /// <summary>
        /// Collects logical state from WorldTimeSystem, WeatherSystem, VegetationManager, Vendors, and
        /// WildlifeManager. Existing entries for unloaded regions are preserved by upserting.
        /// </summary>
        public WorldStateData GenerateWorldStateSnapshot()
        {
            WorldTimeSystem time = WorldTimeSystem.Instance;
            var data = new WorldStateData
            {
                schemaVersion = CurrentWorldSchemaVersion,
                lastSavedTimestampUtc = DateTime.UtcNow.ToString("o"),
                totalElapsedHours = time != null ? time.TotalElapsedInGameHours : 0.0,
                worldYear = time != null ? time.Year : 2026,
                worldMonth = time != null ? time.Month : 10,
                worldDay = time != null ? time.Day : 15,
                worldHour = time != null ? time.HourOfDay : 9.0f,
                currentSeason = (int)(time != null ? time.CurrentSeason : TamilNaduSeason.NortheastMonsoon),
                currentWeather = (int)(WeatherSystem.Instance != null
                    ? WeatherSystem.Instance.CurrentWeather
                    : WeatherType.Clear),
                currentRegionId = RegionalSceneManager.Instance != null
                    ? RegionalSceneManager.Instance.ActiveRegionId
                    : "chennai",
                farmerStarterKitGranted = activeWorldState != null && activeWorldState.farmerStarterKitGranted,
                woodcutterStarterKitGranted = activeWorldState != null && activeWorldState.woodcutterStarterKitGranted,
                fishermanStarterKitGranted = activeWorldState != null && activeWorldState.fishermanStarterKitGranted,
                livestockStarterKitGranted = activeWorldState != null && activeWorldState.livestockStarterKitGranted,
                artisanCarverKitGranted = activeWorldState != null && activeWorldState.artisanCarverKitGranted,
                artisanTileKitGranted = activeWorldState != null && activeWorldState.artisanTileKitGranted,
                artisanWeaverKitGranted = activeWorldState != null && activeWorldState.artisanWeaverKitGranted,
                cookingStarterKitGranted = activeWorldState != null && activeWorldState.cookingStarterKitGranted
            };

            WhisperingWilds.Gameplay.WoodcutterState.CaptureToWorldState(data);
            WhisperingWilds.Gameplay.FishermanState.CaptureToWorldState(data);
            WhisperingWilds.Gameplay.LivestockState.CaptureToWorldState(data);
            WhisperingWilds.Gameplay.ArtisanState.CaptureToWorldState(data);
            WhisperingWilds.Gameplay.CookingState.CaptureToWorldState(data);
            if (WhisperingWilds.Gameplay.PlayerVitalsManager.Instance != null)
            {
                WhisperingWilds.Gameplay.PlayerVitalsManager.Instance.CaptureToWorldState(data);
            }
            else if (activeWorldState != null)
            {
                data.playerEnergy = activeWorldState.playerEnergy;
                data.playerHunger = activeWorldState.playerHunger;
                data.playerHydration = activeWorldState.playerHydration;
                data.playerWarmthSeconds = activeWorldState.playerWarmthSeconds;
            }

            if (WhisperingWilds.Gameplay.MarketEconomyManager.Instance != null)
            {
                WhisperingWilds.Gameplay.MarketEconomyManager.Instance.CaptureToWorldState(data);
            }
            else if (activeWorldState != null && activeWorldState.playerShop != null)
            {
                data.playerShop = activeWorldState.playerShop;
            }

            if (WhisperingWilds.NPC.NPCSocialManager.Instance != null)
            {
                WhisperingWilds.NPC.NPCSocialManager.Instance.CaptureToWorldState(data);
            }
            else if (activeWorldState != null)
            {
                if (activeWorldState.npcSocialRecords != null) data.npcSocialRecords.AddRange(activeWorldState.npcSocialRecords);
                if (activeWorldState.npcTrustScores != null) data.npcTrustScores.AddRange(activeWorldState.npcTrustScores);
                if (activeWorldState.factionAffinities != null) data.factionAffinities.AddRange(activeWorldState.factionAffinities);
                if (activeWorldState.npcMemories != null) data.npcMemories.AddRange(activeWorldState.npcMemories);
                if (activeWorldState.appliedDialogueChoiceIds != null) data.appliedDialogueChoiceIds.AddRange(activeWorldState.appliedDialogueChoiceIds);
                if (activeWorldState.npcSocialFeed != null) data.npcSocialFeed.AddRange(activeWorldState.npcSocialFeed);
            }

            if (MultiplayerSocialManager.Instance != null)
            {
                MultiplayerSocialManager.Instance.CaptureToWorldState(data);
            }
            else if (activeWorldState != null)
            {
                data.preferredChatChannel = activeWorldState.preferredChatChannel;
                if (activeWorldState.savedFriends != null) data.savedFriends.AddRange(activeWorldState.savedFriends);
            }

            if (WhisperingWilds.NPC.NPCSocietyManager.Instance != null)
            {
                WhisperingWilds.NPC.NPCSocietyManager.Instance.CaptureToWorldState(data);
            }
            else if (activeWorldState != null)
            {
                if (activeWorldState.npcSocietyAgents != null) data.npcSocietyAgents.AddRange(activeWorldState.npcSocietyAgents);
                if (activeWorldState.npcSocietyTransactions != null) data.npcSocietyTransactions.AddRange(activeWorldState.npcSocietyTransactions);
                if (activeWorldState.processedNpcTransactionIds != null) data.processedNpcTransactionIds.AddRange(activeWorldState.processedNpcTransactionIds);
            }

            if (activeWorldState != null)
            {
                // Crops, fruit trees, timber trees, fishing spots, crab traps, livestock pens, artisan stations, cooking stations, and vendor balances only exist as live objects in the active scene,
                // so cached entries from unloaded regions must be carried forward. Wildlife populations are
                // different: WildlifeManager simulates all logical cells globally, including
                // distant regions, so its live list is the complete authority and cached rows
                // must never be merged back in (that would resurrect stale populations).
                if (activeWorldState.farmPlots != null) data.farmPlots.AddRange(activeWorldState.farmPlots);
                if (activeWorldState.fruitTrees != null) data.fruitTrees.AddRange(activeWorldState.fruitTrees);
                if (activeWorldState.timberTrees != null) data.timberTrees.AddRange(activeWorldState.timberTrees);
                if (activeWorldState.fishingSpots != null) data.fishingSpots.AddRange(activeWorldState.fishingSpots);
                if (activeWorldState.crabTraps != null) data.crabTraps.AddRange(activeWorldState.crabTraps);
                if (activeWorldState.livestockPens != null) data.livestockPens.AddRange(activeWorldState.livestockPens);
                if (activeWorldState.artisanNodes != null) data.artisanNodes.AddRange(activeWorldState.artisanNodes);
                if (activeWorldState.artisanCuringStations != null) data.artisanCuringStations.AddRange(activeWorldState.artisanCuringStations);
                if (activeWorldState.cookingHearths != null) data.cookingHearths.AddRange(activeWorldState.cookingHearths);
                if (activeWorldState.cookingPrepStations != null) data.cookingPrepStations.AddRange(activeWorldState.cookingPrepStations);
                if (activeWorldState.vendors != null) data.vendors.AddRange(activeWorldState.vendors);
            }

            bool awaitingArrivalRestore = RegionalSceneManager.Instance != null && RegionalSceneManager.Instance.IsAwaitingArrivalStateRestore;
            if (!awaitingArrivalRestore)
            {
                // Capture Farm Plots in the currently loaded scene.
                var plots = FindObjectsByType<FarmPlot>();
                foreach (var p in plots)
                {
                    if (p == null) continue;
                    UpsertFarmPlot(data.farmPlots, p.CaptureState());
                }

            // Capture Fruit Trees in the currently loaded scene.
            var trees = FindObjectsByType<FruitTreeInstance>();
            foreach (var t in trees)
            {
                if (t == null) continue;
                UpsertFruitTree(data.fruitTrees, new SavedFruitTreeState
                {
                    treeId = t.gameObject.name,
                    plantId = t.PlantId,
                    cycleStage = (int)t.CycleStage,
                    stageProgress = t.StageProgress,
                    lastHarvestDay = t.CycleStage == FruitTreeCycleStage.Harvested && time != null ? time.Day : 0
                });
            }

            // Capture Timber Trees in the currently loaded scene.
            var timberTrees = FindObjectsByType<TimberTreeInstance>();
            foreach (var timber in timberTrees)
            {
                if (timber == null) continue;
                UpsertTimberTree(data.timberTrees, timber.CaptureState());
            }

            // Capture Fishing Spots & Crab Traps in the currently loaded scene.
            var fishingSpots = FindObjectsByType<WhisperingWilds.Gameplay.FishingSpotInteractable>();
            foreach (var spot in fishingSpots)
            {
                if (spot == null) continue;
                UpsertFishingSpot(data.fishingSpots, spot.ExportSaveState());
            }

            var crabTraps = FindObjectsByType<WhisperingWilds.Gameplay.CrabTrapInteractable>();
            foreach (var trap in crabTraps)
            {
                if (trap == null) continue;
                UpsertCrabTrap(data.crabTraps, trap.ExportSaveState());
            }

            // Capture Livestock Pens in the currently loaded scene.
            var livestockPens = FindObjectsByType<WhisperingWilds.Gameplay.LivestockPenInteractable>();
            foreach (var pen in livestockPens)
            {
                if (pen == null) continue;
                UpsertLivestockPen(data.livestockPens, pen.ExportSaveState());
            }

            // Capture Phase 1F Artisan Resource Nodes & Timed Curing Stations in the currently loaded scene.
            var artisanNodes = FindObjectsByType<WhisperingWilds.Gameplay.ArtisanResourceNodeInteractable>();
            foreach (var node in artisanNodes)
            {
                if (node == null) continue;
                UpsertArtisanNode(data.artisanNodes, node.ExportSaveState());
            }

            var artisanStations = FindObjectsByType<WhisperingWilds.Gameplay.ArtisanStationInteractable>();
            foreach (var station in artisanStations)
            {
                if (station == null || station.Mode != WhisperingWilds.Gameplay.ArtisanStationInteractable.StationMode.TimedCuringStation) continue;
                UpsertArtisanCuring(data.artisanCuringStations, station.ExportSaveState());
            }

            // Capture Phase 2 Cooking Hearths & Prep Stations in the currently loaded scene.
            var hearths = FindObjectsByType<WhisperingWilds.Gameplay.CookingHearthInteractable>();
            foreach (var hearth in hearths)
            {
                if (hearth == null) continue;
                UpsertCookingHearth(data.cookingHearths, hearth.ExportSaveState());
            }

            var prepStations = FindObjectsByType<WhisperingWilds.Gameplay.CookingPrepStationInteractable>();
            foreach (var prep in prepStations)
            {
                if (prep == null) continue;
                UpsertCookingPrep(data.cookingPrepStations, prep.ExportSaveState());
            }

            // Capture live Vendors in the currently loaded scene.
            var liveVendors = FindObjectsByType<VendorInteraction>();
            foreach (var v in liveVendors)
            {
                if (v == null || v.Wallet == null) continue;
                string vid = ResolveVendorId(v);
                if (string.IsNullOrEmpty(vid)) continue;
                var snap = v.Snapshot();
                UpsertVendor(data.vendors, new SavedVendorState
                {
                    vendorId = vid,
                    coinBalance = snap.coinBalance,
                    stockSnapshot = snap.stockSnapshot ?? new System.Collections.Generic.List<NPCWallet.StockLine>()
                });
            }
            }

            if (WildlifeManager.Instance != null)
            {
                data.wildlifePopulations.Clear();
                data.wildlifePopulations.AddRange(WildlifeManager.Instance.CaptureLogicalPopulationState());
            }
            else if (activeWorldState != null && activeWorldState.wildlifePopulations != null)
            {
                // No live wildlife authority exists (e.g. a menu-only context); keep the last
                // known logical populations rather than erasing player progress.
                data.wildlifePopulations.AddRange(activeWorldState.wildlifePopulations);
            }

            savedPlotsCount = data.farmPlots.Count;
            activeWorldState = data;
            return data;
        }

        private static string ResolveVendorId(VendorInteraction vendor)
        {
            if (vendor == null) return string.Empty;
            var npc = vendor.GetComponent<NPCCharacter>();
            if (npc != null && !string.IsNullOrWhiteSpace(npc.NpcId)) return npc.NpcId;
            if (vendor.VendorSystem != null && !string.IsNullOrWhiteSpace(vendor.VendorSystem.vendorId)) return vendor.VendorSystem.vendorId;
            return vendor.gameObject.name;
        }

        private static void ApplyPersistedVendors(System.Collections.Generic.List<SavedVendorState> savedVendors)
        {
            if (savedVendors == null || savedVendors.Count == 0) return;

            var liveVendors = FindObjectsByType<VendorInteraction>();
            for (int s = 0; s < savedVendors.Count; s++)
            {
                var saved = savedVendors[s];
                if (saved == null || string.IsNullOrEmpty(saved.vendorId)) continue;

                for (int i = 0; i < liveVendors.Length; i++)
                {
                    var v = liveVendors[i];
                    if (v == null) continue;
                    string vid = ResolveVendorId(v);
                    if (!string.Equals(vid, saved.vendorId, StringComparison.OrdinalIgnoreCase)) continue;

                    v.Restore(new VendorSaveData
                    {
                        coinBalance = saved.coinBalance,
                        stockSnapshot = saved.stockSnapshot ?? new System.Collections.Generic.List<NPCWallet.StockLine>()
                    });
                    break;
                }
            }
        }

        private static void UpsertVendor(System.Collections.Generic.List<SavedVendorState> list, SavedVendorState state)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].vendorId, state.vendorId, StringComparison.OrdinalIgnoreCase))
                {
                    list[i] = state;
                    return;
                }
            }
            list.Add(state);
        }

        private static void UpsertFarmPlot(System.Collections.Generic.List<SavedFarmPlotState> list, SavedFarmPlotState state)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].plotId, state.plotId, StringComparison.OrdinalIgnoreCase))
                {
                    list[i] = state;
                    return;
                }
            }
            list.Add(state);
        }

        private static void UpsertFruitTree(System.Collections.Generic.List<SavedFruitTreeState> list, SavedFruitTreeState state)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].treeId, state.treeId, StringComparison.OrdinalIgnoreCase))
                {
                    list[i] = state;
                    return;
                }
            }
            list.Add(state);
        }

        private static void UpsertTimberTree(System.Collections.Generic.List<SavedTimberTreeState> list, SavedTimberTreeState state)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].treeId, state.treeId, StringComparison.OrdinalIgnoreCase))
                {
                    list[i] = state;
                    return;
                }
            }
            list.Add(state);
        }

        private static void UpsertFishingSpot(System.Collections.Generic.List<SavedFishingSpotState> list, SavedFishingSpotState state)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].spotId, state.spotId, StringComparison.OrdinalIgnoreCase))
                {
                    list[i] = state;
                    return;
                }
            }
            list.Add(state);
        }

        private static void UpsertCrabTrap(System.Collections.Generic.List<SavedCrabTrapState> list, SavedCrabTrapState state)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].trapId, state.trapId, StringComparison.OrdinalIgnoreCase))
                {
                    list[i] = state;
                    return;
                }
            }
            list.Add(state);
        }

        private static void UpsertLivestockPen(System.Collections.Generic.List<SavedLivestockPenState> list, SavedLivestockPenState state)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].penId, state.penId, StringComparison.OrdinalIgnoreCase))
                {
                    list[i] = state;
                    return;
                }
            }
            list.Add(state);
        }

        private static void UpsertArtisanNode(System.Collections.Generic.List<SavedArtisanNodeState> list, SavedArtisanNodeState state)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].nodeId, state.nodeId, StringComparison.OrdinalIgnoreCase))
                {
                    list[i] = state;
                    return;
                }
            }
            list.Add(state);
        }

        private static void UpsertArtisanCuring(System.Collections.Generic.List<SavedArtisanCuringState> list, SavedArtisanCuringState state)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].stationId, state.stationId, StringComparison.OrdinalIgnoreCase))
                {
                    list[i] = state;
                    return;
                }
            }
            list.Add(state);
        }

        private static void UpsertCookingHearth(System.Collections.Generic.List<SavedCookingHearthState> list, SavedCookingHearthState state)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].hearthId, state.hearthId, StringComparison.OrdinalIgnoreCase))
                {
                    list[i] = state;
                    return;
                }
            }
            list.Add(state);
        }

        private static void UpsertCookingPrep(System.Collections.Generic.List<SavedCookingPrepState> list, SavedCookingPrepState state)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].prepId, state.prepId, StringComparison.OrdinalIgnoreCase))
                {
                    list[i] = state;
                    return;
                }
            }
            list.Add(state);
        }

        public void CaptureAndPersistWorldState() => SaveWorldState();

        public void SaveWorldState()
        {
            try
            {
                WorldStateData data = GenerateWorldStateSnapshot();
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(WorldSaveFilePath, json);

                isDirty = false;
                lastSavedTime = DateTime.UtcNow.ToString("HH:mm:ss");
                Debug.Log($"<color=#00FF99><b>[WorldPersistence]</b></color> World state check-pointed to {WorldSaveFilePath} ({data.farmPlots.Count} plots, {data.fruitTrees.Count} trees, {data.timberTrees.Count} timber trees, {data.fishingSpots.Count} fishing spots, {data.crabTraps.Count} crab traps, {data.livestockPens.Count} livestock pens, {data.artisanNodes.Count} artisan nodes, {data.artisanCuringStations.Count} curing stations, {data.cookingHearths.Count} hearths, {data.cookingPrepStations.Count} prep benches, {data.currentWeather}).");

                // Dispatch to Firebase cloud sync if active
                if (CloudSaveManager.Instance != null)
                {
                    CloudSaveManager.Instance.SynchronizeWorldStateToFirebase(data);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[WorldPersistence] Save failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Reads world state from local disk and restores the single authoritative world state.
        /// </summary>
        public void LoadAndApplyWorldState()
        {
            if (!File.Exists(WorldSaveFilePath))
            {
                activeWorldState = new WorldStateData();
                HasLoadedWorldState = false;
                Debug.Log("[WorldPersistence] No existing world state file found. Starting fresh calendar.");

                // Fresh saves still need regional identities discovered and starter kits recorded
                // through the same authoritative restore path.
                WhisperingWilds.Gameplay.ArtisanState.RestoreFromWorldState(activeWorldState);
                WhisperingWilds.Gameplay.CookingState.RestoreFromWorldState(activeWorldState);
                if (WhisperingWilds.Gameplay.PlayerVitalsManager.Instance != null)
                {
                    WhisperingWilds.Gameplay.PlayerVitalsManager.Instance.RestoreFromWorldState(activeWorldState);
                }
                if (WhisperingWilds.Gameplay.MarketEconomyManager.Instance != null)
                {
                    WhisperingWilds.Gameplay.MarketEconomyManager.Instance.RestoreFromWorldState(activeWorldState);
                }
                if (WhisperingWilds.NPC.NPCSocialManager.Instance != null)
                {
                    WhisperingWilds.NPC.NPCSocialManager.Instance.RestoreFromWorldState(activeWorldState);
                }
                if (MultiplayerSocialManager.Instance != null)
                {
                    MultiplayerSocialManager.Instance.RestoreFromWorldState(activeWorldState);
                }
                if (WhisperingWilds.NPC.NPCSocietyManager.Instance != null)
                {
                    WhisperingWilds.NPC.NPCSocietyManager.Instance.RestoreFromWorldState(activeWorldState);
                }
                if (VegetationManager.Instance != null)
                {
                    VegetationManager.Instance.ApplyPersistedBotanicalState(
                        activeWorldState.farmPlots,
                        activeWorldState.fruitTrees,
                        activeWorldState.timberTrees,
                        activeWorldState.fishingSpots,
                        activeWorldState.crabTraps,
                        activeWorldState.livestockPens,
                        activeWorldState.artisanNodes,
                        activeWorldState.artisanCuringStations,
                        activeWorldState.cookingHearths,
                        activeWorldState.cookingPrepStations);
                }
                return;
            }

            try
            {
                string json = File.ReadAllText(WorldSaveFilePath);
                WorldStateData data = JsonUtility.FromJson<WorldStateData>(json);
                if (data == null) return;

                if (data.schemaVersion > CurrentWorldSchemaVersion)
                {
                    Debug.LogError($"[WorldPersistence] Save schema v{data.schemaVersion} is newer than supported v{CurrentWorldSchemaVersion}; ignoring it to avoid corrupting state.");
                    return;
                }

                // Older v1-v11 files simply deserialize missing fields as zero/default. No migration
                // is required: Clear weather, full sharpness/gear/tool condition, trough 0.85, healthy vitals, empty Santhai shop, neutral social records, empty friends list, and fresh NPC society rosters are safe defaults.
                Sanitize(data);
                activeWorldState = data;
                HasLoadedWorldState = true;

                Debug.Log($"<color=#00D2FF><b>[WorldPersistence]</b></color> Loaded world state from {data.lastSavedTimestampUtc}.");

                // 1. Restore authoritative calendar, weather, region, and occupation tool/gear/culinary/social state.
                WhisperingWilds.Gameplay.WoodcutterState.RestoreFromWorldState(data);
                WhisperingWilds.Gameplay.FishermanState.RestoreFromWorldState(data);
                WhisperingWilds.Gameplay.LivestockState.RestoreFromWorldState(data);
                WhisperingWilds.Gameplay.ArtisanState.RestoreFromWorldState(data);
                WhisperingWilds.Gameplay.CookingState.RestoreFromWorldState(data);
                if (WhisperingWilds.Gameplay.PlayerVitalsManager.Instance != null)
                {
                    WhisperingWilds.Gameplay.PlayerVitalsManager.Instance.RestoreFromWorldState(data);
                }
                if (WhisperingWilds.Gameplay.MarketEconomyManager.Instance != null)
                {
                    WhisperingWilds.Gameplay.MarketEconomyManager.Instance.RestoreFromWorldState(data);
                }
                if (WhisperingWilds.NPC.NPCSocialManager.Instance != null)
                {
                    WhisperingWilds.NPC.NPCSocialManager.Instance.RestoreFromWorldState(data);
                }
                if (MultiplayerSocialManager.Instance != null)
                {
                    MultiplayerSocialManager.Instance.RestoreFromWorldState(data);
                }
                if (WhisperingWilds.NPC.NPCSocietyManager.Instance != null)
                {
                    WhisperingWilds.NPC.NPCSocietyManager.Instance.RestoreFromWorldState(data);
                }

                if (WorldTimeSystem.Instance != null)
                {
                    WorldTimeSystem.Instance.SetCalendarAndClock(data.worldYear, data.worldMonth, data.worldDay, data.worldHour);
                }

                if (WeatherSystem.Instance != null)
                {
                    WeatherSystem.Instance.ApplyPersistedWeather((WeatherType)data.currentWeather);
                }

                if (RegionalSceneManager.Instance != null)
                {
                    RegionalSceneManager.Instance.RestoreActiveRegionId(data.currentRegionId);
                }

                // 2. Restore logical world state into managers that exist right now. Region-scene
                //    managers re-apply the cached entries when their scene finishes loading.
                if (VegetationManager.Instance != null)
                {
                    VegetationManager.Instance.ApplyPersistedBotanicalState(
                        data.farmPlots,
                        data.fruitTrees,
                        data.timberTrees,
                        data.fishingSpots,
                        data.crabTraps,
                        data.livestockPens,
                        data.artisanNodes,
                        data.artisanCuringStations,
                        data.cookingHearths,
                        data.cookingPrepStations);
                }

                ApplyPersistedVendors(data.vendors);

                if (WildlifeManager.Instance != null)
                {
                    WildlifeManager.Instance.RestoreLogicalPopulationState(data.wildlifePopulations);
                }

                if (RegionalClimateSystem.Instance != null)
                {
                    RegionalClimateSystem.Instance.EvaluateAtmosphere();
                }

                if (NPCScheduleManager.Instance != null)
                {
                    NPCScheduleManager.Instance.ForceEvaluateAllSchedules();
                }

                // 3. Offline catch-up is driven through the authoritative clock so every daily
                //    listener advances once from the same elapsed-time value.
                if (DateTime.TryParse(data.lastSavedTimestampUtc, out DateTime lastTime))
                {
                    TimeSpan realTimeDifference = DateTime.UtcNow - lastTime;
                    if (realTimeDifference.TotalMinutes > 5)
                    {
                        float elapsedInGameDays = Mathf.Clamp((float)realTimeDifference.TotalHours, 0.5f, 30f);
                        Debug.Log($"<color=#FFCC00><b>[Offline Catch-Up]</b></color> Player was away for {realTimeDifference.TotalHours:F1} real hours -> Advancing world by {elapsedInGameDays:F1} game days.");

                        if (WorldTimeSystem.Instance != null)
                        {
                            WorldTimeSystem.Instance.AdvanceWorldSimulation(elapsedInGameDays * 24f);
                        }
                        else
                        {
                            VegetationManager.Instance?.StepDailyBotanicalSimulation(elapsedInGameDays);
                            WildlifeManager.Instance?.AdvanceLogicalEcologySimulation(elapsedInGameDays * 24f);
                        }

                        WeatherSystem.Instance?.EvaluatePeriodicWeatherShift();
                        NPCScheduleManager.Instance?.ForceEvaluateAllSchedules();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[WorldPersistence] Load error: {ex.Message}");
            }
        }

        private static void Sanitize(WorldStateData data)
        {
            data.farmPlots ??= new System.Collections.Generic.List<SavedFarmPlotState>();
            data.fruitTrees ??= new System.Collections.Generic.List<SavedFruitTreeState>();
            data.timberTrees ??= new System.Collections.Generic.List<SavedTimberTreeState>();
            data.fishingSpots ??= new System.Collections.Generic.List<SavedFishingSpotState>();
            data.crabTraps ??= new System.Collections.Generic.List<SavedCrabTrapState>();
            data.livestockPens ??= new System.Collections.Generic.List<SavedLivestockPenState>();
            data.artisanNodes ??= new System.Collections.Generic.List<SavedArtisanNodeState>();
            data.artisanCuringStations ??= new System.Collections.Generic.List<SavedArtisanCuringState>();
            data.cookingHearths ??= new System.Collections.Generic.List<SavedCookingHearthState>();
            data.cookingPrepStations ??= new System.Collections.Generic.List<SavedCookingPrepState>();
            data.carriedFoodBatches ??= new System.Collections.Generic.List<SavedCookedBatchEntry>();
            data.storedFoodEntries ??= new System.Collections.Generic.List<SavedStoredFoodEntry>();
            data.wildlifePopulations ??= new System.Collections.Generic.List<SavedWildlifePopulationState>();
            data.vendors ??= new System.Collections.Generic.List<SavedVendorState>();
            data.npcSocialRecords ??= new System.Collections.Generic.List<SavedNpcSocialRecord>();
            data.npcTrustScores ??= new System.Collections.Generic.List<SavedNpcTrustEntry>();
            data.factionAffinities ??= new System.Collections.Generic.List<SavedFactionAffinityEntry>();
            data.npcMemories ??= new System.Collections.Generic.List<SavedNPCMemory>();
            data.appliedDialogueChoiceIds ??= new System.Collections.Generic.List<string>();
            data.npcSocialFeed ??= new System.Collections.Generic.List<string>();
            data.savedFriends ??= new System.Collections.Generic.List<SavedFriendEntry>();
            data.npcSocietyAgents ??= new System.Collections.Generic.List<SavedNpcSocietyAgentState>();
            data.npcSocietyTransactions ??= new System.Collections.Generic.List<SavedNpcSocietyTransaction>();
            data.processedNpcTransactionIds ??= new System.Collections.Generic.List<string>();
            if (!Enum.IsDefined(typeof(ChatChannel), data.preferredChatChannel))
            {
                data.preferredChatChannel = (int)ChatChannel.Nearby;
            }
            for (int i = data.savedFriends.Count - 1; i >= 0; i--)
            {
                var f = data.savedFriends[i];
                if (f == null || string.IsNullOrWhiteSpace(f.handle))
                {
                    data.savedFriends.RemoveAt(i);
                    continue;
                }
                f.handle = f.handle.Trim().ToLowerInvariant();
                f.displayName = string.IsNullOrWhiteSpace(f.displayName) ? f.handle : f.displayName.Trim();
                f.lastSeenRegionId = RealtimeManager.NormalizeRegionId(f.lastSeenRegionId);
            }

            for (int i = data.npcSocietyAgents.Count - 1; i >= 0; i--)
            {
                var agent = data.npcSocietyAgents[i];
                if (agent == null || string.IsNullOrWhiteSpace(agent.npcId))
                {
                    data.npcSocietyAgents.RemoveAt(i);
                    continue;
                }
                agent.npcId = agent.npcId.Trim().ToLowerInvariant();
                agent.regionId = WhisperingWilds.Gameplay.MarketCatalog.NormalizeRegionId(agent.regionId);
                agent.maxCoins = Mathf.Clamp(agent.maxCoins, 100, 50000);
                agent.coins = Mathf.Clamp(agent.coins, 0, agent.maxCoins);
                agent.hunger = Mathf.Clamp(agent.hunger, 0f, 100f);
                agent.energy = Mathf.Clamp(agent.energy, 0f, 100f);
                agent.dailyProductionCount = Mathf.Clamp(agent.dailyProductionCount, 0, WhisperingWilds.NPC.NPCSocietyManager.MaxDailyProductionPerNpc);
                agent.dailyMealsEaten = Mathf.Max(0, agent.dailyMealsEaten);
                agent.lastWorkWorldDay = Mathf.Max(0, agent.lastWorkWorldDay);
                agent.statusNoteEn ??= string.Empty;
                agent.statusNoteTa ??= string.Empty;
                agent.stockLines ??= new System.Collections.Generic.List<WhisperingWilds.NPC.NPCWallet.StockLine>();
                for (int s = agent.stockLines.Count - 1; s >= 0; s--)
                {
                    var line = agent.stockLines[s];
                    if (string.IsNullOrWhiteSpace(line.itemId) || line.count <= 0)
                    {
                        agent.stockLines.RemoveAt(s);
                        continue;
                    }
                    line.maxCount = Mathf.Clamp(line.maxCount <= 0 ? 50 : line.maxCount, 1, 50);
                    line.count = Mathf.Clamp(line.count, 1, line.maxCount);
                    agent.stockLines[s] = line;
                }
            }

            for (int i = data.npcSocietyTransactions.Count - 1; i >= 0; i--)
            {
                var tx = data.npcSocietyTransactions[i];
                if (tx == null || string.IsNullOrWhiteSpace(tx.txId))
                {
                    data.npcSocietyTransactions.RemoveAt(i);
                    continue;
                }
                tx.regionId = WhisperingWilds.Gameplay.MarketCatalog.NormalizeRegionId(tx.regionId);
                tx.buyerId ??= string.Empty;
                tx.sellerId ??= string.Empty;
                tx.itemId ??= string.Empty;
                tx.reason ??= string.Empty;
                tx.worldDay = Mathf.Max(1, tx.worldDay);
                tx.hour = Mathf.Clamp(tx.hour, 0, 23);
                tx.quantity = Mathf.Clamp(tx.quantity, 1, 50);
                tx.unitPrice = Mathf.Clamp(tx.unitPrice, 1, 5000);
                tx.totalCoins = Mathf.Clamp(tx.totalCoins, 1, 250000);
            }

            for (int i = 0; i < data.farmPlots.Count; i++)
            {
                var plot = data.farmPlots[i];
                if (plot == null) continue;
                plot.ownerId ??= string.Empty;
                plot.selectedSeedItemId ??= string.Empty;
                if (plot.soilFertility <= 0f) plot.soilFertility = 1f;
                plot.soilFertility = Mathf.Clamp01(plot.soilFertility);
                plot.soilMoisture = Mathf.Clamp01(plot.soilMoisture);
                plot.lastTendedWorldDay = Mathf.Max(0, plot.lastTendedWorldDay);
            }

            for (int i = 0; i < data.timberTrees.Count; i++)
            {
                var timber = data.timberTrees[i];
                if (timber == null) continue;
                timber.treeId ??= string.Empty;
                timber.regionId ??= "agasthyamalai";
                timber.speciesId ??= TimberSpeciesCatalog.SpeciesFuelwood;
                if (!Enum.IsDefined(typeof(TimberGrowthStage), timber.growthStage))
                {
                    timber.growthStage = (int)TimberGrowthStage.MatureTimber;
                }
                timber.remainingChops = Mathf.Max(0, timber.remainingChops);
                timber.regrowthProgress = Mathf.Clamp01(timber.regrowthProgress);
                timber.felledWorldDay = Mathf.Max(0, timber.felledWorldDay);
            }

            for (int i = 0; i < data.fishingSpots.Count; i++)
            {
                var spot = data.fishingSpots[i];
                if (spot == null) continue;
                spot.spotId ??= string.Empty;
                spot.regionId ??= "pichavaram";
                spot.remainingStock = Mathf.Max(0, spot.remainingStock);
                spot.replenishProgress = Mathf.Clamp01(spot.replenishProgress);
                spot.catchSequence = Mathf.Max(0, spot.catchSequence);
            }

            for (int i = 0; i < data.crabTraps.Count; i++)
            {
                var trap = data.crabTraps[i];
                if (trap == null) continue;
                trap.trapId ??= string.Empty;
                trap.regionId ??= "pichavaram";
                if (!Enum.IsDefined(typeof(WhisperingWilds.Gameplay.CrabTrapStage), trap.stage))
                {
                    trap.stage = (int)WhisperingWilds.Gameplay.CrabTrapStage.Unset;
                }
                trap.soakProgress = Mathf.Clamp01(trap.soakProgress);
                trap.caughtCount = Mathf.Max(0, trap.caughtCount);
            }

            for (int i = 0; i < data.livestockPens.Count; i++)
            {
                var pen = data.livestockPens[i];
                if (pen == null) continue;
                pen.penId ??= string.Empty;
                pen.regionId ??= "delta";
                pen.speciesId ??= WhisperingWilds.Gameplay.LivestockCatalog.DefaultSpeciesForPen(pen.penId);
                pen.satiety = Mathf.Clamp01(pen.satiety);
                pen.hydration = Mathf.Clamp01(pen.hydration);
                pen.health = Mathf.Clamp01(pen.health);
                pen.cleanliness = Mathf.Clamp01(pen.cleanliness);
                pen.productionProgress = Mathf.Clamp01(pen.productionProgress);
                pen.readyYieldCount = Mathf.Max(0, pen.readyYieldCount);
                pen.manureReadyCount = Mathf.Max(0, pen.manureReadyCount);
            }

            for (int i = 0; i < data.artisanNodes.Count; i++)
            {
                var node = data.artisanNodes[i];
                if (node == null) continue;
                node.nodeId ??= string.Empty;
                node.regionId = WhisperingWilds.Gameplay.ArtisanCatalog.NormalizeRegionId(node.regionId);
                node.remainingStock = Mathf.Max(0, node.remainingStock);
                node.replenishProgress = Mathf.Max(0f, node.replenishProgress);
            }

            for (int i = 0; i < data.artisanCuringStations.Count; i++)
            {
                var station = data.artisanCuringStations[i];
                if (station == null) continue;
                station.stationId ??= string.Empty;
                station.regionId = WhisperingWilds.Gameplay.ArtisanCatalog.NormalizeRegionId(station.regionId);
                station.activeBatchCount = Mathf.Max(0, station.activeBatchCount);
                station.curingProgress = Mathf.Clamp01(station.curingProgress);
                station.readyOutputCount = Mathf.Max(0, station.readyOutputCount);
            }

            for (int i = 0; i < data.cookingHearths.Count; i++)
            {
                var hearth = data.cookingHearths[i];
                if (hearth == null) continue;
                hearth.hearthId ??= string.Empty;
                hearth.regionId = WhisperingWilds.Gameplay.CookingCatalog.NormalizeRegionId(hearth.regionId);
                hearth.fuelLevel = Mathf.Clamp01(hearth.fuelLevel);
                hearth.activeRecipeId ??= string.Empty;
                hearth.activeBatchCount = Mathf.Max(0, hearth.activeBatchCount);
                hearth.cookProgress = Mathf.Clamp01(hearth.cookProgress);
                hearth.simmerOvercookHours = Mathf.Max(0f, hearth.simmerOvercookHours);
                hearth.tendedScore = Mathf.Max(0, hearth.tendedScore);
                hearth.pendingQuality = Mathf.Clamp(hearth.pendingQuality, 0, (int)WhisperingWilds.Gameplay.CulinaryQuality.Masterwork);
            }

            for (int i = 0; i < data.cookingPrepStations.Count; i++)
            {
                var prep = data.cookingPrepStations[i];
                if (prep == null) continue;
                prep.prepId ??= string.Empty;
                prep.regionId = WhisperingWilds.Gameplay.CookingCatalog.NormalizeRegionId(prep.regionId);
                prep.selectedRecipeId ??= string.Empty;
                prep.stepProgress = Mathf.Clamp(prep.stepProgress, 0, 2);
                prep.readyBatchCount = Mathf.Max(0, prep.readyBatchCount);
                prep.cleanliness = prep.cleanliness <= 0f ? 1.0f : Mathf.Clamp01(prep.cleanliness);
            }

            for (int i = 0; i < data.carriedFoodBatches.Count; i++)
            {
                var b = data.carriedFoodBatches[i];
                if (b == null) continue;
                b.itemId ??= string.Empty;
                b.quality = Mathf.Clamp(b.quality, 0, (int)WhisperingWilds.Gameplay.CulinaryQuality.Masterwork);
                b.freshness = Mathf.Clamp01(b.freshness);
                b.count = Mathf.Max(0, b.count);
            }

            for (int i = 0; i < data.storedFoodEntries.Count; i++)
            {
                var s = data.storedFoodEntries[i];
                if (s == null) continue;
                s.storageId ??= string.Empty;
                s.itemId ??= string.Empty;
                s.quality = Mathf.Clamp(s.quality, 0, (int)WhisperingWilds.Gameplay.CulinaryQuality.Masterwork);
                s.freshness = Mathf.Clamp01(s.freshness);
                s.count = Mathf.Max(0, s.count);
            }

            data.woodcutterSelectedToolId ??= string.Empty;
            if (data.schemaVersion < 4 && data.woodcutterAxeSharpness <= 0f)
            {
                data.woodcutterAxeSharpness = 1.0f;
            }
            data.woodcutterAxeSharpness = Mathf.Clamp01(data.woodcutterAxeSharpness);

            data.equippedFishingGearId ??= string.Empty;
            data.activeFishingBaitId ??= string.Empty;
            if (data.schemaVersion < 5 && data.fishingGearCondition <= 0f)
            {
                data.fishingGearCondition = 1.0f;
            }
            data.fishingGearCondition = Mathf.Clamp01(data.fishingGearCondition);

            if (data.schemaVersion < 6 && data.livestockTroughWaterLevel <= 0f)
            {
                data.livestockTroughWaterLevel = 0.85f;
            }
            data.livestockTroughWaterLevel = Mathf.Clamp01(data.livestockTroughWaterLevel);

            if (data.schemaVersion < 7)
            {
                if (data.artisanChiselSharpness <= 0f) data.artisanChiselSharpness = 1.0f;
                if (data.artisanMouldCleanliness <= 0f) data.artisanMouldCleanliness = 1.0f;
                if (data.artisanMistHydration <= 0f) data.artisanMistHydration = 1.0f;
            }
            data.artisanChiselSharpness = Mathf.Clamp01(data.artisanChiselSharpness);
            data.artisanMouldCleanliness = Mathf.Clamp01(data.artisanMouldCleanliness);
            data.artisanMistHydration = Mathf.Clamp01(data.artisanMistHydration);

            if (data.schemaVersion < 8)
            {
                data.playerEnergy = 100f;
                data.playerHunger = 88f;
                data.playerHydration = 90f;
                data.playerWarmthSeconds = 0f;
            }
            data.playerEnergy = Mathf.Clamp(data.playerEnergy, 0f, 100f);
            data.playerHunger = Mathf.Clamp(data.playerHunger, 0f, 100f);
            data.playerHydration = Mathf.Clamp(data.playerHydration, 0f, 100f);
            data.playerWarmthSeconds = Mathf.Max(0f, data.playerWarmthSeconds);

            data.playerShop ??= new SavedPlayerShopState();
            data.playerShop.shopName ??= string.Empty;
            data.playerShop.shopTier = Mathf.Clamp(data.playerShop.shopTier, 0, 3);
            data.playerShop.reputation = Mathf.Max(0, data.playerShop.reputation);
            data.playerShop.pendingRevenueCoins = Mathf.Max(0, data.playerShop.pendingRevenueCoins);
            data.playerShop.lifetimeSalesCount = Mathf.Max(0, data.playerShop.lifetimeSalesCount);
            data.playerShop.lifetimeRevenueCoins = Mathf.Max(0, data.playerShop.lifetimeRevenueCoins);
            data.playerShop.dailyTransactionCount = Mathf.Max(0, data.playerShop.dailyTransactionCount);
            data.playerShop.stallSlots ??= new System.Collections.Generic.List<SavedPlayerShopSlot>();
            data.playerShop.fulfilledOrderIds ??= new System.Collections.Generic.List<string>();
            data.playerShop.activeOrderIds ??= new System.Collections.Generic.List<string>();
            data.playerShop.recentCustomerLogs ??= new System.Collections.Generic.List<string>();

            for (int i = 0; i < data.playerShop.stallSlots.Count; i++)
            {
                var slot = data.playerShop.stallSlots[i];
                if (slot == null) continue;
                slot.itemId ??= string.Empty;
                slot.quantity = Mathf.Clamp(slot.quantity, 0, 99);
                slot.unitPrice = Mathf.Max(0, slot.unitPrice);
                slot.pricingTier = Mathf.Clamp(slot.pricingTier, 0, 2);
                slot.culinaryQuality = Mathf.Clamp(slot.culinaryQuality, 0, (int)WhisperingWilds.Gameplay.CulinaryQuality.Masterwork);
                slot.freshness = Mathf.Clamp01(slot.freshness);
                slot.listedDay = Mathf.Max(0, slot.listedDay);
                slot.regionId = WhisperingWilds.Gameplay.MarketCatalog.NormalizeRegionId(slot.regionId);
            }

            if (!Enum.IsDefined(typeof(WeatherType), data.currentWeather)) data.currentWeather = (int)WeatherType.Clear;
            if (string.IsNullOrWhiteSpace(data.currentRegionId)) data.currentRegionId = "chennai";
            data.worldYear = Mathf.Max(1, data.worldYear);
            data.worldMonth = Mathf.Clamp(data.worldMonth, 1, 12);
            data.worldDay = Mathf.Clamp(data.worldDay, 1, 30);
            data.worldHour = Mathf.Repeat(float.IsNaN(data.worldHour) ? 9f : data.worldHour, 24f);
            if (!Enum.IsDefined(typeof(TamilNaduSeason), data.currentSeason)) data.currentSeason = (int)TamilNaduSeasonExtensions.GetSeasonForMonth(data.worldMonth);
        }
    }
}
