using UnityEngine;
using UnityEngine.UI;
using WhisperingWilds.Data;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.World;

namespace WhisperingWilds.UI
{
    /// <summary>
    /// Event-driven HUD card on <c>HUD_Canvas</c> for Phase 3 Santhai shops and wholesale order boards.
    /// Visible only while focusing a <see cref="PlayerShopStallInteractable"/> or <see cref="WholesaleOrderBoardInteractable"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class MarketEconomyHUD : MonoBehaviour
    {
        public static MarketEconomyHUD Instance { get; private set; }

        [SerializeField] private GameObject hudRoot;
        [SerializeField] private Text titleText;
        [SerializeField] private Text statsText;
        [SerializeField] private Text detailsText;
        [SerializeField] private Image progressFillBar;
        [SerializeField] private GameObject alertIndicator;

        private PlayerShopStallInteractable focusedStall;
        private WholesaleOrderBoardInteractable focusedBoard;
        private bool subscribed;

        public static MarketEconomyHUD EnsureAttachedToHUDCanvas()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<MarketEconomyHUD>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var hudMgr = HUDManager.Instance != null ? HUDManager.Instance : FindAnyObjectByType<HUDManager>();
            GameObject canvasHost = hudMgr != null ? hudMgr.gameObject : GameObject.Find("HUD_Canvas");
            if (canvasHost == null) return null;

            return canvasHost.AddComponent<MarketEconomyHUD>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            EnsureVisualPanel();
        }

        private void OnEnable() => SubscribeEvents();
        private void OnDisable() => UnsubscribeEvents();

        private void Start()
        {
            EnsureVisualPanel();
            SubscribeEvents();
            ApplyFonts();
            RefreshHUD();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (Instance == this) Instance = null;
        }

        private void SubscribeEvents()
        {
            if (subscribed) return;
            subscribed = true;

            MarketEconomyManager.OnMarketStateChanged += RefreshHUD;
            if (InventoryManager.Instance != null) InventoryManager.Instance.OnInventoryChanged += RefreshHUD;
            if (WeatherSystem.Instance != null) WeatherSystem.Instance.OnWeatherChanged += OnWeatherChanged;
            if (LocalizationManager.Instance != null) LocalizationManager.Instance.OnLanguageChanged += OnLanguageChanged;
        }

        private void UnsubscribeEvents()
        {
            if (!subscribed) return;
            subscribed = false;

            MarketEconomyManager.OnMarketStateChanged -= RefreshHUD;
            if (InventoryManager.Instance != null) InventoryManager.Instance.OnInventoryChanged -= RefreshHUD;
            if (WeatherSystem.Instance != null) WeatherSystem.Instance.OnWeatherChanged -= OnWeatherChanged;
            if (LocalizationManager.Instance != null) LocalizationManager.Instance.OnLanguageChanged -= OnLanguageChanged;
        }

        public void SetFocusedStall(PlayerShopStallInteractable stall)
        {
            focusedBoard = null;
            focusedStall = stall;
            RefreshHUD();
        }

        public void ClearFocusedStall(PlayerShopStallInteractable stall)
        {
            if (focusedStall == stall)
            {
                focusedStall = null;
                RefreshHUD();
            }
        }

        public void SetFocusedBoard(WholesaleOrderBoardInteractable board)
        {
            focusedStall = null;
            focusedBoard = board;
            RefreshHUD();
        }

        public void ClearFocusedBoard(WholesaleOrderBoardInteractable board)
        {
            if (focusedBoard == board)
            {
                focusedBoard = null;
                RefreshHUD();
            }
        }

        private void OnWeatherChanged(WeatherType _) => RefreshHUD();

        private void OnLanguageChanged(Language _)
        {
            ApplyFonts();
            RefreshHUD();
        }

        public void RefreshHUD()
        {
            if (hudRoot == null) return;

            bool hasTarget = focusedStall != null || focusedBoard != null;
            hudRoot.SetActive(hasTarget);
            if (!hasTarget) return;

            var mgr = MarketEconomyManager.Instance;
            bool tamil = LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil;

            if (focusedStall != null)
            {
                if (mgr == null || !mgr.ShopOwned)
                {
                    if (titleText != null) titleText.text = MarketEconomyManager.L("market.hud.unclaimed_title", "Santhai Market Stall");
                    if (statsText != null) statsText.text = MarketEconomyManager.L("market.hud.unclaimed_stats", "Free Starter License | Earn Coins & Reputation");
                    if (detailsText != null) detailsText.text = MarketEconomyManager.L("market.hud.unclaimed_hint", "[E] Claim Stall  |  [B] Open Santhai Ledger");
                    if (progressFillBar != null) progressFillBar.fillAmount = 0f;
                    if (alertIndicator != null) alertIndicator.SetActive(false);
                    return;
                }

                string tierTitle = MarketCatalog.GetShopTierTitle(mgr.CurrentTier);
                int taxPct = Mathf.RoundToInt(MarketCatalog.GetMarketTaxRate(mgr.CurrentTier) * 100f);

                if (titleText != null)
                {
                    titleText.text = $"{tierTitle}  •  {(tamil ? "புகழ்" : "Rep")} {mgr.Reputation}";
                }

                if (statsText != null)
                {
                    statsText.text = MarketEconomyManager.L("market.hud.stall_stats",
                        "Slots: {0}/{1} | Cashbox: {2}c | Tax: {3}%",
                        mgr.StallSlots.Count, mgr.MaxStallSlots, mgr.PendingRevenueCoins, taxPct);
                }

                if (detailsText != null)
                {
                    string topDemandPart = string.Empty;
                    var quotes = mgr.GetActiveRegionPeakDemand(1);
                    if (quotes.Count > 0)
                    {
                        var topItem = GameDataCatalog.GetItem(quotes[0].itemId);
                        string itemName = MarketCatalog.GetItemDisplayName(topItem, quotes[0].itemId);
                        topDemandPart = $"Peak: {itemName} ({quotes[0].multiplier:0.00}x)";
                    }

                    string lastSale = mgr.RecentCustomerLogs.Count > 0 ? mgr.RecentCustomerLogs[0] : "[E] Shop | [Q] Price | [F] Stock/Collect | [B] Trade";
                    detailsText.text = string.IsNullOrEmpty(topDemandPart) ? lastSale : $"{topDemandPart}  •  {lastSale}";
                }

                if (progressFillBar != null)
                {
                    if (mgr.CurrentTier == ShopTier.GrandHeritageEmporium)
                    {
                        progressFillBar.fillAmount = 1f;
                    }
                    else
                    {
                        int nextRep = MarketCatalog.GetRequiredReputation(mgr.CurrentTier + 1);
                        progressFillBar.fillAmount = nextRep > 0 ? Mathf.Clamp01((float)mgr.Reputation / nextRep) : 1f;
                    }
                }

                if (alertIndicator != null)
                {
                    alertIndicator.SetActive(mgr.PendingRevenueCoins > 0);
                }
                return;
            }

            if (focusedBoard != null)
            {
                var order = focusedBoard.SelectedOrder;
                if (order == null) return;

                string orderTitle = tamil ? order.titleTa : order.titleEn;
                bool fulfilled = mgr != null && mgr.IsOrderFulfilled(order.orderId);
                int payout = 0;
                string missingReason = string.Empty;
                bool canFulfill = mgr != null && mgr.CanFulfillWholesaleOrder(order.orderId, out payout, out missingReason);

                if (titleText != null) titleText.text = orderTitle;

                int metCount = 0;
                var inv = InventoryManager.Instance;
                for (int i = 0; i < order.requirements.Length; i++)
                {
                    if (inv != null && inv.GetItemCountById(order.requirements[i].itemId) >= order.requirements[i].count)
                    {
                        metCount++;
                    }
                }

                if (statsText != null)
                {
                    if (fulfilled)
                    {
                        statsText.text = MarketEconomyManager.L("market.hud.board_fulfilled", "Delivered Today! Next cycle resets tomorrow.");
                    }
                    else
                    {
                        statsText.text = MarketEconomyManager.L("market.hud.board_stats",
                            "Items Ready: {0}/{1} | Bonus: {2:0.00}x (+{3} Rep)",
                            metCount, order.requirements.Length, order.payoutMultiplier, order.reputationReward);
                    }
                }

                if (detailsText != null)
                {
                    if (canFulfill)
                    {
                        detailsText.text = MarketEconomyManager.L("market.hud.board_ready_hint",
                            "[E] Deliver Now (+{0}c) | [Q] Next Contract | [F] Open Ledger", payout);
                    }
                    else
                    {
                        detailsText.text = string.IsNullOrEmpty(missingReason)
                            ? MarketEconomyManager.L("market.hud.board_hint", "[Q] Next Contract | [F] View Details")
                            : missingReason;
                    }
                }

                if (progressFillBar != null)
                {
                    progressFillBar.fillAmount = order.requirements.Length > 0
                        ? Mathf.Clamp01((float)metCount / order.requirements.Length)
                        : 0f;
                }

                if (alertIndicator != null)
                {
                    alertIndicator.SetActive(canFulfill);
                }
            }
        }

        private void ApplyFonts()
        {
            if (titleText != null) LocalizedFontProvider.Apply(titleText);
            if (statsText != null) LocalizedFontProvider.Apply(statsText);
            if (detailsText != null) LocalizedFontProvider.Apply(detailsText);
        }

        private void EnsureVisualPanel()
        {
            if (hudRoot != null) return;

            GameObject root = new GameObject("MarketEconomyHUDPanel", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(transform, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.02f, 0.25f);
            rect.anchorMax = new Vector2(0.02f, 0.25f);
            rect.pivot = new Vector2(0f, 0f);
            rect.sizeDelta = new Vector2(430f, 122f);

            root.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.10f, 0.88f);

            titleText = CreateText(root.transform, "Title", new Vector2(12f, -10f), new Vector2(406f, 24f), 15, FontStyle.Bold, new Color(1f, 0.90f, 0.56f));
            statsText = CreateText(root.transform, "Stats", new Vector2(12f, -38f), new Vector2(406f, 22f), 13, FontStyle.Normal, new Color(0.88f, 0.97f, 0.90f));
            detailsText = CreateText(root.transform, "Details", new Vector2(12f, -66f), new Vector2(406f, 22f), 12, FontStyle.Italic, new Color(0.95f, 0.84f, 0.60f));

            var barBg = new GameObject("BarBg", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(root.transform, false);
            var barRect = barBg.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0f, 1f);
            barRect.anchorMax = new Vector2(0f, 1f);
            barRect.pivot = new Vector2(0f, 1f);
            barRect.anchoredPosition = new Vector2(12f, -96f);
            barRect.sizeDelta = new Vector2(380f, 10f);
            barBg.GetComponent<Image>().color = new Color(0.18f, 0.22f, 0.20f, 1f);

            var barFill = new GameObject("BarFill", typeof(RectTransform), typeof(Image));
            barFill.transform.SetParent(barBg.transform, false);
            var fillRect = barFill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            progressFillBar = barFill.GetComponent<Image>();
            progressFillBar.type = Image.Type.Filled;
            progressFillBar.fillMethod = Image.FillMethod.Horizontal;
            progressFillBar.color = new Color(0.28f, 0.82f, 0.52f, 1f);

            var alert = new GameObject("ReadyAlert", typeof(RectTransform), typeof(Image));
            alert.transform.SetParent(root.transform, false);
            var aRect = alert.GetComponent<RectTransform>();
            aRect.anchorMin = new Vector2(0f, 1f);
            aRect.anchorMax = new Vector2(0f, 1f);
            aRect.pivot = new Vector2(0f, 1f);
            aRect.anchoredPosition = new Vector2(400f, -93f);
            aRect.sizeDelta = new Vector2(16f, 16f);
            alert.GetComponent<Image>().color = new Color(0.98f, 0.78f, 0.20f, 1f);
            alert.SetActive(false);

            hudRoot = root;
            alertIndicator = alert;
            hudRoot.SetActive(false);
        }

        private static Text CreateText(Transform parent, string name, Vector2 pos, Vector2 size, int fontSize, FontStyle style, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            var t = go.GetComponent<Text>();
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAnchor.MiddleLeft;
            LocalizedFontProvider.Apply(t);
            return t;
        }
    }
}
