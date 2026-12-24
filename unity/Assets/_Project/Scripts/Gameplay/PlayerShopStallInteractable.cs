using System;
using UnityEngine;
using WhisperingWilds.Inventory;
using WhisperingWilds.Player;
using WhisperingWilds.UI;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Interactive regional Tamil Nadu Santhai shop stall owned and operated by the player.
    /// Connects world exploration directly to Shop Tier progression, pricing, stock display,
    /// NPC customer earnings collection, and the full Market &amp; Player Trade UI.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerShopStallInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string stallId = "santhai_stall";
        [SerializeField] private string regionId = "chennai";

        public string StallId => stallId;
        public string RegionId => regionId;

        public void ConfigureForBootstrap(string id, string region)
        {
            stallId = string.IsNullOrWhiteSpace(id) ? "santhai_stall" : id;
            regionId = MarketCatalog.NormalizeRegionId(region);
        }

        public string InteractionPrompt
        {
            get
            {
                var mgr = MarketEconomyManager.Instance;
                if (mgr == null || !mgr.ShopOwned)
                {
                    return MarketEconomyManager.L("market.stall.prompt_claim", "[E] Claim Your Santhai Market Stall");
                }

                if (mgr.PendingRevenueCoins > 0)
                {
                    return MarketEconomyManager.L("market.stall.prompt_cashbox",
                        "[E] Open Shop & Trade | [Q] Adjust Price | [F] Collect {0}c",
                        mgr.PendingRevenueCoins);
                }

                return MarketEconomyManager.L("market.stall.prompt_open",
                    "[E] Manage Santhai Shop ({0}/{1}) | [Q] Price Tier | [F] Stock Best",
                    mgr.StallSlots.Count, mgr.MaxStallSlots);
            }
        }

        public InteractionType Type => InteractionType.Open;

        public bool CanInteract(PlayerInteractor interactor) => InventoryManager.Instance != null;

        public void OnFocusEnter()
        {
            MarketEconomyHUD.EnsureAttachedToHUDCanvas()?.SetFocusedStall(this);
        }

        public void OnFocusExit()
        {
            MarketEconomyHUD.Instance?.ClearFocusedStall(this);
        }

        public void Interact(PlayerInteractor interactor)
        {
            var mgr = MarketEconomyManager.EnsureInstance();
            if (!mgr.ShopOwned)
            {
                mgr.ClaimStarterShop(regionId, out string msg);
                Notify(msg);
                return;
            }

            MarketShopUI.EnsureInstance()?.Open(MarketShopUI.MarketTab.MyShop);
        }

        public bool TryQuickStockOrCollect(out string message)
        {
            var mgr = MarketEconomyManager.EnsureInstance();
            if (!mgr.ShopOwned)
            {
                return mgr.ClaimStarterShop(regionId, out message);
            }

            if (mgr.PendingRevenueCoins > 0)
            {
                return mgr.CollectRevenue(out _, out message);
            }

            return mgr.TryAutoStockBestItem(PricingTier.Fair, out message, regionId);
        }

        public bool TryCycleFirstSlotPricing(out string message)
        {
            var mgr = MarketEconomyManager.EnsureInstance();
            if (!mgr.ShopOwned)
            {
                return mgr.ClaimStarterShop(regionId, out message);
            }

            if (mgr.StallSlots.Count == 0)
            {
                return mgr.TryAutoStockBestItem(PricingTier.Fair, out message, regionId);
            }

            return mgr.CycleSlotPricingTier(0, out message);
        }

        private static void Notify(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            HUDManager.Instance?.ShowNotification(message, 3.5f);
        }
    }
}
