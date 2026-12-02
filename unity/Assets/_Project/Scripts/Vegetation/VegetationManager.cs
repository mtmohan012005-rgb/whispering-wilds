using System;
using System.Collections.Generic;
using UnityEngine;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Persistence;
using WhisperingWilds.World;

namespace WhisperingWilds.Vegetation
{
    /// <summary>
    /// Central botanical governor managing all agricultural crops, farm plots, and fruit trees.
    /// Operates entirely via event-driven daily ticks and batch time-skips,
    /// strictly avoiding per-frame Update loops across hundreds of plant instances.
    /// </summary>
    [DisallowMultipleComponent]
    public class VegetationManager : MonoBehaviour
    {
        public static VegetationManager Instance { get; private set; }

        [Header("Scene Registrations")]
        [SerializeField] private List<FarmPlot> registeredPlots = new List<FarmPlot>();
        [SerializeField] private List<CropInstance> registeredCrops = new List<CropInstance>();
        [SerializeField] private List<FruitTreeInstance> registeredTrees = new List<FruitTreeInstance>();
        [SerializeField] private List<TimberTreeInstance> registeredTimberTrees = new List<TimberTreeInstance>();
        [SerializeField] private List<FishingSpotInteractable> registeredFishingSpots = new List<FishingSpotInteractable>();
        [SerializeField] private List<CrabTrapInteractable> registeredCrabTraps = new List<CrabTrapInteractable>();
        [SerializeField] private List<LivestockPenInteractable> registeredLivestockPens = new List<LivestockPenInteractable>();
        [SerializeField] private List<ArtisanResourceNodeInteractable> registeredArtisanNodes = new List<ArtisanResourceNodeInteractable>();
        [SerializeField] private List<ArtisanStationInteractable> registeredArtisanStations = new List<ArtisanStationInteractable>();

        public int ActivePlotCount => registeredPlots.Count;
        public int ActiveCropCount => registeredCrops.Count;
        public int ActiveTreeCount => registeredTrees.Count;
        public int ActiveTimberTreeCount => registeredTimberTrees.Count;
        public int ActiveFishingSpotCount => registeredFishingSpots.Count;
        public int ActiveCrabTrapCount => registeredCrabTraps.Count;
        public int ActiveLivestockPenCount => registeredLivestockPens.Count;
        public int ActiveArtisanNodeCount => registeredArtisanNodes.Count;
        public int ActiveArtisanStationCount => registeredArtisanStations.Count;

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
            FarmGameplayBootstrap.EnsureThanjavurFarm();
            LivestockGameplayBootstrap.EnsureThanjavurLivestock();
            WoodcutterGameplayBootstrap.EnsureAgasthyamalaiForest();
            FishermanGameplayBootstrap.EnsurePichavaramFishery();
            ArtisanGameplayBootstrap.EnsureActiveRegionOccupations();
            DiscoverVegetationInScene();
            EnsureEventSubscriptions();
        }

        private void EnsureEventSubscriptions()
        {
            if (WorldTimeSystem.Instance != null)
            {
                WorldTimeSystem.Instance.OnDayChanged -= HandleDayChanged;
                WorldTimeSystem.Instance.OnDayChanged += HandleDayChanged;
                WorldTimeSystem.Instance.OnWorldTimeAdvanced -= HandleBatchTimeAdvanced;
                WorldTimeSystem.Instance.OnWorldTimeAdvanced += HandleBatchTimeAdvanced;
            }

            if (RegionalSceneManager.Instance != null)
            {
                RegionalSceneManager.Instance.OnRegionLoadCompleted -= HandleRegionLoaded;
                RegionalSceneManager.Instance.OnRegionLoadCompleted += HandleRegionLoaded;
            }
        }

        private void OnDestroy()
        {
            if (WorldTimeSystem.Instance != null)
            {
                WorldTimeSystem.Instance.OnDayChanged -= HandleDayChanged;
                WorldTimeSystem.Instance.OnWorldTimeAdvanced -= HandleBatchTimeAdvanced;
            }

            if (RegionalSceneManager.Instance != null)
            {
                RegionalSceneManager.Instance.OnRegionLoadCompleted -= HandleRegionLoaded;
            }

            if (Instance == this) Instance = null;
        }

        public void DiscoverVegetationInScene()
        {
            EnsureEventSubscriptions();

            registeredPlots.Clear();
            registeredPlots.AddRange(FindObjectsByType<FarmPlot>());

            registeredCrops.Clear();
            registeredCrops.AddRange(FindObjectsByType<CropInstance>());

            registeredTrees.Clear();
            registeredTrees.AddRange(FindObjectsByType<FruitTreeInstance>());

            registeredTimberTrees.Clear();
            registeredTimberTrees.AddRange(FindObjectsByType<TimberTreeInstance>());

            registeredFishingSpots.Clear();
            registeredFishingSpots.AddRange(FindObjectsByType<FishingSpotInteractable>());

            registeredCrabTraps.Clear();
            registeredCrabTraps.AddRange(FindObjectsByType<CrabTrapInteractable>());

            registeredLivestockPens.Clear();
            registeredLivestockPens.AddRange(FindObjectsByType<LivestockPenInteractable>());

            registeredArtisanNodes.Clear();
            registeredArtisanNodes.AddRange(FindObjectsByType<ArtisanResourceNodeInteractable>());

            registeredArtisanStations.Clear();
            registeredArtisanStations.AddRange(FindObjectsByType<ArtisanStationInteractable>());

            Debug.Log($"<color=#00FF99><b>[VegetationManager]</b></color> Registered in active scene: {registeredPlots.Count} plots, {registeredCrops.Count} crops, {registeredTrees.Count} fruit trees, {registeredTimberTrees.Count} timber trees, {registeredFishingSpots.Count} fishing spots, {registeredCrabTraps.Count} crab traps, {registeredLivestockPens.Count} livestock pens, {registeredArtisanNodes.Count} artisan nodes, {registeredArtisanStations.Count} artisan stations.");
        }

        /// <summary>
        /// Applies saved crop/tree/fishery/livestock/artisan values to the current scene's registered instances. Entries for
        /// regions that are not currently loaded stay in the world-state cache for later scenes.
        /// </summary>
        public void ApplyPersistedBotanicalState(List<SavedFarmPlotState> savedPlots, List<SavedFruitTreeState> savedTrees,
            List<SavedTimberTreeState> savedTimberTrees = null,
            List<SavedFishingSpotState> savedFishingSpots = null,
            List<SavedCrabTrapState> savedCrabTraps = null,
            List<SavedLivestockPenState> savedLivestockPens = null,
            List<SavedArtisanNodeState> savedArtisanNodes = null,
            List<SavedArtisanCuringState> savedArtisanCuring = null)
        {
            // A direct scene load can ask for saved state before VegetationManager.Start has run.
            // The bootstraps are idempotent, so ensuring plots/trees/fishery/livestock/artisan here keeps restoration authoritative.
            FarmGameplayBootstrap.EnsureThanjavurFarm();
            LivestockGameplayBootstrap.EnsureThanjavurLivestock();
            WoodcutterGameplayBootstrap.EnsureAgasthyamalaiForest();
            FishermanGameplayBootstrap.EnsurePichavaramFishery();
            ArtisanGameplayBootstrap.EnsureActiveRegionOccupations();
            DiscoverVegetationInScene();

            if (savedPlots != null)
            {
                for (int s = 0; s < savedPlots.Count; s++)
                {
                    var saved = savedPlots[s];
                    if (saved == null || string.IsNullOrEmpty(saved.plotId)) continue;

                    FarmPlot plot = null;
                    for (int i = 0; i < registeredPlots.Count; i++)
                    {
                        if (registeredPlots[i] != null && string.Equals(registeredPlots[i].PlotId, saved.plotId, StringComparison.OrdinalIgnoreCase))
                        {
                            plot = registeredPlots[i];
                            break;
                        }
                    }
                    if (plot == null) continue;

                    if (!string.Equals(saved.plantId, "none", StringComparison.OrdinalIgnoreCase))
                    {
                        plot.EnsureCropInstance();
                    }

                    // Full plot state includes ownership, seedbed preparation, fertility, mulch,
                    // selected seed, and the last tended day as well as moisture and crop values.
                    plot.RestoreState(saved);
                }
            }

            if (savedTrees != null)
            {
                for (int s = 0; s < savedTrees.Count; s++)
                {
                    var saved = savedTrees[s];
                    if (saved == null || string.IsNullOrEmpty(saved.treeId)) continue;

                    FruitTreeInstance tree = null;
                    for (int i = 0; i < registeredTrees.Count; i++)
                    {
                        if (registeredTrees[i] != null && string.Equals(registeredTrees[i].gameObject.name, saved.treeId, StringComparison.OrdinalIgnoreCase))
                        {
                            tree = registeredTrees[i];
                            break;
                        }
                    }
                    if (tree == null || !Enum.IsDefined(typeof(FruitTreeCycleStage), saved.cycleStage)) continue;

                    tree.RestoreState(saved.plantId, (FruitTreeCycleStage)saved.cycleStage, saved.stageProgress);
                }
            }

            if (savedTimberTrees != null)
            {
                for (int s = 0; s < savedTimberTrees.Count; s++)
                {
                    var saved = savedTimberTrees[s];
                    if (saved == null || string.IsNullOrEmpty(saved.treeId)) continue;

                    TimberTreeInstance timber = null;
                    for (int i = 0; i < registeredTimberTrees.Count; i++)
                    {
                        if (registeredTimberTrees[i] != null && string.Equals(registeredTimberTrees[i].TreeId, saved.treeId, StringComparison.OrdinalIgnoreCase))
                        {
                            timber = registeredTimberTrees[i];
                            break;
                        }
                    }
                    if (timber == null) continue;

                    timber.RestoreState(saved);
                }
            }

            if (savedFishingSpots != null)
            {
                for (int s = 0; s < savedFishingSpots.Count; s++)
                {
                    var saved = savedFishingSpots[s];
                    if (saved == null || string.IsNullOrEmpty(saved.spotId)) continue;

                    FishingSpotInteractable spot = null;
                    for (int i = 0; i < registeredFishingSpots.Count; i++)
                    {
                        if (registeredFishingSpots[i] != null && string.Equals(registeredFishingSpots[i].SpotId, saved.spotId, StringComparison.OrdinalIgnoreCase))
                        {
                            spot = registeredFishingSpots[i];
                            break;
                        }
                    }
                    if (spot == null) continue;

                    spot.RestoreState(saved);
                }
            }

            if (savedCrabTraps != null)
            {
                for (int s = 0; s < savedCrabTraps.Count; s++)
                {
                    var saved = savedCrabTraps[s];
                    if (saved == null || string.IsNullOrEmpty(saved.trapId)) continue;

                    CrabTrapInteractable trap = null;
                    for (int i = 0; i < registeredCrabTraps.Count; i++)
                    {
                        if (registeredCrabTraps[i] != null && string.Equals(registeredCrabTraps[i].TrapId, saved.trapId, StringComparison.OrdinalIgnoreCase))
                        {
                            trap = registeredCrabTraps[i];
                            break;
                        }
                    }
                    if (trap == null) continue;

                    trap.RestoreState(saved);
                }
            }

            if (savedLivestockPens != null)
            {
                for (int s = 0; s < savedLivestockPens.Count; s++)
                {
                    var saved = savedLivestockPens[s];
                    if (saved == null || string.IsNullOrEmpty(saved.penId)) continue;

                    LivestockPenInteractable pen = null;
                    for (int i = 0; i < registeredLivestockPens.Count; i++)
                    {
                        if (registeredLivestockPens[i] != null && string.Equals(registeredLivestockPens[i].PenId, saved.penId, StringComparison.OrdinalIgnoreCase))
                        {
                            pen = registeredLivestockPens[i];
                            break;
                        }
                    }
                    if (pen == null) continue;

                    pen.RestoreState(saved);
                }
            }

            if (savedArtisanNodes != null)
            {
                for (int s = 0; s < savedArtisanNodes.Count; s++)
                {
                    var saved = savedArtisanNodes[s];
                    if (saved == null || string.IsNullOrEmpty(saved.nodeId)) continue;

                    for (int i = 0; i < registeredArtisanNodes.Count; i++)
                    {
                        var node = registeredArtisanNodes[i];
                        if (node != null && string.Equals(node.NodeId, saved.nodeId, StringComparison.OrdinalIgnoreCase))
                        {
                            node.RestoreState(saved);
                            break;
                        }
                    }
                }
            }

            if (savedArtisanCuring != null)
            {
                for (int s = 0; s < savedArtisanCuring.Count; s++)
                {
                    var saved = savedArtisanCuring[s];
                    if (saved == null || string.IsNullOrEmpty(saved.stationId)) continue;

                    for (int i = 0; i < registeredArtisanStations.Count; i++)
                    {
                        var station = registeredArtisanStations[i];
                        if (station != null &&
                            station.Mode == ArtisanStationInteractable.StationMode.TimedCuringStation &&
                            string.Equals(station.StationId, saved.stationId, StringComparison.OrdinalIgnoreCase))
                        {
                            station.RestoreState(saved);
                            break;
                        }
                    }
                }
            }

            if (Application.isPlaying)
            {
                bool grantedFarm = FarmGameplayBootstrap.GrantStarterKitIfNeeded();
                bool grantedLivestock = LivestockGameplayBootstrap.GrantStarterKitIfNeeded();
                bool grantedWood = WoodcutterGameplayBootstrap.GrantStarterKitIfNeeded();
                bool grantedFish = FishermanGameplayBootstrap.GrantStarterKitIfNeeded();
                bool grantedArtisan = ArtisanGameplayBootstrap.GrantStarterKitsIfNeeded();
                if (grantedFarm || grantedLivestock || grantedWood || grantedFish || grantedArtisan)
                {
                    // Persist the one-time marker only after all saved values have been applied,
                    // otherwise an early checkpoint would overwrite the state just restored.
                    WorldPersistenceManager.Instance?.SaveWorldState();
                }
            }
        }

        private void HandleRegionLoaded(string regionId)
        {
            FarmGameplayBootstrap.EnsureThanjavurFarm();
            LivestockGameplayBootstrap.EnsureThanjavurLivestock();
            WoodcutterGameplayBootstrap.EnsureAgasthyamalaiForest();
            FishermanGameplayBootstrap.EnsurePichavaramFishery();
            ArtisanGameplayBootstrap.EnsureActiveRegionOccupations();
            DiscoverVegetationInScene();
            WorldPersistenceManager.Instance?.ApplyCachedStateToCurrentScene();
        }

        private void HandleDayChanged(int day, int month, int year)
        {
            // Batch advances emit OnWorldTimeAdvanced with the exact elapsed day fraction,
            // so stepping 1.0 full day here would double-advance multi-hour rests and sleeps.
            if (WorldTimeSystem.Instance != null && WorldTimeSystem.Instance.IsBatchAdvancing)
            {
                return;
            }
            StepDailyBotanicalSimulation(1.0f);
        }

        private void HandleBatchTimeAdvanced(double elapsedHours)
        {
            float days = (float)(elapsedHours / 24.0);
            if (days > 0.05f)
            {
                StepDailyBotanicalSimulation(days);
            }
        }

        /// <summary>
        /// Executes a single consolidated simulation step across all flora, fishery spots, livestock pens, and artisan stations.
        /// </summary>
        public void StepDailyBotanicalSimulation(float daysElapsed)
        {
            float clampedDays = Mathf.Max(0f, daysElapsed);
            TamilNaduSeason season = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.CurrentSeason : TamilNaduSeason.NortheastMonsoon;
            RegionalClimateSystem climate = RegionalClimateSystem.Instance;
            WeatherSystem weather = WeatherSystem.Instance;

            float evaporationRate = climate != null ? climate.SoilEvaporationRate * clampedDays : 0.05f * clampedDays;
            float rainBonus = 0f;

            if (weather != null && (weather.CurrentWeather == WeatherType.LightRain || 
                                    weather.CurrentWeather == WeatherType.HeavyRain || 
                                    weather.CurrentWeather == WeatherType.Thunderstorm))
            {
                rainBonus = (weather.CurrentWeather == WeatherType.HeavyRain ? 0.6f : 0.3f) * clampedDays;
            }

            // 1. Advance Farm Plots
            WeatherType activeWeather = weather != null ? weather.CurrentWeather : WeatherType.Clear;
            float growthMult = climate != null ? climate.PlantGrowthMultiplier : 1.0f;
            for (int i = 0; i < registeredPlots.Count; i++)
            {
                if (registeredPlots[i] != null)
                {
                    registeredPlots[i].AdvanceDailySimulation(evaporationRate, rainBonus, season,
                        growthMult, activeWeather, clampedDays);
                }
            }

            // 2. Advance Fruit Trees
            float avgSoil = 0.6f;
            for (int i = 0; i < registeredTrees.Count; i++)
            {
                if (registeredTrees[i] != null)
                {
                    registeredTrees[i].AdvanceTreeCycle(clampedDays, season, avgSoil);
                }
            }

            // 3. Advance Woodcutter Timber Trees & daily resin wear
            for (int i = 0; i < registeredTimberTrees.Count; i++)
            {
                if (registeredTimberTrees[i] != null)
                {
                    registeredTimberTrees[i].AdvanceDailySimulation(clampedDays, season, activeWeather);
                }
            }
            WoodcutterState.AdvanceDailyMaintenanceWear(clampedDays);

            // 4. Advance Pichavaram Fishery spots & mud-crab traps
            for (int i = 0; i < registeredFishingSpots.Count; i++)
            {
                if (registeredFishingSpots[i] != null)
                {
                    registeredFishingSpots[i].AdvanceDailySimulation(clampedDays, season, activeWeather);
                }
            }
            for (int i = 0; i < registeredCrabTraps.Count; i++)
            {
                if (registeredCrabTraps[i] != null)
                {
                    registeredCrabTraps[i].AdvanceDailySimulation(clampedDays, season, activeWeather);
                }
            }

            // 5. Advance Thanjavur Livestock Pens
            for (int i = 0; i < registeredLivestockPens.Count; i++)
            {
                if (registeredLivestockPens[i] != null)
                {
                    registeredLivestockPens[i].AdvanceDailySimulation(clampedDays, season, activeWeather);
                }
            }

            // 6. Advance Regional Artisan Nodes & Timed Curing Stations
            for (int i = 0; i < registeredArtisanNodes.Count; i++)
            {
                if (registeredArtisanNodes[i] != null)
                {
                    registeredArtisanNodes[i].AdvanceDailySimulation(clampedDays, season, activeWeather);
                }
            }
            for (int i = 0; i < registeredArtisanStations.Count; i++)
            {
                if (registeredArtisanStations[i] != null)
                {
                    registeredArtisanStations[i].AdvanceDailySimulation(clampedDays, season, activeWeather);
                }
            }
            ArtisanState.AdvanceDailyWear(clampedDays, season, activeWeather);

            Debug.Log($"<color=#77DD77><b>[Vegetation]</b></color> Botanical growth simulation advanced by {daysElapsed:F1} days (Season: {season}, RainBonus: {rainBonus:F2}).");
        }
    }
}
