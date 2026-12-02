using UnityEngine;
using UnityEngine.UI;
using WhisperingWilds.Data;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Localization;
using WhisperingWilds.Vegetation;
using WhisperingWilds.World;

namespace WhisperingWilds.UI
{
    /// <summary>
    /// Lightweight reactive HUD widget for the Phase 1C Woodcutter occupation in Agasthyamalai.
    /// Shows only when focusing a <see cref="TimberTreeInstance"/> or <see cref="WoodcutterStationInteractable"/>,
    /// rendering zero per-frame Update allocations. Builds itself lazily under <c>HUD_Canvas</c>.
    /// </summary>
    [DisallowMultipleComponent]
    public class ForestryStatusHUD : MonoBehaviour
    {
        public static ForestryStatusHUD Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private GameObject hudRoot;
        [SerializeField] private Text titleText;
        [SerializeField] private Text detailsText;
        [SerializeField] private Text toolStatusText;
        [SerializeField] private Image progressFillBar;
        [SerializeField] private GameObject hazardIndicator;

        private TimberTreeInstance focusedTree;
        private WoodcutterStationInteractable focusedStation;
        private bool subscribed;

        public static ForestryStatusHUD EnsureAttachedToHUDCanvas()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<ForestryStatusHUD>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var hudMgr = HUDManager.Instance != null ? HUDManager.Instance : FindAnyObjectByType<HUDManager>();
            GameObject canvasHost = hudMgr != null ? hudMgr.gameObject : GameObject.Find("HUD_Canvas");
            if (canvasHost == null) return null;

            return canvasHost.AddComponent<ForestryStatusHUD>();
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

            TimberTreeInstance.OnAnyTimberTreeChanged += OnTreeChanged;
            WoodcutterState.OnStateChanged += RefreshHUD;
            WoodcutterStationInteractable.OnStationUpdated += OnStationChanged;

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

            TimberTreeInstance.OnAnyTimberTreeChanged -= OnTreeChanged;
            WoodcutterState.OnStateChanged -= RefreshHUD;
            WoodcutterStationInteractable.OnStationUpdated -= OnStationChanged;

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

        public void SetFocusedTree(TimberTreeInstance tree)
        {
            focusedTree = tree;
            focusedStation = null;
            RefreshHUD();
        }

        public void ClearFocusedTree(TimberTreeInstance tree)
        {
            if (focusedTree == tree)
            {
                focusedTree = null;
                RefreshHUD();
            }
        }

        public void SetFocusedStation(WoodcutterStationInteractable station)
        {
            focusedStation = station;
            focusedTree = null;
            RefreshHUD();
        }

        public void ClearFocusedStation(WoodcutterStationInteractable station)
        {
            if (focusedStation == station)
            {
                focusedStation = null;
                RefreshHUD();
            }
        }

        private void OnTreeChanged(TimberTreeInstance tree)
        {
            if (focusedTree == tree) RefreshHUD();
        }

        private void OnStationChanged(WoodcutterStationInteractable station)
        {
            if (focusedStation == station) RefreshHUD();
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
            LocalizedFontProvider.Apply(toolStatusText);
            if (hazardIndicator != null)
            {
                LocalizedFontProvider.Apply(hazardIndicator.GetComponentInChildren<Text>(true));
            }
        }

        public void RefreshHUD()
        {
            EnsureVisualPanel();
            if (hudRoot == null) return;

            if (focusedTree == null && focusedStation == null)
            {
                hudRoot.SetActive(false);
                return;
            }

            hudRoot.SetActive(true);

            var lm = LocalizationManager.Instance;
            bool tamil = lm != null && lm.CurrentLanguage == Language.Tamil;
            string toolId = WoodcutterState.ResolveActiveOwnedToolId();
            var toolItem = !string.IsNullOrEmpty(toolId) ? GameDataCatalog.GetItem(toolId) : GameDataCatalog.GetItem(WoodcutterContent.ToolBillhook);
            string toolName = WoodcutterState.LocalizeItemName(toolItem, toolId);
            int sharpPct = Mathf.RoundToInt(WoodcutterState.AxeSharpness * 100f);
            string resinLabel = WoodcutterState.ResinGripActive
                ? T(lm, "wood.hud.resin_on", "Resin Grip On")
                : T(lm, "wood.hud.resin_off", "No Resin");

            if (toolStatusText != null)
            {
                toolStatusText.text = $"{toolName} ({sharpPct}%) | {resinLabel}";
            }

            if (focusedTree != null)
            {
                var def = focusedTree.Definition;
                string speciesName = TimberTreeInstance.LocalizeSpeciesName(def);
                string stageName = TimberTreeInstance.LocalizeStage(focusedTree.GrowthStage);

                if (titleText != null)
                {
                    titleText.text = $"{speciesName} ({stageName})";
                }

                if (detailsText != null)
                {
                    string seasonLabel = LocalizedWeatherAndSeason.SeasonName(WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.CurrentSeason : TamilNaduSeason.NortheastMonsoon);
                    string weatherLabel = LocalizedWeatherAndSeason.WeatherName(WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear);

                    string statusLine = focusedTree.IsMature
                        ? (tamil
                            ? $"வெட்டுகள் மீதம்: {focusedTree.RemainingChops}/{def.chopsRequired} | {seasonLabel} | {weatherLabel}"
                            : $"Integrity: {focusedTree.RemainingChops}/{def.chopsRequired} chops | {seasonLabel} | {weatherLabel}")
                        : (tamil
                            ? $"மீள்வளர்ச்சி: {Mathf.RoundToInt(focusedTree.ComputeOverallRegrowthRatio() * 100f)}% | {seasonLabel}"
                            : $"Regrowth: {Mathf.RoundToInt(focusedTree.ComputeOverallRegrowthRatio() * 100f)}% | {seasonLabel}");

                    string hintLine = T(lm, "wood.hud.hints", "[E] Chop/Inspect | [Q] Switch Axe | [F] Hone/Resin/Tend");
                    detailsText.text = $"{statusLine}\n{hintLine}";
                }

                if (progressFillBar != null)
                {
                    float ratio = focusedTree.IsMature
                        ? Mathf.Clamp01((float)focusedTree.RemainingChops / Mathf.Max(1, def.chopsRequired))
                        : focusedTree.ComputeOverallRegrowthRatio();
                    progressFillBar.fillAmount = ratio;
                    progressFillBar.color = focusedTree.IsMature ? new Color(0.24f, 0.78f, 0.36f) : new Color(0.86f, 0.68f, 0.24f);
                }

                if (hazardIndicator != null)
                {
                    bool dull = focusedTree.IsMature && WoodcutterState.AxeSharpness < def.minSharpnessRequired;
                    bool weatherRisk = focusedTree.IsMature && WoodcutterState.IsWeatherSlipHazardous() && !WoodcutterState.ResinGripActive;
                    hazardIndicator.SetActive(dull || weatherRisk);
                    if (dull || weatherRisk)
                    {
                        var warnText = hazardIndicator.GetComponentInChildren<Text>(true);
                        if (warnText != null)
                        {
                            warnText.text = dull
                                ? T(lm, "wood.hud.dull_warn", "Dull Edge - Use Whetstone [F]!")
                                : T(lm, "wood.hud.rain_warn", "Rain Slip Risk - Apply Resin [F]!");
                        }
                    }
                }
            }
            else if (focusedStation != null)
            {
                var recipe = GameDataCatalog.GetRecipe(focusedStation.SelectedRecipeId);
                string recTitle = recipe != null
                    ? (tamil && !string.IsNullOrEmpty(recipe.titleTa) ? recipe.titleTa : recipe.titleEn)
                    : string.Empty;

                if (titleText != null)
                {
                    titleText.text = $"{T(lm, "wood.hud.sawhorse", "Timber Sawhorse")}: {recTitle}";
                }

                if (detailsText != null)
                {
                    detailsText.text = T(lm, "wood.hud.station_hints", "[E] Process 2 Logs | [Q] Next Timber Recipe | [F] Hone/Resin");
                }

                if (progressFillBar != null)
                {
                    progressFillBar.fillAmount = WoodcutterState.AxeSharpness;
                    progressFillBar.color = new Color(0.32f, 0.72f, 0.90f);
                }

                if (hazardIndicator != null)
                {
                    hazardIndicator.SetActive(false);
                }
            }

            ApplyFonts();
        }

        private void EnsureVisualPanel()
        {
            if (hudRoot != null) return;

            Transform existing = transform.Find("ForestryStatusPanel");
            if (existing != null)
            {
                hudRoot = existing.gameObject;
                titleText = existing.Find("Title")?.GetComponent<Text>();
                detailsText = existing.Find("Details")?.GetComponent<Text>();
                toolStatusText = existing.Find("ToolStatus")?.GetComponent<Text>();
                progressFillBar = existing.Find("ProgressBarBg/ProgressFill")?.GetComponent<Image>();
                hazardIndicator = existing.Find("HazardBadge")?.gameObject;
                return;
            }

            hudRoot = new GameObject("ForestryStatusPanel", typeof(RectTransform), typeof(Image));
            hudRoot.transform.SetParent(transform, false);
            var rect = hudRoot.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-24f, 60f);
            rect.sizeDelta = new Vector2(410f, 152f);

            var bg = hudRoot.GetComponent<Image>();
            bg.color = new Color(0.08f, 0.11f, 0.09f, 0.84f);

            titleText = CreateLabel(hudRoot.transform, "Title", new Vector2(14f, -10f), new Vector2(382f, 28f), 17, FontStyle.Bold, Color.white);
            toolStatusText = CreateLabel(hudRoot.transform, "ToolStatus", new Vector2(14f, -38f), new Vector2(382f, 22f), 14, FontStyle.Normal, new Color(0.85f, 0.92f, 0.76f));
            detailsText = CreateLabel(hudRoot.transform, "Details", new Vector2(14f, -64f), new Vector2(382f, 44f), 13, FontStyle.Normal, new Color(0.92f, 0.92f, 0.92f));

            var barBg = new GameObject("ProgressBarBg", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(hudRoot.transform, false);
            var barBgRect = barBg.GetComponent<RectTransform>();
            barBgRect.anchorMin = new Vector2(0f, 1f);
            barBgRect.anchorMax = new Vector2(0f, 1f);
            barBgRect.pivot = new Vector2(0f, 1f);
            barBgRect.anchoredPosition = new Vector2(14f, -112f);
            barBgRect.sizeDelta = new Vector2(382f, 10f);
            barBg.GetComponent<Image>().color = new Color(0.18f, 0.22f, 0.20f, 0.95f);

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
            progressFillBar.color = new Color(0.24f, 0.78f, 0.36f);

            hazardIndicator = new GameObject("HazardBadge", typeof(RectTransform), typeof(Image));
            hazardIndicator.transform.SetParent(hudRoot.transform, false);
            var hazRect = hazardIndicator.GetComponent<RectTransform>();
            hazRect.anchorMin = new Vector2(0f, 1f);
            hazRect.anchorMax = new Vector2(0f, 1f);
            hazRect.pivot = new Vector2(0f, 1f);
            hazRect.anchoredPosition = new Vector2(14f, -126f);
            hazRect.sizeDelta = new Vector2(382f, 22f);
            hazardIndicator.GetComponent<Image>().color = new Color(0.65f, 0.20f, 0.14f, 0.92f);

            CreateLabel(hazardIndicator.transform, "HazardText", new Vector2(6f, -2f), new Vector2(370f, 18f), 12, FontStyle.Bold, Color.white);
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
