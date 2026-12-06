using UnityEngine;
using WhisperingWilds.Economy;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Player;
using WhisperingWilds.UI;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// World-space forestry ledger attached to Maruthan's Agasthyamalai camp props. Uses
    /// <see cref="VendorInteraction"/>'s atomic buy/sell transactions rather than creating a parallel economy.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WoodcutterVendorInteractable : MonoBehaviour, IInteractable
    {
        public enum DepotMode
        {
            BuySupplies = 0,
            SellTimber = 1
        }

        [SerializeField] private DepotMode mode = DepotMode.SellTimber;
        [SerializeField] private VendorInteraction vendor;

        public void Configure(DepotMode depotMode, VendorInteraction vendorInteraction)
        {
            mode = depotMode;
            vendor = vendorInteraction;
        }

        public string InteractionPrompt
        {
            get
            {
                var lm = LocalizationManager.Instance;
                if (lm == null) return mode == DepotMode.BuySupplies
                    ? "Buy forestry tools & supplies from Maruthan"
                    : "Sell logs & timber at Maruthan's depot";

                return lm.GetForDisplay(
                    mode == DepotMode.BuySupplies ? "wood.supply.buy" : "wood.sell.depot");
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
            WoodcutterContent.EnsureInitialized();

            if (mode == DepotMode.BuySupplies) BuySupplies();
            else SellTimber();
        }

        public bool BuySupplies()
        {
            var inv = InventoryManager.Instance;
            if (inv == null || vendor == null) return false;

            int bought = 0;
            string lastResult = string.Empty;

            // Ensure at least a billhook and maintenance supplies are stocked up.
            if (inv.GetItemCountById(WoodcutterContent.ToolBillhook) == 0 &&
                inv.GetItemCountById(WoodcutterContent.ToolIronAxe) == 0)
            {
                if (vendor.TryBuyItem(WoodcutterContent.ToolBillhook, 1, out string res)) bought++;
                else lastResult = res;
            }

            (string itemId, int wanted)[] supplies =
            {
                (WoodcutterContent.Whetstone, 2),
                (WoodcutterContent.ResinGrip, 2)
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
                Notify(Localized("wood.supply.bought", "Bought forestry supplies from Maruthan."));
                return true;
            }

            Notify(string.IsNullOrEmpty(lastResult)
                ? Localized("wood.supply.none", "You already carry enough forestry supplies.")
                : lastResult);
            return false;
        }

        public bool SellTimber()
        {
            var inv = InventoryManager.Instance;
            if (inv == null || vendor == null) return false;

            string[] timberIds =
            {
                WoodcutterContent.TimberVengaiBeam,
                WoodcutterContent.TimberTeakPlank,
                WoodcutterContent.TimberBambooPoles,
                WoodcutterContent.TimberFirewoodBundle,
                WoodcutterContent.LogVengai,
                WoodcutterContent.LogTeak,
                WoodcutterContent.LogBamboo,
                WoodcutterContent.LogFuelwood
            };

            int units = 0;
            int earned = 0;

            for (int i = 0; i < timberIds.Length; i++)
            {
                int count = inv.GetItemCountById(timberIds[i]);
                if (count <= 0) continue;

                int coinsBefore = inv.Currency;
                if (vendor.TrySellItem(timberIds[i], count, out _))
                {
                    units += count;
                    earned += Mathf.Max(0, inv.Currency - coinsBefore);
                }
            }

            if (units > 0)
            {
                Notify(Localized("wood.sell.result", "Sold {0} timber units for {1} coins.", units, earned));
                return true;
            }

            Notify(Localized("wood.sell.none", "You have no logs or timber to sell."));
            return false;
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
            else Debug.Log("[TimberDepot] " + message);
        }
    }
}
