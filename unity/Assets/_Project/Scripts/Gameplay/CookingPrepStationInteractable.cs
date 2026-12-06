using System;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Inventory;
using WhisperingWilds.Persistence;
using WhisperingWilds.Player;
using WhisperingWilds.UI;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Interactive Ammikallu &amp; Kitchen Preparation Table:
    /// Players wash vegetables/grains, peel/cut, stone-grind batter/masala, and mix ingredients
    /// step-by-step before cooking on a clay hearth. Holding an Artisan-carved
    /// <see cref="ArtisanContent.MortarPestle"/> boosts prepared base quality toward Masterwork.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CookingPrepStationInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prepId = "";
        [SerializeField] private string regionId = "";
        [SerializeField] private string[] prepRecipeIds =
        {
            CookingContent.RecipePrepBatter,
            CookingContent.RecipePrepVeg,
            CookingContent.RecipePrepMasala,
            CookingContent.RecipePrepSeafood
        };
        [SerializeField] private int selectedIndex = 0;
        [SerializeField] private int stepProgress = 0; // 0: Ready to Wash/Start -> 1 -> 2 -> 3 (collect)
        [SerializeField] private int readyBatchCount = 0;
        [SerializeField] private float cleanliness = 1.0f;

        public string PrepId => prepId;
        public string RegionId => regionId;
        public int StepProgress => stepProgress;
        public int ReadyBatchCount => readyBatchCount;
        public float Cleanliness => cleanliness;

        public string ActiveRecipeId =>
            prepRecipeIds != null && prepRecipeIds.Length > 0
                ? prepRecipeIds[Mathf.Clamp(selectedIndex, 0, prepRecipeIds.Length - 1)]
                : CookingContent.RecipePrepBatter;

        public event Action<CookingPrepStationInteractable> OnPrepChanged;

        public void ConfigureForBootstrap(string id, string region, params string[] customRecipes)
        {
            prepId = id;
            regionId = CookingCatalog.NormalizeRegionId(region);
            if (customRecipes != null && customRecipes.Length > 0)
            {
                prepRecipeIds = customRecipes;
            }
            selectedIndex = 0;
        }

        public SavedCookingPrepState ExportSaveState() => new SavedCookingPrepState
        {
            prepId = prepId,
            regionId = regionId,
            selectedRecipeId = ActiveRecipeId,
            stepProgress = stepProgress,
            readyBatchCount = readyBatchCount,
            cleanliness = cleanliness
        };

        public void RestoreState(SavedCookingPrepState state)
        {
            if (state == null) return;
            if (!string.IsNullOrEmpty(state.selectedRecipeId) && prepRecipeIds != null)
            {
                for (int i = 0; i < prepRecipeIds.Length; i++)
                {
                    if (string.Equals(prepRecipeIds[i], state.selectedRecipeId, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedIndex = i;
                        break;
                    }
                }
            }
            stepProgress = Mathf.Clamp(state.stepProgress, 0, 2);
            readyBatchCount = Mathf.Max(0, state.readyBatchCount);
            cleanliness = state.cleanliness <= 0f ? 1.0f : Mathf.Clamp01(state.cleanliness);
            OnPrepChanged?.Invoke(this);
        }

        public string InteractionPrompt
        {
            get
            {
                CookingContent.EnsureInitialized();
                var def = CookingCatalog.GetPrep(ActiveRecipeId);
                string prepTitle = def != null
                    ? CookingState.LocalizeName(def.titleEn, def.titleTa)
                    : ActiveRecipeId;

                if (readyBatchCount > 0)
                {
                    return CookingState.L("cooking.prep.prompt_collect",
                        "[E] Collect Prepared {0} (x{1}) | [Q] Switch Prep",
                        prepTitle, readyBatchCount);
                }

                if (stepProgress == 1 && def != null)
                {
                    return CookingState.L("cooking.prep.prompt_step2",
                        "[E] {0} | [F] Rinse Stone",
                        CookingState.LocalizeName(def.step2En, def.step2Ta));
                }

                if (stepProgress == 2 && def != null)
                {
                    return CookingState.L("cooking.prep.prompt_step3",
                        "[E] {0} | [F] Rinse Stone",
                        CookingState.LocalizeName(def.step3En, def.step3Ta));
                }

                return CookingState.L("cooking.prep.prompt_start",
                    "[E] Prep {0} (Wash & Soak) | [Q] Switch | [F] Wash Stone",
                    prepTitle);
            }
        }

        public InteractionType Type => InteractionType.Open;

        public bool CanInteract(PlayerInteractor interactor) =>
            !string.IsNullOrEmpty(prepId) && InventoryManager.Instance != null;

        public void OnFocusEnter()
        {
            CookingStatusHUD.Instance?.SetFocusedPrep(this);
        }

        public void OnFocusExit()
        {
            CookingStatusHUD.Instance?.ClearFocusedPrep(this);
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            AdvancePreparationStep(out string msg);
            Notify(msg);
        }

        public bool CyclePrepRecipe(out string message)
        {
            CookingContent.EnsureInitialized();
            if (stepProgress > 0 || readyBatchCount > 0)
            {
                message = CookingState.L("cooking.prep.finish_active_first",
                    "Finish or collect the current preparation on the ammi-kallu first.");
                return false;
            }

            if (prepRecipeIds == null || prepRecipeIds.Length == 0)
            {
                message = string.Empty;
                return false;
            }

            selectedIndex = (selectedIndex + 1) % prepRecipeIds.Length;
            var def = CookingCatalog.GetPrep(ActiveRecipeId);
            string title = def != null ? CookingState.LocalizeName(def.titleEn, def.titleTa) : ActiveRecipeId;
            message = CookingState.L("cooking.prep.switched", "Selected kitchen prep: {0}.", title);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnPrepChanged?.Invoke(this);
            return true;
        }

        public bool RinseStation(out string message)
        {
            CookingContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            ItemData water = GameDataCatalog.GetItem(CookingContent.CleanPotWater);
            if (inv != null && water != null && inv.HasItem(water, 1))
            {
                inv.RemoveItem(water, 1);
                cleanliness = 1.0f;
                message = CookingState.L("cooking.prep.rinsed_water",
                    "Washed the ammi-kallu and cutting plank sparkling clean with earthen-pot water (100%).");
            }
            else
            {
                cleanliness = Mathf.Max(cleanliness, 0.72f);
                message = CookingState.L("cooking.prep.rinsed_scrub",
                    "Wiped the ammi-kallu clean ({0}%). Keep Clay-Pot Water for full sanitation.",
                    Mathf.RoundToInt(cleanliness * 100f));
            }

            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_cooking_simmer", transform.position, 0.16f, 0.8f);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnPrepChanged?.Invoke(this);
            return true;
        }

        public bool AdvancePreparationStep(out string message)
        {
            CookingContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            RecipeData recipe = GameDataCatalog.GetRecipe(ActiveRecipeId);
            CookingPrepDefinition def = CookingCatalog.GetPrep(ActiveRecipeId);

            if (inv == null || recipe == null)
            {
                message = string.Empty;
                return false;
            }

            // Collect ready batch if waiting on board
            if (readyBatchCount > 0 && recipe.resultItem != null)
            {
                if (!inv.TryAddItem(recipe.resultItem, readyBatchCount, InventoryManager.ItemGrantSource.Crafted, out int added) || added <= 0)
                {
                    message = CookingState.L("cooking.inventory_full", "Your satchel cannot hold any more weight or slots.");
                    return false;
                }

                CulinaryQuality prepQuality = ResolvePrepQuality(inv);
                CookingState.RecordPreparedOrCookedBatch(recipe.resultItem.itemId, prepQuality, added, 1.0f);

                readyBatchCount -= added;
                WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_cooking_simmer", transform.position, 0.16f, 0.85f);
                WorldPersistenceManager.Instance?.MarkDirty();
                OnPrepChanged?.Invoke(this);

                message = CookingState.L("cooking.prep.collected",
                    "Collected {0} x{1} ({2}).",
                    CookingState.LocalizeItemName(recipe.resultItem, recipe.resultItem.itemId),
                    added,
                    CookingState.LocalizedQuality(prepQuality));
                return true;
            }

            // Step 0 -> Step 1: Consume raw ingredients & start washing/soaking
            if (stepProgress == 0)
            {
                if (CraftingManager.Instance != null && !CraftingManager.Instance.CanCraft(recipe))
                {
                    message = CookingState.L("cooking.prep.missing_ingredients",
                        "Missing raw ingredients to prepare {0}. Harvest, fish, or buy dal & spices first.",
                        CookingState.LocalizeName(recipe.titleEn, recipe.titleTa));
                    return false;
                }

                if (recipe.ingredients != null)
                {
                    foreach (var req in recipe.ingredients)
                    {
                        if (req.item == null || req.count <= 0 || !inv.HasItem(req.item, req.count))
                        {
                            message = CookingState.L("cooking.prep.missing_ingredients",
                                "Missing raw ingredients to prepare {0}.",
                                CookingState.LocalizeName(recipe.titleEn, recipe.titleTa));
                            return false;
                        }
                    }

                    foreach (var req in recipe.ingredients)
                    {
                        inv.RemoveItem(req.item, req.count);
                    }
                }

                stepProgress = 1;
                PlayerVitalsManager.Instance?.SpendWorkEnergy(2.5f);
                WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_cooking_simmer", transform.position, 0.16f, 0.8f);
                WorldPersistenceManager.Instance?.MarkDirty();
                OnPrepChanged?.Invoke(this);
                message = def != null
                    ? CookingState.L("cooking.prep.step1_done", "{0} complete. Press [E] next to chop/grind.", CookingState.LocalizeName(def.step1En, def.step1Ta))
                    : "Washed ingredients. Press [E] again.";
                return true;
            }

            // Step 1 -> Step 2: Cut / Stone-grind
            if (stepProgress == 1)
            {
                stepProgress = 2;
                PlayerVitalsManager.Instance?.SpendWorkEnergy(2.5f);
                WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_cooking_simmer", transform.position, 0.16f, 0.85f);
                WorldPersistenceManager.Instance?.MarkDirty();
                OnPrepChanged?.Invoke(this);
                message = def != null
                    ? CookingState.L("cooking.prep.step2_done", "{0} complete. Press [E] to finish mixing.", CookingState.LocalizeName(def.step2En, def.step2Ta))
                    : "Ground & cut ingredients cleanly.";
                return true;
            }

            // Step 2 -> Step 3: Mix & produce prepared base (auto-collect if room, otherwise keep on board)
            stepProgress = 0;
            cleanliness = Mathf.Clamp01(cleanliness - 0.10f);
            CraftingHistory.Record(recipe.recipeId);
            GameplayEventBus.ReportCraftCompleted(recipe.recipeId);

            CulinaryQuality quality = ResolvePrepQuality(inv);
            int produceCount = Mathf.Max(1, recipe.resultCount);

            if (inv.TryAddItem(recipe.resultItem, produceCount, InventoryManager.ItemGrantSource.Crafted, out int directAdded) && directAdded > 0)
            {
                CookingState.RecordPreparedOrCookedBatch(recipe.resultItem.itemId, quality, directAdded, 1.0f);
                int leftover = produceCount - directAdded;
                if (leftover > 0) readyBatchCount += leftover;

                WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_cooking_simmer", transform.position, 0.16f, 0.9f);
                WorldPersistenceManager.Instance?.MarkDirty();
                OnPrepChanged?.Invoke(this);
                message = CookingState.L("cooking.prep.finished",
                    "Prepared {0} x{1} ({2}) cleanly!",
                    CookingState.LocalizeItemName(recipe.resultItem, recipe.resultItem.itemId),
                    directAdded,
                    CookingState.LocalizedQuality(quality));
                return true;
            }

            readyBatchCount += produceCount;
            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_cooking_simmer", transform.position, 0.16f, 0.85f);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnPrepChanged?.Invoke(this);
            message = CookingState.L("cooking.prep.board_ready",
                "Prepared {0} x{1} waiting on the board (satchel full).",
                CookingState.LocalizeItemName(recipe.resultItem, recipe.resultItem.itemId),
                readyBatchCount);
            return true;
        }

        private CulinaryQuality ResolvePrepQuality(InventoryManager inv)
        {
            bool hasCarvedAmmi = inv != null && inv.HasItemById(ArtisanContent.MortarPestle, 1);
            if (cleanliness >= 0.80f && hasCarvedAmmi) return CulinaryQuality.Masterwork;
            if (cleanliness >= 0.55f) return CulinaryQuality.Home;
            return CulinaryQuality.Simple;
        }

        private static void Notify(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            HUDManager.Instance?.ShowNotification(message, 3.2f);
        }
    }
}
