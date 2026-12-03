using System;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Persistence;
using WhisperingWilds.Player;
using WhisperingWilds.UI;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Interactive village livestock enclosure/coop around Thanjavur's cattle shed.
    /// Driven purely by VegetationManager daily/time-skip simulation and player interactions:
    /// [E] Milk / Gather Eggs when ready, else Feed / Water / Groom.
    /// [Q] Toggle Shed Shelter vs Open Pasture grazing (weather protection vs natural grazing).
    /// [F] Apply Siddha Herbal Tonic when unwell/stressed or Wash &amp; Brush animal.
    /// </summary>
    [DisallowMultipleComponent]
    public class LivestockPenInteractable : MonoBehaviour, IInteractable
    {
        public static event Action<LivestockPenInteractable> OnAnyPenChanged;

        [Header("Identity")]
        [SerializeField] private string penId = LivestockCatalog.PenKangayamCow;
        [SerializeField] private string regionId = "delta";
        [SerializeField] private string speciesId = LivestockCatalog.SpeciesCow;
        [SerializeField] private float interactionRange = 3.8f;

        [Header("Husbandry Simulation")]
        [Range(0f, 1f)] [SerializeField] private float satiety = 0.45f;
        [Range(0f, 1f)] [SerializeField] private float hydration = 0.55f;
        [Range(0f, 1f)] [SerializeField] private float health = 0.90f;
        [Range(0f, 1f)] [SerializeField] private float cleanliness = 0.80f;
        [Range(0f, 1f)] [SerializeField] private float productionProgress = 0.0f;
        [SerializeField] private int readyYieldCount = 0;
        [SerializeField] private int manureReadyCount = 0;
        [SerializeField] private bool inShed = true;

        public string PenId => penId;
        public string RegionId => regionId;
        public string SpeciesId => speciesId;
        public float Satiety => satiety;
        public float Hydration => hydration;
        public float Health => health;
        public float Cleanliness => cleanliness;
        public float ProductionProgress => productionProgress;
        public int ReadyYieldCount => readyYieldCount;
        public int ManureReadyCount => manureReadyCount;
        public bool InShed => inShed;

        public LivestockSpeciesDefinition Definition => LivestockCatalog.GetSpecies(speciesId);
        public string InteractionPrompt => GetPromptText();
        public InteractionType Type => InteractionType.Collect;

        public void ConfigureForBootstrap(string newPenId, string newRegionId, string newSpeciesId = null)
        {
            penId = string.IsNullOrEmpty(newPenId) ? LivestockCatalog.PenKangayamCow : newPenId;
            regionId = string.IsNullOrEmpty(newRegionId) ? "delta" : newRegionId;
            speciesId = string.IsNullOrEmpty(newSpeciesId) ? LivestockCatalog.DefaultSpeciesForPen(penId) : newSpeciesId;
            satiety = 0.45f;
            hydration = 0.55f;
            health = 0.92f;
            cleanliness = 0.82f;
            productionProgress = 0f;
            readyYieldCount = 0;
            manureReadyCount = 0;
            inShed = true;
        }

        public string GetPromptText()
        {
            LivestockContent.EnsureInitialized();
            var def = Definition;
            string name = LivestockState.LocalizeSpeciesName(def);

            if (readyYieldCount > 0)
            {
                var prodItem = GameDataCatalog.GetItem(def.primaryProductId);
                string prodName = LivestockState.LocalizeItemName(prodItem, def.primaryProductId);
                return LivestockState.L("livestock.pen.prompt_harvest", "{0} — Collect {1}x {2} [E] | Shelter [Q] | Tonic/Care [F]",
                    name, readyYieldCount, prodName);
            }

            if (satiety < 0.72f)
            {
                var feedItem = GameDataCatalog.GetItem(def.feedItemId);
                string feedName = LivestockState.LocalizeItemName(feedItem, def.feedItemId);
                return LivestockState.L("livestock.pen.prompt_feed", "{0} — Feed {1} [E] | Shelter [Q] | Tonic/Care [F]",
                    name, feedName);
            }

            int pct = Mathf.RoundToInt(Mathf.Clamp01(productionProgress) * 100f);
            return LivestockState.L("livestock.pen.prompt_tend", "{0} ({1}%) — Tend [E] | Shelter [Q] | Tonic/Care [F]",
                name, pct);
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return interactor == null || Vector3.Distance(transform.position, interactor.transform.position) <= interactionRange;
        }

        public void Interact(PlayerInteractor interactor)
        {
            bool changed = TryPrimaryInteraction(out string msg);
            if (!string.IsNullOrEmpty(msg) && HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowNotification(msg, changed ? 3.5f : 3.0f);
            }
            LivestockStatusHUD.Instance?.RefreshHUD();
        }

        public void OnFocusEnter()
        {
            LivestockStatusHUD.EnsureAttachedToHUDCanvas()?.SetFocusedPen(this);
        }

        public void OnFocusExit()
        {
            LivestockStatusHUD.Instance?.ClearFocusedPen(this);
        }

        public bool TryPrimaryInteraction(out string message)
        {
            LivestockContent.EnsureInitialized();
            if (readyYieldCount > 0)
            {
                return TryHarvestProduce(out message);
            }

            if (satiety < 0.72f)
            {
                return TryFeedAnimal(out message);
            }

            if (hydration < 0.70f)
            {
                return TryWaterAnimal(out message);
            }

            return TryGroomAnimal(out message);
        }

        public bool TryHarvestProduce(out string message)
        {
            LivestockContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            var def = Definition;
            string animalName = LivestockState.LocalizeSpeciesName(def);

            if (readyYieldCount <= 0)
            {
                int pct = Mathf.RoundToInt(Mathf.Clamp01(productionProgress) * 100f);
                message = LivestockState.L("livestock.harvest.not_ready", "{0} has no milk or eggs ready yet ({1}%).", animalName, pct);
                return false;
            }

            if (inv == null)
            {
                message = LivestockState.L("livestock.bag_full", "Pack is full — store or sell goods on the bullock cart first.");
                return false;
            }

            if (def.requiresMilkPail && inv.GetItemCountById(LivestockContent.MilkPail) <= 0)
            {
                message = LivestockState.L("livestock.need_pail", "Need a Brass Milk Kudam to milk {0}. Get one at Kalaiyarasi's fodder rack.", animalName);
                return false;
            }

            ItemData prodItem = GameDataCatalog.GetItem(def.primaryProductId);
            if (prodItem == null)
            {
                message = "Livestock item missing.";
                return false;
            }

            inv.TryAddItem(prodItem, readyYieldCount, InventoryManager.ItemGrantSource.Collected, out int added);
            if (added <= 0)
            {
                message = LivestockState.L("livestock.bag_full", "Pack is full — store or sell goods on the bullock cart first.");
                return false;
            }

            int manureCollected = 0;
            if (manureReadyCount > 0)
            {
                var manureItem = GameDataCatalog.GetItem(LivestockContent.ShedManure);
                if (manureItem != null)
                {
                    inv.TryAddItem(manureItem, manureReadyCount, InventoryManager.ItemGrantSource.Collected, out manureCollected);
                    manureReadyCount = Mathf.Max(0, manureReadyCount - manureCollected);
                }
            }

            readyYieldCount = Mathf.Max(0, readyYieldCount - added);
            cleanliness = Mathf.Clamp01(cleanliness - 0.10f);
            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_livestock_care", transform.position, 0.16f, 0.88f);
            WorldTimeSystem.Instance?.AdvanceWorldSimulation(0.20);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnAnyPenChanged?.Invoke(this);

            string prodName = LivestockState.LocalizeItemName(prodItem, def.primaryProductId);
            message = manureCollected > 0
                ? LivestockState.L("livestock.harvest.with_manure", "Collected {0}x {1} and {2}x Dried Shed Manure from {3}.", added, prodName, manureCollected, animalName)
                : LivestockState.L("livestock.harvest.ok", "Collected {0}x {1} from {2}.", added, prodName, animalName);
            return true;
        }

        public bool TryFeedAnimal(out string message)
        {
            LivestockContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            var def = Definition;
            string animalName = LivestockState.LocalizeSpeciesName(def);
            ItemData feedItem = GameDataCatalog.GetItem(def.feedItemId);
            string feedName = LivestockState.LocalizeItemName(feedItem, def.feedItemId);

            if (satiety >= 0.96f)
            {
                message = LivestockState.L("livestock.feed.full", "{0} is already well fed.", animalName);
                return false;
            }

            if (inv == null || feedItem == null || !inv.HasItem(feedItem, 1))
            {
                message = LivestockState.L("livestock.feed.missing", "Need {0} to feed {1}. Buy fodder at the cattle shed rack.", feedName, animalName);
                return false;
            }

            inv.RemoveItem(feedItem, 1);
            satiety = Mathf.Clamp01(satiety + 0.55f);
            health = Mathf.Clamp01(health + 0.06f);
            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_livestock_care", transform.position, 0.16f, 0.85f);
            WorldTimeSystem.Instance?.AdvanceWorldSimulation(0.10);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnAnyPenChanged?.Invoke(this);

            message = LivestockState.L("livestock.feed.ok", "Fed {0} to {1}.", feedName, animalName);
            return true;
        }

        public bool TryWaterAnimal(out string message)
        {
            LivestockContent.EnsureInitialized();
            var def = Definition;
            string animalName = LivestockState.LocalizeSpeciesName(def);

            if (hydration >= 0.96f)
            {
                message = LivestockState.L("livestock.water.full", "{0} is already hydrated.", animalName);
                return false;
            }

            if (LivestockState.TroughWaterLevel < 0.10f)
            {
                message = LivestockState.L("livestock.trough.empty", "Cattle-shed water trough is dry! Refill it beside the shed.");
                return false;
            }

            LivestockState.ConsumeTroughWater(0.15f);
            hydration = Mathf.Clamp01(hydration + 0.55f);
            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_livestock_care", transform.position, 0.16f, 0.82f);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnAnyPenChanged?.Invoke(this);

            message = LivestockState.L("livestock.water.ok", "Watered {0} from the cattle-shed stone trough.", animalName);
            return true;
        }

        public bool TryGroomAnimal(out string message)
        {
            var def = Definition;
            string animalName = LivestockState.LocalizeSpeciesName(def);

            cleanliness = Mathf.Clamp01(cleanliness + 0.35f);
            health = Mathf.Clamp01(health + 0.05f);
            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_livestock_care", transform.position, 0.16f, 0.85f);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnAnyPenChanged?.Invoke(this);

            message = LivestockState.L("livestock.groom.ok", "Brushed and settled {0} cleanly.", animalName);
            return true;
        }

        public bool ToggleShelter(out string message)
        {
            inShed = !inShed;
            string animalName = LivestockState.LocalizeSpeciesName(Definition);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnAnyPenChanged?.Invoke(this);

            message = inShed
                ? LivestockState.L("livestock.shelter.in", "{0} brought inside the thatched cattle shed.", animalName)
                : LivestockState.L("livestock.shelter.out", "{0} let out into the open green pasture.", animalName);
            LivestockStatusHUD.Instance?.RefreshHUD();
            return true;
        }

        public bool TryQuickCare(out string message)
        {
            LivestockContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            var def = Definition;
            string animalName = LivestockState.LocalizeSpeciesName(def);

            if (health < 0.78f && inv != null)
            {
                var tonic = GameDataCatalog.GetItem(LivestockContent.HerbalTonic);
                if (tonic != null && inv.HasItem(tonic, 1))
                {
                    inv.RemoveItem(tonic, 1);
                    health = 1.0f;
                    cleanliness = Mathf.Clamp01(cleanliness + 0.20f);
                    WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_livestock_care", transform.position, 0.16f, 0.85f);
                    WorldPersistenceManager.Instance?.MarkDirty();
                    OnAnyPenChanged?.Invoke(this);
                    message = LivestockState.L("livestock.tonic.ok", "Gave Siddha Herbal Tonic to {0}. Health restored!", animalName);
                    LivestockStatusHUD.Instance?.RefreshHUD();
                    return true;
                }
            }

            if (hydration < 0.75f && LivestockState.TroughWaterLevel >= 0.10f)
            {
                bool ok = TryWaterAnimal(out message);
                LivestockStatusHUD.Instance?.RefreshHUD();
                return ok;
            }

            bool groomed = TryGroomAnimal(out message);
            LivestockStatusHUD.Instance?.RefreshHUD();
            return groomed;
        }

        /// <summary>
        /// Phase 6 occupational LivestockFarmer routine:
        /// shelters livestock under thatched roof during storm or scorching summer heat,
        /// hydrates/grooms animals, and collects ready yield into the herder's bounded wallet.
        /// </summary>
        public bool NPCPerformHusbandryWork(WeatherType weather, out string producedItemId, out int producedQty)
        {
            LivestockContent.EnsureInitialized();
            producedItemId = string.Empty;
            producedQty = 0;

            bool harsh = LivestockState.IsStormWeather(weather) || weather == WeatherType.HotClear;
            bool acted = false;
            if (harsh && !inShed)
            {
                inShed = true;
                acted = true;
            }
            else if (!harsh && inShed && weather == WeatherType.Clear && satiety < 0.7f)
            {
                inShed = false;
                acted = true;
            }

            if (hydration < 0.65f && LivestockState.TroughWaterLevel >= 0.10f)
            {
                LivestockState.ConsumeTroughWater(0.10f);
                hydration = Mathf.Clamp01(hydration + 0.45f);
                acted = true;
            }

            if (cleanliness < 0.70f)
            {
                cleanliness = Mathf.Clamp01(cleanliness + 0.30f);
                health = Mathf.Clamp01(health + 0.04f);
                acted = true;
            }

            if (readyYieldCount > 0)
            {
                var def = Definition;
                int take = Mathf.Min(readyYieldCount, Mathf.Max(1, def.yieldPerHarvest));
                readyYieldCount -= take;
                producedItemId = def.primaryProductId;
                producedQty = take;
                acted = true;
            }

            if (acted)
            {
                OnAnyPenChanged?.Invoke(this);
            }
            return acted;
        }

        public void AdvanceDailySimulation(float daysElapsed, TamilNaduSeason season, WeatherType weather)
        {
            float remainingDays = Mathf.Max(0f, daysElapsed);
            if (remainingDays <= 0f) return;

            var def = Definition;
            bool harshRain = LivestockState.IsStormWeather(weather);
            bool hotDry = season == TamilNaduSeason.Summer && weather == WeatherType.HotClear;

            while (remainingDays > 0.0001f)
            {
                float days = Mathf.Min(0.5f, remainingDays);
                remainingDays -= days;

                float prevSatiety = satiety;
                float prevHydration = hydration;

                // Open pasture gives natural grass sustenance on fair days cleanly reducing fodder burn.
                float hungerDrain = def.dailyHungerDrain * days;
                if (!inShed && !harshRain && !hotDry)
                {
                    hungerDrain *= 0.45f;
                }

                float thirstDrain = def.dailyThirstDrain * days * (hotDry ? 1.35f : 1.0f);
                satiety = Mathf.Clamp01(satiety - hungerDrain);
                hydration = Mathf.Clamp01(hydration - thirstDrain);
                cleanliness = Mathf.Clamp01(cleanliness - (inShed ? 0.22f : 0.10f) * days);

                // Auto-sip gently if trough is still full and in shed, though active tending fills faster.
                if (inShed && LivestockState.TroughWaterLevel > 0.25f && hydration < 0.35f)
                {
                    LivestockState.ConsumeTroughWater(0.08f * days);
                    hydration = Mathf.Clamp01(hydration + 0.25f * days);
                }

                float avgSatiety = (prevSatiety + satiety) * 0.5f;
                float avgHydration = (prevHydration + hydration) * 0.5f;

                // Weather exposure impact on animal health when left unsheltered in harsh rain or scorching summer heat.
                if (!inShed && harshRain)
                {
                    health = Mathf.Clamp01(health - 0.22f * def.rainVulnerability * days);
                }
                else if (!inShed && hotDry)
                {
                    health = Mathf.Clamp01(health - 0.18f * def.heatVulnerability * days);
                }
                else if (avgSatiety < 0.15f || avgHydration < 0.15f)
                {
                    health = Mathf.Clamp01(health - 0.15f * days);
                }
                else if (avgSatiety >= 0.40f && avgHydration >= 0.40f && cleanliness >= 0.35f)
                {
                    health = Mathf.Clamp01(health + 0.08f * days);
                }

                // Production advances ONLY when fed, hydrated, and reasonably healthy (never instant on feed/unlock).
                if (avgSatiety >= 0.25f && avgHydration >= 0.25f && health >= 0.35f)
                {
                    float careFactor = 0.55f + 0.25f * avgSatiety + 0.20f * health;
                    if (def.kind == LivestockSpeciesKind.MurrahBuffalo &&
                        (season == TamilNaduSeason.NortheastMonsoon || season == TamilNaduSeason.SouthwestMonsoon))
                    {
                        careFactor *= 1.15f;
                    }

                    float rate = (days / Mathf.Max(0.25f, def.productionDays)) * careFactor;
                    productionProgress += rate;

                    while (productionProgress >= 1.0f)
                    {
                        productionProgress -= 1.0f;
                        int cap = def.yieldPerHarvest * 2;
                        readyYieldCount = Mathf.Min(cap, readyYieldCount + def.yieldPerHarvest);
                        if (def.producesManure)
                        {
                            manureReadyCount = Mathf.Min(6, manureReadyCount + 1);
                        }
                    }
                }
            }

            OnAnyPenChanged?.Invoke(this);
        }

        public SavedLivestockPenState ExportSaveState()
        {
            return new SavedLivestockPenState
            {
                penId = penId,
                regionId = regionId,
                speciesId = speciesId,
                satiety = satiety,
                hydration = hydration,
                health = health,
                cleanliness = cleanliness,
                productionProgress = productionProgress,
                readyYieldCount = readyYieldCount,
                manureReadyCount = manureReadyCount,
                inShed = inShed
            };
        }

        public void RestoreState(SavedLivestockPenState saved)
        {
            if (saved == null) return;
            if (!string.IsNullOrEmpty(saved.penId)) penId = saved.penId;
            if (!string.IsNullOrEmpty(saved.regionId)) regionId = saved.regionId;
            if (!string.IsNullOrEmpty(saved.speciesId)) speciesId = saved.speciesId;
            satiety = Mathf.Clamp01(saved.satiety);
            hydration = Mathf.Clamp01(saved.hydration);
            health = Mathf.Clamp01(saved.health);
            cleanliness = Mathf.Clamp01(saved.cleanliness);
            productionProgress = Mathf.Clamp01(saved.productionProgress);
            readyYieldCount = Mathf.Max(0, saved.readyYieldCount);
            manureReadyCount = Mathf.Max(0, saved.manureReadyCount);
            inShed = saved.inShed;
            OnAnyPenChanged?.Invoke(this);
        }
    }
}
