using System;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Persistence;
using WhisperingWilds.Player;
using WhisperingWilds.UI;
using WhisperingWilds.World;

namespace WhisperingWilds.Vegetation
{
    /// <summary>
    /// Represents a dedicated agricultural plot or paddy bund bed.
    ///
    /// Phase 1B extends the Phase 1A living-world plot into a real player occupation: the plot can
    /// be claimed, prepared, planted, watered, maintained, harvested, and restored from a stable
    /// save identifier. Growth remains a batched simulation driven by the authoritative
    /// <see cref="WorldTimeSystem"/> calendar through <see cref="VegetationManager"/>; this class
    /// never ticks from Update and never grows a crop the moment it is planted.
    /// </summary>
    [DisallowMultipleComponent]
    public class FarmPlot : MonoBehaviour, IInteractable
    {
        private const string PlayerOwnerId = "player";
        private const int GrowthStageCount = 6;

        [Header("Plot Identification")]
        [SerializeField] private string plotId = "delta_plot_01";
        [SerializeField] private string regionId = "delta";

        [Header("Soil & Water Metrics")]
        [Range(0f, 1f)] [SerializeField] private float soilMoisture = 0.75f;
        [Range(0f, 1f)] [SerializeField] private float soilFertility = 0.65f;
        [SerializeField] private bool soilPrepared = false;
        [SerializeField] private bool weatherProtected = false;
        [SerializeField] private bool hasActiveCrop = false;

        [Header("Ownership & Routine")]
        [SerializeField] private string ownerId = "";
        [SerializeField] private string selectedSeedItemId = FarmContent.SeedPaddy;
        [SerializeField] private int lastTendedWorldDay = 0;

        [Header("Crop Attachment")]
        [SerializeField] private CropInstance crop;
        [SerializeField] private Transform farmerWorkWaypoint;

        public static event Action<FarmPlot> OnAnyPlotChanged;

        private GameObject plotVisualBed;
        private Renderer soilRenderer;
        private GameObject mulchVisualGroup;

        public string PlotId => plotId;
        public string RegionId => regionId;
        public float SoilMoisture => soilMoisture;
        public float SoilFertility => soilFertility;
        public bool SoilPrepared => soilPrepared;
        public bool WeatherProtected => weatherProtected;
        public bool HasActiveCrop => hasActiveCrop && crop != null;
        public string OwnerId => ownerId;
        public bool IsClaimedByPlayer => string.Equals(ownerId, PlayerOwnerId, StringComparison.OrdinalIgnoreCase);
        public string SelectedSeedItemId => selectedSeedItemId;
        public int LastTendedWorldDay => lastTendedWorldDay;
        public CropInstance Crop => crop;
        public Vector3 FarmerWorkPosition => farmerWorkWaypoint != null ? farmerWorkWaypoint.position : transform.position;

        private void Awake()
        {
            EnsureConfiguration();
        }

        private void Start()
        {
            RefreshVisualBed();
        }

        /// <summary>
        /// Idempotent setup for scene-authored plots and plots added by the Thanjavur runtime farm
        /// bootstrap. Runtime-added components have Awake called immediately, but calling this from
        /// the bootstrap keeps configuration explicit and safe on scene reload.
        /// </summary>
        public void EnsureConfiguration()
        {
            FarmContent.EnsureInitialized();

            if (string.IsNullOrWhiteSpace(plotId))
            {
                plotId = "delta_plot_" + gameObject.name;
            }
            if (string.IsNullOrWhiteSpace(regionId))
            {
                regionId = "delta";
            }
            if (string.IsNullOrWhiteSpace(selectedSeedItemId))
            {
                selectedSeedItemId = FarmContent.SeedPaddy;
            }
            if (crop == null)
            {
                crop = GetComponentInChildren<CropInstance>();
            }
            if (crop != null)
            {
                crop.Plot = this;
                crop.SetVisualVisible(hasActiveCrop);
            }

            soilMoisture = Mathf.Clamp01(soilMoisture);
            soilFertility = Mathf.Clamp01(soilFertility);
        }

        /// <summary>
        /// Daily agricultural progression step invoked by VegetationManager. The caller supplies
        /// evaporation and rainfall derived from the authoritative clock, region, season, and
        /// weather; no wall-clock time is read here.
        /// </summary>
        public void AdvanceDailySimulation(float dailyMoistureLoss, float rainfallBonus, TamilNaduSeason season)
        {
            AdvanceDailySimulation(dailyMoistureLoss, rainfallBonus, season, 1.0f);
        }

        public void AdvanceDailySimulation(float dailyMoistureLoss, float rainfallBonus, TamilNaduSeason season, float regionalGrowthMultiplier)
        {
            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            AdvanceDailySimulation(dailyMoistureLoss, rainfallBonus, season, regionalGrowthMultiplier, weather);
        }

        public void AdvanceDailySimulation(float dailyMoistureLoss, float rainfallBonus, TamilNaduSeason season,
            float regionalGrowthMultiplier, WeatherType weather, float daysElapsed = 1.0f)
        {
            EnsureConfiguration();

            float days = Mathf.Max(0f, daysElapsed);

            // Straw mulch slows evaporation and softens the impact of heavy rain. It never stops
            // rainfall or irrigation entirely, so weather still matters.
            float evaporation = dailyMoistureLoss * (weatherProtected ? 0.65f : 1f);
            float rain = rainfallBonus * (weatherProtected && rainfallBonus > 0.4f ? 0.75f : 1f);
            soilMoisture = Mathf.Clamp01(soilMoisture - evaporation + rain);

            if (soilPrepared && !HasActiveCrop)
            {
                soilFertility = Mathf.Clamp01(soilFertility + (0.01f * days));
            }

            if (!HasActiveCrop)
            {
                RefreshVisualBed();
                OnAnyPlotChanged?.Invoke(this);
                return;
            }

            var def = PlantCatalog.GetDefinition(crop.PlantId);

            // CropInstance tracks progress inside one stage. Dividing the stage count by the
            // definition's total growth days (or regrowth duration when regrowing) keeps cycles accurate.
            float cycleDays = crop.CurrentStage == GrowthStage.Regrowing && def.canRegrow
                ? Mathf.Max(1f, def.regrowthDurationDays)
                : Mathf.Max(1f, def.totalGrowthDays);
            float stagesForCycle = crop.CurrentStage == GrowthStage.Regrowing && def.canRegrow ? 2f : GrowthStageCount;
            float dailyStep = (stagesForCycle / cycleDays) * days;
            dailyStep *= Mathf.Max(0.1f, regionalGrowthMultiplier);
            dailyStep *= Mathf.Lerp(0.8f, 1.2f, soilFertility);

            crop.AdvanceGrowth(dailyStep, soilMoisture, season, weather, weatherProtected, days);

            // Continuous cultivation slowly draws down fertility; compost restores it.
            soilFertility = Mathf.Clamp01(soilFertility - (0.008f * days));
            RefreshVisualBed();
            OnAnyPlotChanged?.Invoke(this);
        }

        public void WaterPlot(float amount = 0.5f)
        {
            soilMoisture = Mathf.Clamp01(soilMoisture + Mathf.Max(0f, amount));
            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_farm_tool", transform.position, 0.14f, 0.8f);
            RefreshVisualBed();
            OnAnyPlotChanged?.Invoke(this);
        }

        /// <summary>
        /// Applies stable identity to a runtime-created Thanjavur plot. Bootstrap-created plots are
        /// real FarmPlot components on real scene props; this only fills their serialized settings.
        /// </summary>
        public void ConfigureForBootstrap(string id, string owningRegion, string seedItemId, float startingMoisture)
        {
            if (!string.IsNullOrWhiteSpace(id)) plotId = id;
            if (!string.IsNullOrWhiteSpace(owningRegion)) regionId = owningRegion;
            if (FarmContent.IsSeed(seedItemId)) selectedSeedItemId = seedItemId;
            soilMoisture = Mathf.Clamp01(startingMoisture);
            soilFertility = 0.65f;
            soilPrepared = false;
            weatherProtected = false;
            ownerId = string.Empty;
            hasActiveCrop = false;
            lastTendedWorldDay = 0;
            EnsureConfiguration();
            RefreshVisualBed();
        }

        /// <summary>
        /// Ensures a child CropInstance exists before a persisted crop is restored. The plot keeps
        /// <see cref="hasActiveCrop"/> false until planting or restoration explicitly turns it on.
        /// </summary>
        public CropInstance EnsureCropInstance()
        {
            EnsureConfiguration();
            if (crop != null) return crop;

            var cropObject = new GameObject("Crop_" + plotId);
            cropObject.transform.SetParent(transform, false);
            crop = cropObject.AddComponent<CropInstance>();
            crop.Plot = this;
            crop.SetVisualVisible(hasActiveCrop);
            return crop;
        }

        public void SetSelectedSeed(string seedItemId)
        {
            if (FarmContent.IsSeed(seedItemId))
            {
                selectedSeedItemId = seedItemId;
                OnAnyPlotChanged?.Invoke(this);
            }
        }

        public void ClaimPlot()
        {
            ownerId = PlayerOwnerId;
            OnAnyPlotChanged?.Invoke(this);
        }

        public bool PrepareSoil()
        {
            soilPrepared = true;
            soilFertility = Mathf.Clamp01(Mathf.Max(soilFertility, 0.65f));
            // Preparing the seedbed does not irrigate it. Keeping the plot dry until the player
            // waters makes irrigation a real step in the farming loop instead of a no-op.
            soilMoisture = Mathf.Clamp01(Mathf.Max(soilMoisture, 0.18f));
            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_farm_tool", transform.position, 0.14f, 0.9f);
            RefreshVisualBed();
            OnAnyPlotChanged?.Invoke(this);
            return true;
        }

        /// <summary>
        /// Cycles the plot's active seed selection in-world ([Q]). Prefers seeds the player
        /// actually carries in their bag; cycles deterministically through registered seed types.
        /// </summary>
        public bool CycleSelectedSeed(out string message, bool requireOwnedSeed = true)
        {
            EnsureConfiguration();
            var seeds = FarmContent.GetSeedIds();
            if (seeds.Count == 0)
            {
                message = Localized("farm.seed.none_owned", "You carry no seeds yet. Visit Arumugam or the paddy bundle.");
                return false;
            }

            var inv = InventoryManager.Instance;
            var ownedSeeds = new System.Collections.Generic.List<string>();
            if (inv != null)
            {
                for (int i = 0; i < seeds.Count; i++)
                {
                    if (inv.GetItemCountById(seeds[i]) > 0)
                    {
                        ownedSeeds.Add(seeds[i]);
                    }
                }
            }

            var pool = ownedSeeds.Count > 0 ? ownedSeeds : seeds;
            if (requireOwnedSeed && ownedSeeds.Count == 0)
            {
                message = Localized("farm.seed.none_owned", "You carry no seeds yet. Visit Arumugam or the paddy bundle.");
                return false;
            }

            int currentIdx = pool.FindIndex(s => string.Equals(s, selectedSeedItemId, StringComparison.OrdinalIgnoreCase));
            int nextIdx = (currentIdx + 1) % pool.Count;
            selectedSeedItemId = pool[nextIdx];

            var item = GameDataCatalog.GetItem(selectedSeedItemId);
            string seedName = item != null
                ? (CurrentLanguageIsTamil() ? item.itemNameTa : item.itemNameEn)
                : selectedSeedItemId;
            int ownedCount = inv != null ? inv.GetItemCountById(selectedSeedItemId) : 0;

            message = Localized("farm.seed.cycled", "Selected seed: {0} ({1} in bag)", seedName, ownedCount);
            MarkChanged();
            OnAnyPlotChanged?.Invoke(this);
            return true;
        }

        /// <summary>
        /// Quick field care ([F]): applies straw mulch or field compost from inventory without
        /// requiring a separate menu or hitting a same-day lockout.
        /// </summary>
        public bool TryQuickCare(out string message)
        {
            EnsureConfiguration();
            if (!IsClaimedByPlayer || !soilPrepared)
            {
                message = Localized("farm.plot.not_prepared", "The soil must be prepared first.");
                return false;
            }

            var inv = InventoryManager.Instance;
            if (inv == null)
            {
                message = Localized("farm.plot.no_supplies_care", "Need Field Compost or Straw Mulch for [F] care.");
                return false;
            }

            bool hasCompost = inv.HasItemById(FarmContent.FertilizerCompost, 1);
            bool hasMulch = inv.HasItemById(FarmContent.WeatherProtection, 1);
            bool weatherRisky = IsCurrentWeatherHarsh();

            if (!weatherProtected && hasMulch && (weatherRisky || soilFertility >= 0.9f || !hasCompost))
            {
                return TryApplyWeatherProtection(out message);
            }

            if (soilFertility < 0.95f && hasCompost)
            {
                return TryApplyCompost(out message);
            }

            if (!weatherProtected && hasMulch)
            {
                return TryApplyWeatherProtection(out message);
            }

            if (!hasCompost && !hasMulch)
            {
                message = Localized("farm.plot.no_supplies_care", "Need Field Compost or Straw Mulch for [F] care.");
                return false;
            }

            message = Localized("farm.plot.no_care_needed", "Soil fertility is high and crop is already protected.");
            return false;
        }

        private static bool IsCurrentWeatherHarsh()
        {
            return WeatherSystem.Instance != null &&
                   (WeatherSystem.Instance.CurrentWeather == WeatherType.HeavyRain ||
                    WeatherSystem.Instance.CurrentWeather == WeatherType.Thunderstorm ||
                    WeatherSystem.Instance.CurrentWeather == WeatherType.HotClear ||
                    WeatherSystem.Instance.CurrentWeather == WeatherType.Windy);
        }

        /// <summary>
        /// Plants one seed from the player's inventory. The selected seed is preferred; if the
        /// player bought a different seed, the first carried seed is used so the interaction never
        /// dead-ends. Nothing is planted without consuming a real catalog item.
        /// </summary>
        public bool TryPlant(out string message)
        {
            EnsureConfiguration();
            message = Localized("farm.plot.no_seed", "No seed available. Ask Arumugam for field supplies.");

            if (!soilPrepared)
            {
                message = Localized("farm.plot.not_prepared", "The soil must be prepared first.");
                return false;
            }
            if (HasActiveCrop) return false;

            string seedId = selectedSeedItemId;
            var inventory = InventoryManager.Instance;
            if (inventory == null) return false;

            if (!inventory.HasItemById(seedId, 1))
            {
                var seeds = FarmContent.GetSeedIds();
                for (int i = 0; i < seeds.Count; i++)
                {
                    if (!inventory.HasItemById(seeds[i], 1)) continue;
                    seedId = seeds[i];
                    break;
                }
            }

            var seedItem = GameDataCatalog.GetItem(seedId);
            string plantId = FarmContent.GetPlantIdForSeed(seedId);
            if (seedItem == null || string.IsNullOrEmpty(plantId) || !inventory.RemoveItem(seedItem, 1))
            {
                message = Localized("farm.plot.no_seed", "No seed available. Ask Arumugam for field supplies.");
                return false;
            }

            selectedSeedItemId = seedId;
            CropInstance plantedCrop = EnsureCropInstance();

            int day = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.Day : 1;
            plantedCrop.Initialize(plantId, day, GrowthStage.Seed);
            plantedCrop.Plot = this;
            hasActiveCrop = true;
            plantedCrop.SetVisualVisible(true);

            var def = PlantCatalog.GetDefinition(plantId);
            string cropName = CurrentLanguageIsTamil() ? def.tamilName : def.englishName;
            message = Localized("farm.plot.planted", "Planted {0} on day {1}.", cropName, day);
            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_farm_tool", transform.position, 0.14f, 0.85f);
            RefreshVisualBed();
            MarkChanged();
            OnAnyPlotChanged?.Invoke(this);
            return true;
        }

        /// <summary>
        /// Applies consumed compost to restore fertility, with a safe fallback when no compost is
        /// carried. Used as the maintenance action when fertility is low.
        /// </summary>
        public bool TryApplyCompost(out string message)
        {
            EnsureConfiguration();
            message = string.Empty;

            var inventory = InventoryManager.Instance;
            var compost = inventory != null ? GameDataCatalog.GetItem(FarmContent.FertilizerCompost) : null;
            if (inventory != null && compost != null && inventory.RemoveItem(compost, 1))
            {
                soilFertility = Mathf.Clamp01(soilFertility + 0.35f);
                message = Localized("farm.plot.composted", "Compost improved soil fertility.");
                WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_farm_tool", transform.position, 0.14f, 0.85f);
                RefreshVisualBed();
                MarkChanged();
                OnAnyPlotChanged?.Invoke(this);
                return true;
            }

            soilFertility = Mathf.Clamp01(soilFertility + 0.03f);
            message = Localized("farm.plot.tended", "You tended the crop; fertility {0}%.", Mathf.RoundToInt(soilFertility * 100f));
            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_farm_tool", transform.position, 0.14f, 0.8f);
            RefreshVisualBed();
            MarkChanged();
            OnAnyPlotChanged?.Invoke(this);
            return true;
        }

        /// <summary>
        /// Applies straw mulch, or tends the plot when no mulch is carried. Weather protection is a
        /// persistent plot condition saved with the farm state.
        /// </summary>
        public bool TryApplyWeatherProtection(out string message)
        {
            EnsureConfiguration();
            message = string.Empty;

            var inventory = InventoryManager.Instance;
            var mulch = inventory != null ? GameDataCatalog.GetItem(FarmContent.WeatherProtection) : null;
            if (inventory != null && mulch != null && inventory.RemoveItem(mulch, 1))
            {
                weatherProtected = true;
                message = Localized("farm.plot.protected", "Straw mulch will shield the crop from harsh weather.");
                WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_farm_tool", transform.position, 0.14f, 0.85f);
                RefreshVisualBed();
                MarkChanged();
                OnAnyPlotChanged?.Invoke(this);
                return true;
            }

            message = Localized("farm.plot.tended", "You tended the crop; fertility {0}%.", Mathf.RoundToInt(soilFertility * 100f));
            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_farm_tool", transform.position, 0.14f, 0.8f);
            RefreshVisualBed();
            MarkChanged();
            OnAnyPlotChanged?.Invoke(this);
            return true;
        }

        public bool TryHarvest(out int count, out string itemId)
        {
            count = 0;
            itemId = string.Empty;
            if (!HasActiveCrop || !crop.IsHarvestable) return false;

            bool harvested = crop.Harvest(out count, out itemId, soilFertility);
            if (harvested)
            {
                bool regrowing = crop.CurrentStage == GrowthStage.Regrowing;
                hasActiveCrop = regrowing;
                if (!regrowing)
                {
                    weatherProtected = false;
                }
                crop.SetVisualVisible(regrowing);
                WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_crop_harvest", transform.position, 0.14f, 0.92f);
                RefreshVisualBed();
                MarkChanged();
                OnAnyPlotChanged?.Invoke(this);
            }
            return harvested;
        }

        /// <summary>
        /// Performs the next contextual chore. This is the single player interaction on a plot:
        /// claim, prepare, plant, water, maintain, harvest, or plant again. It is deliberately not
        /// a button-only menu; the player performs the action by standing at the plot and using the
        /// existing world interaction input.
        /// </summary>
        public bool PerformNextAction(out string message)
        {
            EnsureConfiguration();
            message = string.Empty;

            if (!IsClaimedByPlayer)
            {
                ClaimPlot();
                PrepareSoil();
                message = Localized("farm.plot.claimed", "You now tend this plot.");
                MarkChanged();
                OnAnyPlotChanged?.Invoke(this);
                return true;
            }

            if (!soilPrepared)
            {
                PrepareSoil();
                message = Localized("farm.plot.prepared", "Soil prepared for planting.");
                MarkChanged();
                OnAnyPlotChanged?.Invoke(this);
                return true;
            }

            if (!HasActiveCrop)
            {
                return TryPlant(out message);
            }

            var def = PlantCatalog.GetDefinition(crop.PlantId);
            if (crop.IsHarvestable)
            {
                if (TryHarvest(out int count, out string itemId))
                {
                    var item = GameDataCatalog.GetItem(itemId);
                    string displayName = item != null
                        ? (CurrentLanguageIsTamil() ? item.itemNameTa : item.itemNameEn)
                        : itemId;
                    bool regrowing = HasActiveCrop && crop.CurrentStage == GrowthStage.Regrowing;
                    message = regrowing
                        ? Localized("farm.plot.harvested_regrow", "Stored {0}x {1}. Plant will regrow.", count, displayName)
                        : Localized("farm.plot.harvested", "Stored {0}x {1} in your bag.", count, displayName);
                    return true;
                }
            }

            if (soilMoisture < def.dailyWaterRequirement * 0.75f)
            {
                WaterPlot(0.55f);
                message = Localized("farm.plot.watered", "Watered the plot; soil moisture is now {0}%.", Mathf.RoundToInt(soilMoisture * 100f));
                MarkChanged();
                OnAnyPlotChanged?.Invoke(this);
                return true;
            }

            int today = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.Day : 0;
            if (lastTendedWorldDay != today)
            {
                lastTendedWorldDay = today;

                if (!weatherProtected && IsCurrentWeatherHarsh())
                {
                    return TryApplyWeatherProtection(out message);
                }
                if (soilFertility < 0.9f)
                {
                    return TryApplyCompost(out message);
                }

                WaterPlot(0.18f);
                soilFertility = Mathf.Clamp01(soilFertility + 0.02f);
                message = Localized("farm.plot.tended", "You tended the crop; fertility {0}%.", Mathf.RoundToInt(soilFertility * 100f));
                MarkChanged();
                OnAnyPlotChanged?.Invoke(this);
                return true;
            }

            message = Localized("farm.plot.inspect", "Inspect the plot");
            return false;
        }

        /// <summary>
        /// Restores persisted soil/crop attachment state without running a daily tick.
        /// </summary>
        public void RestoreState(float moisture, bool activeCrop)
        {
            EnsureConfiguration();
            soilMoisture = Mathf.Clamp01(moisture);
            hasActiveCrop = activeCrop && crop != null;
            if (crop != null) crop.SetVisualVisible(hasActiveCrop);
            RefreshVisualBed();
            OnAnyPlotChanged?.Invoke(this);
        }

        public void RestoreState(SavedFarmPlotState saved)
        {
            if (saved == null) return;
            EnsureConfiguration();

            if (!string.IsNullOrWhiteSpace(saved.plotId)) plotId = saved.plotId;
            if (!string.IsNullOrWhiteSpace(saved.regionId)) regionId = saved.regionId;
            ownerId = saved.ownerId ?? string.Empty;
            if (FarmContent.IsSeed(saved.selectedSeedItemId)) selectedSeedItemId = saved.selectedSeedItemId;

            soilMoisture = Mathf.Clamp01(saved.soilMoisture);
            soilFertility = Mathf.Clamp01(saved.soilFertility <= 0f ? 0.65f : saved.soilFertility);
            soilPrepared = saved.soilPrepared;
            weatherProtected = saved.weatherProtected;
            lastTendedWorldDay = Mathf.Max(0, saved.lastTendedWorldDay);

            bool hasCrop = !string.IsNullOrWhiteSpace(saved.plantId) &&
                           !string.Equals(saved.plantId, "none", StringComparison.OrdinalIgnoreCase);
            if (hasCrop)
            {
                EnsureCropInstance();
                if (crop != null && Enum.IsDefined(typeof(GrowthStage), saved.growthStage))
                {
                    crop.RestoreState(saved.plantId, saved.plantedWorldDay,
                        (GrowthStage)saved.growthStage, saved.growthProgress, saved.health);
                }
                hasActiveCrop = crop != null;
                if (crop != null) crop.SetVisualVisible(true);
            }
            else
            {
                hasActiveCrop = false;
                if (crop != null) crop.SetVisualVisible(false);
            }

            RefreshVisualBed();
            OnAnyPlotChanged?.Invoke(this);
        }

        public SavedFarmPlotState CaptureState()
        {
            EnsureConfiguration();
            var captured = new SavedFarmPlotState
            {
                plotId = plotId,
                regionId = regionId,
                ownerId = ownerId,
                soilMoisture = soilMoisture,
                soilFertility = soilFertility,
                soilPrepared = soilPrepared,
                weatherProtected = weatherProtected,
                selectedSeedItemId = selectedSeedItemId,
                lastTendedWorldDay = lastTendedWorldDay,
                plantId = "none",
                plantedWorldDay = 1,
                health = 1f
            };

            if (HasActiveCrop)
            {
                captured.plantId = crop.PlantId;
                captured.growthStage = (int)crop.CurrentStage;
                captured.growthProgress = crop.GrowthProgress;
                captured.plantedWorldDay = crop.PlantedWorldDay;
                captured.health = crop.Health;
            }

            return captured;
        }

        /// <summary>
        /// Invoked when an NPC Farmer approaches the plot during their morning/afternoon work slot.
        /// NPC tending is explicitly separate from the player's save-owned plot state: it waters
        /// and harvests ready NPC crops only.
        /// </summary>
        public void NPCPerformFarmTending()
        {
            NPCPerformFarmTending(out _, out _);
        }

        /// <summary>
        /// Phase 6 occupational farmer routine on unclaimed village plots:
        /// prepares fallow soil, waters dry soil, plants regional seeds, and harvests ripe crops
        /// into the NPC's own wallet without mutating any player-owned plot.
        /// </summary>
        public bool NPCPerformFarmTending(out string producedItemId, out int producedQty)
        {
            producedItemId = string.Empty;
            producedQty = 0;
            if (IsClaimedByPlayer) return false; // The player's plot routine owns its moisture and crop.

            EnsureConfiguration();
            if (!soilPrepared)
            {
                PrepareSoil();
            }

            bool acted = false;
            if (soilMoisture < 0.72f)
            {
                WaterPlot(0.35f);
                acted = true;
            }

            if (crop != null && crop.CurrentStage == GrowthStage.Harvestable)
            {
                string activePlantId = crop.PlantId;
                if (crop.HarvestForNpc(out producedItemId, out producedQty, soilFertility))
                {
                    var def = PlantCatalog.GetDefinition(activePlantId);
                    if (def == null || !def.canRegrow)
                    {
                        hasActiveCrop = false;
                        crop.SetVisualVisible(false);
                    }
                    RefreshVisualBed();
                    OnAnyPlotChanged?.Invoke(this);
                    return true;
                }
            }

            if (!HasActiveCrop)
            {
                string plantId = FarmContent.GetPlantIdForSeed(selectedSeedItemId);
                if (string.IsNullOrEmpty(plantId)) plantId = "crop_paddy";
                var cropInst = EnsureCropInstance();
                if (cropInst != null)
                {
                    int day = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.Day : 1;
                    cropInst.Initialize(plantId, day, GrowthStage.Seed);
                    cropInst.Plot = this;
                    hasActiveCrop = true;
                    cropInst.SetVisualVisible(true);
                    RefreshVisualBed();
                    OnAnyPlotChanged?.Invoke(this);
                    acted = true;
                }
            }

            return acted;
        }

        private void RefreshVisualBed()
        {
            if (!Application.isPlaying && plotVisualBed == null) return;

            if (plotVisualBed == null)
            {
                plotVisualBed = new GameObject("PlotVisualBed");
                plotVisualBed.transform.SetParent(transform, false);

                var soilGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                soilGo.name = "SoilSurface";
                soilGo.transform.SetParent(plotVisualBed.transform, false);
                soilGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                soilGo.transform.localScale = new Vector3(2.2f, 0.06f, 2.2f);
                var col = soilGo.GetComponent<Collider>();
                if (col != null) Destroy(col);
                soilRenderer = soilGo.GetComponent<Renderer>();

                // Timber bund border frame
                Color bundColor = new Color(0.36f, 0.25f, 0.14f);
                CreateBundRail(plotVisualBed.transform, new Vector3(0f, 0.06f, 1.12f), new Vector3(2.36f, 0.09f, 0.12f), bundColor);
                CreateBundRail(plotVisualBed.transform, new Vector3(0f, 0.06f, -1.12f), new Vector3(2.36f, 0.09f, 0.12f), bundColor);
                CreateBundRail(plotVisualBed.transform, new Vector3(1.12f, 0.06f, 0f), new Vector3(0.12f, 0.09f, 2.12f), bundColor);
                CreateBundRail(plotVisualBed.transform, new Vector3(-1.12f, 0.06f, 0f), new Vector3(0.12f, 0.09f, 2.12f), bundColor);

                // Straw mulch cover slats (visible when WeatherProtected == true)
                mulchVisualGroup = new GameObject("StrawMulchCover");
                mulchVisualGroup.transform.SetParent(plotVisualBed.transform, false);
                Color strawColor = new Color(0.84f, 0.72f, 0.34f);
                for (int i = -1; i <= 1; i++)
                {
                    CreateBundRail(mulchVisualGroup.transform, new Vector3(0f, 0.065f, i * 0.58f),
                        new Vector3(1.9f, 0.03f, 0.14f), strawColor);
                }
            }

            if (soilRenderer != null)
            {
                Color soilTint;
                if (!soilPrepared)
                {
                    soilTint = new Color(0.55f, 0.46f, 0.32f);
                }
                else if (soilMoisture >= 0.45f)
                {
                    soilTint = new Color(0.22f, 0.14f, 0.09f);
                }
                else
                {
                    soilTint = new Color(0.42f, 0.29f, 0.17f);
                }

                var mat = FarmVisualPalette.GetTintMaterial(soilTint);
                if (mat != null) soilRenderer.sharedMaterial = mat;
            }

            if (mulchVisualGroup != null)
            {
                mulchVisualGroup.SetActive(weatherProtected);
            }
        }

        private static void CreateBundRail(Transform parent, Vector3 localPos, Vector3 localScale, Color color)
        {
            var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.transform.SetParent(parent, false);
            rail.transform.localPosition = localPos;
            rail.transform.localScale = localScale;
            var col = rail.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            var r = rail.GetComponent<Renderer>();
            if (r != null)
            {
                var mat = FarmVisualPalette.GetTintMaterial(color);
                if (mat != null) r.sharedMaterial = mat;
            }
        }

        private static bool CurrentLanguageIsTamil()
        {
            var mgr = LocalizationManager.Instance;
            return mgr != null && mgr.CurrentLanguage == Language.Tamil;
        }

        private static string Localized(string key, string fallback, params object[] args)
        {
            var mgr = LocalizationManager.Instance;
            if (mgr == null || !LocalizationDatabase.Has(key))
            {
                return args != null && args.Length > 0 ? string.Format(fallback, args) : fallback;
            }
            return mgr.Get(key, args);
        }

        private static void MarkChanged()
        {
            WorldPersistenceManager.Instance?.MarkDirty();
        }

        // --- IInteractable Implementation ---

        public string InteractionPrompt
        {
            get
            {
                EnsureConfiguration();

                if (!IsClaimedByPlayer) return Localized("farm.plot.claim", "Claim this plot");
                if (!soilPrepared) return Localized("farm.plot.prepare", "Prepare the soil");
                if (!HasActiveCrop)
                {
                    string seed = selectedSeedItemId;
                    var item = GameDataCatalog.GetItem(seed);
                    if (item != null) seed = CurrentLanguageIsTamil() ? item.itemNameTa : item.itemNameEn;
                    return Localized("farm.plot.plant", "Plant selected seed") + " (" + seed + ") | " + Localized("farm.seed.select", "Select seed: {0}", "[Q]");
                }
                if (crop.IsHarvestable) return Localized("farm.plot.harvest", "Harvest ripe crop");

                var def = PlantCatalog.GetDefinition(crop.PlantId);
                if (soilMoisture < def.dailyWaterRequirement * 0.75f)
                {
                    return Localized("farm.plot.water", "Water the crop");
                }
                return Localized("farm.plot.maintain", "Maintain the crop");
            }
        }

        public InteractionType Type => HasActiveCrop && crop != null && crop.IsHarvestable
            ? InteractionType.Collect
            : InteractionType.Inspect;

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnFocusEnter()
        {
            AgricultureMoistureHUD.Instance?.SetFocusedPlot(this);
        }

        public void OnFocusExit()
        {
            AgricultureMoistureHUD.Instance?.ClearFocusedPlot(this);
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!PerformNextAction(out string message) && string.IsNullOrEmpty(message))
            {
                message = Localized("farm.plot.inspect", "Inspect the plot");
            }

            if (!string.IsNullOrEmpty(message) && Application.isPlaying)
            {
                var hud = HUDManager.Instance;
                if (hud != null) hud.ShowNotification(message);
                else Debug.Log("[FarmPlot] " + message);
            }
        }
    }
}
