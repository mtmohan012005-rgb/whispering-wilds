using System;
using System.Collections.Generic;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Inventory;
using WhisperingWilds.Persistence;

namespace WhisperingWilds.Online
{
    [Serializable]
    public sealed class TradeOfferLine
    {
        public string itemId;
        public int quantity;
    }

    [Serializable]
    public sealed class TradeSessionView
    {
        public string tradeId;
        public string status;
        public string proposerId;
        public string proposerName;
        public string targetId;
        public string targetName;
        public int proposerCoins;
        public int targetCoins;
        public bool proposerConfirmed;
        public bool targetConfirmed;
        public List<TradeOfferLine> proposerItems = new List<TradeOfferLine>();
        public List<TradeOfferLine> targetItems = new List<TradeOfferLine>();
    }

    [Serializable]
    public sealed class RemoteStallSlotView
    {
        public string itemId;
        public int quantity;
        public int unitPrice;
        public int quality;
        public float freshness;
    }

    [Serializable]
    public sealed class RemoteStallView
    {
        public string sellerId;
        public string sellerName;
        public string shopName;
        public int shopTier;
        public List<RemoteStallSlotView> slots = new List<RemoteStallSlotView>();
    }

    /// <summary>
    /// Coordinates player-to-player barter &amp; coin trades plus co-op Santhai stall purchases.
    /// Guarantees atomic local InventoryManager updates paired with RealtimeManager server authority.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerTradeManager : MonoBehaviour
    {
        public static PlayerTradeManager Instance { get; private set; }

        private readonly List<RemoteStallView> remoteStalls = new List<RemoteStallView>();
        private readonly HashSet<string> settledTradeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private TradeSessionView activeTrade;
        private string lastTradeStatusMessage = string.Empty;
        private bool subscribed;

        public TradeSessionView ActiveTrade => activeTrade;
        public IReadOnlyList<RemoteStallView> RemoteStalls => remoteStalls;
        public string LastTradeStatusMessage => lastTradeStatusMessage;
        public bool IsOnlineRoomActive => RealtimeManager.Instance != null && RealtimeManager.Instance.IsConnected && !string.IsNullOrEmpty(RealtimeManager.Instance.CurrentRoom);

        public static event Action OnTradeStateChanged;

        public static PlayerTradeManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindAnyObjectByType<PlayerTradeManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }
            GameObject host = GameObject.Find("--- MANAGERS ---") ?? new GameObject("PlayerTradeManager");
            return host.AddComponent<PlayerTradeManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
        }

        private void OnEnable() => SubscribeNetworkEvents();
        private void OnDisable() => UnsubscribeNetworkEvents();

        private void Start() => SubscribeNetworkEvents();

        private void OnDestroy()
        {
            UnsubscribeNetworkEvents();
            if (Instance == this) Instance = null;
        }

        private void SubscribeNetworkEvents()
        {
            if (subscribed || RealtimeManager.Instance == null) return;
            subscribed = true;
            var rt = RealtimeManager.Instance;
            rt.OnTradeProposed += HandleTradeProposed;
            rt.OnTradeUpdated += HandleTradeUpdated;
            rt.OnTradeCompleted += HandleTradeCompleted;
            rt.OnTradeCancelled += HandleTradeCancelled;
            rt.OnTradeRejected += HandleTradeRejected;
            rt.OnStallListingsUpdated += HandleStallListingsUpdated;
            rt.OnStallPurchaseCompleted += HandleStallPurchaseCompleted;
            rt.OnLeftRoom += HandleLeftRoom;
        }

        private void UnsubscribeNetworkEvents()
        {
            if (!subscribed || RealtimeManager.Instance == null) return;
            subscribed = false;
            var rt = RealtimeManager.Instance;
            rt.OnTradeProposed -= HandleTradeProposed;
            rt.OnTradeUpdated -= HandleTradeUpdated;
            rt.OnTradeCompleted -= HandleTradeCompleted;
            rt.OnTradeCancelled -= HandleTradeCancelled;
            rt.OnTradeRejected -= HandleTradeRejected;
            rt.OnStallListingsUpdated -= HandleStallListingsUpdated;
            rt.OnStallPurchaseCompleted -= HandleStallPurchaseCompleted;
            rt.OnLeftRoom -= HandleLeftRoom;
        }

        public bool ProposeTrade(string targetPlayerId, IReadOnlyList<TradeOfferLine> items, int coins, out string message)
        {
            SubscribeNetworkEvents();
            if (!IsOnlineRoomActive)
            {
                message = MarketEconomyManager.L("market.trade.need_multiplayer", "Join or host a co-op room in the Multiplayer Lobby to trade with another player.");
                return false;
            }

            if (!ValidateLocalOfferAvailable(items, coins, out message))
            {
                return false;
            }

            RealtimeManager.Instance.SendProposeTrade(targetPlayerId, SerializeOfferLines(items), coins);
            message = MarketEconomyManager.L("market.trade.proposed", "Sent trade invitation.");
            lastTradeStatusMessage = message;
            OnTradeStateChanged?.Invoke();
            return true;
        }

        public bool RespondToTrade(bool accept, out string message)
        {
            if (!IsOnlineRoomActive || activeTrade == null)
            {
                message = MarketEconomyManager.L("market.trade.none_active", "No active player trade right now.");
                return false;
            }

            RealtimeManager.Instance.SendRespondTrade(activeTrade.tradeId, accept);
            message = accept ? "Accepted trade invite." : "Declined trade invite.";
            return true;
        }

        public bool UpdateMyOffer(IReadOnlyList<TradeOfferLine> items, int coins, out string message)
        {
            if (!IsOnlineRoomActive || activeTrade == null)
            {
                message = MarketEconomyManager.L("market.trade.none_active", "No active player trade right now.");
                return false;
            }

            if (!ValidateLocalOfferAvailable(items, coins, out message)) return false;

            RealtimeManager.Instance.SendUpdateTradeOffer(activeTrade.tradeId, SerializeOfferLines(items), coins);
            message = MarketEconomyManager.L("market.trade.offer_updated", "Updated your trade offer.");
            lastTradeStatusMessage = message;
            OnTradeStateChanged?.Invoke();
            return true;
        }

        public bool ConfirmActiveTrade(out string message)
        {
            if (!IsOnlineRoomActive || activeTrade == null)
            {
                message = MarketEconomyManager.L("market.trade.none_active", "No active player trade right now.");
                return false;
            }

            string localId = RealtimeManager.Instance.LocalPlayerId;
            bool isProposer = string.Equals(activeTrade.proposerId, localId, StringComparison.Ordinal);
            var myItems = isProposer ? activeTrade.proposerItems : activeTrade.targetItems;
            int myCoins = isProposer ? activeTrade.proposerCoins : activeTrade.targetCoins;

            if (!ValidateLocalOfferAvailable(myItems, myCoins, out message)) return false;

            RealtimeManager.Instance.SendConfirmTrade(activeTrade.tradeId);
            message = MarketEconomyManager.L("market.trade.confirmed_wait", "Confirmed your side—waiting for partner confirmation.");
            lastTradeStatusMessage = message;
            OnTradeStateChanged?.Invoke();
            return true;
        }

        public void CancelActiveTrade()
        {
            if (IsOnlineRoomActive && activeTrade != null)
            {
                RealtimeManager.Instance.SendCancelTrade(activeTrade.tradeId);
            }
            activeTrade = null;
            OnTradeStateChanged?.Invoke();
        }

        public void PublishCurrentShopToRoom()
        {
            if (!IsOnlineRoomActive || MarketEconomyManager.Instance == null) return;

            var shop = MarketEconomyManager.Instance;
            var payload = new List<object>();
            for (int i = 0; i < shop.StallSlots.Count; i++)
            {
                var slot = shop.StallSlots[i];
                if (slot == null || slot.quantity <= 0) continue;
                payload.Add(new Dictionary<string, object>
                {
                    { "itemId", slot.itemId },
                    { "quantity", slot.quantity },
                    { "unitPrice", slot.unitPrice },
                    { "quality", (int)slot.culinaryQuality },
                    { "freshness", slot.freshness }
                });
            }

            RealtimeManager.Instance.SendPublishStallListing(shop.ShopName, (int)shop.CurrentTier, payload);
        }

        public bool TryBuyFromRemoteStall(string sellerId, string itemId, int quantity, int totalCost, out string message)
        {
            if (!IsOnlineRoomActive)
            {
                message = MarketEconomyManager.L("market.trade.need_multiplayer", "Join or host a co-op room to buy from another player's stall.");
                return false;
            }

            var inv = InventoryManager.Instance;
            if (inv == null || inv.Currency < totalCost)
            {
                message = MarketEconomyManager.L("vendor.insufficient_funds", "Insufficient coins.");
                return false;
            }

            RealtimeManager.Instance.SendBuyFromPlayerStall(sellerId, itemId, quantity, totalCost);
            message = MarketEconomyManager.L("market.trade.buying_remote", "Submitting co-op stall purchase...");
            lastTradeStatusMessage = message;
            OnTradeStateChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Atomic local-side settlement used by both server-confirmed Socket.IO completions
        /// and deterministic EditMode/PlayMode multiplayer trade verification.
        /// Validates sufficient outgoing inventory and coins BEFORE mutating any state.
        /// </summary>
        public bool TryApplyAtomicSwap(
            IReadOnlyList<TradeOfferLine> outgoingItems,
            int outgoingCoins,
            IReadOnlyList<TradeOfferLine> incomingItems,
            int incomingCoins,
            out string message)
        {
            var inv = InventoryManager.Instance;
            if (inv == null)
            {
                message = "Inventory unavailable.";
                return false;
            }

            if (!ValidateLocalOfferAvailable(outgoingItems, outgoingCoins, out message))
            {
                return false;
            }

            // Pre-check that incoming items exist in catalog
            if (incomingItems != null)
            {
                for (int i = 0; i < incomingItems.Count; i++)
                {
                    var line = incomingItems[i];
                    if (line == null || string.IsNullOrEmpty(line.itemId) || line.quantity <= 0) continue;
                    if (GameDataCatalog.GetItem(line.itemId) == null)
                    {
                        message = $"Unknown incoming trade item '{line.itemId}'.";
                        return false;
                    }
                }
            }

            // 1. Spend outgoing coins & remove outgoing items
            if (outgoingCoins > 0 && !inv.SpendCurrency(outgoingCoins))
            {
                message = "Insufficient coins for trade settlement.";
                return false;
            }

            var removedCache = new List<(ItemData item, int qty)>();
            if (outgoingItems != null)
            {
                for (int i = 0; i < outgoingItems.Count; i++)
                {
                    var line = outgoingItems[i];
                    if (line == null || string.IsNullOrEmpty(line.itemId) || line.quantity <= 0) continue;
                    var itemData = GameDataCatalog.GetItem(line.itemId);
                    if (itemData == null || !inv.RemoveItem(itemData, line.quantity))
                    {
                        // Full rollback on failure
                        for (int r = 0; r < removedCache.Count; r++)
                        {
                            inv.TryAddItem(removedCache[r].item, removedCache[r].qty, InventoryManager.ItemGrantSource.Restored, out _);
                        }
                        if (outgoingCoins > 0) inv.AddCurrency(outgoingCoins);
                        message = $"Failed to transfer {line.itemId}; trade rolled back cleanly.";
                        return false;
                    }
                    removedCache.Add((itemData, line.quantity));

                    if (CookingContent.IsCookedDish(line.itemId) || CookingContent.IsPreparedBase(line.itemId))
                    {
                        for (int k = 0; k < line.quantity; k++) CookingState.ConsumeCarriedBatch(line.itemId, out _, out _);
                    }
                }
            }

            // 2. Grant incoming coins & items
            if (incomingCoins > 0) inv.AddCurrency(incomingCoins);
            if (incomingItems != null)
            {
                for (int i = 0; i < incomingItems.Count; i++)
                {
                    var line = incomingItems[i];
                    if (line == null || string.IsNullOrEmpty(line.itemId) || line.quantity <= 0) continue;
                    var itemData = GameDataCatalog.GetItem(line.itemId);
                    if (itemData == null) continue;
                    inv.TryAddItem(itemData, line.quantity, InventoryManager.ItemGrantSource.Rewarded, out _);
                    if (CookingContent.IsCookedDish(line.itemId) || CookingContent.IsPreparedBase(line.itemId))
                    {
                        CookingState.RecordPreparedOrCookedBatch(line.itemId, CulinaryQuality.Home, line.quantity, 0.95f);
                    }
                }
            }

            WorldPersistenceManager.Instance?.MarkDirty();
            message = MarketEconomyManager.L("market.trade.completed", "Player trade completed!");
            lastTradeStatusMessage = message;
            OnTradeStateChanged?.Invoke();
            return true;
        }

        private bool ValidateLocalOfferAvailable(IReadOnlyList<TradeOfferLine> items, int coins, out string message)
        {
            var inv = InventoryManager.Instance;
            if (inv == null)
            {
                message = "Inventory unavailable.";
                return false;
            }

            if (coins < 0 || inv.Currency < coins)
            {
                message = MarketEconomyManager.L("vendor.insufficient_funds", "Not enough coins for that offer.");
                return false;
            }

            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    var line = items[i];
                    if (line == null || string.IsNullOrEmpty(line.itemId)) continue;
                    if (line.quantity <= 0 || line.quantity > 99)
                    {
                        message = "Trade item quantity must be between 1 and 99.";
                        return false;
                    }
                    int held = inv.GetItemCountById(line.itemId);
                    if (held < line.quantity)
                    {
                        var itemData = GameDataCatalog.GetItem(line.itemId);
                        string itemName = MarketCatalog.GetItemDisplayName(itemData, line.itemId);
                        message = $"You need {itemName} x{line.quantity} (have x{held}).";
                        return false;
                    }
                }
            }

            message = string.Empty;
            return true;
        }

        private void HandleTradeProposed(Dictionary<string, object> payload)
        {
            activeTrade = ParseTradeView(payload);
            lastTradeStatusMessage = activeTrade != null
                ? $"Trade invite: {activeTrade.proposerName} <-> {activeTrade.targetName}"
                : string.Empty;
            OnTradeStateChanged?.Invoke();
        }

        private void HandleTradeUpdated(Dictionary<string, object> payload)
        {
            activeTrade = ParseTradeView(payload);
            OnTradeStateChanged?.Invoke();
        }

        private void HandleTradeCompleted(Dictionary<string, object> payload)
        {
            var settled = ParseTradeView(payload);
            if (settled == null || string.IsNullOrEmpty(settled.tradeId)) return;
            if (!settledTradeIds.Add(settled.tradeId)) return;

            string localId = RealtimeManager.Instance != null ? RealtimeManager.Instance.LocalPlayerId : string.Empty;
            bool isProposer = string.Equals(settled.proposerId, localId, StringComparison.Ordinal);

            var outItems = isProposer ? settled.proposerItems : settled.targetItems;
            int outCoins = isProposer ? settled.proposerCoins : settled.targetCoins;
            var inItems = isProposer ? settled.targetItems : settled.proposerItems;
            int inCoins = isProposer ? settled.targetCoins : settled.proposerCoins;

            TryApplyAtomicSwap(outItems, outCoins, inItems, inCoins, out lastTradeStatusMessage);
            activeTrade = null;
            OnTradeStateChanged?.Invoke();
        }

        private void HandleTradeCancelled(Dictionary<string, object> payload)
        {
            string reason = MiniJson.GetString(payload, "reason", "Trade cancelled.");
            activeTrade = null;
            lastTradeStatusMessage = reason;
            OnTradeStateChanged?.Invoke();
        }

        private void HandleTradeRejected(Dictionary<string, object> payload)
        {
            lastTradeStatusMessage = MiniJson.GetString(payload, "reason", "Trade request rejected.");
            OnTradeStateChanged?.Invoke();
        }

        private void HandleStallListingsUpdated(Dictionary<string, object> payload)
        {
            remoteStalls.Clear();
            if (payload != null && payload.TryGetValue("stalls", out object rawObj) && rawObj is List<object> rawList)
            {
                string localId = RealtimeManager.Instance != null ? RealtimeManager.Instance.LocalPlayerId : string.Empty;
                for (int i = 0; i < rawList.Count; i++)
                {
                    var obj = MiniJson.AsObject(rawList[i]);
                    if (obj == null) continue;
                    string sellerId = MiniJson.GetString(obj, "sellerId");
                    if (string.IsNullOrEmpty(sellerId) || sellerId == localId) continue;

                    var listing = new RemoteStallView
                    {
                        sellerId = sellerId,
                        sellerName = MiniJson.GetString(obj, "sellerName", "Merchant"),
                        shopName = MiniJson.GetString(obj, "shopName", "Santhai Stall"),
                        shopTier = (int)MiniJson.GetNumber(obj, "shopTier", 0)
                    };

                    if (obj.TryGetValue("slots", out object slotsObj) && slotsObj is List<object> slotList)
                    {
                        for (int s = 0; s < slotList.Count; s++)
                        {
                            var sObj = MiniJson.AsObject(slotList[s]);
                            if (sObj == null) continue;
                            listing.slots.Add(new RemoteStallSlotView
                            {
                                itemId = MiniJson.GetString(sObj, "itemId"),
                                quantity = (int)MiniJson.GetNumber(sObj, "quantity", 0),
                                unitPrice = (int)MiniJson.GetNumber(sObj, "unitPrice", 0),
                                quality = (int)MiniJson.GetNumber(sObj, "quality", 1),
                                freshness = (float)MiniJson.GetNumber(sObj, "freshness", 1.0)
                            });
                        }
                    }

                    remoteStalls.Add(listing);
                }
            }
            OnTradeStateChanged?.Invoke();
        }

        private void HandleStallPurchaseCompleted(Dictionary<string, object> payload)
        {
            if (payload == null) return;
            string localId = RealtimeManager.Instance != null ? RealtimeManager.Instance.LocalPlayerId : string.Empty;
            string buyerId = MiniJson.GetString(payload, "buyerId");
            string sellerId = MiniJson.GetString(payload, "sellerId");
            string buyerName = MiniJson.GetString(payload, "buyerName", "Explorer");
            string itemId = MiniJson.GetString(payload, "itemId");
            int qty = (int)MiniJson.GetNumber(payload, "quantity", 0);
            int totalCoins = (int)MiniJson.GetNumber(payload, "totalCoins", 0);
            int quality = (int)MiniJson.GetNumber(payload, "quality", 1);
            float freshness = (float)MiniJson.GetNumber(payload, "freshness", 1.0);

            if (string.Equals(sellerId, localId, StringComparison.Ordinal))
            {
                MarketEconomyManager.Instance?.HandleRemotePlayerStallPurchase(itemId, qty, totalCoins, buyerName);
                lastTradeStatusMessage = $"{buyerName} bought {itemId} x{qty} from your stall (+{totalCoins} coins)!";
            }
            else if (string.Equals(buyerId, localId, StringComparison.Ordinal))
            {
                var inv = InventoryManager.Instance;
                var item = GameDataCatalog.GetItem(itemId);
                if (inv != null && item != null && totalCoins > 0 && inv.SpendCurrency(totalCoins))
                {
                    inv.TryAddItem(item, qty, InventoryManager.ItemGrantSource.Rewarded, out _);
                    if (CookingContent.IsCookedDish(itemId) || CookingContent.IsPreparedBase(itemId))
                    {
                        CookingState.RecordPreparedOrCookedBatch(itemId, (CulinaryQuality)quality, qty, freshness);
                    }
                    WorldPersistenceManager.Instance?.MarkDirty();
                    lastTradeStatusMessage = $"Purchased {MarketCatalog.GetItemDisplayName(item, itemId)} x{qty} from remote stall (-{totalCoins} coins)!";
                }
            }
            OnTradeStateChanged?.Invoke();
        }

        private void HandleLeftRoom()
        {
            activeTrade = null;
            remoteStalls.Clear();
            OnTradeStateChanged?.Invoke();
        }

        private static List<object> SerializeOfferLines(IReadOnlyList<TradeOfferLine> lines)
        {
            var list = new List<object>();
            if (lines == null) return list;
            for (int i = 0; i < lines.Count; i++)
            {
                var l = lines[i];
                if (l == null || string.IsNullOrEmpty(l.itemId) || l.quantity <= 0) continue;
                list.Add(new Dictionary<string, object>
                {
                    { "itemId", l.itemId },
                    { "quantity", l.quantity }
                });
            }
            return list;
        }

        private static TradeSessionView ParseTradeView(Dictionary<string, object> payload)
        {
            if (payload == null) return null;
            var view = new TradeSessionView
            {
                tradeId = MiniJson.GetString(payload, "tradeId"),
                status = MiniJson.GetString(payload, "status", "Pending"),
                proposerId = MiniJson.GetString(payload, "proposerId"),
                proposerName = MiniJson.GetString(payload, "proposerName", "Explorer"),
                targetId = MiniJson.GetString(payload, "targetId"),
                targetName = MiniJson.GetString(payload, "targetName", "Explorer")
            };

            if (payload.TryGetValue("proposerOffer", out object pObj))
            {
                ParseOfferSide(MiniJson.AsObject(pObj), view.proposerItems, out view.proposerCoins, out view.proposerConfirmed);
            }
            if (payload.TryGetValue("targetOffer", out object tObj))
            {
                ParseOfferSide(MiniJson.AsObject(tObj), view.targetItems, out view.targetCoins, out view.targetConfirmed);
            }
            return view;
        }

        private static void ParseOfferSide(Dictionary<string, object> side, List<TradeOfferLine> dstItems, out int coins, out bool confirmed)
        {
            coins = 0;
            confirmed = false;
            if (side == null) return;
            coins = (int)MiniJson.GetNumber(side, "coins", 0);
            confirmed = MiniJson.GetBool(side, "confirmed", false);
            if (side.TryGetValue("items", out object itemsObj) && itemsObj is List<object> list)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    var obj = MiniJson.AsObject(list[i]);
                    if (obj == null) continue;
                    string id = MiniJson.GetString(obj, "itemId");
                    int qty = (int)MiniJson.GetNumber(obj, "quantity", 0);
                    if (!string.IsNullOrEmpty(id) && qty > 0)
                    {
                        dstItems.Add(new TradeOfferLine { itemId = id, quantity = qty });
                    }
                }
            }
        }
    }
}
