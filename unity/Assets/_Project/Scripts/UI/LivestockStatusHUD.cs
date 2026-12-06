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
    /// Event-driven reactive HUD panel for Phase 1E Livestock &amp; Dairy gameplay on <c>HUD_Canvas</c>.
    /// Zero per-frame Update() overhead; appears only when focusing a <see cref="LivestockPenInteractable"/>
    /// or <see cref="DairyChurnInteractable"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class LivestockStatusHUD : MonoBehaviour
    {
        public static LivestockStatusHUD Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private GameObject hudRoot;
        [SerializeField] private Text titleText;
        [SerializeField] private Text statsText;
        [SerializeField] private Text detailsText;
        [SerializeField] private Image progressFillBar;
        [SerializeField] private GameObject hazardIndicator;

        private LivestockPenInteractable focusedPen;
        private DairyChurnInteractable focusedChurn;
        private bool subscribed;

        public static LivestockStatusHUD EnsureAttachedToHUDCanvas()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<LivestockStatusHUD>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var hudMgr = HUDManager.Instance != null ? HUDManager.Instance : FindAnyObjectByType<HUDManager>();
            GameObject canvasHost = hudMgr != null ? hudMgr.gameObject : GameObject.Find("HUD_Canvas");
            if (canvasHost == null) return null;

            return canvasHost.AddComponent<LivestockStatusHUD>();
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

            LivestockPenInteractable.OnAnyPenChanged += OnPenChanged;
            DairyChurnInteractable.OnChurnUpdated += OnChurnChanged;
            LivestockState.OnStateChanged += RefreshHUD;

            if (WorldTimeSystem.Instance != null)
            {
                WorldTimeSystem.Instance.OnDayPhaseChanged += OnDayPhaseChanged;
            }
            if (WeatherSystem.Instance != null)
            {
                WeatherSystem.Instance.OnWeatherChanged += OnWeatherChanged;
            }
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged += OnLanguageChanged;
            }
        }

        private void UnsubscribeEvents()
        {
            if (!subscribed) return;
            subscribed = false;

            LivestockPenInteractable.OnAnyPenChanged -= OnPenChanged;
            DairyChurnInteractable.OnChurnUpdated -= OnChurnChanged;
            LivestockState.OnStateChanged -= RefreshHUD;

            if (WorldTimeSystem.Instance != null)
            {
                WorldTimeSystem.Instance.OnDayPhaseChanged -= OnDayPhaseChanged;
            }
            if (WeatherSystem.Instance != null)
            {
                WeatherSystem.Instance.OnWeatherChanged -= OnWeatherChanged;
            }
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged -= OnLanguageChanged;
            }
        }

        public void SetFocusedPen(LivestockPenInteractable pen)
        {
            focusedPen = pen;
            focusedChurn = null;
            RefreshHUD();
        }

        public void ClearFocusedPen(LivestockPenInteractable pen)
        {
            if (focusedPen == pen)
            {
                focusedPen = null;
                RefreshHUD();
            }
        }

        public void SetFocusedChurn(DairyChurnInteractable churn)
        {
            focusedChurn = churn;
            focusedPen = null;
            RefreshHUD();
        }

        public void ClearFocusedChurn(DairyChurnInteractable churn)
        {
            if (focusedChurn == churn)
            {
                focusedChurn = null;
                RefreshHUD();
            }
        }

        private void OnPenChanged(LivestockPenInteractable pen)
        {
            if (focusedPen == pen) RefreshHUD();
        }

        private void OnChurnChanged(DairyChurnInteractable churn)
        {
            if (focusedChurn == churn) RefreshHUD();
        }

        private void OnDayPhaseChanged(DayPhase _) => RefreshHUD();
        private void OnWeatherChanged(WeatherType _) => RefreshHUD();

        private void OnLanguageChanged(Language _)
        {
            ApplyFonts();
            RefreshHUD();
        }

        private void ApplyFonts()
        {
            LocalizedFontProvider.Apply(titleText);
            LocalizedFontProvider.Apply(statsText);
            LocalizedFontProvider.Apply(detailsText);
            if (hazardIndicator != null)
            {
                LocalizedFontProvider.Apply(hazardIndicator.GetComponentInChildren<Text>(true));
            }
        }

        public void RefreshHUD()
        {
            EnsureVisualPanel();
            if (hudRoot == null) return;

            if (focusedPen == null && focusedChurn == null)
            {
                hudRoot.SetActive(false);
                return;
            }

            hudRoot.SetActive(true);
            LivestockContent.EnsureInitialized();

            var lm = LocalizationManager.Instance;
            bool tamil = lm != null && lm.CurrentLanguage == Language.Tamil;
            int troughPct = Mathf.RoundToInt(LivestockState.TroughWaterLevel * 100f);

            if (focusedPen != null)
            {
                var def = focusedPen.Definition;
                string speciesName = LivestockState.LocalizeSpeciesName(def);
                string shelterLabel = focusedPen.InShed
                    ? T(lm, "livestock.hud.in_shed", "In Shed")
                    : T(lm, "livestock.hud.pasture", "Open Pasture");

                if (titleText != null)
                {
                    titleText.text = focusedPen.ReadyYieldCount > 0
                        ? $"{speciesName} — {focusedPen.ReadyYieldCount}x " + T(lm, "livestock.hud.ready", "Ready!")
                        : $"{speciesName} ({shelterLabel})";
                }

                int fedPct = Mathf.RoundToInt(focusedPen.Satiety * 100f);
                int watPct = Mathf.RoundToInt(focusedPen.Hydration * 100f);
                int hpPct = Mathf.RoundToInt(focusedPen.Health * 100f);
                int clnPct = Mathf.RoundToInt(focusedPen.Cleanliness * 100f);

                if (statsText != null)
                {
                    statsText.text = tamil
                        ? $"உணவு {fedPct}% | நீர் {watPct}% | நலம் {hpPct}% | தூய்மை {clnPct}% | தொட்டி {troughPct}%"
                        : $"Fed {fedPct}% | Water {watPct}% | Health {hpPct}% | Clean {clnPct}% | Trough {troughPct}%";
                }

                if (detailsText != null)
                {
                    int prodPct = Mathf.RoundToInt(Mathf.Clamp01(focusedPen.ProductionProgress) * 100f);
                    string progressLine = focusedPen.ReadyYieldCount > 0
                        ? T(lm, "livestock.hud.harvest_hint", "Yield ready! Press [E] to collect.")
                        : (tamil ? $"பால்/முட்டை வளர்ச்சி: {prodPct}%" : $"Dairy/Egg cycle: {prodPct}%");
                    string hintLine = T(lm, "livestock.hud.hints", "[E] Milk/Feed/Care | [Q] Shed/Pasture | [F] Tonic/Water");
                    detailsText.text = $"{progressLine}\n{hintLine}";
                }

                if (progressFillBar != null)
                {
                    progressFillBar.fillAmount = focusedPen.ReadyYieldCount > 0 ? 1f : Mathf.Clamp01(focusedPen.ProductionProgress);
                    progressFillBar.color = focusedPen.ReadyYieldCount > 0
                        ? new Color(0.95f, 0.78f, 0.25f)
                        : new Color(0.32f, 0.80f, 0.45f);
                }

                if (hazardIndicator != null)
                {
                    TamilNaduSeason season = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.CurrentSeason : TamilNaduSeason.NortheastMonsoon;
                    WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
                    bool stormRisk = !focusedPen.InShed && LivestockState.IsWeatherStressfulForPasture(season, weather);
                    bool sickRisk = focusedPen.Health < 0.70f;
                    bool dryTrough = LivestockState.TroughWaterLevel < 0.20f;

                    hazardIndicator.SetActive(stormRisk || sickRisk || dryTrough);
                    if (stormRisk || sickRisk || dryTrough)
                    {
                        var warnText = hazardIndicator.GetComponentInChildren<Text>(true);
                        if (warnText != null)
                        {
                            warnText.text = stormRisk
                                ? T(lm, "livestock.hud.storm_warn", "Harsh Weather - Shelter Herd in Shed [Q]!")
                                : (sickRisk
                                    ? T(lm, "livestock.hud.sick_warn", "Low Animal Health - Apply Herbal Tonic [F]!")
                                    : T(lm, "livestock.hud.trough_warn", "Stone Trough Dry - Refill Beside Shed!"));
                        }
                    }
                }
            }
            else if (focusedChurn != null)
            {
                var recipe = GameDataCatalog.GetRecipe(focusedChurn.SelectedRecipeId);
                string recTitle = recipe != null
                    ? (tamil && !string.IsNullOrEmpty(recipe.titleTa) ? recipe.titleTa : recipe.titleEn)
                    : string.Empty;

                if (titleText != null)
                {
                    titleText.text = $"{T(lm, "livestock.hud.churn", "Dairy Churn & Compost Vat")}: {recTitle}";
                }
                if (statsText != null)
                {
                    int milk = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemCountById(LivestockContent.FreshMilk) + InventoryManager.Instance.GetItemCountById(LivestockContent.BuffaloMilk) : 0;
                    int butter = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemCountById(LivestockContent.ChurnedButter) : 0;
                    int manure = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemCountById(LivestockContent.ShedManure) : 0;
                    statsText.text = tamil
                        ? $"பால் {milk} | வெண்ணெய் {butter} | சாண உரம் {manure} | தொட்டி {troughPct}%"
                        : $"Milk {milk} | Butter {butter} | Manure {manure} | Trough {troughPct}%";
                }
                if (detailsText != null)
                {
                    detailsText.text = T(lm, "livestock.hud.churn_hints", "[E] Churn Dairy / Blend Compost | [Q] Switch Recipe");
                }
                if (progressFillBar != null)
                {
                    progressFillBar.fillAmount = LivestockState.TroughWaterLevel;
                    progressFillBar.color = new Color(0.88f, 0.72f, 0.34f);
                }
                if (hazardIndicator != null) hazardIndicator.SetActive(false);
            }

            ApplyFonts();
        }

        private void EnsureVisualPanel()
        {
            if (hudRoot != null) return;

            Transform existing = transform.Find("LivestockStatusPanel");
            if (existing != null)
            {
                hudRoot = existing.gameObject;
                titleText = existing.Find("Title")?.GetComponent<Text>();
                statsText = existing.Find("Stats")?.GetComponent<Text>();
                detailsText = existing.Find("Details")?.GetComponent<Text>();
                progressFillBar = existing.Find("ProgressBarBg/ProgressFill")?.GetComponent<Image>();
                hazardIndicator = existing.Find("HazardBadge")?.gameObject;
                return;
            }

            hudRoot = new GameObject("LivestockStatusPanel", typeof(RectTransform), typeof(Image));
            hudRoot.transform.SetParent(transform, false);
            var rect = hudRoot.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-24f, -110f);
            rect.sizeDelta = new Vector2(420f, 152f);

            var bg = hudRoot.GetComponent<Image>();
            bg.color = new Color(0.14f, 0.11f, 0.08f, 0.88f);

            titleText = CreateLabel(hudRoot.transform, "Title", new Vector2(14f, -10f), new Vector2(392f, 28f), 17, FontStyle.Bold, Color.white);
            statsText = CreateLabel(hudRoot.transform, "Stats", new Vector2(14f, -38f), new Vector2(392f, 22f), 13, FontStyle.Normal, new Color(0.98f, 0.90f, 0.72f));
            detailsText = CreateLabel(hudRoot.transform, "Details", new Vector2(14f, -64f), new Vector2(392f, 44f), 13, FontStyle.Normal, new Color(0.95f, 0.95f, 0.92f));

            var barBg = new GameObject("ProgressBarBg", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(hudRoot.transform, false);
            var barBgRect = barBg.GetComponent<RectTransform>();
            barBgRect.anchorMin = new Vector2(0f, 1f);
            barBgRect.anchorMax = new Vector2(0f, 1f);
            barBgRect.pivot = new Vector2(0f, 1f);
            barBgRect.anchoredPosition = new Vector2(14f, -112f);
            barBgRect.sizeDelta = new Vector2(392f, 10f);
            barBg.GetComponent<Image>().color = new Color(0.24f, 0.20f, 0.14f, 0.95f);

            var fillGo = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(barBg.transform, false);
            var fillRect = fillGo.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            progressFillBar = fillGo.GetComponent<Image>();
            progressFillBar.type = Image.Type.Filled;
            progressFillBar.fillMethod = Image.FillMethod.Horizontal;
            progressFillBar.color = new Color(0.32f, 0.80f, 0.45f);

            hazardIndicator = new GameObject("HazardBadge", typeof(RectTransform), typeof(Image));
            hazardIndicator.transform.SetParent(hudRoot.transform, false);
            var hazRect = hazardIndicator.GetComponent<RectTransform>();
            hazRect.anchorMin = new Vector2(0f, 1f);
            hazRect.anchorMax = new Vector2(0f, 1f);
            hazRect.pivot = new Vector2(0f, 1f);
            hazRect.anchoredPosition = new Vector2(14f, -126f);
            hazRect.sizeDelta = new Vector2(392f, 22f);
            hazardIndicator.GetComponent<Image>().color = new Color(0.72f, 0.24f, 0.12f, 0.92f);

            CreateLabel(hazardIndicator.transform, "HazardText", new Vector2(6f, -2f), new Vector2(380f, 18f), 12, FontStyle.Bold, Color.white);
            hazardIndicator.SetActive(false);
            hudRoot.SetActive(false);
        }

        private static Text CreateLabel(Transform parent, string name, Vector2 anchoredPos, Vector2 size,
            int fontSize, FontStyle style, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var t = go.GetComponent<Text>();
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAnchor.UpperLeft;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            LocalizedFontProvider.Apply(t);
            return t;
        }

        private static string T(LocalizationManager lm, string key, string fallback)
        {
            if (lm == null || !LocalizationDatabase.Has(key)) return fallback;
            return lm.Get(key);
        }
    }
}
