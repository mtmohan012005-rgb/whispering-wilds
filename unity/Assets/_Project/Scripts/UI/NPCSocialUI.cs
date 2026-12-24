using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WhisperingWilds.Campaign;
using WhisperingWilds.Core;
using WhisperingWilds.Data;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.NPC;
using WhisperingWilds.Player;
using WhisperingWilds.World;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace WhisperingWilds.UI
{
    /// <summary>
    /// Full Tamil Nadu Community &amp; Social Directory UI ([N]):
    /// Shows all local residents with live routine states (working, monsoon shelter, temple prayer,
    /// socializing, sleeping), trust progress &amp; perks, favorite gifts, quick Greet / Gift actions,
    /// and a live Village Chatter &amp; Social Feed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NPCSocialUI : MonoBehaviour
    {
        public static NPCSocialUI Instance { get; private set; }

        public enum SocialTab
        {
            Neighbors = 0,
            ChatterFeed = 1,
            TownEconomy = 2
        }

        private GameObject panelRoot;
        private Text headerStatsText;
        private Text feedbackText;
        private Transform listContainer;
        private Button tabNeighborsBtn;
        private Button tabChatterBtn;
        private Button tabEconomyBtn;
        private SocialTab activeTab = SocialTab.Neighbors;
        private GameState stateBeforeOpen = GameState.Gameplay;
        private PlayerInputHandler input;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        public static NPCSocialUI EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindAnyObjectByType<NPCSocialUI>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var go = new GameObject("NPCSocialUI");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<NPCSocialUI>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildUI();
        }

        private void OnEnable()
        {
            if (NPCSocialManager.Instance != null)
            {
                NPCSocialManager.Instance.OnSocialStateChanged += RefreshIfOpen;
            }
            if (NPCSocietyManager.Instance != null)
            {
                NPCSocietyManager.Instance.OnSocietyStateChanged += RefreshIfOpen;
            }
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged += OnLanguageChanged;
            }
        }

        private void OnDisable()
        {
            if (NPCSocialManager.Instance != null)
            {
                NPCSocialManager.Instance.OnSocialStateChanged -= RefreshIfOpen;
            }
            if (NPCSocietyManager.Instance != null)
            {
                NPCSocietyManager.Instance.OnSocietyStateChanged -= RefreshIfOpen;
            }
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged -= OnLanguageChanged;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            if (input == null) input = FindAnyObjectByType<PlayerInputHandler>();
            if (input != null)
            {
                if (input.CommunityTriggered)
                {
                    if (IsOpen)
                    {
                        input.ConsumeCommunity();
                        Close();
                        return;
                    }
                    if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Gameplay)
                    {
                        input.ConsumeCommunity();
                        Open(activeTab);
                        return;
                    }
                }
                else if (IsOpen && input.CancelTriggered)
                {
                    input.ConsumeCancel();
                    Close();
                    return;
                }
            }

            if (!IsOpen) return;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
#endif
        }

        private void OnLanguageChanged(Language _) => RefreshIfOpen();
        private void RefreshIfOpen()
        {
            if (IsOpen) Refresh();
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open(activeTab);
        }

        public void Open(SocialTab tab = SocialTab.Neighbors)
        {
            activeTab = tab;
            if (NPCSocialManager.Instance != null)
            {
                NPCSocialManager.Instance.OnSocialStateChanged -= RefreshIfOpen;
                NPCSocialManager.Instance.OnSocialStateChanged += RefreshIfOpen;
            }
            if (NPCSocietyManager.Instance != null)
            {
                NPCSocietyManager.Instance.OnSocietyStateChanged -= RefreshIfOpen;
                NPCSocietyManager.Instance.OnSocietyStateChanged += RefreshIfOpen;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Paused)
            {
                stateBeforeOpen = GameManager.Instance.CurrentState;
                GameManager.Instance.SetGameState(GameState.Paused);
            }

            if (panelRoot != null) panelRoot.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (panelRoot != null) panelRoot.SetActive(false);

            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused)
            {
                GameManager.Instance.SetGameState(stateBeforeOpen == GameState.Paused ? GameState.Gameplay : stateBeforeOpen);
            }
        }

        public void Refresh()
        {
            if (panelRoot == null) return;

            var social = NPCSocialManager.EnsureInstance();
            var society = NPCSocietyManager.Instance;
            bool tamil = LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil;
            string sceneRegion = NPCRoutineBootstrap.ResolveActiveRegionId();
            string regionId = !string.IsNullOrEmpty(sceneRegion)
                ? sceneRegion
                : (RegionalSceneManager.Instance != null && !string.IsNullOrEmpty(RegionalSceneManager.Instance.ActiveRegionId)
                    ? MarketCatalog.NormalizeRegionId(RegionalSceneManager.Instance.ActiveRegionId)
                    : "chennai");

            float avgTrust = social.GetRegionAverageTrust(regionId);
            int demandBoostPct = Mathf.RoundToInt((social.GetRegionBuyerBoostFactor(regionId) - 1f) * 100f);
            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            int hour = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.WholeHour : 9;

            headerStatsText.text = NPCSocialManager.L("social.ui.header_stats",
                "Region: {0}  •  Avg Trust: {1:F0}/100  •  Santhai Demand Bonus: +{2}%  •  {3:00}:00 ({4})",
                CultureTitle(regionId), avgTrust, demandBoostPct, hour, weather);
            LocalizedFontProvider.Apply(headerStatsText);

            SetTabHighlight(tabNeighborsBtn, activeTab == SocialTab.Neighbors);
            SetTabHighlight(tabChatterBtn, activeTab == SocialTab.ChatterFeed);
            SetTabHighlight(tabEconomyBtn, activeTab == SocialTab.TownEconomy);

            ClearChildren(listContainer);

            if (activeTab == SocialTab.Neighbors)
            {
                RenderNeighborsTab(social, society, regionId, tamil);
            }
            else if (activeTab == SocialTab.ChatterFeed)
            {
                RenderChatterTab(social);
            }
            else
            {
                RenderEconomyTab(society, regionId, weather, hour, tamil);
            }
        }

        private void RenderNeighborsTab(NPCSocialManager social, NPCSocietyManager society, string regionId, bool tamil)
        {
            var sceneNpcs = FindObjectsByType<NPCCharacter>();
            var renderedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < sceneNpcs.Length; i++)
            {
                var npc = sceneNpcs[i];
                if (npc == null || string.IsNullOrEmpty(npc.NpcId)) continue;
                renderedIds.Add(npc.NpcId);
                BuildNpcRow(social, society, npc, null, tamil);
            }

            // Also list any regional roster templates not yet spawned in isolated tests
            var roster = NPCSocialCatalog.GetRegionalRoster(regionId);
            for (int i = 0; i < roster.Count; i++)
            {
                if (!renderedIds.Contains(roster[i].npcId))
                {
                    BuildNpcRow(social, society, null, roster[i], tamil);
                }
            }

            if (renderedIds.Count == 0 && (roster == null || roster.Count == 0))
            {
                AddInfoRow(NPCSocialManager.L("social.ui.no_residents", "No neighbors found in this district yet."));
            }
        }

        private void BuildNpcRow(NPCSocialManager social, NPCSocietyManager society, NPCCharacter liveNpc, RegionalVillagerTemplate template, bool tamil)
        {
            string npcId = liveNpc != null ? liveNpc.NpcId : template.npcId;
            string name = liveNpc != null
                ? (tamil && !string.IsNullOrEmpty(liveNpc.DisplayNameTa) ? liveNpc.DisplayNameTa : liveNpc.DisplayNameEn)
                : (tamil && !string.IsNullOrEmpty(template.displayNameTa) ? template.displayNameTa : template.displayNameEn);
            string prof = liveNpc != null
                ? (!string.IsNullOrEmpty(liveNpc.Profession) ? liveNpc.Profession : liveNpc.Occupation.ToString())
                : (tamil ? template.professionTa : template.professionEn);
            NPCOccupation occ = liveNpc != null ? liveNpc.Occupation : template.occupation;

            int trust = social.GetTrust(npcId);
            var tier = EndingController.GetRelationshipTier(trust);
            string tierLabel = NPCSocialCatalog.GetTierLabel(tier, tamil);
            int barterPct = NPCSocialCatalog.GetTrustBarterBonusPercent(trust);
            string favHint = NPCSocialCatalog.GetPrimaryFavoriteHint(npcId, occ);
            string activity = liveNpc != null ? liveNpc.GetCurrentActivitySummary(tamil) : NPCSocialManager.L("social.ui.out_district", "Elsewhere in Tamil Nadu");

            var agent = society != null ? society.GetAgent(npcId) : null;
            string societyLine = agent != null && agent.Wallet != null
                ? "  •  " + NPCSocialManager.L(
                    "social.society.hud_line",
                    "Wallet: {0}c  •  Hunger: {1:F0}%  •  Energy: {2:F0}%",
                    agent.Wallet.CoinBalance,
                    agent.hunger,
                    agent.energy)
                : string.Empty;

            var row = CreateRowBox(new Color(0.11f, 0.17f, 0.22f, 0.96f), 68f);
            var info = CreateRowText(row.transform,
                $"{name} ({prof})  —  {tierLabel} [{trust}/100]  |  +{barterPct}% Barter Favor{societyLine}\n{activity}  •  Loves: {favHint}",
                13, Color.white);
            info.GetComponent<RectTransform>().sizeDelta = new Vector2(590f, 58f);

            if (liveNpc != null)
            {
                var captured = liveNpc;
                CreateRowButton(row.transform, social.HasGreetedToday(npcId) ? "Chat" : "Greet +3", new Color(0.20f, 0.48f, 0.38f), () =>
                {
                    social.TryGreetNpc(captured, out string msg);
                    ShowFeedback(msg);
                    Refresh();
                }, 92f);

                CreateRowButton(row.transform, "Gift Best", new Color(0.56f, 0.36f, 0.18f), () =>
                {
                    social.TryGiveBestGiftToNpc(captured, out string msg);
                    ShowFeedback(msg);
                    Refresh();
                }, 92f);
            }
        }

        private void RenderChatterTab(NPCSocialManager social)
        {
            var feed = social.RecentSocialFeed;
            if (feed == null || feed.Count == 0)
            {
                AddInfoRow(NPCSocialManager.L("social.ui.empty_feed", "No village chatter yet. Walk near neighbors or greet villagers with [Q]!"));
                return;
            }

            for (int i = 0; i < feed.Count; i++)
            {
                AddInfoRow($"• {feed[i]}");
            }
        }

        private void RenderEconomyTab(NPCSocietyManager society, string regionId, WeatherType weather, int hour, bool tamil)
        {
            if (society == null)
            {
                AddInfoRow(NPCSocialManager.L("social.society.no_transactions",
                    "No village market transactions recorded yet today. Villagers shop as shifts change!"));
                return;
            }

            int regionAgents = 0;
            int regionCoins = 0;
            var regionalList = new List<NPCSocietyManager.NPCSocietyAgentState>();
            foreach (var kv in society.Agents)
            {
                var agent = kv.Value;
                if (agent == null) continue;
                if (!string.Equals(MarketCatalog.NormalizeRegionId(agent.regionId), regionId, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                regionAgents++;
                regionCoins += agent.Wallet != null ? agent.Wallet.CoinBalance : 0;
                regionalList.Add(agent);
            }

            var txs = society.RecentTransactions;
            int txCount = txs != null ? txs.Count : 0;

            AddInfoRow(NPCSocialManager.L(
                "social.society.economy_summary",
                "Active Villagers: {0}  •  Village Coins: {1}c  •  Daily Ledger Entries: {2}",
                regionAgents,
                regionCoins,
                txCount));

            string shiftNote = hour >= 22 || hour < 5
                ? (tamil ? "இரவு ஓய்வு" : "Night Rest")
                : (weather == WeatherType.HeavyRain || weather == WeatherType.Thunderstorm
                    ? (tamil ? "மழை பாதுகாப்பு" : "Monsoon Shelter")
                    : (tamil ? "பணி & சந்தை நேரம்" : "Work & Bazaar Shifts"));
            AddInfoRow(NPCSocialManager.L(
                "social.society.shift_summary",
                "Shift Focus ({0}): {1}",
                CultureTitle(regionId),
                shiftNote));

            for (int i = 0; i < regionalList.Count && i < 6; i++)
            {
                var agent = regionalList[i];
                NPCSocialCatalog.GetStateActivitySummary(agent.currentActivity, agent.occupation, weather, out string actEn, out string actTa);
                string actLabel = tamil && !string.IsNullOrEmpty(actTa) ? actTa : actEn;
                int coins = agent.Wallet != null ? agent.Wallet.CoinBalance : 0;
                int maxCoins = agent.Wallet != null ? agent.Wallet.MaxCoins : 2500;
                int stockTotal = agent.Wallet != null ? agent.Wallet.TotalStock : 0;
                AddInfoRow($"{agent.npcId} ({agent.occupation})  •  {coins}/{maxCoins}c  •  Stock: {stockTotal}  •  {actLabel}");
            }

            if (txs == null || txs.Count == 0)
            {
                AddInfoRow(NPCSocialManager.L("social.society.no_transactions",
                    "No village market transactions recorded yet today. Villagers shop as shifts change!"));
                return;
            }

            int start = Mathf.Max(0, txs.Count - 8);
            for (int i = txs.Count - 1; i >= start; i--)
            {
                var tx = txs[i];
                if (tx == null) continue;
                AddInfoRow(NPCSocialManager.L(
                    "social.society.tx_row",
                    "Day {0} {1:00}:00  •  {2} bought {3} x{4} from {5} for {6}c ({7})",
                    tx.worldDay,
                    tx.hour,
                    tx.buyerId,
                    tx.itemId,
                    tx.quantity,
                    tx.sellerId,
                    tx.totalCoins,
                    tx.reason));
            }
        }

        private void ShowFeedback(string msg)
        {
            if (feedbackText == null) return;
            feedbackText.text = msg ?? "";
            LocalizedFontProvider.Apply(feedbackText);
        }

        private GameObject CreateRowBox(Color color, float height = 46f)
        {
            var row = new GameObject("Row", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.transform.SetParent(listContainer, false);
            row.GetComponent<Image>().color = color;
            var le = row.GetComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 4, 4);
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            return row;
        }

        private void AddInfoRow(string text)
        {
            var row = CreateRowBox(new Color(0.10f, 0.14f, 0.19f, 0.9f), 40f);
            var txt = CreateRowText(row.transform, text, 13, new Color(0.92f, 0.94f, 0.96f));
            txt.GetComponent<RectTransform>().sizeDelta = new Vector2(820f, 34f);
        }

        private static Text CreateRowText(Transform parent, string msg, int size, Color color)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(560f, 36f);
            var le = go.GetComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            var txt = go.GetComponent<Text>();
            txt.font = LocalizedFontProvider.Font;
            txt.fontSize = size;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.text = msg;
            return txt;
        }

        private static void CreateRowButton(Transform parent, string label, Color bg, Action onClick, float width = 100f)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = width;
            le.minWidth = width;
            le.preferredHeight = 32f;
            go.GetComponent<Image>().color = bg;
            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());

            var tGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            tGo.transform.SetParent(go.transform, false);
            var trt = tGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var txt = tGo.GetComponent<Text>();
            txt.font = LocalizedFontProvider.Font;
            txt.fontSize = 12;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.text = label;
        }

        private void BuildUI()
        {
            var canvasGo = new GameObject("NPCSocialCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 415;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            panelRoot = new GameObject("SocialPanelRoot", typeof(RectTransform), typeof(Image));
            panelRoot.transform.SetParent(canvasGo.transform, false);
            var rootRt = panelRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0.5f);
            rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.sizeDelta = new Vector2(920f, 620f);
            panelRoot.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.11f, 0.96f);

            var title = CreateAbsoluteText(panelRoot.transform, "Title",
                NPCSocialManager.L("social.ui.title", "Tamil Nadu Community & Neighbors [N]"),
                22, FontStyle.Bold, new Color(1f, 0.85f, 0.42f), new Vector2(24f, -16f), new Vector2(700f, 32f));

            var closeBtnGo = CreateAbsoluteButton(panelRoot.transform, "Close", "X", new Color(0.55f, 0.18f, 0.18f),
                new Vector2(856f, -16f), new Vector2(40f, 32f), Close);

            headerStatsText = CreateAbsoluteText(panelRoot.transform, "HeaderStats", "",
                14, FontStyle.Normal, new Color(0.75f, 0.94f, 0.85f), new Vector2(24f, -52f), new Vector2(870f, 24f));

            tabNeighborsBtn = CreateAbsoluteButton(panelRoot.transform, "TabNeighbors",
                NPCSocialManager.L("social.ui.tab_neighbors", "Neighbors & Routines"),
                new Color(0.18f, 0.34f, 0.44f), new Vector2(24f, -86f), new Vector2(215f, 34f),
                () => { activeTab = SocialTab.Neighbors; Refresh(); });

            tabChatterBtn = CreateAbsoluteButton(panelRoot.transform, "TabChatter",
                NPCSocialManager.L("social.ui.tab_chatter", "Village Chatter Feed"),
                new Color(0.14f, 0.20f, 0.26f), new Vector2(251f, -86f), new Vector2(215f, 34f),
                () => { activeTab = SocialTab.ChatterFeed; Refresh(); });

            tabEconomyBtn = CreateAbsoluteButton(panelRoot.transform, "TabEconomy",
                NPCSocialManager.L("social.society.ui_tab", "Town Economy"),
                new Color(0.14f, 0.20f, 0.26f), new Vector2(478f, -86f), new Vector2(215f, 34f),
                () => { activeTab = SocialTab.TownEconomy; Refresh(); });

            // Scroll / list container
            var scrollGo = new GameObject("ListViewport", typeof(RectTransform), typeof(Image));
            scrollGo.transform.SetParent(panelRoot.transform, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0f, 1f);
            scrollRt.anchorMax = new Vector2(0f, 1f);
            scrollRt.pivot = new Vector2(0f, 1f);
            scrollRt.anchoredPosition = new Vector2(24f, -132f);
            scrollRt.sizeDelta = new Vector2(872f, 424f);
            scrollGo.GetComponent<Image>().color = new Color(0.03f, 0.05f, 0.07f, 0.8f);

            var vlg = scrollGo.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            listContainer = scrollGo.transform;

            feedbackText = CreateAbsoluteText(panelRoot.transform, "Feedback", "",
                13, FontStyle.Italic, new Color(1f, 0.92f, 0.60f), new Vector2(24f, -572f), new Vector2(872f, 32f));

            panelRoot.SetActive(false);
        }

        private static Text CreateAbsoluteText(Transform parent, string name, string content, int size, FontStyle style, Color color,
            Vector2 pos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            var txt = go.GetComponent<Text>();
            txt.font = LocalizedFontProvider.Font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.text = content;
            return txt;
        }

        private static Button CreateAbsoluteButton(Transform parent, string name, string label, Color bg, Vector2 pos, Vector2 sizeDelta, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            go.GetComponent<Image>().color = bg;
            var btn = go.GetComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            var tGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            tGo.transform.SetParent(go.transform, false);
            var trt = tGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var txt = tGo.GetComponent<Text>();
            txt.font = LocalizedFontProvider.Font;
            txt.fontSize = 13;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.text = label;
            return btn;
        }

        private static void SetTabHighlight(Button btn, bool active)
        {
            if (btn == null) return;
            var img = btn.GetComponent<Image>();
            if (img != null) img.color = active ? new Color(0.18f, 0.44f, 0.42f) : new Color(0.13f, 0.18f, 0.24f);
        }

        private static void ClearChildren(Transform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                Destroy(t.GetChild(i).gameObject);
            }
        }

        private static string CultureTitle(string regionId)
        {
            if (string.IsNullOrEmpty(regionId)) return "Chennai";
            return char.ToUpperInvariant(regionId[0]) + regionId.Substring(1);
        }
    }
}
