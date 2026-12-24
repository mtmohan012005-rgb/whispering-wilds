using System;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Economy;
using WhisperingWilds.Inventory;
using WhisperingWilds.Persistence;
using WhisperingWilds.Player;
using WhisperingWilds.UI;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Culinary market counter for buying regional spices/dals/pot-water and selling
    /// prepared dishes to village eateries &amp; stalls with Quality, Freshness, and Regional Specialty bonuses.
    /// Reuses existing <see cref="VendorInteraction"/> wallets &amp; NPC trust cleanly.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CookingVendorInteractable : MonoBehaviour, IInteractable
    {
        public enum CounterMode
        {
            BuyPantrySpices = 0,
            SellCookedMeals = 1
        }

        [SerializeField] private CounterMode mode = CounterMode.SellCookedMeals;
        [SerializeField] private string regionId = "";
        [SerializeField] private VendorInteraction vendorInteraction;

        public CounterMode Mode => mode;
        public string RegionId => regionId;
        public VendorInteraction VendorInteraction => vendorInteraction;

        public void Configure(CounterMode counterMode, string region, VendorInteraction linkedVendor)
        {
            mode = counterMode;
            regionId = CookingCatalog.NormalizeRegionId(region);
            vendorInteraction = linkedVendor;
        }

        public string InteractionPrompt => mode == CounterMode.BuyPantrySpices
            ? CookingState.L("cooking.vendor.buy_prompt", "[E] Buy Dals, Tamarind & Masala Spices")
            : CookingState.L("cooking.vendor.sell_prompt", "[E] Sell Cooked Meals & Drinks at Eatery Counter");

        public InteractionType Type => InteractionType.Open;

        public bool CanInteract(PlayerInteractor interactor) =>
            InventoryManager.Instance != null && vendorInteraction != null;

        public void OnFocusEnter()
        {
            CookingStatusHUD.Instance?.SetFocusedVendor(this);
        }

        public void OnFocusExit()
        {
            CookingStatusHUD.Instance?.ClearFocusedVendor(this);
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;

            if (mode == CounterMode.BuyPantrySpices)
            {
                BuyPantryBundle(out string msg);
                Notify(msg);
            }
            else
            {
                SellCookedMeals(out string msg);
                Notify(msg);
            }
        }

        public bool BuyPantryBundle(out string message)
        {
            CookingContent.EnsureInitialized();
            if (vendorInteraction == null || InventoryManager.Instance == null)
            {
                message = string.Empty;
                return false;
            }

            string[] neededIds =
            {
                CookingContent.BlackGram,
                CookingContent.PigeonPea,
                CookingContent.TamarindPulp,
                CookingContent.RoastedMasala,
                CookingContent.CleanPotWater
            };

            int bought = 0;
            var inv = InventoryManager.Instance;
            for (int i = 0; i < neededIds.Length; i++)
            {
                if (inv.GetItemCountById(neededIds[i]) >= 4) continue;
                if (vendorInteraction.TryBuyItem(neededIds[i], 2, out _))
                {
                    bought += 2;
                }
                else if (vendorInteraction.TryBuyItem(neededIds[i], 1, out _))
                {
                    bought += 1;
                }
            }

            if (bought > 0)
            {
                WorldPersistenceManager.Instance?.MarkDirty();
                message = CookingState.L("cooking.vendor.bought",
                    "Restocked {0} pantry spices & dals for cooking.", bought);
                return true;
            }

            message = CookingState.L("cooking.vendor.already_stocked",
                "Your pantry satchel already carries plenty of dals, tamarind, and spices (or coins/stock insufficient).");
            return false;
        }

        public bool SellCookedMeals(out string message)
        {
            CookingContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            if (inv == null || vendorInteraction == null)
            {
                message = string.Empty;
                return false;
            }

            var dishes = CookingContent.GetOrderedDishIds();
            int totalSold = 0;
            int totalCoins = 0;

            for (int i = 0; i < dishes.Count; i++)
            {
                string dishId = dishes[i];
                int held = inv.GetItemCountById(dishId);
                if (held <= 0) continue;

                ItemData itemData = GameDataCatalog.GetItem(dishId);
                if (itemData == null) continue;

                // Determine vendor base payout via VendorInteraction stock table or default 65% of baseValue
                int basePayout = ResolveBasePayout(dishId, itemData);

                int soldThisDish = 0;
                for (int unit = 0; unit < held; unit++)
                {
                    CookingState.PeekBestCarriedBatch(dishId, out CulinaryQuality quality, out float freshness);
                    if (CookingCatalog.IsSpoiled(freshness))
                    {
                        continue; // Vendors refuse spoiled dishes cleanly!
                    }

                    int price = CookingState.ComputeCookedDishPrice(dishId, basePayout, quality, freshness, regionId);
                    if (price <= 0) continue;

                    if (vendorInteraction.Wallet != null && vendorInteraction.Wallet.CoinBalance < price)
                    {
                        break;
                    }

                    if (!inv.RemoveItem(itemData, 1)) break;

                    CookingState.ConsumeCarriedBatch(dishId, out _, out _);
                    inv.AddCurrency(price);

                    if (vendorInteraction.Wallet != null)
                    {
                        vendorInteraction.Wallet.RemoveCoins(price);
                        vendorInteraction.Wallet.AddStockPublic(dishId, 1, 50);
                    }

                    totalSold++;
                    soldThisDish++;
                    totalCoins += price;
                }

                if (soldThisDish > 0 && vendorInteraction.VendorSystem != null)
                {
                    vendorInteraction.VendorSystem.AddTrustPoints(Mathf.Min(4, soldThisDish));
                }
            }

            if (totalSold <= 0)
            {
                message = CookingState.L("cooking.vendor.none_to_sell",
                    "You have no fresh cooked meals to sell right now (vendors refuse spoiled food).");
                return false;
            }

            WorldPersistenceManager.Instance?.MarkDirty();
            message = CookingState.L("cooking.vendor.sold",
                "Sold {0} fresh Tamil Nadu dishes for {1} coins!", totalSold, totalCoins);
            return true;
        }

        private int ResolveBasePayout(string itemId, ItemData itemData)
        {
            if (vendorInteraction != null)
            {
                var buyList = vendorInteraction.BuyStock;
                for (int i = 0; i < buyList.Count; i++)
                {
                    var line = buyList[i];
                    if (line != null && string.Equals(line.itemId, itemId, StringComparison.OrdinalIgnoreCase))
                    {
                        return Mathf.Max(1, vendorInteraction.GetEffectiveSellPayout(line));
                    }
                }
            }

            int trust = vendorInteraction?.VendorSystem != null ? (int)vendorInteraction.VendorSystem.currentTrustTier : 0;
            float bonus = 1.0f + trust * 0.02f;
            return Mathf.Max(1, Mathf.RoundToInt(itemData.baseValue * 0.70f * bonus));
        }

        private static void Notify(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            HUDManager.Instance?.ShowNotification(message, 3.5f);
        }
    }
}
