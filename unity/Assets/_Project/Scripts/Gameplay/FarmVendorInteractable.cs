using UnityEngine;
using WhisperingWilds.Economy;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Player;
using WhisperingWilds.UI;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// World-space farm ledger attached to an existing Thanjavur prop. It trades through the
    /// resident VendorInteraction's atomic buy/sell API instead of introducing a second economy.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FarmVendorInteractable : MonoBehaviour, IInteractable
    {
        public enum LedgerMode
        {
            BuySupplies,
            SellProduce
        }

        [SerializeField] private LedgerMode mode = LedgerMode.SellProduce;
        [SerializeField] private VendorInteraction vendor;

        public void Configure(LedgerMode ledgerMode, VendorInteraction vendorInteraction)
        {
            mode = ledgerMode;
            vendor = vendorInteraction;
        }

        public string InteractionPrompt
        {
            get
            {
                var lm = LocalizationManager.Instance;
                if (lm == null) return mode == LedgerMode.BuySupplies
                    ? "Buy field supplies from Arumugam"
                    : "Sell all produce to Arumugam";

                return lm.GetForDisplay(
                    mode == LedgerMode.BuySupplies ? "farm.supply.buy" : "farm.sell.crate");
            }
        }

        public InteractionType Type => InteractionType.Open;

        public bool CanInteract(PlayerInteractor interactor)
        {
            return vendor != null && InventoryManager.Instance != null;
        }

        public void OnFocusEnter()
        {
        }

        public void OnFocusExit()
        {
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            FarmContent.EnsureInitialized();

            if (mode == LedgerMode.BuySupplies) BuySupplies();
            else SellProduce();
        }

        private void BuySupplies()
        {
            var inventory = InventoryManager.Instance;
            string lastResult = string.Empty;
            int bought = 0;

            // Only top up what the player has used, so returning to the stall never forces a sale.
            (string itemId, int wanted)[] supplies =
            {
                (FarmContent.SeedPaddy, 4),
                (FarmContent.SeedBrinjal, 2),
                (FarmContent.SeedTomato, 2),
                (FarmContent.FertilizerCompost, 2),
                (FarmContent.WeatherProtection, 1)
            };

            for (int i = 0; i < supplies.Length; i++)
            {
                string itemId = supplies[i].itemId;
                int missing = supplies[i].wanted - inventory.GetItemCountById(itemId);
                if (missing <= 0) continue;

                if (vendor.TryBuyItem(itemId, missing, out string result))
                {
                    bought += missing;
                }
                else
                {
                    lastResult = result;
                }
            }

            if (bought > 0)
            {
                Notify(Localized("farm.supply.bought", "Bought field supplies from Arumugam."));
                return;
            }

            Notify(string.IsNullOrEmpty(lastResult)
                ? Localized("farm.supply.none", "You already carry enough field supplies.")
                : lastResult);
        }

        private void SellProduce()
        {
            var inventory = InventoryManager.Instance;
            string[] produceIds =
            {
                FarmContent.ProduceRice,
                FarmContent.ProduceBrinjal,
                FarmContent.ProduceTomato,
                FarmContent.ProduceTea,
                FarmContent.ProduceBanana,
                FarmContent.ProducePalmyra
            };

            int units = 0;
            int earned = 0;

            for (int i = 0; i < produceIds.Length; i++)
            {
                int count = inventory.GetItemCountById(produceIds[i]);
                if (count <= 0) continue;

                int coinsBefore = inventory.Currency;
                if (vendor.TrySellItem(produceIds[i], count, out _))
                {
                    units += count;
                    earned += Mathf.Max(0, inventory.Currency - coinsBefore);
                }
            }

            if (units > 0)
            {
                Notify(Localized("farm.sell.result", "Sold {0} produce for {1} coins.", units, earned));
                return;
            }

            Notify(Localized("farm.sell.none", "You have no produce to sell."));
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
            else Debug.Log("[FarmLedger] " + message);
        }
    }
}
