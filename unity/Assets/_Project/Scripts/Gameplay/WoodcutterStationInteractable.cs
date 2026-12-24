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
    /// Interactive Agasthyamalai timber workbench (sawhorse) that converts raw logs into higher-value
    /// processed timber using the existing <see cref="CraftingManager"/> pipeline.
    /// [Q] cycles sawmill recipes; [E] processes the selected batch; [F] maintains axe edge/grip.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WoodcutterStationInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string selectedRecipeId = WoodcutterContent.RecipeSplitFirewood;

        public string SelectedRecipeId => selectedRecipeId;

        public static event Action<WoodcutterStationInteractable> OnStationUpdated;

        public string InteractionPrompt
        {
            get
            {
                WoodcutterContent.EnsureInitialized();
                var recipe = GameDataCatalog.GetRecipe(selectedRecipeId);
                string title = LocalizeRecipeTitle(recipe);
                return Localized("wood.station.prompt", "Sawhorse: {0} ([Q] switch)", title);
            }
        }

        public InteractionType Type => InteractionType.Open;

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnFocusEnter()
        {
            ForestryStatusHUD.Instance?.SetFocusedStation(this);
        }

        public void OnFocusExit()
        {
            ForestryStatusHUD.Instance?.ClearFocusedStation(this);
        }

        private void Awake()
        {
            WoodcutterContent.EnsureInitialized();
            if (string.IsNullOrEmpty(selectedRecipeId))
            {
                selectedRecipeId = WoodcutterContent.RecipeSplitFirewood;
            }
        }

        public void Interact(PlayerInteractor interactor)
        {
            TryProcessSelectedRecipe(out string message);
            Notify(message);
        }

        public bool CycleRecipe(out string message)
        {
            WoodcutterContent.EnsureInitialized();
            var recipes = WoodcutterContent.GetOrderedProcessRecipeIds();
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

            message = Localized("wood.station.cycled", "Sawhorse set to: {0}", title);
            OnStationUpdated?.Invoke(this);
            return true;
        }

        public bool TryProcessSelectedRecipe(out string message)
        {
            WoodcutterContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            if (inv == null)
            {
                message = string.Empty;
                return false;
            }

            var recipe = GameDataCatalog.GetRecipe(selectedRecipeId);
            if (recipe == null || !HasIngredients(inv, recipe))
            {
                // Auto-select any currently craftable timber recipe so players aren't blocked cycling manually.
                var all = WoodcutterContent.GetOrderedProcessRecipeIds();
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
                message = Localized("wood.station.need_logs", "Need 2 matching raw logs to process at the sawhorse.");
                OnStationUpdated?.Invoke(this);
                return false;
            }

            bool crafted = CraftingManager.Instance != null
                ? CraftingManager.Instance.CraftById(recipe.recipeId)
                : CraftFallback(inv, recipe);

            if (!crafted)
            {
                message = Localized("wood.station.full", "Not enough bag capacity for processed timber.");
                return false;
            }

            WorldPersistenceManager.Instance?.MarkDirty();
            OnStationUpdated?.Invoke(this);
            string resultName = WoodcutterState.LocalizeItemName(recipe.resultItem, recipe.titleEn);
            message = Localized("wood.station.crafted", "Processed {0}x {1} at the sawhorse.", recipe.resultCount, resultName);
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

        private static string Localized(string key, string fallback, params object[] args)
        {
            var lm = LocalizationManager.Instance;
            if (lm == null || !LocalizationDatabase.Has(key))
            {
                return args != null && args.Length > 0 ? string.Format(fallback, args) : fallback;
            }
            return lm.Get(key, args);
        }

        private static void Notify(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            var hud = HUDManager.Instance;
            if (hud != null) hud.ShowNotification(message);
            else Debug.Log("[Sawhorse] " + message);
        }
    }
}
