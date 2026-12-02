using UnityEngine;
using UnityEngine.UI;
using WhisperingWilds.Data;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Localization;
using WhisperingWilds.World;

namespace WhisperingWilds.UI
{
    /// <summary>
    /// Event-driven reactive HUD card for Phase 1F regional artisan occupations on <c>HUD_Canvas</c>.
    /// Zero per-frame polling; shows only while focusing an <see cref="ArtisanResourceNodeInteractable"/>
    /// or <see cref="ArtisanStationInteractable"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class ArtisanStatusHUD : MonoBehaviour
    {
        public static ArtisanStatusHUD Instance { get; private set; }

        [SerializeField] private GameObject hudRoot;
        [SerializeField] private Text titleText;
        [SerializeField] private Text statsText;
        [SerializeField] private Text detailsText;
        [SerializeField] private Image progressFillBar;
        [SerializeField] private GameObject hazardIndicator;

        private ArtisanResourceNodeInteractable focusedNode;
        private ArtisanStationInteractable focusedStation;
        private bool subscribed;

        public static ArtisanStatusHUD EnsureAttachedToHUDCanvas()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<ArtisanStatusHUD>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var hudMgr = HUDManager.Instance != null ? HUDManager.Instance : FindAnyObjectByType<HUDManager>();
            GameObject canvasHost = hudMgr != null ? hudMgr.gameObject : GameObject.Find("HUD_Canvas");
            if (canvasHost == null) return null;

            return canvasHost.AddComponent<ArtisanStatusHUD>();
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

            ArtisanState.OnStateChanged += RefreshHUD;
            if (WorldTimeSystem.Instance != null) WorldTimeSystem.Instance.OnDayPhaseChanged += OnDayPhaseChanged;
            if (WeatherSystem.Instance != null) WeatherSystem.Instance.OnWeatherChanged += OnWeatherChanged;
            if (LocalizationManager.Instance != null) LocalizationManager.Instance.OnLanguageChanged += OnLanguageChanged;
        }

        private void UnsubscribeEvents()
        {
            if (!subscribed) return;
            subscribed = false;

            ArtisanState.OnStateChanged -= RefreshHUD;
            if (WorldTimeSystem.Instance != null) WorldTimeSystem.Instance.OnDayPhaseChanged -= OnDayPhaseChanged;
            if (WeatherSystem.Instance != null) WeatherSystem.Instance.OnWeatherChanged -= OnWeatherChanged;
            if (LocalizationManager.Instance != null) LocalizationManager.Instance.OnLanguageChanged -= OnLanguageChanged;
        }

        public void SetFocusedNode(ArtisanResourceNodeInteractable node)
        {
            if (focusedNode != null) focusedNode.OnNodeChanged -= OnNodeChanged;
            if (focusedStation != null) focusedStation.OnStationChanged -= OnStationChanged;

            focusedNode = node;
            focusedStation = null;
            if (focusedNode != null) focusedNode.OnNodeChanged += OnNodeChanged;
            RefreshHUD();
        }

        public void ClearFocusedNode(ArtisanResourceNodeInteractable node)
        {
            if (focusedNode == node)
            {
                if (focusedNode != null) focusedNode.OnNodeChanged -= OnNodeChanged;
                focusedNode = null;
                RefreshHUD();
            }
        }

        public void SetFocusedStation(ArtisanStationInteractable station)
        {
            if (focusedNode != null) focusedNode.OnNodeChanged -= OnNodeChanged;
            if (focusedStation != null) focusedStation.OnStationChanged -= OnStationChanged;

            focusedStation = station;
            focusedNode = null;
            if (focusedStation != null) focusedStation.OnStationChanged += OnStationChanged;
            RefreshHUD();
        }

        public void ClearFocusedStation(ArtisanStationInteractable station)
        {
            if (focusedStation == station)
            {
                if (focusedStation != null) focusedStation.OnStationChanged -= OnStationChanged;
                focusedStation = null;
                RefreshHUD();
            }
        }

        private void OnNodeChanged(ArtisanResourceNodeInteractable node)
        {
            if (focusedNode == node) RefreshHUD();
        }

        private void OnStationChanged(ArtisanStationInteractable station)
        {
            if (focusedStation == station) RefreshHUD();
        }

        private void OnDayPhaseChanged(DayPhase _) => RefreshHUD();
        private void OnWeatherChanged(WeatherType _) => RefreshHUD();
        private void OnLanguageChanged(Language _)
        {
            ApplyFonts();
            RefreshHUD();
        }

        public void RefreshHUD()
        {
            if (hudRoot == null) return;

            bool hasTarget = focusedNode != null || focusedStation != null;
            hudRoot.SetActive(hasTarget);
            if (!hasTarget) return;

            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;

            if (focusedNode != null)
            {
                var def = ArtisanCatalog.GetNode(focusedNode.NodeId);
                string title = def != null ? ArtisanState.LocalizeName(def.displayNameEn, def.displayNameTa) : focusedNode.name;
                int max = def != null ? def.maxStock : 4;
                int cond = def != null ? Mathf.RoundToInt(ArtisanState.GetToolCondition(def.occupation) * 100f) : 100;

                if (titleText != null) titleText.text = title;
                if (statsText != null)
                {
                    statsText.text = ArtisanState.L("artisan.hud.node_stats",
                        "Stock: {0}/{1} | Tool/Care: {2}%",
                        focusedNode.RemainingStock, max, cond);
                }
                if (detailsText != null)
                {
                    detailsText.text = ArtisanState.L("artisan.hud.node_actions",
                        "[E] Gather/Quarry | [F] Tool Care & Maintenance");
                }
                if (progressFillBar != null)
                {
                    progressFillBar.fillAmount = max > 0 ? Mathf.Clamp01((float)focusedNode.RemainingStock / max) : 0f;
                }
                if (hazardIndicator != null) hazardIndicator.SetActive(cond < 25);
                return;
            }

            if (focusedStation != null)
            {
                if (focusedStation.Mode == ArtisanStationInteractable.StationMode.ImmediateBench)
                {
                    RecipeData recipe = GameDataCatalog.GetRecipe(focusedStation.ActiveRecipeId);
                    string rTitle = recipe != null ? ArtisanState.LocalizeName(recipe.titleEn, recipe.titleTa) : focusedStation.name;
                    int cond = Mathf.RoundToInt(ArtisanState.GetToolCondition(focusedStation.Occupation) * 100f);

                    if (titleText != null) titleText.text = rTitle;
                    if (statsText != null)
                    {
                        statsText.text = ArtisanState.L("artisan.hud.bench_stats",
                            "Workbench Pattern | Condition: {0}%", cond);
                    }
                    if (detailsText != null)
                    {
                        detailsText.text = ArtisanState.L("artisan.hud.bench_actions",
                            "[E] Craft | [Q] Switch Pattern | [F] Maintain Tool");
                    }
                    if (progressFillBar != null) progressFillBar.fillAmount = Mathf.Clamp01(cond / 100f);
                    if (hazardIndicator != null) hazardIndicator.SetActive(cond < 20);
                }
                else
                {
                    var def = ArtisanCatalog.GetCuringStation(focusedStation.StationId);
                    string sTitle = def != null ? ArtisanState.LocalizeName(def.displayNameEn, def.displayNameTa) : focusedStation.name;
                    bool rainRisk = def != null && def.weatherSensitive && ArtisanState.IsRainWeather(weather) && !focusedStation.ShelterCovered;

                    if (titleText != null) titleText.text = sTitle;
                    if (statsText != null)
                    {
                        statsText.text = ArtisanState.L("artisan.hud.curing_stats",
                            "Curing: x{0} ({1}%) | Ready: x{2}",
                            focusedStation.ActiveBatchCount,
                            Mathf.RoundToInt(focusedStation.CuringProgress * 100f),
                            focusedStation.ReadyOutputCount);
                    }
                    if (detailsText != null)
                    {
                        string cover = focusedStation.ShelterCovered
                            ? ArtisanState.L("artisan.curing.covered", "Tarp Closed")
                            : ArtisanState.L("artisan.curing.open", "Open Air");
                        detailsText.text = ArtisanState.L("artisan.hud.curing_actions",
                            "[E] Load/Collect | [Q] Shelter ({0})", cover);
                    }
                    if (progressFillBar != null)
                    {
                        progressFillBar.fillAmount = focusedStation.ReadyOutputCount > 0 ? 1f : focusedStation.CuringProgress;
                    }
                    if (hazardIndicator != null) hazardIndicator.SetActive(rainRisk);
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

            GameObject root = new GameObject("ArtisanHUDPanel", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(transform, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.02f, 0.25f);
            rect.anchorMax = new Vector2(0.02f, 0.25f);
            rect.pivot = new Vector2(0f, 0f);
            rect.sizeDelta = new Vector2(360f, 118f);

            var bg = root.GetComponent<Image>();
            bg.color = new Color(0.08f, 0.09f, 0.11f, 0.84f);

            titleText = CreateText(root.transform, "Title", new Vector2(12f, -10f), new Vector2(336f, 24f), 15, FontStyle.Bold, Color.white);
            statsText = CreateText(root.transform, "Stats", new Vector2(12f, -38f), new Vector2(336f, 22f), 13, FontStyle.Normal, new Color(0.86f, 0.94f, 0.86f));
            detailsText = CreateText(root.transform, "Details", new Vector2(12f, -64f), new Vector2(336f, 22f), 12, FontStyle.Italic, new Color(0.95f, 0.85f, 0.62f));

            var barBg = new GameObject("BarBg", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(root.transform, false);
            var barRect = barBg.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0f, 1f);
            barRect.anchorMax = new Vector2(0f, 1f);
            barRect.pivot = new Vector2(0f, 1f);
            barRect.anchoredPosition = new Vector2(12f, -94f);
            barRect.sizeDelta = new Vector2(310f, 10f);
            barBg.GetComponent<Image>().color = new Color(0.2f, 0.22f, 0.24f, 1f);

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
            progressFillBar.color = new Color(0.92f, 0.68f, 0.24f, 1f);

            var warn = new GameObject("Hazard", typeof(RectTransform), typeof(Image));
            warn.transform.SetParent(root.transform, false);
            var wRect = warn.GetComponent<RectTransform>();
            wRect.anchorMin = new Vector2(0f, 1f);
            wRect.anchorMax = new Vector2(0f, 1f);
            wRect.pivot = new Vector2(0f, 1f);
            wRect.anchoredPosition = new Vector2(330f, -91f);
            wRect.sizeDelta = new Vector2(16f, 16f);
            warn.GetComponent<Image>().color = new Color(0.95f, 0.30f, 0.25f, 1f);
            warn.SetActive(false);

            hudRoot = root;
            hazardIndicator = warn;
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
