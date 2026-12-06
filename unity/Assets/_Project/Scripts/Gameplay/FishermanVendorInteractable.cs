using UnityEngine;
using WhisperingWilds.Economy;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Player;
using WhisperingWilds.UI;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// World-space dockside ledger attached to Mani's Pichavaram boat props. Routes through
    /// <see cref="VendorInteraction"/>'s atomic buy/sell transactions rather than creating a parallel economy.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FishermanVendorInteractable : MonoBehaviour, IInteractable
    {
        public enum DockVendorMode
        {
            BuyTackleAndBait = 0,
            SellSeafood = 1
        }

        [SerializeField] private DockVendorMode mode = DockVendorMode.SellSeafood;
        [SerializeField] private VendorInteraction vendor;

        public void Configure(DockVendorMode vendorMode, VendorInteraction vendorInteraction)
        {
            mode = vendorMode;
            vendor = vendorInteraction;
        }

        public string InteractionPrompt
        {
            get
            {
                var lm = LocalizationManager.Instance;
                if (lm == null) return mode == DockVendorMode.BuyTackleAndBait
                    ? "Buy fishing gear, bait & sea salt from Mani"
                    : "Sell fresh & dried fish at Mani's dock basket";

                return lm.GetForDisplay(
                    mode == DockVendorMode.BuyTackleAndBait ? "fish.supply.buy" : "fish.sell.basket");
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
            FishermanContent.EnsureInitialized();

            if (mode == DockVendorMode.BuyTackleAndBait) BuyTackleAndBait();
            else SellSeafood();
        }

        public bool BuyTackleAndBait()
        {
            var inv = InventoryManager.Instance;
            if (inv == null || vendor == null) return false;

            int bought = 0;
            string lastResult = string.Empty;

            // Ensure at least a Bamboo Rod or Cast Net is carried.
            if (inv.GetItemCountById(FishermanContent.GearBambooRod) == 0 &&
                inv.GetItemCountById(FishermanContent.GearCastNet) == 0)
            {
                if (vendor.TryBuyItem(FishermanContent.GearBambooRod, 1, out string res)) bought++;
                else lastResult = res;
            }

            (string itemId, int wanted)[] supplies =
            {
                (FishermanContent.BaitEarthworm, 4),
                (FishermanContent.BaitPrawnPaste, 2),
                (FishermanContent.SaltPack, 2),
                (FishermanContent.CrabTrap, 1)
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
                FishermanStatusHUD.Instance?.RefreshHUD();
                Notify(FishermanState.L("fish.supply.bought", "Bought tackle, bait, and salt supplies from Mani."));
                return true;
            }

            Notify(string.IsNullOrEmpty(lastResult)
                ? FishermanState.L("fish.supply.none", "Your tackle pouch already carries plenty of gear and bait.")
                : lastResult);
            return false;
        }

        public bool SellSeafood()
        {
            var inv = InventoryManager.Instance;
            if (inv == null || vendor == null) return false;

            string[] seafoodIds =
            {
                FishermanContent.CuredHilsa,
                FishermanContent.CuredPrawns,
                FishermanContent.CuredPearlspot,
                FishermanContent.CuredMullet,
                FishermanContent.FishHilsa,
                FishermanContent.FishMudCrab,
                FishermanContent.FishTigerPrawn,
                FishermanContent.FishPearlspot,
                FishermanContent.FishMullet
            };

            int units = 0;
            int earned = 0;

            for (int i = 0; i < seafoodIds.Length; i++)
            {
                int count = inv.GetItemCountById(seafoodIds[i]);
                if (count <= 0) continue;

                int coinsBefore = inv.Currency;
                if (vendor.TrySellItem(seafoodIds[i], count, out _))
                {
                    units += count;
                    earned += Mathf.Max(0, inv.Currency - coinsBefore);
                }
            }

            if (units > 0)
            {
                Notify(FishermanState.L("fish.sell.result", "Sold {0} seafood units for {1} coins.", units, earned));
                return true;
            }

            Notify(FishermanState.L("fish.sell.none", "You have no fresh catch or karuvadu to sell."));
            return false;
        }

        private static void Notify(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            var hud = HUDManager.Instance;
            if (hud != null) hud.ShowNotification(message);
            else Debug.Log("[FisheryDepot] " + message);
        }
    }
}
