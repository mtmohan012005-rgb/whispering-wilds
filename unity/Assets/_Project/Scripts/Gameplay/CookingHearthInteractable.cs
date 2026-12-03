using System;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Inventory;
using WhisperingWilds.Persistence;
using WhisperingWilds.Player;
using WhisperingWilds.UI;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    public enum CookingHearthStage
    {
        Idle = 0,
        Cooking = 1,
        Ready = 2,
        Burned = 3
    }

    /// <summary>
    /// Traditional Tamil Nadu wood-fired clay hearth (<c>Viragu Aduppu</c>) / tea stove:
    /// Consumes firewood (<see cref="WoodcutterContent.TimberFirewoodBundle"/> or <see cref="WoodcutterContent.LogFuelwood"/>),
    /// simmers recipes over real game time and live heat, respects monsoon rain shelter cover,
    /// rewards flame tending with <see cref="CulinaryQuality.Masterwork"/> dishes, and warns before scorching.
    /// Zero allocation when Idle.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CookingHearthInteractable : MonoBehaviour, IInteractable
    {
        public static readonly string[] AllCookableRecipeIds =
        {
            CookingContent.RecipeCookIdliSambar,
            CookingContent.RecipeCookNaatiDosa,
            CookingContent.RecipeCookVenPongal,
            CookingContent.RecipeCookCurdRice,
            CookingContent.RecipeCookThanjavurMeal,
            CookingContent.RecipeCookMeenKuzhambu,
            CookingContent.RecipeCookPrawnRoast,
            CookingContent.RecipeCookEggMasala,
            CookingContent.RecipeCookMasalaChai,
            CookingContent.RecipeCookPanchamirtham
        };

        [SerializeField] private string hearthId = "";
        [SerializeField] private string regionId = "";
        [SerializeField] private string[] recipeIds = AllCookableRecipeIds;
        [SerializeField] private int selectedRecipeIndex = 0;
        [SerializeField] private float fuelLevel = 0.45f;
        [SerializeField] private CookingHearthStage stage = CookingHearthStage.Idle;
        [SerializeField] private int activeBatchCount = 0;
        [SerializeField] private float cookProgress = 0f;
        [SerializeField] private float simmerOvercookHours = 0f;
        [SerializeField] private int tendedScore = 0;
        [SerializeField] private CulinaryQuality pendingQuality = CulinaryQuality.Home;
        [SerializeField] private bool shelterCovered = true;

        public string HearthId => hearthId;
        public string RegionId => regionId;
        public float FuelLevel => fuelLevel;
        public CookingHearthStage Stage => stage;
        public int ActiveBatchCount => activeBatchCount;
        public float CookProgress => cookProgress;
        public CulinaryQuality PendingQuality => pendingQuality;
        public bool ShelterCovered => shelterCovered;

        public string ActiveRecipeId =>
            recipeIds != null && recipeIds.Length > 0
                ? recipeIds[Mathf.Clamp(selectedRecipeIndex, 0, recipeIds.Length - 1)]
                : CookingContent.RecipeCookIdliSambar;

        public event Action<CookingHearthInteractable> OnHearthChanged;

        private float hudBroadcastTimer = 0f;

        public void ConfigureForBootstrap(string id, string region, bool startSheltered = true, params string[] customRecipes)
        {
            hearthId = id;
            regionId = CookingCatalog.NormalizeRegionId(region);
            shelterCovered = startSheltered;
            if (customRecipes != null && customRecipes.Length > 0)
            {
                recipeIds = customRecipes;
            }
            else
            {
                recipeIds = AllCookableRecipeIds;
            }
            selectedRecipeIndex = 0;
        }

        public SavedCookingHearthState ExportSaveState() => new SavedCookingHearthState
        {
            hearthId = hearthId,
            regionId = regionId,
            fuelLevel = fuelLevel,
            stage = (int)stage,
            activeRecipeId = ActiveRecipeId,
            activeBatchCount = activeBatchCount,
            cookProgress = cookProgress,
            simmerOvercookHours = simmerOvercookHours,
            tendedScore = tendedScore,
            pendingQuality = (int)pendingQuality,
            shelterCovered = shelterCovered
        };

        public void RestoreState(SavedCookingHearthState state)
        {
            if (state == null) return;
            fuelLevel = Mathf.Clamp01(state.fuelLevel);
            stage = Enum.IsDefined(typeof(CookingHearthStage), state.stage)
                ? (CookingHearthStage)state.stage
                : CookingHearthStage.Idle;

            if (!string.IsNullOrEmpty(state.activeRecipeId) && recipeIds != null)
            {
                for (int i = 0; i < recipeIds.Length; i++)
                {
                    if (string.Equals(recipeIds[i], state.activeRecipeId, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedRecipeIndex = i;
                        break;
                    }
                }
            }

            activeBatchCount = Mathf.Max(0, state.activeBatchCount);
            cookProgress = Mathf.Clamp01(state.cookProgress);
            simmerOvercookHours = Mathf.Max(0f, state.simmerOvercookHours);
            tendedScore = Mathf.Max(0, state.tendedScore);
            pendingQuality = Enum.IsDefined(typeof(CulinaryQuality), state.pendingQuality)
                ? (CulinaryQuality)state.pendingQuality
                : CulinaryQuality.Home;
            shelterCovered = state.shelterCovered;

            if (stage != CookingHearthStage.Idle && activeBatchCount <= 0)
            {
                stage = CookingHearthStage.Idle;
                cookProgress = 0f;
            }

            OnHearthChanged?.Invoke(this);
        }

        public string InteractionPrompt
        {
            get
            {
                CookingContent.EnsureInitialized();
                RecipeData recipe = GameDataCatalog.GetRecipe(ActiveRecipeId);
                string dishTitle = recipe != null
                    ? CookingState.LocalizeName(recipe.titleEn, recipe.titleTa)
                    : ActiveRecipeId;

                if (stage == CookingHearthStage.Ready)
                {
                    return CookingState.L("cooking.hearth.prompt_ready",
                        "[E] Serve {0} ({1}) | [Q] Canopy",
                        dishTitle, CookingState.LocalizedQuality(pendingQuality));
                }

                if (stage == CookingHearthStage.Burned)
                {
                    return CookingState.L("cooking.hearth.prompt_burned",
                        "[E] Scrape Burned Pot ({0}) | [F] Add Fuel",
                        dishTitle);
                }

                if (stage == CookingHearthStage.Cooking)
                {
                    int pct = Mathf.RoundToInt(cookProgress * 100f);
                    return CookingState.L("cooking.hearth.prompt_cooking",
                        "[E] Stir & Tend ({0}: {1}%) | [Q] Canopy | [F] Stoke",
                        dishTitle, pct);
                }

                WeatherType weatherNow = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
                bool rainExposed = !shelterCovered && (weatherNow == WeatherType.LightRain || weatherNow == WeatherType.HeavyRain || weatherNow == WeatherType.Thunderstorm);
                if (rainExposed)
                {
                    return CookingState.L("cooking.hearth.prompt_rain_idle",
                        "[Q] Close Rain Hood to Cook {0} | [F] Add Wood",
                        dishTitle);
                }

                return CookingState.L("cooking.hearth.prompt_idle",
                    "[E] Cook {0} (Fuel {1}%) | [Q] Next Dish | [F] Add Wood",
                    dishTitle, Mathf.RoundToInt(fuelLevel * 100f));
            }
        }

        public InteractionType Type => InteractionType.Open;

        public bool CanInteract(PlayerInteractor interactor) =>
            !string.IsNullOrEmpty(hearthId) && InventoryManager.Instance != null;

        public void OnFocusEnter()
        {
            CookingStatusHUD.Instance?.SetFocusedHearth(this);
        }

        public void OnFocusExit()
        {
            CookingStatusHUD.Instance?.ClearFocusedHearth(this);
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;

            string msg;
            switch (stage)
            {
                case CookingHearthStage.Ready:
                    TryServeDish(out msg);
                    break;
                case CookingHearthStage.Burned:
                    TryClearBurnedPot(out msg);
                    break;
                case CookingHearthStage.Cooking:
                    TryTendHearth(out msg);
                    break;
                default:
                    TryStartCooking(out msg);
                    break;
            }

            Notify(msg);
        }

        public bool CycleOrToggleCanopy(out string message)
        {
            WeatherType weatherNow = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            bool raining = weatherNow == WeatherType.LightRain || weatherNow == WeatherType.HeavyRain || weatherNow == WeatherType.Thunderstorm;

            if (stage == CookingHearthStage.Idle && !(raining && !shelterCovered))
            {
                return CycleRecipe(out message);
            }

            return TryToggleCanopy(out message);
        }

        public bool TryToggleCanopy(out string message)
        {
            shelterCovered = !shelterCovered;
            WorldPersistenceManager.Instance?.MarkDirty();
            OnHearthChanged?.Invoke(this);

            message = shelterCovered
                ? CookingState.L("cooking.hearth.canopy_closed", "Pulled the thatched rain hood over the clay hearth.")
                : CookingState.L("cooking.hearth.canopy_open", "Opened hearth vent hood for brisk smoke draft.");
            return true;
        }

        public bool CycleRecipe(out string message)
        {
            CookingContent.EnsureInitialized();
            if (stage != CookingHearthStage.Idle)
            {
                return TryToggleCanopy(out message);
            }

            if (recipeIds == null || recipeIds.Length == 0)
            {
                message = string.Empty;
                return false;
            }

            selectedRecipeIndex = (selectedRecipeIndex + 1) % recipeIds.Length;
            RecipeData recipe = GameDataCatalog.GetRecipe(ActiveRecipeId);
            string title = recipe != null ? CookingState.LocalizeName(recipe.titleEn, recipe.titleTa) : ActiveRecipeId;
            message = CookingState.L("cooking.hearth.switched", "Selected hearth dish: {0}.", title);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnHearthChanged?.Invoke(this);
            return true;
        }

        public bool TryAddFirewoodFuel(out string message)
        {
            CookingContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            if (inv == null)
            {
                message = string.Empty;
                return false;
            }

            if (fuelLevel >= 0.96f)
            {
                message = CookingState.L("cooking.hearth.fuel_full", "The clay hearth is already stacked with glowing embers.");
                return false;
            }

            ItemData bundle = GameDataCatalog.GetItem(WoodcutterContent.TimberFirewoodBundle);
            ItemData rawLog = GameDataCatalog.GetItem(WoodcutterContent.LogFuelwood);

            if (bundle != null && inv.HasItem(bundle, 1))
            {
                inv.RemoveItem(bundle, 1);
                fuelLevel = Mathf.Clamp01(fuelLevel + 0.65f);
                if (stage == CookingHearthStage.Cooking) tendedScore++;
                WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_cooking_firewood", transform.position, 0.16f, 0.9f);
                WorldPersistenceManager.Instance?.MarkDirty();
                OnHearthChanged?.Invoke(this);
                message = CookingState.L("cooking.hearth.fueled_bundle",
                    "Fed a Split Firewood Bundle into the clay hearth (Fuel: {0}%).",
                    Mathf.RoundToInt(fuelLevel * 100f));
                return true;
            }

            if (rawLog != null && inv.HasItem(rawLog, 1))
            {
                inv.RemoveItem(rawLog, 1);
                fuelLevel = Mathf.Clamp01(fuelLevel + 0.40f);
                WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_cooking_firewood", transform.position, 0.16f, 0.85f);
                WorldPersistenceManager.Instance?.MarkDirty();
                OnHearthChanged?.Invoke(this);
                message = CookingState.L("cooking.hearth.fueled_log",
                    "Added Dry Scrub Fuelwood to the hearth embers (Fuel: {0}%).",
                    Mathf.RoundToInt(fuelLevel * 100f));
                return true;
            }

            message = CookingState.L("cooking.hearth.need_fuel",
                "You need Split Firewood or Dry Fuelwood (press [F] after buying or chopping in Agasthyamalai).");
            return false;
        }

        public bool TryStartCooking(out string message)
        {
            CookingContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            RecipeData recipe = GameDataCatalog.GetRecipe(ActiveRecipeId);
            CookingDishDefinition dish = CookingCatalog.GetDishByRecipe(ActiveRecipeId);

            if (inv == null || recipe == null || dish == null)
            {
                message = string.Empty;
                return false;
            }

            if (stage != CookingHearthStage.Idle)
            {
                message = CookingState.L("cooking.hearth.busy", "A pot is already on the hearth fire.");
                return false;
            }

            if (fuelLevel < dish.requiredFuel)
            {
                message = CookingState.L("cooking.hearth.low_fuel",
                    "The hearth fire is too low ({0}%). Press [F] to add firewood before cooking.",
                    Mathf.RoundToInt(fuelLevel * 100f));
                return false;
            }

            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            bool raining = weather == WeatherType.LightRain || weather == WeatherType.HeavyRain || weather == WeatherType.Thunderstorm;
            if (raining && !shelterCovered)
            {
                message = CookingState.L("cooking.hearth.rain_doused",
                    "Monsoon rain is dousing the open hearth! Press [Q] to pull the thatched rain hood closed.");
                return false;
            }

            // Validate & consume all required ingredients (combining farm, livestock, fishery & prepared bases)
            if (recipe.ingredients == null || recipe.ingredients.Count == 0)
            {
                message = string.Empty;
                return false;
            }

            for (int i = 0; i < recipe.ingredients.Count; i++)
            {
                var req = recipe.ingredients[i];
                if (req.item == null || req.count <= 0 || !inv.HasItem(req.item, req.count))
                {
                    message = CookingState.L("cooking.hearth.missing_ingredients",
                        "Missing ingredients for {0}. Prepare bases or gather farm, dairy & fishery produce.",
                        CookingState.LocalizeName(recipe.titleEn, recipe.titleTa));
                    return false;
                }
            }

            // Determine baseline quality from ingredient preparation batches + spices
            int qualityScore = 1; // Home default
            for (int i = 0; i < recipe.ingredients.Count; i++)
            {
                var req = recipe.ingredients[i];
                if (CookingContent.IsPreparedBase(req.item.itemId))
                {
                    CookingState.ConsumeCarriedBatch(req.item.itemId, out CulinaryQuality prepQ, out _);
                    if (prepQ == CulinaryQuality.Masterwork) qualityScore++;
                    else if (prepQ == CulinaryQuality.Simple) qualityScore--;
                }
                inv.RemoveItem(req.item, req.count);
            }

            if (inv.HasItemById(ArtisanContent.MortarPestle, 1))
            {
                qualityScore++;
            }

            fuelLevel = Mathf.Clamp01(fuelLevel - dish.requiredFuel);
            stage = CookingHearthStage.Cooking;
            activeBatchCount = Mathf.Max(1, recipe.resultCount);
            cookProgress = 0f;
            simmerOvercookHours = 0f;
            tendedScore = qualityScore >= 2 ? 1 : 0;
            pendingQuality = qualityScore >= 2 ? CulinaryQuality.Masterwork : CulinaryQuality.Home;

            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_cooking_simmer", transform.position, 0.16f, 0.9f);
            PlayerVitalsManager.Instance?.SpendWorkEnergy(3.5f);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnHearthChanged?.Invoke(this);

            message = CookingState.L("cooking.hearth.started",
                "Lit the earthen pot for {0}. Simmering over wood embers—tend the pot cleanly!",
                CookingState.LocalizeName(recipe.titleEn, recipe.titleTa));
            return true;
        }

        public bool TryTendHearth(out string message)
        {
            if (stage != CookingHearthStage.Cooking)
            {
                message = string.Empty;
                return false;
            }

            tendedScore++;
            cookProgress = Mathf.Clamp01(cookProgress + 0.18f);
            if (tendedScore >= 2) pendingQuality = CulinaryQuality.Masterwork;

            if (cookProgress >= 1.0f)
            {
                stage = CookingHearthStage.Ready;
                simmerOvercookHours = 0f;
            }

            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_cooking_simmer", transform.position, 0.16f, 0.85f);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnHearthChanged?.Invoke(this);

            message = stage == CookingHearthStage.Ready
                ? CookingState.L("cooking.hearth.tended_ready",
                    "Aromatic steam rises—{0} ({1}) is ready to serve! Press [E] to collect.",
                    ResolveActiveDishName(), CookingState.LocalizedQuality(pendingQuality))
                : CookingState.L("cooking.hearth.tended",
                    "Stirred gently & fanned embers ({0}%, Quality: {1}).",
                    Mathf.RoundToInt(cookProgress * 100f), CookingState.LocalizedQuality(pendingQuality));
            return true;
        }

        public bool TryServeDish(out string message)
        {
            CookingContent.EnsureInitialized();
            if (stage != CookingHearthStage.Ready || activeBatchCount <= 0)
            {
                message = string.Empty;
                return false;
            }

            RecipeData recipe = GameDataCatalog.GetRecipe(ActiveRecipeId);
            var inv = InventoryManager.Instance;
            if (recipe == null || recipe.resultItem == null || inv == null)
            {
                message = string.Empty;
                return false;
            }

            if (!inv.TryAddItem(recipe.resultItem, activeBatchCount, InventoryManager.ItemGrantSource.Crafted, out int added) || added <= 0)
            {
                message = CookingState.L("cooking.inventory_full", "Your satchel cannot hold any more weight or slots.");
                return false;
            }

            CookingState.RecordPreparedOrCookedBatch(recipe.resultItem.itemId, pendingQuality, added, 1.0f);
            CraftingHistory.Record(recipe.recipeId);
            GameplayEventBus.ReportCraftCompleted(recipe.recipeId);

            activeBatchCount -= added;
            if (activeBatchCount <= 0)
            {
                activeBatchCount = 0;
                stage = CookingHearthStage.Idle;
                cookProgress = 0f;
                simmerOvercookHours = 0f;
                tendedScore = 0;
            }

            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_cooking_simmer", transform.position, 0.16f, 0.92f);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnHearthChanged?.Invoke(this);

            message = CookingState.L("cooking.hearth.served",
                "Served {0} x{1} ({2}) hot off the clay hearth!",
                CookingState.LocalizeItemName(recipe.resultItem, recipe.resultItem.itemId),
                added,
                CookingState.LocalizedQuality(pendingQuality));
            return true;
        }

        public bool TryClearBurnedPot(out string message)
        {
            if (stage != CookingHearthStage.Burned)
            {
                message = string.Empty;
                return false;
            }

            stage = CookingHearthStage.Idle;
            activeBatchCount = 0;
            cookProgress = 0f;
            simmerOvercookHours = 0f;
            tendedScore = 0;

            var inv = InventoryManager.Instance;
            ItemData compost = GameDataCatalog.GetItem(FarmContent.FertilizerCompost);
            if (inv != null && compost != null)
            {
                inv.TryAddItem(compost, 1, InventoryManager.ItemGrantSource.Crafted, out _);
            }

            WorldPersistenceManager.Instance?.MarkDirty();
            OnHearthChanged?.Invoke(this);
            message = CookingState.L("cooking.hearth.cleared_burned",
                "Scraped the scorched pot ash cleanly and salvaged +1 Field Compost.");
            return true;
        }

        private void Update()
        {
            // Strict minimal live simmer update ONLY when a dish is actively cooking on fire
            if (stage != CookingHearthStage.Cooking) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            var dish = CookingCatalog.GetDishByRecipe(ActiveRecipeId);
            float simSeconds = dish != null ? Mathf.Max(4f, dish.realSimmerSeconds) : 8f;

            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            bool rainingUncovered = !shelterCovered && (weather == WeatherType.LightRain || weather == WeatherType.HeavyRain || weather == WeatherType.Thunderstorm);
            if (rainingUncovered) return; // Rain stalls uncovered pot simmer

            cookProgress = Mathf.Clamp01(cookProgress + dt / simSeconds);
            if (cookProgress >= 1.0f)
            {
                stage = CookingHearthStage.Ready;
                simmerOvercookHours = 0f;
                WorldPersistenceManager.Instance?.MarkDirty();
                OnHearthChanged?.Invoke(this);
                return;
            }

            hudBroadcastTimer += dt;
            if (hudBroadcastTimer >= 0.35f)
            {
                hudBroadcastTimer = 0f;
                OnHearthChanged?.Invoke(this);
            }
        }

        /// <summary>
        /// Advances simmering &amp; overcook checks across persistent in-game hours (TimeOfDay / Sleep / Travel).
        /// </summary>
        public void AdvanceSimulationHours(float inGameHours, WeatherType weather)
        {
            if (inGameHours <= 0f) return;
            if (stage == CookingHearthStage.Idle || stage == CookingHearthStage.Burned) return;

            bool rainingUncovered = !shelterCovered && (weather == WeatherType.LightRain || weather == WeatherType.HeavyRain || weather == WeatherType.Thunderstorm);
            var dish = CookingCatalog.GetDishByRecipe(ActiveRecipeId);
            float requiredHours = dish != null ? Mathf.Max(0.20f, dish.cookHours) : 0.45f;

            if (stage == CookingHearthStage.Cooking)
            {
                if (rainingUncovered)
                {
                    pendingQuality = CulinaryQuality.Simple;
                    OnHearthChanged?.Invoke(this);
                    return;
                }

                float remainingHoursToDone = (1f - cookProgress) * requiredHours;
                if (inGameHours >= remainingHoursToDone)
                {
                    cookProgress = 1.0f;
                    stage = CookingHearthStage.Ready;
                    float excess = inGameHours - remainingHoursToDone;
                    ApplyReadyOvercook(excess);
                }
                else
                {
                    cookProgress = Mathf.Clamp01(cookProgress + inGameHours / requiredHours);
                }
                OnHearthChanged?.Invoke(this);
                return;
            }

            if (stage == CookingHearthStage.Ready)
            {
                ApplyReadyOvercook(inGameHours);
                OnHearthChanged?.Invoke(this);
            }
        }

        private void ApplyReadyOvercook(float extraHours)
        {
            if (extraHours <= 0f) return;
            simmerOvercookHours += extraHours;
            // Leaving food unattended on hot coals >3 hours degrades quality; >6 hours burns
            if (simmerOvercookHours >= 6.0f)
            {
                stage = CookingHearthStage.Burned;
                pendingQuality = CulinaryQuality.Simple;
            }
            else if (simmerOvercookHours >= 2.5f && pendingQuality > CulinaryQuality.Simple)
            {
                pendingQuality = CulinaryQuality.Simple;
            }
        }

        /// <summary>
        /// Phase 6 occupational Cook routine: closes rain hood if raining, tends hearth embers safely
        /// when idle (never confiscating an active player cooking pot), and yields a regional dish
        /// into the cook's bounded shop/wallet.
        /// </summary>
        public bool NPCPerformCookingWork(WeatherType weather, string npcPreferredDishId, out string producedItemId, out int producedQty)
        {
            CookingContent.EnsureInitialized();
            producedItemId = string.Empty;
            producedQty = 0;

            bool raining = weather == WeatherType.LightRain || weather == WeatherType.HeavyRain || weather == WeatherType.Thunderstorm;
            bool acted = false;
            if (raining && !shelterCovered)
            {
                shelterCovered = true;
                acted = true;
            }

            if (stage == CookingHearthStage.Idle)
            {
                if (fuelLevel < 0.30f)
                {
                    fuelLevel = Mathf.Clamp01(fuelLevel + 0.30f);
                    acted = true;
                }

                string dishId = !string.IsNullOrEmpty(npcPreferredDishId) ? npcPreferredDishId : string.Empty;
                if (string.IsNullOrEmpty(dishId))
                {
                    RecipeData r = GameDataCatalog.GetRecipe(ActiveRecipeId);
                    dishId = r != null && r.resultItem != null ? r.resultItem.itemId : CookingContent.DishIdliSambar;
                }

                if ((!raining || shelterCovered) && fuelLevel >= 0.25f)
                {
                    fuelLevel = Mathf.Clamp01(fuelLevel - 0.15f);
                    producedItemId = dishId;
                    producedQty = 1;
                    acted = true;
                }
            }

            if (acted)
            {
                OnHearthChanged?.Invoke(this);
            }
            return acted;
        }

        private string ResolveActiveDishName()
        {
            var r = GameDataCatalog.GetRecipe(ActiveRecipeId);
            return r != null ? CookingState.LocalizeName(r.titleEn, r.titleTa) : ActiveRecipeId;
        }

        private static void Notify(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            HUDManager.Instance?.ShowNotification(message, 3.5f);
        }
    }
}
