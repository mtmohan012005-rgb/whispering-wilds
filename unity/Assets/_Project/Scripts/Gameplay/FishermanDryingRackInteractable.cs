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
    /// Interactive Pichavaram dock drying & brining rack that cures fresh catch with sea salt
    /// into traditional sun-dried karuvadu via <see cref="CraftingManager"/>.
    /// [Q] cycles drying recipes; [E] cures the selected seafood batch; [F] baits/mends tackle.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FishermanDryingRackInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string selectedRecipeId = FishermanContent.RecipeDryMullet;

        public string SelectedRecipeId => selectedRecipeId;

        public static event Action<FishermanDryingRackInteractable> OnRackUpdated;

        public string InteractionPrompt
        {
            get
            {
                FishermanContent.EnsureInitialized();
                var recipe = GameDataCatalog.GetRecipe(selectedRecipeId);
                string title = LocalizeRecipeTitle(recipe);
                return FishermanState.L("fish.rack.prompt", "Drying Rack: {0} ([Q] switch)", title);
            }
        }

        public InteractionType Type => InteractionType.Open;

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnFocusEnter()
        {
            FishermanStatusHUD.EnsureAttachedToHUDCanvas()?.SetFocusedRack(this);
        }

        public void OnFocusExit()
        {
            FishermanStatusHUD.Instance?.ClearFocusedRack(this);
        }

        private void Awake()
        {
            FishermanContent.EnsureInitialized();
            if (string.IsNullOrEmpty(selectedRecipeId))
            {
                selectedRecipeId = FishermanContent.RecipeDryMullet;
            }
        }

        public void Interact(PlayerInteractor interactor)
        {
            TryCureSelectedRecipe(out string message);
            Notify(message);
        }

        public bool CycleRecipe(out string message)
        {
            FishermanContent.EnsureInitialized();
            var recipes = FishermanContent.GetOrderedCureRecipeIds();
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
            string title = LocalizeRecipeTitle(selected);

            message = FishermanState.L("fish.rack.cycled", "Drying rack set to: {0}", title);
            OnRackUpdated?.Invoke(this);
            FishermanStatusHUD.Instance?.RefreshHUD();
            return true;
        }

        public bool TryCureSelectedRecipe(out string message)
        {
            FishermanContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            if (inv == null)
            {
                message = string.Empty;
                return false;
            }

            var recipe = GameDataCatalog.GetRecipe(selectedRecipeId);
            if (recipe == null || !HasIngredients(inv, recipe))
            {
                // Auto-select any currently craftable karuvadu recipe when ingredients are in the bag.
                var all = FishermanContent.GetOrderedCureRecipeIds();
                for (int i = 0; i < all.Count; i++)
                {
                    var candidate = GameDataCatalog.GetRecipe(all[i]);
                    if (candidate != null && HasIngredients(inv, candidate))
                    {
                        selectedRecipeId = all[i];
                        recipe = candidate;
                        break;
                    }
                }
            }

            if (recipe == null || !HasIngredients(inv, recipe))
            {
                message = FishermanState.L("fish.rack.need_materials", "Need matching fresh fish and a Coastal Sea Salt Pack to cure on the rack.");
                OnRackUpdated?.Invoke(this);
                FishermanStatusHUD.Instance?.RefreshHUD();
                return false;
            }

            bool crafted = CraftingManager.Instance != null
                ? CraftingManager.Instance.CraftById(recipe.recipeId)
                : CraftFallback(inv, recipe);

            if (!crafted)
            {
                message = FishermanState.L("fish.rack.full", "Not enough bag capacity for cured seafood.");
                return false;
            }

            WorldPersistenceManager.Instance?.MarkDirty();
            OnRackUpdated?.Invoke(this);
            FishermanStatusHUD.Instance?.RefreshHUD();

            string resultName = FishermanState.LocalizeItemName(recipe.resultItem, recipe.titleEn);
            message = FishermanState.L("fish.rack.crafted", "Cured {0}x {1} on the dock drying rack.", recipe.resultCount, resultName);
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

        private static string LocalizeRecipeTitle(RecipeData recipe)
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
            else Debug.Log("[DryingRack] " + message);
        }
    }
}
