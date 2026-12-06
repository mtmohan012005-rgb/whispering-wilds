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
    /// <summary>
    /// Dual-mode Phase 1F artisan station:
    /// - <see cref="StationMode.ImmediateBench"/>: crafts commissions via <see cref="CraftingManager"/> ([E] craft, [Q] cycle recipe, [F] tool care).
    /// - <see cref="StationMode.TimedCuringStation"/>: cures pressed Athangudi tiles / oiled relief slabs / steeped Kadambam petals
    ///   strictly over persistent in-game time (zero instant skips) with monsoon shelter toggle ([Q]).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArtisanStationInteractable : MonoBehaviour, IInteractable
    {
        public enum StationMode
        {
            ImmediateBench = 0,
            TimedCuringStation = 1
        }

        [SerializeField] private StationMode mode = StationMode.ImmediateBench;
        [SerializeField] private string stationId = "";
        [SerializeField] private string regionId = "";
        [SerializeField] private ArtisanOccupationKind occupation = ArtisanOccupationKind.StoneCarver;
        [SerializeField] private string[] recipeIds = Array.Empty<string>();
        [SerializeField] private int selectedRecipeIndex = 0;

        // Timed curing state
        [SerializeField] private int activeBatchCount = 0;
        [SerializeField] private float curingProgress = 0f;
        [SerializeField] private int readyOutputCount = 0;
        [SerializeField] private bool shelterCovered = true;

        public StationMode Mode => mode;
        public string StationId => stationId;
        public string RegionId => regionId;
        public ArtisanOccupationKind Occupation => occupation;
        public int ActiveBatchCount => activeBatchCount;
        public float CuringProgress => curingProgress;
        public int ReadyOutputCount => readyOutputCount;
        public bool ShelterCovered => shelterCovered;

        public event Action<ArtisanStationInteractable> OnStationChanged;

        public void ConfigureBench(string id, string region, ArtisanOccupationKind kind, params string[] recipes)
        {
            mode = StationMode.ImmediateBench;
            stationId = id;
            regionId = ArtisanCatalog.NormalizeRegionId(region);
            occupation = kind;
            recipeIds = recipes ?? Array.Empty<string>();
            selectedRecipeIndex = 0;
        }

        public void ConfigureCuring(string id, string region)
        {
            mode = StationMode.TimedCuringStation;
            stationId = id;
            regionId = ArtisanCatalog.NormalizeRegionId(region);
            var def = ArtisanCatalog.GetCuringStation(id);
            if (def != null) occupation = def.occupation;
            shelterCovered = true;
        }

        public string ActiveRecipeId =>
            (recipeIds != null && recipeIds.Length > 0)
                ? recipeIds[Mathf.Clamp(selectedRecipeIndex, 0, recipeIds.Length - 1)]
                : string.Empty;

        public string InteractionPrompt
        {
            get
            {
                ArtisanContent.EnsureInitialized();
                if (mode == StationMode.ImmediateBench)
                {
                    RecipeData recipe = GameDataCatalog.GetRecipe(ActiveRecipeId);
                    string rTitle = recipe != null
                        ? ArtisanState.LocalizeName(recipe.titleEn, recipe.titleTa)
                        : ArtisanState.L("artisan.bench.default", "Craft Workpiece");
                    return ArtisanState.L("artisan.bench.prompt", "[E] {0} | [Q] Switch Pattern", rTitle);
                }

                var def = ArtisanCatalog.GetCuringStation(stationId);
                string sName = def != null ? ArtisanState.LocalizeName(def.displayNameEn, def.displayNameTa) : gameObject.name;
                string shelterTag = shelterCovered
                    ? ArtisanState.L("artisan.curing.covered", "Tarp Closed")
                    : ArtisanState.L("artisan.curing.open", "Open Air");

                if (readyOutputCount > 0)
                {
                    return ArtisanState.L("artisan.curing.ready_prompt",
                        "[E] Collect {0} finished ({1}) | [Q] {2}",
                        readyOutputCount, sName, shelterTag);
                }
                if (activeBatchCount > 0)
                {
                    return ArtisanState.L("artisan.curing.progress_prompt",
                        "{0}: Curing x{1} ({2}%) | [Q] {3}",
                        sName, activeBatchCount, Mathf.RoundToInt(curingProgress * 100f), shelterTag);
                }

                return ArtisanState.L("artisan.curing.load_prompt",
                    "[E] Load batch into {0} | [Q] {1}",
                    sName, shelterTag);
            }
        }

        public InteractionType Type => InteractionType.Open;

        public bool CanInteract(PlayerInteractor interactor) =>
            !string.IsNullOrEmpty(stationId) && InventoryManager.Instance != null;

        public void OnFocusEnter()
        {
            ArtisanStatusHUD.Instance?.SetFocusedStation(this);
        }

        public void OnFocusExit()
        {
            ArtisanStatusHUD.Instance?.ClearFocusedStation(this);
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;

            string msg;
            if (mode == StationMode.ImmediateBench) TryCraftActiveRecipe(out msg);
            else TryUseCuringStation(out msg);

            Notify(msg);
        }

        public bool CycleRecipe(out string message)
        {
            if (mode != StationMode.ImmediateBench || recipeIds == null || recipeIds.Length == 0)
            {
                return ToggleShelter(out message);
            }

            ArtisanContent.EnsureInitialized();
            selectedRecipeIndex = (selectedRecipeIndex + 1) % recipeIds.Length;
            RecipeData recipe = GameDataCatalog.GetRecipe(ActiveRecipeId);
            string title = recipe != null ? ArtisanState.LocalizeName(recipe.titleEn, recipe.titleTa) : ActiveRecipeId;
            message = ArtisanState.L("artisan.bench.switched", "Selected craft pattern: {0}.", title);
            OnStationChanged?.Invoke(this);
            return true;
        }

        public bool ToggleShelter(out string message)
        {
            shelterCovered = !shelterCovered;
            WorldPersistenceManager.Instance?.MarkDirty();
            OnStationChanged?.Invoke(this);
            message = shelterCovered
                ? ArtisanState.L("artisan.curing.tarp_on", "Spread protective shade tarp over the curing station.")
                : ArtisanState.L("artisan.curing.tarp_off", "Rolled back protective tarp for open air flow.");
            return true;
        }

        public bool TryCraftActiveRecipe(out string message)
        {
            ArtisanContent.EnsureInitialized();
            RecipeData recipe = GameDataCatalog.GetRecipe(ActiveRecipeId);
            if (recipe == null || CraftingManager.Instance == null || InventoryManager.Instance == null)
            {
                message = string.Empty;
                return false;
            }

            if (occupation == ArtisanOccupationKind.StoneCarver && ArtisanState.GetToolCondition(occupation) < 0.20f)
            {
                message = ArtisanState.L("artisan.care.chisel_dull",
                    "Your chisel edge is dull ({0}%). Press [F] to hone on a whetstone first.",
                    Mathf.RoundToInt(ArtisanState.ChiselSharpness * 100f));
                return false;
            }

            if (!CraftingManager.Instance.CanCraft(recipe))
            {
                message = ArtisanState.L("artisan.bench.missing",
                    "Missing materials for {0}. Gather raw supplies or restock from the regional craftsperson.",
                    ArtisanState.LocalizeName(recipe.titleEn, recipe.titleTa));
                return false;
            }

            if (!CraftingManager.Instance.CraftItem(recipe))
            {
                message = string.Empty;
                return false;
            }

            string sfxKey = occupation switch
            {
                ArtisanOccupationKind.StoneCarver => "sfx_stone_carve",
                ArtisanOccupationKind.ChettinadTile => "sfx_tile_craft",
                ArtisanOccupationKind.MaduraiGarland => "sfx_flower_gather",
                _ => "sfx_tile_craft"
            };
            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX(sfxKey, transform.position, 0.16f, 0.9f);

            ArtisanState.ConsumeToolWear(occupation, 0.08f);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnStationChanged?.Invoke(this);

            message = ArtisanState.L("artisan.bench.crafted",
                "Crafted {0}!",
                ArtisanState.LocalizeName(recipe.titleEn, recipe.titleTa));
            return true;
        }

        public bool TryUseCuringStation(out string message)
        {
            ArtisanContent.EnsureInitialized();
            var def = ArtisanCatalog.GetCuringStation(stationId);
            var inv = InventoryManager.Instance;
            if (def == null || inv == null)
            {
                message = string.Empty;
                return false;
            }

            // 1. Collect ready finished pieces first
            if (readyOutputCount > 0)
            {
                ItemData outItem = GameDataCatalog.GetItem(def.outputItemId);
                if (outItem == null)
                {
                    message = string.Empty;
                    return false;
                }

                if (!inv.TryAddItem(outItem, readyOutputCount, InventoryManager.ItemGrantSource.Crafted, out int added) || added <= 0)
                {
                    message = ArtisanState.L("artisan.inventory_full", "Your carry satchel is full. Store or sell crafted goods first.");
                    return false;
                }

                readyOutputCount -= added;
                WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_tile_craft", transform.position, 0.16f, 0.85f);
                WorldPersistenceManager.Instance?.MarkDirty();
                OnStationChanged?.Invoke(this);

                message = ArtisanState.L("artisan.curing.collected",
                    "Collected {0} x{1} from {2}.",
                    ArtisanState.LocalizeItemName(outItem, def.outputItemId),
                    added,
                    ArtisanState.LocalizeName(def.displayNameEn, def.displayNameTa));
                return true;
            }

            // 2. If active batch is still curing, show accurate progress (zero instant completion)
            if (activeBatchCount > 0)
            {
                message = ArtisanState.L("artisan.curing.still_curing",
                    "{0}: batch x{1} is {2}% cured. Let game hours pass naturally.",
                    ArtisanState.LocalizeName(def.displayNameEn, def.displayNameTa),
                    activeBatchCount,
                    Mathf.RoundToInt(curingProgress * 100f));
                return false;
            }

            // 3. Load wet/unseasoned pieces from inventory
            ItemData inItem = GameDataCatalog.GetItem(def.inputItemId);
            int owned = inItem != null ? inv.GetItemCountById(def.inputItemId) : 0;
            if (inItem == null || owned <= 0)
            {
                message = ArtisanState.L("artisan.curing.need_input",
                    "Prepare {0} at the workbench first before curing.",
                    ArtisanState.LocalizeItemName(inItem, def.inputItemId));
                return false;
            }

            int batch = Mathf.Min(3, owned);
            inv.RemoveItem(inItem, batch);
            activeBatchCount = batch;
            curingProgress = 0f;

            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_tile_craft", transform.position, 0.16f, 0.85f);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnStationChanged?.Invoke(this);

            message = ArtisanState.L("artisan.curing.loaded",
                "Placed {0} x{1} into {2} to cure over time.",
                ArtisanState.LocalizeItemName(inItem, def.inputItemId),
                batch,
                ArtisanState.LocalizeName(def.displayNameEn, def.displayNameTa));
            return true;
        }

        /// <summary>
        /// Phase 6 occupational CraftWorker/Artisan routine:
        /// closes protective curing tarp during rain/storms, helps cure/collect village batches,
        /// or shapes 1 regional craft piece when working at a workbench.
        /// </summary>
        public bool NPCPerformArtisanWork(WeatherType weather, out string producedItemId, out int producedQty)
        {
            ArtisanContent.EnsureInitialized();
            producedItemId = string.Empty;
            producedQty = 0;

            bool rain = ArtisanState.IsRainWeather(weather);
            if (mode == StationMode.TimedCuringStation)
            {
                var def = ArtisanCatalog.GetCuringStation(stationId);
                bool acted = false;
                if (rain && !shelterCovered)
                {
                    shelterCovered = true;
                    acted = true;
                }
                if (readyOutputCount > 0 && def != null)
                {
                    int take = Mathf.Min(readyOutputCount, 1);
                    readyOutputCount -= take;
                    producedItemId = def.outputItemId;
                    producedQty = take;
                    acted = true;
                }
                else if (activeBatchCount > 0 && def != null && (!rain || shelterCovered))
                {
                    curingProgress = Mathf.Clamp01(curingProgress + 0.18f);
                    if (curingProgress >= 1.0f)
                    {
                        readyOutputCount += activeBatchCount;
                        activeBatchCount = 0;
                        curingProgress = 0f;
                    }
                    acted = true;
                }
                if (acted) OnStationChanged?.Invoke(this);
                return acted;
            }

            // ImmediateBench: shape 1 regional craft output if recipe exists
            RecipeData recipe = GameDataCatalog.GetRecipe(ActiveRecipeId);
            if (recipe != null && recipe.resultItem != null)
            {
                producedItemId = recipe.resultItem.itemId;
                producedQty = 1;
                OnStationChanged?.Invoke(this);
                return true;
            }

            return false;
        }

        public void AdvanceDailySimulation(float daysElapsed, TamilNaduSeason season, WeatherType weather)
        {
            if (mode != StationMode.TimedCuringStation || daysElapsed <= 0f || activeBatchCount <= 0) return;

            var def = ArtisanCatalog.GetCuringStation(stationId);
            if (def == null) return;

            float weatherMult = 1.0f;
            if (def.weatherSensitive && ArtisanState.IsRainWeather(weather) && !shelterCovered)
            {
                // Uncovered wet rain delays mortar/oil seasoning heavily
                weatherMult = 0.15f;
            }
            else if (season == TamilNaduSeason.Summer && shelterCovered)
            {
                weatherMult = 1.15f;
            }

            float required = Mathf.Max(0.1f, def.requiredDays);
            curingProgress += (daysElapsed / required) * weatherMult;
            if (curingProgress >= 1.0f)
            {
                readyOutputCount += activeBatchCount;
                activeBatchCount = 0;
                curingProgress = 0f;
            }

            OnStationChanged?.Invoke(this);
        }

        public SavedArtisanCuringState ExportSaveState()
        {
            return new SavedArtisanCuringState
            {
                stationId = stationId,
                regionId = regionId,
                activeBatchCount = activeBatchCount,
                curingProgress = curingProgress,
                readyOutputCount = readyOutputCount,
                shelterCovered = shelterCovered
            };
        }

        public void RestoreState(SavedArtisanCuringState state)
        {
            if (state == null) return;
            activeBatchCount = Mathf.Max(0, state.activeBatchCount);
            curingProgress = Mathf.Clamp01(state.curingProgress);
            readyOutputCount = Mathf.Max(0, state.readyOutputCount);
            shelterCovered = state.shelterCovered;
            OnStationChanged?.Invoke(this);
        }

        private static void Notify(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            var hud = HUDManager.Instance;
            if (hud != null) hud.ShowNotification(message);
            else Debug.Log("[ArtisanStation] " + message);
        }
    }
}
