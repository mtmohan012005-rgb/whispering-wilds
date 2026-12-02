using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WhisperingWilds.Core;
using WhisperingWilds.Data;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Online;
using WhisperingWilds.Player;
using WhisperingWilds.World;

namespace WhisperingWilds.UI
{
    /// <summary>
    /// Full interactive Phase 3 Santhai Bazaar, Wholesale Contract Ledger, and Multiplayer
    /// Player Trading / Co-op Stall Browser UI built cleanly at runtime without extra prefab dependencies.
    /// Open/close with [B] or by interacting with any regional <see cref="PlayerShopStallInteractable"/> or <see cref="WholesaleOrderBoardInteractable"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class MarketShopUI : MonoBehaviour
    {
        public enum MarketTab
        {
            MyShop = 0,
            WholesaleOrders = 1,
            PlayerTrade = 2
        }

        public static MarketShopUI Instance { get; private set; }

        private RectTransform panelRoot;
        private RectTransform contentRoot;
        private Text titleText;
        private Text statusBannerText;
        private Font font;

        private bool isOpen;
        private MarketTab activeTab = MarketTab.MyShop;
        private GameState stateBeforeOpen = GameState.Gameplay;
        private PlayerInputHandler input;
        private bool subscribed;

        private readonly List<TradeOfferLine> draftOfferItems = new List<TradeOfferLine>();
        private int draftOfferCoins;

        public bool IsOpen => isOpen;

        public static MarketShopUI EnsureInstance()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<MarketShopUI>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var hudMgr = HUDManager.Instance != null ? HUDManager.Instance : FindAnyObjectByType<HUDManager>();
            GameObject host = hudMgr != null ? hudMgr.gameObject : GameObject.Find("HUD_Canvas");
            if (host == null)
            {
                host = new GameObject("MarketShopCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = host.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 60;
                var scaler = host.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                if (Application.isPlaying) DontDestroyOnLoad(host);
            }

            return host.AddComponent<MarketShopUI>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            font = LocalizedFontProvider.Font;
            BuildPanel();
        }

        private void OnEnable() => SubscribeEvents();
        private void OnDisable() => UnsubscribeEvents();

        private void Start()
        {
            GameplayContentRegistry.EnsureAllInitialized();
            MarketEconomyManager.EnsureInstance();
            PlayerTradeManager.EnsureInstance();
            input = FindAnyObjectByType<PlayerInputHandler>();
            SubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (input == null) input = FindAnyObjectByType<PlayerInputHandler>();
            if (input == null) return;

            if (input.BazaarTriggered)
            {
                input.ConsumeBazaar();
                if (isOpen)
                {
                    Close();
                }
                else if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Gameplay)
                {
                    Open(MarketTab.MyShop);
                }
            }
            else if (isOpen && input.CancelTriggered)
            {
                input.ConsumeCancel();
                Close();
            }
        }

        private void SubscribeEvents()
        {
            if (subscribed) return;
            subscribed = true;

            MarketEconomyManager.OnMarketStateChanged += HandleStateUpdated;
            PlayerTradeManager.OnTradeStateChanged += HandleStateUpdated;
            if (InventoryManager.Instance != null) InventoryManager.Instance.OnInventoryChanged += HandleStateUpdated;
            if (LocalizationManager.Instance != null) LocalizationManager.Instance.OnLanguageChanged += OnLanguageChanged;
        }

        private void UnsubscribeEvents()
        {
            if (!subscribed) return;
            subscribed = false;

            MarketEconomyManager.OnMarketStateChanged -= HandleStateUpdated;
            PlayerTradeManager.OnTradeStateChanged -= HandleStateUpdated;
            if (InventoryManager.Instance != null) InventoryManager.Instance.OnInventoryChanged -= HandleStateUpdated;
            if (LocalizationManager.Instance != null) LocalizationManager.Instance.OnLanguageChanged -= OnLanguageChanged;
        }

        private void OnLanguageChanged(Language _)
        {
            font = LocalizedFontProvider.Font;
            if (isOpen) Refresh();
        }

        private void HandleStateUpdated()
        {
            if (isOpen) Refresh();
        }

        public void Open(MarketTab tab = MarketTab.MyShop)
        {
            MarketEconomyManager.EnsureInstance();
            PlayerTradeManager.EnsureInstance();

            if (!isOpen)
            {
                stateBeforeOpen = GameManager.Instance != null ? GameManager.Instance.CurrentState : GameState.Gameplay;
                isOpen = true;
                if (GameManager.Instance != null && stateBeforeOpen == GameState.Gameplay)
                {
                    GameManager.Instance.SetGameState(GameState.Paused);
                }
            }

            activeTab = tab;
            ApplyVisibility();
            Refresh();
        }

        public void Close()
        {
            if (!isOpen) return;
            isOpen = false;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused)
            {
                GameManager.Instance.SetGameState(stateBeforeOpen == GameState.Paused ? GameState.Gameplay : stateBeforeOpen);
            }
            ApplyVisibility();
        }

        private void ApplyVisibility()
        {
            if (panelRoot != null) panelRoot.gameObject.SetActive(isOpen);

            if (isOpen)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Gameplay)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        public void Refresh()
        {
            if (panelRoot == null || contentRoot == null) return;

            for (int i = contentRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(contentRoot.GetChild(i).gameObject);
            }

            var market = MarketEconomyManager.EnsureInstance();
            var inv = InventoryManager.Instance;
            int wallet = inv != null ? inv.Currency : 0;
            string activeRegion = RegionalSceneManager.Instance != null
                ? MarketCatalog.NormalizeRegionId(RegionalSceneManager.Instance.ActiveRegionId)
                : "chennai";

            if (titleText != null)
            {
                titleText.text = MarketEconomyManager.L("market.ui.title",
                    "Tamil Nadu Santhai Bazaar & Trade Guild   •   {0} Coins   •   Region: {1}",
                    wallet, activeRegion.ToUpperInvariant());
            }

            if (statusBannerText != null)
            {
                var tradeMgr = PlayerTradeManager.Instance;
                string extra = tradeMgr != null && !string.IsNullOrEmpty(tradeMgr.LastTradeStatusMessage)
                    ? $"  |  {tradeMgr.LastTradeStatusMessage}"
                    : string.Empty;
                statusBannerText.text = MarketEconomyManager.L("market.ui.controls_hint", "[B] / [Esc] Close{0}", extra);
            }

            BuildTabStrip();

            switch (activeTab)
            {
                case MarketTab.WholesaleOrders:
                    BuildWholesaleTab(market, activeRegion);
                    break;
                case MarketTab.PlayerTrade:
                    BuildPlayerTradeTab(market, activeRegion);
                    break;
                default:
                    BuildMyShopTab(market, activeRegion);
                    break;
            }
        }

        private void BuildTabStrip()
        {
            var bar = CreateHorizontalRow(40f);
            AddActionButton(bar,
                MarketEconomyManager.L("market.tab.my_shop", "1. My Santhai Stall"),
                activeTab == MarketTab.MyShop ? new Color(0.20f, 0.56f, 0.36f) : new Color(0.18f, 0.24f, 0.28f),
                () => { activeTab = MarketTab.MyShop; Refresh(); },
                240f);

            AddActionButton(bar,
                MarketEconomyManager.L("market.tab.wholesale", "2. Wholesale Contracts"),
                activeTab == MarketTab.WholesaleOrders ? new Color(0.20f, 0.56f, 0.36f) : new Color(0.18f, 0.24f, 0.28f),
                () => { activeTab = MarketTab.WholesaleOrders; Refresh(); },
                250f);

            AddActionButton(bar,
                MarketEconomyManager.L("market.tab.player_trade", "3. Co-op & Player Trade"),
                activeTab == MarketTab.PlayerTrade ? new Color(0.20f, 0.56f, 0.36f) : new Color(0.18f, 0.24f, 0.28f),
                () => { activeTab = MarketTab.PlayerTrade; Refresh(); },
                250f);

            AddActionButton(bar,
                MarketEconomyManager.L("ui.close", "Close"),
                new Color(0.55f, 0.20f, 0.20f),
                Close,
                120f);
        }

        private void BuildMyShopTab(MarketEconomyManager market, string regionId)
        {
            // 1. Shop ownership, progression, cashbox & NPC customer simulation controls
            var headerRow = CreateHorizontalRow(38f);
            if (!market.ShopOwned)
            {
                AddRowLabel(headerRow,
                    MarketEconomyManager.L("market.ui.unclaimed", "Claim your free Santhai Street Basket to display goods for town NPCs & co-op visitors."),
                    16, new Color(1f, 0.92f, 0.65f), 640f);

                AddActionButton(headerRow,
                    MarketEconomyManager.L("market.ui.claim_btn", "Claim Free Stall"),
                    new Color(0.22f, 0.58f, 0.30f),
                    () =>
                    {
                        market.ClaimStarterShop(regionId, out string msg);
                        Notify(msg);
                    },
                    190f);
            }
            else
            {
                int taxPct = Mathf.RoundToInt(MarketCatalog.GetMarketTaxRate(market.CurrentTier) * 100f);
                AddRowLabel(headerRow,
                    $"{MarketCatalog.GetShopTierTitle(market.CurrentTier)}  |  Rep: {market.Reputation}  |  Tax: {taxPct}%  |  Cashbox: {market.PendingRevenueCoins}c",
                    16, new Color(0.88f, 0.96f, 0.88f), 540f);

                AddActionButton(headerRow,
                    MarketEconomyManager.L("market.ui.collect_btn", "Collect {0}c", market.PendingRevenueCoins),
                    market.PendingRevenueCoins > 0 ? new Color(0.75f, 0.56f, 0.14f) : new Color(0.28f, 0.28f, 0.30f),
                    () =>
                    {
                        market.CollectRevenue(out _, out string msg);
                        Notify(msg);
                    },
                    155f);

                if (market.CurrentTier < ShopTier.GrandHeritageEmporium)
                {
                    var nextTier = market.CurrentTier + 1;
                    int cost = MarketCatalog.GetUpgradeCost(nextTier);
                    int rep = MarketCatalog.GetRequiredReputation(nextTier);
                    AddActionButton(headerRow,
                        MarketEconomyManager.L("market.ui.upgrade_btn", "Upgrade ({0}c / {1}r)", cost, rep),
                        new Color(0.20f, 0.45f, 0.65f),
                        () =>
                        {
                            market.TryUpgradeShopTier(out string msg);
                            Notify(msg);
                        },
                        210f);
                }
            }

            // 2. Peak regional demand banner
            var peakQuotes = market.GetActiveRegionPeakDemand(3);
            if (peakQuotes.Count > 0)
            {
                var sb = new System.Text.StringBuilder();
                sb.Append(MarketEconomyManager.L("market.ui.peak_prefix", "Today's Peak Regional Demand: "));
                for (int i = 0; i < peakQuotes.Count; i++)
                {
                    if (i > 0) sb.Append("   |   ");
                    var item = GameDataCatalog.GetItem(peakQuotes[i].itemId);
                    string name = MarketCatalog.GetItemDisplayName(item, peakQuotes[i].itemId);
                    sb.Append($"{name} ({peakQuotes[i].multiplier:0.00}x • {peakQuotes[i].marketUnitPrice}c)");
                }
                AddTextLine(sb.ToString(), 14, new Color(0.65f, 0.92f, 0.85f));
            }

            // 3. Active Stall Slots
            AddHeading(MarketEconomyManager.L("market.ui.stall_slots_heading", "YOUR DISPLAY SLOTS ({0}/{1})", market.StallSlots.Count, market.MaxStallSlots));
            if (market.StallSlots.Count == 0)
            {
                AddTextLine(MarketEconomyManager.L("market.ui.no_slots", "Your stall table is empty. Stock produce, fish, dairy, timber, crafts or cooked meals below!"),
                    15, new Color(0.75f, 0.78f, 0.82f));
            }
            else
            {
                for (int i = 0; i < market.StallSlots.Count && i < 6; i++)
                {
                    int idx = i;
                    var slot = market.StallSlots[idx];
                    var item = GameDataCatalog.GetItem(slot.itemId);
                    string name = MarketCatalog.GetItemDisplayName(item, slot.itemId);
                    string extraFresh = CookingContent.IsCookedDish(slot.itemId) || CookingContent.IsPreparedBase(slot.itemId)
                        ? $" • {Mathf.RoundToInt(slot.freshness * 100f)}% fresh"
                        : string.Empty;

                    var row = CreateHorizontalRow(32f);
                    AddRowLabel(row,
                        $"{name} x{slot.quantity}  —  {slot.unitPrice}c/ea ({MarketCatalog.GetPricingTierLabel(slot.pricingTier)}{extraFresh})",
                        15, new Color(1f, 0.95f, 0.82f), 580f);

                    AddActionButton(row,
                        MarketEconomyManager.L("market.ui.cycle_price_btn", "Cycle Price"),
                        new Color(0.24f, 0.42f, 0.56f),
                        () =>
                        {
                            market.CycleSlotPricingTier(idx, out string msg);
                            Notify(msg);
                        },
                        130f);

                    AddActionButton(row,
                        MarketEconomyManager.L("market.ui.withdraw_btn", "Withdraw"),
                        new Color(0.46f, 0.30f, 0.22f),
                        () =>
                        {
                            market.TryWithdrawStallSlot(idx, out string msg);
                            Notify(msg);
                        },
                        120f);
                }
            }

            // 4. Carry Satchel Tradable Goods across all occupations
            AddHeading(MarketEconomyManager.L("market.ui.satchel_goods_heading", "STOCK FROM YOUR SATCHEL (ALL OCCUPATIONS)"));
            var inv = InventoryManager.Instance;
            int shownGoods = 0;
            if (inv != null)
            {
                var time = WorldTimeSystem.Instance;
                var season = time != null ? time.CurrentSeason : TamilNaduSeason.NortheastMonsoon;
                var weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
                int day = time != null ? time.Day : 15;

                for (int i = 0; i < inv.Slots.Count && shownGoods < 6; i++)
                {
                    var s = inv.Slots[i];
                    if (s == null || s.item == null || s.count <= 0) continue;
                    string id = s.item.itemId;
                    if (MarketCatalog.GetSectorForItem(id) == OccupationSector.General) continue;

                    CulinaryQuality q = CulinaryQuality.Home;
                    float f = 1f;
                    bool isCulinary = CookingContent.IsCookedDish(id) || CookingContent.IsPreparedBase(id);
                    if (isCulinary) CookingState.PeekBestCarriedBatch(id, out q, out f);

                    float mult = MarketCatalog.ComputeRegionalDemandMultiplier(id, regionId, season, weather, day);
                    int quote = market.ComputeSuggestedUnitPrice(id, regionId, q, f, PricingTier.Fair);
                    bool spoiled = isCulinary && CookingCatalog.IsSpoiled(f);

                    var row = CreateHorizontalRow(32f);
                    string sectorLabel = MarketCatalog.GetSectorLabel(MarketCatalog.GetSectorForItem(id));
                    string itemDisp = MarketCatalog.GetItemDisplayName(s.item, id);
                    string lineText = spoiled
                        ? $"[{sectorLabel}] {itemDisp} x{s.count} (Spoiled — compost first)"
                        : $"[{sectorLabel}] {itemDisp} x{s.count}  •  Market: {quote}c ({mult:0.00}x)";

                    AddRowLabel(row, lineText, 14, spoiled ? new Color(0.95f, 0.45f, 0.40f) : new Color(0.86f, 0.92f, 0.98f), 600f);

                    if (!spoiled)
                    {
                        string captureId = id;
                        AddActionButton(row,
                            MarketEconomyManager.L("market.ui.list_1", "List x1"),
                            new Color(0.18f, 0.48f, 0.34f),
                            () =>
                            {
                                market.TryListItemFromInventory(captureId, 1, PricingTier.Fair, out string msg, regionId);
                                Notify(msg);
                            },
                            110f);

                        if (s.count >= 5)
                        {
                            AddActionButton(row,
                                MarketEconomyManager.L("market.ui.list_5", "List x5"),
                                new Color(0.14f, 0.38f, 0.28f),
                                () =>
                                {
                                    market.TryListItemFromInventory(captureId, 5, PricingTier.Fair, out string msg, regionId);
                                    Notify(msg);
                                },
                                110f);
                        }
                    }
                    shownGoods++;
                }
            }

            if (shownGoods == 0)
            {
                AddTextLine(MarketEconomyManager.L("market.ui.no_tradables", "Carry farm crops, timber, fish, dairy, artisan crafts or fresh meals to stock your stall."),
                    14, new Color(0.75f, 0.78f, 0.82f));
            }

            // 5. Recent NPC Customer Log
            if (market.RecentCustomerLogs.Count > 0)
            {
                AddHeading(MarketEconomyManager.L("market.ui.recent_buyers_heading", "RECENT SANTHAI BUYERS & GUILD LOG"));
                for (int i = 0; i < market.RecentCustomerLogs.Count && i < 3; i++)
                {
                    AddTextLine($"• {market.RecentCustomerLogs[i]}", 14, new Color(0.98f, 0.88f, 0.62f));
                }
            }
        }

        private void BuildWholesaleTab(MarketEconomyManager market, string activeRegion)
        {
            AddHeading(MarketEconomyManager.L("market.ui.wholesale_heading", "TAMIL NADU REGIONAL WHOLESALE GUILD CONTRACTS"));

            bool tamil = LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil;
            var orders = MarketCatalog.GetAllWholesaleOrders();
            var inv = InventoryManager.Instance;

            for (int i = 0; i < orders.Count; i++)
            {
                var order = orders[i];
                bool fulfilled = market.IsOrderFulfilled(order.orderId);
                bool canFulfill = market.CanFulfillWholesaleOrder(order.orderId, out int payout, out _);
                bool localMatch = string.Equals(order.regionId, activeRegion, StringComparison.OrdinalIgnoreCase);

                var reqSummary = new System.Text.StringBuilder();
                for (int r = 0; r < order.requirements.Length; r++)
                {
                    if (r > 0) reqSummary.Append(", ");
                    var req = order.requirements[r];
                    var item = GameDataCatalog.GetItem(req.itemId);
                    string iName = MarketCatalog.GetItemDisplayName(item, req.itemId);
                    int held = inv != null ? inv.GetItemCountById(req.itemId) : 0;
                    reqSummary.Append($"{iName} {held}/{req.count}");
                }

                string title = tamil ? order.titleTa : order.titleEn;
                string badge = localMatch ? "[LOCAL] " : string.Empty;
                string label = $"{badge}{title}  (+{order.reputationReward} rep, {order.payoutMultiplier:0.00}x)  ->  {reqSummary}";

                var row = CreateHorizontalRow(36f);
                Color textColor = fulfilled
                    ? new Color(0.55f, 0.88f, 0.60f)
                    : (canFulfill ? new Color(1f, 0.94f, 0.65f) : new Color(0.84f, 0.88f, 0.92f));
                AddRowLabel(row, label, 14, textColor, 760f);

                if (fulfilled)
                {
                    AddRowLabel(row, MarketEconomyManager.L("market.ui.delivered_tag", "Delivered Today"), 14, new Color(0.55f, 0.95f, 0.60f), 160f);
                }
                else
                {
                    string captureId = order.orderId;
                    AddActionButton(row,
                        canFulfill
                            ? MarketEconomyManager.L("market.ui.fulfill_btn", "Deliver (+{0}c)", payout)
                            : MarketEconomyManager.L("market.ui.need_items_btn", "Missing Goods"),
                        canFulfill ? new Color(0.20f, 0.56f, 0.34f) : new Color(0.28f, 0.28f, 0.30f),
                        () =>
                        {
                            market.TryFulfillWholesaleOrder(captureId, out string msg);
                            Notify(msg);
                        },
                        165f);
                }
            }
        }

        private void BuildPlayerTradeTab(MarketEconomyManager market, string regionId)
        {
            var rt = RealtimeManager.Instance;
            var tradeMgr = PlayerTradeManager.EnsureInstance();

            AddHeading(MarketEconomyManager.L("market.ui.coop_peers_heading", "CO-OP EXPLORERS IN ROOM"));
            if (rt == null || !tradeMgr.IsOnlineRoomActive)
            {
                AddTextLine(MarketEconomyManager.L("market.trade.need_multiplayer",
                    "Join or host a co-op room in the Multiplayer Lobby to trade items/coins or shop at friends' Santhai stalls."),
                    15, new Color(0.95f, 0.84f, 0.62f));
            }
            else
            {
                var peers = rt.GetPeerSnapshots();
                if (peers.Count == 0)
                {
                    AddTextLine(MarketEconomyManager.L("market.ui.no_peers", "No other players in room {0} yet. Share the invite code to trade!", rt.CurrentRoom),
                        14, new Color(0.75f, 0.80f, 0.84f));
                }
                else
                {
                    for (int i = 0; i < peers.Count; i++)
                    {
                        var peer = peers[i];
                        string peerId = peer.id;
                        string distBadge = peer.isSameRegion
                            ? $"{peer.regionId} • {peer.distanceMeters:F0}m"
                            : $"{peer.regionId} • other region";
                        var row = CreateHorizontalRow(34f);
                        AddRowLabel(row, $"{peer.name} [{distBadge}]", 15, Color.white, 560f);
                        AddActionButton(row,
                            MarketEconomyManager.L("market.ui.invite_trade_btn", "Propose Trade"),
                            new Color(0.20f, 0.48f, 0.62f),
                            () =>
                            {
                                SyncDraftFromBestInventoryIfEmpty();
                                tradeMgr.ProposeTrade(peerId, draftOfferItems, draftOfferCoins, out string msg);
                                Notify(msg);
                            },
                            175f);
                    }
                }
            }

            // Active P2P Trade Session
            AddHeading(MarketEconomyManager.L("market.ui.active_trade_heading", "PLAYER-TO-PLAYER TRADE SESSION"));
            var session = tradeMgr.ActiveTrade;
            if (session == null)
            {
                AddTextLine(MarketEconomyManager.L("market.ui.no_active_trade", "No active trade session."), 14, new Color(0.75f, 0.78f, 0.82f));
            }
            else
            {
                string localId = rt != null ? rt.LocalPlayerId : string.Empty;
                bool isProposer = string.Equals(session.proposerId, localId, StringComparison.Ordinal);

                AddTextLine($"{session.proposerName}: {FormatOfferSummary(session.proposerItems, session.proposerCoins)} {(session.proposerConfirmed ? "[CONFIRMED]" : "[Editing]")}",
                    15, new Color(0.92f, 0.96f, 0.88f));
                AddTextLine($"{session.targetName}: {FormatOfferSummary(session.targetItems, session.targetCoins)} {(session.targetConfirmed ? "[CONFIRMED]" : "[Editing]")}",
                    15, new Color(0.88f, 0.94f, 1f));

                var ctrlRow = CreateHorizontalRow(36f);
                if (string.Equals(session.status, "Pending", StringComparison.OrdinalIgnoreCase) && !isProposer)
                {
                    AddActionButton(ctrlRow, MarketEconomyManager.L("market.ui.accept_btn", "Accept Invite"), new Color(0.18f, 0.56f, 0.34f),
                        () => { tradeMgr.RespondToTrade(true, out string msg); Notify(msg); }, 155f);
                    AddActionButton(ctrlRow, MarketEconomyManager.L("market.ui.decline_btn", "Decline"), new Color(0.55f, 0.22f, 0.22f),
                        () => { tradeMgr.RespondToTrade(false, out string msg); Notify(msg); }, 135f);
                }
                else
                {
                    AddActionButton(ctrlRow, "+Add Best Item", new Color(0.24f, 0.44f, 0.56f),
                        () =>
                        {
                            AddBestItemToDraft();
                            tradeMgr.UpdateMyOffer(draftOfferItems, draftOfferCoins, out string msg);
                            Notify(msg);
                        }, 155f);

                    AddActionButton(ctrlRow, "+25 Coins", new Color(0.52f, 0.42f, 0.16f),
                        () =>
                        {
                            draftOfferCoins += 25;
                            tradeMgr.UpdateMyOffer(draftOfferItems, draftOfferCoins, out string msg);
                            Notify(msg);
                        }, 130f);

                    AddActionButton(ctrlRow, MarketEconomyManager.L("market.ui.confirm_trade_btn", "Confirm Trade"), new Color(0.18f, 0.58f, 0.34f),
                        () => { tradeMgr.ConfirmActiveTrade(out string msg); Notify(msg); }, 160f);

                    AddActionButton(ctrlRow, MarketEconomyManager.L("market.ui.cancel_trade_btn", "Cancel"), new Color(0.55f, 0.22f, 0.22f),
                        () => { tradeMgr.CancelActiveTrade(); }, 120f);
                }
            }

            // Co-op Remote Player Stalls
            AddHeading(MarketEconomyManager.L("market.ui.remote_stalls_heading", "CO-OP PLAYER SANTHAI STALLS IN THIS ROOM"));
            if (tradeMgr.RemoteStalls.Count == 0)
            {
                AddTextLine(MarketEconomyManager.L("market.ui.no_remote_stalls", "No remote player stalls published in this room yet."),
                    14, new Color(0.75f, 0.78f, 0.82f));
            }
            else
            {
                for (int i = 0; i < tradeMgr.RemoteStalls.Count; i++)
                {
                    var stall = tradeMgr.RemoteStalls[i];
                    for (int s = 0; s < stall.slots.Count; s++)
                    {
                        var slot = stall.slots[s];
                        var item = GameDataCatalog.GetItem(slot.itemId);
                        string iName = MarketCatalog.GetItemDisplayName(item, slot.itemId);
                        var row = CreateHorizontalRow(32f);
                        AddRowLabel(row,
                            $"{stall.sellerName} ({stall.shopName}): {iName} x{slot.quantity} — {slot.unitPrice}c",
                            14, new Color(0.95f, 0.94f, 0.82f), 640f);

                        string captureSeller = stall.sellerId;
                        string captureItem = slot.itemId;
                        int price = slot.unitPrice;
                        AddActionButton(row,
                            MarketEconomyManager.L("market.ui.buy_1_btn", "Buy x1 ({0}c)", price),
                            new Color(0.20f, 0.54f, 0.34f),
                            () =>
                            {
                                tradeMgr.TryBuyFromRemoteStall(captureSeller, captureItem, 1, price, out string msg);
                                Notify(msg);
                            },
                            155f);
                    }
                }
            }
        }

        private void SyncDraftFromBestInventoryIfEmpty()
        {
            if (draftOfferItems.Count == 0 && draftOfferCoins == 0)
            {
                AddBestItemToDraft();
                if (draftOfferItems.Count == 0) draftOfferCoins = 25;
            }
        }

        private void AddBestItemToDraft()
        {
            var inv = InventoryManager.Instance;
            if (inv == null) return;
            for (int i = 0; i < inv.Slots.Count; i++)
            {
                var slot = inv.Slots[i];
                if (slot == null || slot.item == null || slot.count <= 0) continue;
                if (MarketCatalog.GetSectorForItem(slot.item.itemId) == OccupationSector.General) continue;

                draftOfferItems.Clear();
                draftOfferItems.Add(new TradeOfferLine { itemId = slot.item.itemId, quantity = 1 });
                return;
            }
        }

        private static string FormatOfferSummary(List<TradeOfferLine> items, int coins)
        {
            var parts = new List<string>();
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    var d = GameDataCatalog.GetItem(items[i].itemId);
                    parts.Add($"{MarketCatalog.GetItemDisplayName(d, items[i].itemId)} x{items[i].quantity}");
                }
            }
            if (coins > 0) parts.Add($"{coins}c");
            return parts.Count > 0 ? string.Join(", ", parts) : "Nothing";
        }

        private static void Notify(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            HUDManager.Instance?.ShowNotification(message, 3.5f);
        }

        private void AddHeading(string text)
        {
            AddTextLine(text.ToUpperInvariant(), 16, new Color(0.56f, 0.88f, 0.96f), FontStyle.Bold);
        }

        private void AddTextLine(string text, int size, Color color, FontStyle style = FontStyle.Normal)
        {
            if (contentRoot == null || string.IsNullOrEmpty(text)) return;
            var obj = new GameObject("TextLine", typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(contentRoot, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(960f, size + 12f);

            var label = obj.GetComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.text = text;
            label.alignment = TextAnchor.MiddleLeft;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            LocalizedFontProvider.Apply(label);
        }

        private RectTransform CreateHorizontalRow(float height)
        {
            var row = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(contentRoot, false);
            var rect = row.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(960f, height);

            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            return rect;
        }

        private void AddRowLabel(Transform parent, string text, int size, Color color, float width)
        {
            var obj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 30f);

            var label = obj.GetComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.text = text;
            label.alignment = TextAnchor.MiddleLeft;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            LocalizedFontProvider.Apply(label);
        }

        private void AddActionButton(Transform parent, string text, Color bgColor, UnityEngine.Events.UnityAction onClick, float width)
        {
            var btnObj = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(parent, false);
            btnObj.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 32f);
            btnObj.GetComponent<Image>().color = bgColor;

            var lblObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            lblObj.transform.SetParent(btnObj.transform, false);
            var lblRect = lblObj.GetComponent<RectTransform>();
            lblRect.anchorMin = Vector2.zero;
            lblRect.anchorMax = Vector2.one;
            lblRect.offsetMin = Vector2.zero;
            lblRect.offsetMax = Vector2.zero;

            var lbl = lblObj.GetComponent<Text>();
            lbl.font = font;
            lbl.fontSize = 14;
            lbl.fontStyle = FontStyle.Bold;
            lbl.color = Color.white;
            lbl.text = text;
            lbl.alignment = TextAnchor.MiddleCenter;
            LocalizedFontProvider.Apply(lbl);

            btnObj.GetComponent<Button>().onClick.AddListener(onClick);
        }

        private void BuildPanel()
        {
            var panelObj = new GameObject("MarketShopPanel", typeof(RectTransform), typeof(Image));
            panelObj.transform.SetParent(transform, false);

            panelRoot = panelObj.GetComponent<RectTransform>();
            panelRoot.anchorMin = new Vector2(0.5f, 0.5f);
            panelRoot.anchorMax = new Vector2(0.5f, 0.5f);
            panelRoot.pivot = new Vector2(0.5f, 0.5f);
            panelRoot.sizeDelta = new Vector2(1040f, 700f);
            panelObj.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.07f, 0.95f);

            var titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(panelRoot, false);
            var tRect = titleObj.GetComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0f, 1f);
            tRect.anchorMax = new Vector2(1f, 1f);
            tRect.pivot = new Vector2(0.5f, 1f);
            tRect.anchoredPosition = new Vector2(0f, -18f);
            tRect.sizeDelta = new Vector2(-48f, 36f);
            titleText = titleObj.GetComponent<Text>();
            titleText.font = font;
            titleText.fontSize = 22;
            titleText.fontStyle = FontStyle.Bold;
            titleText.color = new Color(1f, 0.90f, 0.58f);
            titleText.alignment = TextAnchor.MiddleLeft;
            LocalizedFontProvider.Apply(titleText);

            var statusObj = new GameObject("StatusBanner", typeof(RectTransform), typeof(Text));
            statusObj.transform.SetParent(panelRoot, false);
            var sRect = statusObj.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0f, 1f);
            sRect.anchorMax = new Vector2(1f, 1f);
            sRect.pivot = new Vector2(0.5f, 1f);
            sRect.anchoredPosition = new Vector2(0f, -54f);
            sRect.sizeDelta = new Vector2(-48f, 24f);
            statusBannerText = statusObj.GetComponent<Text>();
            statusBannerText.font = font;
            statusBannerText.fontSize = 14;
            statusBannerText.color = new Color(0.74f, 0.84f, 0.80f);
            statusBannerText.alignment = TextAnchor.MiddleLeft;
            LocalizedFontProvider.Apply(statusBannerText);

            var listObj = new GameObject("ContentList", typeof(RectTransform), typeof(VerticalLayoutGroup));
            listObj.transform.SetParent(panelRoot, false);
            contentRoot = listObj.GetComponent<RectTransform>();
            contentRoot.anchorMin = new Vector2(0f, 0f);
            contentRoot.anchorMax = new Vector2(1f, 1f);
            contentRoot.offsetMin = new Vector2(28f, 24f);
            contentRoot.offsetMax = new Vector2(-28f, -88f);

            var vlg = listObj.GetComponent<VerticalLayoutGroup>();
            vlg.childControlHeight = false;
            vlg.childControlWidth = false;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.spacing = 6f;

            panelRoot.gameObject.SetActive(false);
        }
    }
}
