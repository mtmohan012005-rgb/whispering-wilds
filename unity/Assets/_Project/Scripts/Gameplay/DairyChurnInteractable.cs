using System;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Persistence;
using WhisperingWilds.Player;
using WhisperingWilds.UI;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Interactive Thanjavur cattle-shed dairy churn &amp; compost vat.
    /// Processes raw milk/butter/manure into curd, butter, clarified ghee, and Field Compost via <see cref="CraftingManager"/>.
    /// [Q] cycles recipe; [E] churns selected recipe.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DairyChurnInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string selectedRecipeId = LivestockContent.RecipeFermentCurd;

        public string SelectedRecipeId => selectedRecipeId;

        public static event Action<DairyChurnInteractable> OnChurnUpdated;

        public string InteractionPrompt
        {
            get
            {
                LivestockContent.EnsureInitialized();
                var recipe = GameDataCatalog.GetRecipe(selectedRecipeId);
                return LivestockState.L("livestock.churn.prompt", "Dairy Churn: {0} ([Q] switch)", LocalizeTitle(recipe));
            }
        }

        public InteractionType Type => InteractionType.Open;

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnFocusEnter()
        {
            LivestockStatusHUD.EnsureAttachedToHUDCanvas()?.SetFocusedChurn(this);
        }

        public void OnFocusExit()
        {
            LivestockStatusHUD.Instance?.ClearFocusedChurn(this);
        }

        private void Awake()
        {
            LivestockContent.EnsureInitialized();
            if (string.IsNullOrEmpty(selectedRecipeId))
            {
                selectedRecipeId = LivestockContent.RecipeFermentCurd;
            }
        }

        public void Interact(PlayerInteractor interactor)
        {
            TryChurnSelectedRecipe(out string msg);
            Notify(msg);
        }

        public bool CycleRecipe(out string message)
        {
            LivestockContent.EnsureInitialized();
            var recipes = LivestockContent.GetOrderedDairyRecipeIds();
            var inv = InventoryManager.Instance;
            var craftable = new System.Collections.Generic.List<string>();

            if (inv != null)
            {
                for (int i = 0; i < recipes.Count; i++)
                {
                    var rec = GameDataCatalog.GetRecipe(recipes[i]);
                    if (rec != null && HasIngredients(inv, rec))
                    {
                        craftable.Add(recipes[i]);
                    }
                }
            }

            var pool = craftable.Count > 0 ? craftable : recipes;
            int idx = -1;
            for (int i = 0; i < pool.Count; i++)
            {
                if (string.Equals(pool[i], selectedRecipeId, StringComparison.OrdinalIgnoreCase))
                {
                    idx = i;
                    break;
                }
            }

            selectedRecipeId = pool[(idx + 1) % pool.Count];
            var selected = GameDataCatalog.GetRecipe(selectedRecipeId);
            message = LivestockState.L("livestock.churn.cycled", "Dairy vat set to: {0}", LocalizeTitle(selected));
            OnChurnUpdated?.Invoke(this);
            LivestockStatusHUD.Instance?.RefreshHUD();
            return true;
        }

        public bool TryChurnSelectedRecipe(out string message)
        {
            LivestockContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            if (inv == null)
            {
                message = string.Empty;
                return false;
            }

            var recipe = GameDataCatalog.GetRecipe(selectedRecipeId);
            if (recipe == null || !HasIngredients(inv, recipe))
            {
                var all = LivestockContent.GetOrderedDairyRecipeIds();
                for (int i = 0; i < all.Count; i++)
                {
                    var cand = GameDataCatalog.GetRecipe(all[i]);
                    if (cand != null && HasIngredients(inv, cand))
                    {
                        selectedRecipeId = all[i];
                        recipe = cand;
                        break;
                    }
                }
            }

            if (recipe == null || !HasIngredients(inv, recipe))
            {
                message = LivestockState.L("livestock.churn.need_materials", "Need matching fresh milk, churned butter, or shed manure + fodder to process here.");
                OnChurnUpdated?.Invoke(this);
                LivestockStatusHUD.Instance?.RefreshHUD();
                return false;
            }

            bool crafted = CraftingManager.Instance != null
                ? CraftingManager.Instance.CraftById(recipe.recipeId)
                : CraftFallback(inv, recipe);

            if (!crafted)
            {
                message = LivestockState.L("livestock.bag_full", "Pack is full — store or sell goods first.");
                return false;
            }

            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_livestock_care", transform.position, 0.2f, 0.88f);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnChurnUpdated?.Invoke(this);
            LivestockStatusHUD.Instance?.RefreshHUD();

            string resultName = LivestockState.LocalizeItemName(recipe.resultItem, recipe.titleEn);
            message = LivestockState.L("livestock.churn.crafted", "Prepared {0}x {1} at the dairy vat.", recipe.resultCount, resultName);
            return true;
        }

        private static bool HasIngredients(InventoryManager inv, RecipeData recipe)
        {
            if (inv == null || recipe == null || recipe.ingredients == null) return false;
            for (int i = 0; i < recipe.ingredients.Count; i++)
            {
                var req = recipe.ingredients[i];
                if (req.item == null || req.count <= 0) return false;
                if (!inv.HasItem(req.item, req.count)) return false;
            }
            return true;
        }

        private static bool CraftFallback(InventoryManager inv, RecipeData recipe)
        {
            if (!HasIngredients(inv, recipe) || recipe.resultItem == null) return false;
            for (int i = 0; i < recipe.ingredients.Count; i++)
            {
                inv.RemoveItem(recipe.ingredients[i].item, recipe.ingredients[i].count);
            }
            CraftingHistory.Record(recipe.recipeId);
            inv.AddItem(recipe.resultItem, recipe.resultCount, InventoryManager.ItemGrantSource.Crafted);
            return true;
        }

        private static string LocalizeTitle(RecipeData recipe)
        {
            if (recipe == null) return string.Empty;
            var lm = LocalizationManager.Instance;
            bool tamil = lm != null && lm.CurrentLanguage == Language.Tamil;
            return tamil && !string.IsNullOrEmpty(recipe.titleTa) ? recipe.titleTa : recipe.titleEn;
        }

        private static void Notify(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            var hud = HUDManager.Instance;
            if (hud != null) hud.ShowNotification(message);
            else Debug.Log("[DairyChurn] " + message);
        }
    }
}
