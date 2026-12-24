using UnityEngine;
using WhisperingWilds.Economy;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Player;
using WhisperingWilds.UI;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// World-space dairy cooperative depot bound to the cattle-shed fodder rack and bullock cart.
    /// Routes all purchases and sales through Kalaiyarasi's <see cref="VendorInteraction"/> wallet.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LivestockVendorInteractable : MonoBehaviour, IInteractable
    {
        public enum LivestockDepotMode
        {
            BuyFeedAndTonic = 0,
            SellDairyAndProduce = 1
        }

        [SerializeField] private LivestockDepotMode mode = LivestockDepotMode.SellDairyAndProduce;
        [SerializeField] private VendorInteraction vendor;

        public LivestockDepotMode Mode => mode;

        public void Configure(LivestockDepotMode depotMode, VendorInteraction vendorInteraction)
        {
            mode = depotMode;
            vendor = vendorInteraction;
        }

        public string InteractionPrompt
        {
            get
            {
                var lm = LocalizationManager.Instance;
                if (lm == null) return mode == LivestockDepotMode.BuyFeedAndTonic
                    ? "Buy fodder, grain, herbal tonic & milk kudam"
                    : "Sell milk, eggs, curd, butter & ghee on bullock cart";

                return lm.GetForDisplay(
                    mode == LivestockDepotMode.BuyFeedAndTonic ? "livestock.supply.buy" : "livestock.sell.cart");
            }
        }

        public InteractionType Type => InteractionType.Open;

        public bool CanInteract(PlayerInteractor interactor) => vendor != null && InventoryManager.Instance != null;

        public void OnFocusEnter()
        {
        }

        public void OnFocusExit()
        {
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            LivestockContent.EnsureInitialized();

            if (mode == LivestockDepotMode.BuyFeedAndTonic) BuyFeedAndSupplies();
            else SellDairyProduce();
        }

        public bool BuyFeedAndSupplies()
        {
            var inv = InventoryManager.Instance;
            if (inv == null || vendor == null) return false;

            int bought = 0;
            string lastResult = string.Empty;

            if (inv.GetItemCountById(LivestockContent.MilkPail) == 0)
            {
                if (vendor.TryBuyItem(LivestockContent.MilkPail, 1, out string res)) bought++;
                else lastResult = res;
            }

            (string itemId, int wanted)[] supplies =
            {
                (LivestockContent.FodderBundle, 4),
                (LivestockContent.PoultryGrain, 4),
                (LivestockContent.HerbalTonic, 2)
            };

            for (int i = 0; i < supplies.Length; i++)
            {
                int missing = supplies[i].wanted - inv.GetItemCountById(supplies[i].itemId);
                if (missing <= 0) continue;

                if (vendor.TryBuyItem(supplies[i].itemId, missing, out string res))
                {
                    bought += missing;
                }
                else
                {
                    lastResult = res;
                }
            }

            if (bought > 0)
            {
                LivestockStatusHUD.Instance?.RefreshHUD();
                Notify(LivestockState.L("livestock.supply.bought", "Stocked up fodder, poultry grain, and Siddha shed tonic from Kalaiyarasi."));
                return true;
            }

            Notify(string.IsNullOrEmpty(lastResult)
                ? LivestockState.L("livestock.supply.none", "Your shed feed loft already has plenty of fodder and grain.")
                : lastResult);
            return false;
        }

        public bool SellDairyProduce()
        {
            var inv = InventoryManager.Instance;
            if (inv == null || vendor == null) return false;

            string[] goods =
            {
                LivestockContent.GoldenGhee,
                LivestockContent.ChurnedButter,
                LivestockContent.ClayPotCurd,
                LivestockContent.BuffaloMilk,
                LivestockContent.GoatMilk,
                LivestockContent.FreshMilk,
                LivestockContent.CountryEggs,
                LivestockContent.ShedManure
            };

            int units = 0;
            int earned = 0;

            for (int i = 0; i < goods.Length; i++)
            {
                int count = inv.GetItemCountById(goods[i]);
                if (count <= 0) continue;

                int coinsBefore = inv.Currency;
                if (vendor.TrySellItem(goods[i], count, out _))
                {
                    units += count;
                    earned += Mathf.Max(0, inv.Currency - coinsBefore);
                }
            }

            if (units > 0)
            {
                Notify(LivestockState.L("livestock.sell.result", "Loaded bullock cart: sold {0} dairy/farmyard items for {1} coins.", units, earned));
                return true;
            }

            Notify(LivestockState.L("livestock.sell.none", "You have no milk, eggs, curd, butter, or ghee ready to sell."));
            return false;
        }

        private static void Notify(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            var hud = HUDManager.Instance;
            if (hud != null) hud.ShowNotification(message);
            else Debug.Log("[DairyDepot] " + message);
        }
    }
}
