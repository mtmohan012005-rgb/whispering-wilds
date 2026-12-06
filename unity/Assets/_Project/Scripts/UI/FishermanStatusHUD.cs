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
    /// Lightweight reactive HUD panel for Phase 1D Fisherman gameplay in Pichavaram.
    /// Visible only when focusing a <see cref="FishingSpotInteractable"/>,
    /// <see cref="CrabTrapInteractable"/>, or <see cref="FishermanDryingRackInteractable"/>.
    /// Builds lazily on <c>HUD_Canvas</c> with zero Update() polling.
    /// </summary>
    [DisallowMultipleComponent]
    public class FishermanStatusHUD : MonoBehaviour
    {
        public static FishermanStatusHUD Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private GameObject hudRoot;
        [SerializeField] private Text titleText;
        [SerializeField] private Text detailsText;
        [SerializeField] private Text gearStatusText;
        [SerializeField] private Image progressFillBar;
        [SerializeField] private GameObject hazardIndicator;

        private FishingSpotInteractable focusedSpot;
        private CrabTrapInteractable focusedTrap;
        private FishermanDryingRackInteractable focusedRack;
        private bool subscribed;

        public static FishermanStatusHUD EnsureAttachedToHUDCanvas()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<FishermanStatusHUD>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var hudMgr = HUDManager.Instance != null ? HUDManager.Instance : FindAnyObjectByType<HUDManager>();
            GameObject canvasHost = hudMgr != null ? hudMgr.gameObject : GameObject.Find("HUD_Canvas");
            if (canvasHost == null) return null;

            return canvasHost.AddComponent<FishermanStatusHUD>();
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

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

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

            FishingSpotInteractable.OnAnyFishingSpotChanged += OnSpotChanged;
            CrabTrapInteractable.OnAnyTrapChanged += OnTrapChanged;
            FishermanDryingRackInteractable.OnRackUpdated += OnRackChanged;
            FishermanState.OnStateChanged += RefreshHUD;

            if (WorldTimeSystem.Instance != null)
            {
                WorldTimeSystem.Instance.OnHourChanged += OnHourChanged;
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

            FishingSpotInteractable.OnAnyFishingSpotChanged -= OnSpotChanged;
            CrabTrapInteractable.OnAnyTrapChanged -= OnTrapChanged;
            FishermanDryingRackInteractable.OnRackUpdated -= OnRackChanged;
            FishermanState.OnStateChanged -= RefreshHUD;

            if (WorldTimeSystem.Instance != null)
            {
                WorldTimeSystem.Instance.OnHourChanged -= OnHourChanged;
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

        public void SetFocusedSpot(FishingSpotInteractable spot)
        {
            focusedSpot = spot;
            focusedTrap = null;
            focusedRack = null;
            RefreshHUD();
        }

        public void ClearFocusedSpot(FishingSpotInteractable spot)
        {
            if (focusedSpot == spot)
            {
                focusedSpot = null;
                RefreshHUD();
            }
        }

        public void SetFocusedTrap(CrabTrapInteractable trap)
        {
            focusedTrap = trap;
            focusedSpot = null;
            focusedRack = null;
            RefreshHUD();
        }

        public void ClearFocusedTrap(CrabTrapInteractable trap)
        {
            if (focusedTrap == trap)
            {
                focusedTrap = null;
                RefreshHUD();
            }
        }

        public void SetFocusedRack(FishermanDryingRackInteractable rack)
        {
            focusedRack = rack;
            focusedSpot = null;
            focusedTrap = null;
            RefreshHUD();
        }

        public void ClearFocusedRack(FishermanDryingRackInteractable rack)
        {
            if (focusedRack == rack)
            {
                focusedRack = null;
                RefreshHUD();
            }
        }

        private void OnSpotChanged(FishingSpotInteractable spot)
        {
            if (focusedSpot == spot) RefreshHUD();
        }

        private void OnTrapChanged(CrabTrapInteractable trap)
        {
            if (focusedTrap == trap) RefreshHUD();
        }

        private void OnRackChanged(FishermanDryingRackInteractable rack)
        {
            if (focusedRack == rack) RefreshHUD();
        }

        private void OnHourChanged(int _) => RefreshHUD();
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
            LocalizedFontProvider.Apply(detailsText);
            LocalizedFontProvider.Apply(gearStatusText);
            if (hazardIndicator != null)
            {
                LocalizedFontProvider.Apply(hazardIndicator.GetComponentInChildren<Text>(true));
            }
        }

        public void RefreshHUD()
        {
            EnsureVisualPanel();
            if (hudRoot == null) return;

            if (focusedSpot == null && focusedTrap == null && focusedRack == null)
            {
                hudRoot.SetActive(false);
                return;
            }

            hudRoot.SetActive(true);
            FishermanContent.EnsureInitialized();

            var lm = LocalizationManager.Instance;
            bool tamil = lm != null && lm.CurrentLanguage == Language.Tamil;
            string gearId = FishermanState.ResolveActiveOwnedGearId();
            var gearItem = !string.IsNullOrEmpty(gearId) ? GameDataCatalog.GetItem(gearId) : GameDataCatalog.GetItem(FishermanContent.GearBambooRod);
            string gearName = FishermanState.LocalizeItemName(gearItem, gearId);
            int condPct = Mathf.RoundToInt(FishermanState.GearCondition * 100f);

            string baitId = FishermanState.ResolveActiveBaitIfAvailable();
            string baitSummary;
            if (!string.IsNullOrEmpty(baitId) && InventoryManager.Instance != null)
            {
                var baitItem = GameDataCatalog.GetItem(baitId);
                string baitName = FishermanState.LocalizeItemName(baitItem, baitId);
                int count = InventoryManager.Instance.GetItemCountById(baitId);
                baitSummary = $"{baitName} ({count})";
            }
            else
            {
                baitSummary = T(lm, "fish.hud.no_bait", "No Bait");
            }

            string tideName = FishermanState.LocalizeTide(FishermanState.GetCurrentTidePhase());

            if (gearStatusText != null)
            {
                gearStatusText.text = $"{gearName} ({condPct}%) | {baitSummary} | {tideName}";
            }

            if (focusedSpot != null)
            {
                var def = focusedSpot.Definition;
                string spotName = FishingSpotInteractable.LocalizeSpotName(def);
                FishingSpotStage stage = focusedSpot.SpotStage;

                if (titleText != null)
                {
                    titleText.text = $"{spotName} ({focusedSpot.RemainingStock}/{def.maxFishStock})";
                }

                if (detailsText != null)
                {
                    string seasonLabel = LocalizedWeatherAndSeason.SeasonName(WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.CurrentSeason : TamilNaduSeason.NortheastMonsoon);
                    string weatherLabel = LocalizedWeatherAndSeason.WeatherName(WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear);

                    string statusLine;
                    if (stage == FishingSpotStage.BiteHooked)
                    {
                        statusLine = T(lm, "fish.hud.bite_ready", "BITE ON LINE! Pull catch now [E]");
                    }
                    else if (stage == FishingSpotStage.WaitingForBite)
                    {
                        statusLine = T(lm, "fish.hud.waiting", "Float drifting... watching ripples");
                    }
                    else if (stage == FishingSpotStage.Depleted || focusedSpot.RemainingStock <= 0)
                    {
                        int pct = Mathf.RoundToInt(focusedSpot.ReplenishProgress * 100f);
                        statusLine = tamil
                            ? $"மீன் இருப்பு மீள்வு: {pct}% | {seasonLabel} | {weatherLabel}"
                            : $"Restocking: {pct}% | {seasonLabel} | {weatherLabel}";
                    }
                    else
                    {
                        statusLine = $"{seasonLabel} | {weatherLabel}";
                    }

                    string hintLine = T(lm, "fish.hud.hints", "[E] Cast/Reel | [Q] Switch Gear | [F] Bait/Mend");
                    detailsText.text = $"{statusLine}\n{hintLine}";
                }

                if (progressFillBar != null)
                {
                    float ratio = focusedSpot.RemainingStock > 0
                        ? Mathf.Clamp01((float)focusedSpot.RemainingStock / Mathf.Max(1, def.maxFishStock))
                        : Mathf.Clamp01(focusedSpot.ReplenishProgress);
                    progressFillBar.fillAmount = ratio;
                    progressFillBar.color = stage == FishingSpotStage.BiteHooked
                        ? new Color(0.95f, 0.72f, 0.22f)
                        : (focusedSpot.RemainingStock > 0 ? new Color(0.22f, 0.76f, 0.88f) : new Color(0.60f, 0.65f, 0.68f));
                }

                if (hazardIndicator != null)
                {
                    bool lowGear = FishermanState.GearCondition < 0.25f;
                    WeatherType w = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
                    bool channelNeedNet = def.requiresCastNetInChannel &&
                        !string.Equals(gearId, FishermanContent.GearCastNet, System.StringComparison.OrdinalIgnoreCase) &&
                        (w == WeatherType.HeavyRain || w == WeatherType.Thunderstorm || FishermanState.GetCurrentTidePhase() == TidePhase.HighTide);

                    hazardIndicator.SetActive(lowGear || channelNeedNet);
                    if (lowGear || channelNeedNet)
                    {
                        var warnText = hazardIndicator.GetComponentInChildren<Text>(true);
                        if (warnText != null)
                        {
                            warnText.text = lowGear
                                ? T(lm, "fish.hud.frayed_warn", "Frayed Tackle - Mend Line [F]!")
                                : T(lm, "fish.hud.net_warn", "Strong Current - Switch to Cast Net [Q]!");
                        }
                    }
                }
            }
            else if (focusedTrap != null)
            {
                if (titleText != null)
                {
                    titleText.text = T(lm, "fish.hud.crab_trap", "Mangrove Mud Crab Trap");
                }

                if (detailsText != null)
                {
                    int pct = Mathf.RoundToInt(Mathf.Clamp01(focusedTrap.SoakProgress) * 100f);
                    string line = focusedTrap.Stage switch
                    {
                        CrabTrapStage.ReadyToHaul => T(lm, "fish.hud.trap_ready", "Crabs caught! Press [E] to haul basket."),
                        CrabTrapStage.Baited => tamil ? $"நண்டு கூடு ஊறுகிறது ({pct}%)" : $"Trap soaking in roots ({pct}%)",
                        _ => T(lm, "fish.hud.trap_unset", "Press [E] to bait & set trap among mangrove roots.")
                    };
                    detailsText.text = line;
                }

                if (progressFillBar != null)
                {
                    progressFillBar.fillAmount = focusedTrap.Stage == CrabTrapStage.ReadyToHaul ? 1f : Mathf.Clamp01(focusedTrap.SoakProgress);
                    progressFillBar.color = focusedTrap.Stage == CrabTrapStage.ReadyToHaul
                        ? new Color(0.28f, 0.85f, 0.45f)
                        : new Color(0.24f, 0.72f, 0.85f);
                }

                if (hazardIndicator != null) hazardIndicator.SetActive(false);
            }
            else if (focusedRack != null)
            {
                var recipe = GameDataCatalog.GetRecipe(focusedRack.SelectedRecipeId);
                string recTitle = recipe != null
                    ? (tamil && !string.IsNullOrEmpty(recipe.titleTa) ? recipe.titleTa : recipe.titleEn)
                    : string.Empty;

                if (titleText != null)
                {
                    titleText.text = $"{T(lm, "fish.hud.rack", "Karuvadu Drying Rack")}: {recTitle}";
                }

                if (detailsText != null)
                {
                    detailsText.text = T(lm, "fish.hud.rack_hints", "[E] Cure with Sea Salt | [Q] Next Recipe | [F] Bait/Mend");
                }

                if (progressFillBar != null)
                {
                    progressFillBar.fillAmount = FishermanState.GearCondition;
                    progressFillBar.color = new Color(0.92f, 0.66f, 0.25f);
                }

                if (hazardIndicator != null) hazardIndicator.SetActive(false);
            }

            ApplyFonts();
        }

        private void EnsureVisualPanel()
        {
            if (hudRoot != null) return;

            Transform existing = transform.Find("FishermanStatusPanel");
            if (existing != null)
            {
                hudRoot = existing.gameObject;
                titleText = existing.Find("Title")?.GetComponent<Text>();
                detailsText = existing.Find("Details")?.GetComponent<Text>();
                gearStatusText = existing.Find("GearStatus")?.GetComponent<Text>();
                progressFillBar = existing.Find("ProgressBarBg/ProgressFill")?.GetComponent<Image>();
                hazardIndicator = existing.Find("HazardBadge")?.gameObject;
                return;
            }

            hudRoot = new GameObject("FishermanStatusPanel", typeof(RectTransform), typeof(Image));
            hudRoot.transform.SetParent(transform, false);
            var rect = hudRoot.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-24f, 60f);
            rect.sizeDelta = new Vector2(420f, 152f);

            var bg = hudRoot.GetComponent<Image>();
            bg.color = new Color(0.06f, 0.13f, 0.16f, 0.86f);

            titleText = CreateLabel(hudRoot.transform, "Title", new Vector2(14f, -10f), new Vector2(392f, 28f), 17, FontStyle.Bold, Color.white);
            gearStatusText = CreateLabel(hudRoot.transform, "GearStatus", new Vector2(14f, -38f), new Vector2(392f, 22f), 14, FontStyle.Normal, new Color(0.75f, 0.94f, 0.96f));
            detailsText = CreateLabel(hudRoot.transform, "Details", new Vector2(14f, -64f), new Vector2(392f, 44f), 13, FontStyle.Normal, new Color(0.92f, 0.95f, 0.96f));

            var barBg = new GameObject("ProgressBarBg", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(hudRoot.transform, false);
            var barBgRect = barBg.GetComponent<RectTransform>();
            barBgRect.anchorMin = new Vector2(0f, 1f);
            barBgRect.anchorMax = new Vector2(0f, 1f);
            barBgRect.pivot = new Vector2(0f, 1f);
            barBgRect.anchoredPosition = new Vector2(14f, -112f);
            barBgRect.sizeDelta = new Vector2(392f, 10f);
            barBg.GetComponent<Image>().color = new Color(0.14f, 0.24f, 0.28f, 0.95f);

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
            progressFillBar.color = new Color(0.22f, 0.76f, 0.88f);

            hazardIndicator = new GameObject("HazardBadge", typeof(RectTransform), typeof(Image));
            hazardIndicator.transform.SetParent(hudRoot.transform, false);
            var hazRect = hazardIndicator.GetComponent<RectTransform>();
            hazRect.anchorMin = new Vector2(0f, 1f);
            hazRect.anchorMax = new Vector2(0f, 1f);
            hazRect.pivot = new Vector2(0f, 1f);
            hazRect.anchoredPosition = new Vector2(14f, -126f);
            hazRect.sizeDelta = new Vector2(392f, 22f);
            hazardIndicator.GetComponent<Image>().color = new Color(0.68f, 0.22f, 0.14f, 0.92f);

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
