using System;
using UnityEngine;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Player;
using WhisperingWilds.UI;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Town Santhai Trade Guild notice board offering multi-occupation wholesale contracts
    /// linking Farmer, Fisherman, Livestock, Woodcutter, Artisan, and Cooking goods.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WholesaleOrderBoardInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string boardId = "wholesale_board";
        [SerializeField] private string regionId = "chennai";
        [SerializeField] private int selectedOrderIndex = 0;

        public string BoardId => boardId;
        public string RegionId => regionId;

        public WholesaleOrderDefinition SelectedOrder
        {
            get
            {
                var orders = MarketCatalog.GetAllWholesaleOrders();
                if (orders.Count == 0) return null;
                int safeIdx = ((selectedOrderIndex % orders.Count) + orders.Count) % orders.Count;
                return orders[safeIdx];
            }
        }

        public void ConfigureForBootstrap(string id, string region)
        {
            boardId = string.IsNullOrWhiteSpace(id) ? "wholesale_board" : id;
            regionId = MarketCatalog.NormalizeRegionId(region);

            var orders = MarketCatalog.GetAllWholesaleOrders();
            for (int i = 0; i < orders.Count; i++)
            {
                if (string.Equals(orders[i].regionId, regionId, StringComparison.OrdinalIgnoreCase))
                {
                    selectedOrderIndex = i;
                    break;
                }
            }
        }

        public string InteractionPrompt
        {
            get
            {
                var order = SelectedOrder;
                if (order == null) return "[E] Guild Wholesale Orders";
                bool tamil = LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil;
                string title = tamil ? order.titleTa : order.titleEn;
                return MarketEconomyManager.L("market.board.prompt",
                    "[E] Fulfill {0} | [Q] Next Order | [F] Open Market Ledger", title);
            }
        }

        public InteractionType Type => InteractionType.Open;

        public bool CanInteract(PlayerInteractor interactor) => InventoryManager.Instance != null;

        public void OnFocusEnter()
        {
            MarketEconomyHUD.EnsureAttachedToHUDCanvas()?.SetFocusedBoard(this);
        }

        public void OnFocusExit()
        {
            MarketEconomyHUD.Instance?.ClearFocusedBoard(this);
        }

        public void Interact(PlayerInteractor interactor)
        {
            var mgr = MarketEconomyManager.EnsureInstance();
            var order = SelectedOrder;
            if (order != null && mgr.CanFulfillWholesaleOrder(order.orderId, out _, out _))
            {
                if (mgr.TryFulfillWholesaleOrder(order.orderId, out string msg))
                {
                    Notify(msg);
                    return;
                }
            }

            MarketShopUI.EnsureInstance()?.Open(MarketShopUI.MarketTab.WholesaleOrders);
        }

        public void CycleOrder(out string message)
        {
            var orders = MarketCatalog.GetAllWholesaleOrders();
            if (orders.Count == 0)
            {
                message = string.Empty;
                return;
            }
            selectedOrderIndex = (selectedOrderIndex + 1) % orders.Count;
            var order = SelectedOrder;
            bool tamil = LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil;
            string title = order != null ? (tamil ? order.titleTa : order.titleEn) : "";
            message = MarketEconomyManager.L("market.board.switched", "Viewing Wholesale Contract: {0}.", title);
            MarketEconomyHUD.Instance?.RefreshHUD();
        }

        public void OpenLedgerUI()
        {
            MarketShopUI.EnsureInstance()?.Open(MarketShopUI.MarketTab.WholesaleOrders);
        }

        private static void Notify(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            HUDManager.Instance?.ShowNotification(message, 3.5f);
        }
    }
}
