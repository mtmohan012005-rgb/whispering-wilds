using UnityEngine;
using WhisperingWilds.Economy;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Persistence;
using WhisperingWilds.Player;
using WhisperingWilds.UI;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Regional craftsperson trade depot and work-shift bell for Phase 1F occupations:
    /// - BuySupplies: buys missing tools and consumable supplies from Sundaram, Velu, or Meenakshi.
    /// - SellGoods: sells finished stone carvings, Athangudi tiles/teak, or Madurai garlands through VendorInteraction.
    /// - ShiftBell: advances the daily shift cleanly (Dawn/Morning -> Afternoon -> Evening -> Next Dawn).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArtisanVendorInteractable : MonoBehaviour, IInteractable
    {
        public enum DepotAction
        {
            BuySupplies = 0,
            SellGoods = 1,
            ShiftBell = 2
        }

        [SerializeField] private DepotAction action = DepotAction.SellGoods;
        [SerializeField] private ArtisanOccupationKind occupation = ArtisanOccupationKind.StoneCarver;
        [SerializeField] private VendorInteraction vendor;

        public DepotAction Action => action;
        public ArtisanOccupationKind Occupation => occupation;

        public void Configure(DepotAction depotAction, ArtisanOccupationKind kind, VendorInteraction vendorInteraction)
        {
            action = depotAction;
            occupation = kind;
            vendor = vendorInteraction;
        }

        public string InteractionPrompt
        {
            get
            {
                if (action == DepotAction.ShiftBell)
                {
                    var time = WorldTimeSystem.Instance;
                    DayPhase phase = time != null ? time.CurrentDayPhase : DayPhase.Morning;
                    return phase switch
                    {
                        DayPhase.Dawn or DayPhase.Morning => ArtisanState.L("artisan.bell.morning", "Ring Afternoon Shift Bell (advance to Afternoon craft & curing)"),
                        DayPhase.Noon or DayPhase.Afternoon => ArtisanState.L("artisan.bell.afternoon", "Ring Evening Bazaar Bell (advance to Evening deliveries)"),
                        _ => ArtisanState.L("artisan.bell.evening", "Close Workshop for Night (rest until crisp Dawn shift)")
                    };
                }

                string key = (occupation, action) switch
                {
                    (ArtisanOccupationKind.StoneCarver, DepotAction.BuySupplies) => "artisan.depot.buy_carver",
                    (ArtisanOccupationKind.StoneCarver, DepotAction.SellGoods) => "artisan.depot.sell_carver",
                    (ArtisanOccupationKind.ChettinadTile, DepotAction.BuySupplies) => "artisan.depot.buy_tile",
                    (ArtisanOccupationKind.ChettinadTile, DepotAction.SellGoods) => "artisan.depot.sell_tile",
                    (ArtisanOccupationKind.MaduraiGarland, DepotAction.BuySupplies) => "artisan.depot.buy_garland",
                    _ => "artisan.depot.sell_garland"
                };

                string fallback = (occupation, action) switch
                {
                    (ArtisanOccupationKind.StoneCarver, DepotAction.BuySupplies) => "Buy chisels, whetstones & seasoning oil (Sundaram)",
                    (ArtisanOccupationKind.StoneCarver, DepotAction.SellGoods) => "Deliver granite lamps, mortars & Nandi reliefs (Sell)",
                    (ArtisanOccupationKind.ChettinadTile, DepotAction.BuySupplies) => "Buy brass moulds, mineral oxide & teak polish (Velu)",
                    (ArtisanOccupationKind.ChettinadTile, DepotAction.SellGoods) => "Deliver cured Athangudi tiles & teak rosettes (Sell)",
                    (ArtisanOccupationKind.MaduraiGarland, DepotAction.BuySupplies) => "Buy paneer atomizer & banana-fibre twine (Meenakshi)",
                    _ => "Deliver woven malli, marigold & kadambam garlands (Sell)"
                };

                return ArtisanState.L(key, fallback);
            }
        }

        public InteractionType Type => InteractionType.Open;

        public bool CanInteract(PlayerInteractor interactor) =>
            action == DepotAction.ShiftBell || (vendor != null && InventoryManager.Instance != null);

        public void OnFocusEnter()
        {
        }

        public void OnFocusExit()
        {
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            ArtisanContent.EnsureInitialized();

            if (action == DepotAction.BuySupplies) BuyRegionalSupplies(out _);
            else if (action == DepotAction.SellGoods) SellRegionalGoods(out _);
            else AdvanceWorkshopShift(out _);
        }

        public bool BuyRegionalSupplies(out string message)
        {
            ArtisanContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            if (inv == null || vendor == null)
            {
                message = string.Empty;
                return false;
            }

            (string itemId, int targetQty)[] supplies = occupation switch
            {
                ArtisanOccupationKind.StoneCarver => new[]
                {
                    (ArtisanContent.TemperedChisel, 1),
                    (ArtisanContent.WhetstoneBlock, 3),
                    (ArtisanContent.CarvingOil, 3)
                },
                ArtisanOccupationKind.ChettinadTile => new[]
                {
                    (ArtisanContent.BrassTileMould, 1),
                    (ArtisanContent.MineralOxide, 4),
                    (ArtisanContent.TeakPolish, 3)
                },
                _ => new[]
                {
                    (ArtisanContent.RosewaterAtomizer, 1),
                    (ArtisanContent.CottonTwine, 5)
                }
            };

            int bought = 0;
            string lastResult = string.Empty;
            for (int i = 0; i < supplies.Length; i++)
            {
                int missing = supplies[i].targetQty - inv.GetItemCountById(supplies[i].itemId);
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
                ArtisanStatusHUD.Instance?.RefreshHUD();
                message = ArtisanState.L("artisan.supply.bought", "Restocked regional craft supplies ({0} items).", bought);
                Notify(message);
                return true;
            }

            message = string.IsNullOrEmpty(lastResult)
                ? ArtisanState.L("artisan.supply.full", "You already carry plenty of craft tools and materials.")
                : lastResult;
            Notify(message);
            return false;
        }

        public bool SellRegionalGoods(out string message)
        {
            ArtisanContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            if (inv == null || vendor == null)
            {
                message = string.Empty;
                return false;
            }

            string[] goods = occupation switch
            {
                ArtisanOccupationKind.StoneCarver => new[]
                {
                    ArtisanContent.CuredNandiRelief,
                    ArtisanContent.StoneLamp,
                    ArtisanContent.MortarPestle,
                    ArtisanContent.RawGranite
                },
                ArtisanOccupationKind.ChettinadTile => new[]
                {
                    ArtisanContent.AthangudiFloralTile,
                    ArtisanContent.TeakDoorRosette,
                    ArtisanContent.TeakScrap
                },
                _ => new[]
                {
                    ArtisanContent.KadambamStrand,
                    ArtisanContent.MalliGarland,
                    ArtisanContent.MarigoldFestoon,
                    ArtisanContent.MalliBuds
                }
            };

            int units = 0;
            int earned = 0;
            for (int i = 0; i < goods.Length; i++)
            {
                int count = inv.GetItemCountById(goods[i]);
                if (count <= 0) continue;

                int before = inv.Currency;
                if (vendor.TrySellItem(goods[i], count, out _))
                {
                    units += count;
                    earned += Mathf.Max(0, inv.Currency - before);
                }
            }

            if (units > 0)
            {
                ArtisanStatusHUD.Instance?.RefreshHUD();
                message = ArtisanState.L("artisan.sell.result", "Sold {0} handcrafted items for {1} coins.", units, earned);
                Notify(message);
                return true;
            }

            message = ArtisanState.L("artisan.sell.none", "You have no regional craft goods ready to deliver.");
            Notify(message);
            return false;
        }

        public bool AdvanceWorkshopShift(out string message)
        {
            var time = WorldTimeSystem.Instance;
            if (time == null)
            {
                message = string.Empty;
                return false;
            }

            double deltaHours = time.CurrentDayPhase switch
            {
                DayPhase.Dawn or DayPhase.Morning => 5.5,
                DayPhase.Noon or DayPhase.Afternoon => 5.0,
                _ => Mathf.Max(6.0f, (24.0f - time.HourOfDay) + 6.0f)
            };

            string key = time.CurrentDayPhase switch
            {
                DayPhase.Dawn or DayPhase.Morning => "artisan.shift.afternoon",
                DayPhase.Noon or DayPhase.Afternoon => "artisan.shift.evening",
                _ => "artisan.shift.dawn"
            };

            time.AdvanceWorldSimulation(deltaHours);
            WorldPersistenceManager.Instance?.MarkDirty();
            ArtisanStatusHUD.Instance?.RefreshHUD();

            message = key switch
            {
                "artisan.shift.afternoon" => ArtisanState.L(key, "Afternoon work bell — check curing racks and keep blades honed."),
                "artisan.shift.evening" => ArtisanState.L(key, "Evening delivery hour — collect finished work and trade at the depot."),
                _ => ArtisanState.L(key, "Fresh dawn shift — veins restocked and morning jasmine blooms are crisp.")
            };
            Notify(message);
            return true;
        }

        private static void Notify(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            var hud = HUDManager.Instance;
            if (hud != null) hud.ShowNotification(message);
            else Debug.Log("[ArtisanDepot] " + message);
        }
    }
}
