using UnityEngine;
using UnityEngine.UI;
using WhisperingWilds.Data;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Localization;
using WhisperingWilds.World;

namespace WhisperingWilds.UI
{
    /// <summary>
    /// Event-driven reactive HUD card for Phase 2 cooking stations on <c>HUD_Canvas</c>.
    /// Shows only while focusing a prep table, clay hearth, cool-pot pantry safe, or eatery counter.
    /// </summary>
    [DisallowMultipleComponent]
    public class CookingStatusHUD : MonoBehaviour
    {
        public static CookingStatusHUD Instance { get; private set; }

        [SerializeField] private GameObject hudRoot;
        [SerializeField] private Text titleText;
        [SerializeField] private Text statsText;
        [SerializeField] private Text detailsText;
        [SerializeField] private Image progressFillBar;
        [SerializeField] private GameObject hazardIndicator;

        private CookingPrepStationInteractable focusedPrep;
        private CookingHearthInteractable focusedHearth;
        private CookingStorageInteractable focusedStorage;
        private CookingVendorInteractable focusedVendor;
        private bool subscribed;

        public static CookingStatusHUD EnsureAttachedToHUDCanvas()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<CookingStatusHUD>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var hudMgr = HUDManager.Instance != null ? HUDManager.Instance : FindAnyObjectByType<HUDManager>();
            GameObject canvasHost = hudMgr != null ? hudMgr.gameObject : GameObject.Find("HUD_Canvas");
            if (canvasHost == null) return null;

            return canvasHost.AddComponent<CookingStatusHUD>();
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

            CookingState.OnStateChanged += RefreshHUD;
            if (WeatherSystem.Instance != null) WeatherSystem.Instance.OnWeatherChanged += OnWeatherChanged;
            if (LocalizationManager.Instance != null) LocalizationManager.Instance.OnLanguageChanged += OnLanguageChanged;
        }

        private void UnsubscribeEvents()
        {
            if (!subscribed) return;
            subscribed = false;

            CookingState.OnStateChanged -= RefreshHUD;
            if (WeatherSystem.Instance != null) WeatherSystem.Instance.OnWeatherChanged -= OnWeatherChanged;
            if (LocalizationManager.Instance != null) LocalizationManager.Instance.OnLanguageChanged -= OnLanguageChanged;
        }

        public void SetFocusedPrep(CookingPrepStationInteractable prep)
        {
            ClearBindings();
            focusedPrep = prep;
            if (focusedPrep != null) focusedPrep.OnPrepChanged += OnPrepChanged;
            RefreshHUD();
        }

        public void ClearFocusedPrep(CookingPrepStationInteractable prep)
        {
            if (focusedPrep == prep)
            {
                ClearBindings();
                RefreshHUD();
            }
        }

        public void SetFocusedHearth(CookingHearthInteractable hearth)
        {
            ClearBindings();
            focusedHearth = hearth;
            if (focusedHearth != null) focusedHearth.OnHearthChanged += OnHearthChanged;
            RefreshHUD();
        }

        public void ClearFocusedHearth(CookingHearthInteractable hearth)
        {
            if (focusedHearth == hearth)
            {
                ClearBindings();
                RefreshHUD();
            }
        }

        public void SetFocusedStorage(CookingStorageInteractable storage)
        {
            ClearBindings();
            focusedStorage = storage;
            if (focusedStorage != null) focusedStorage.OnStorageChanged += OnStorageChanged;
            RefreshHUD();
        }

        public void ClearFocusedStorage(CookingStorageInteractable storage)
        {
            if (focusedStorage == storage)
            {
                ClearBindings();
                RefreshHUD();
            }
        }

        public void SetFocusedVendor(CookingVendorInteractable vendor)
        {
            ClearBindings();
            focusedVendor = vendor;
            RefreshHUD();
        }

        public void ClearFocusedVendor(CookingVendorInteractable vendor)
        {
            if (focusedVendor == vendor)
            {
                ClearBindings();
                RefreshHUD();
            }
        }

        private void ClearBindings()
        {
            if (focusedPrep != null) focusedPrep.OnPrepChanged -= OnPrepChanged;
            if (focusedHearth != null) focusedHearth.OnHearthChanged -= OnHearthChanged;
            if (focusedStorage != null) focusedStorage.OnStorageChanged -= OnStorageChanged;

            focusedPrep = null;
            focusedHearth = null;
            focusedStorage = null;
            focusedVendor = null;
        }

        private void OnPrepChanged(CookingPrepStationInteractable _) => RefreshHUD();
        private void OnHearthChanged(CookingHearthInteractable _) => RefreshHUD();
        private void OnStorageChanged(CookingStorageInteractable _) => RefreshHUD();
        private void OnWeatherChanged(WeatherType _) => RefreshHUD();
        private void OnLanguageChanged(Language _)
        {
            ApplyFonts();
            RefreshHUD();
        }

        public void RefreshHUD()
        {
            if (hudRoot == null) return;

            bool hasTarget = focusedPrep != null || focusedHearth != null || focusedStorage != null || focusedVendor != null;
            hudRoot.SetActive(hasTarget);
            if (!hasTarget) return;

            if (focusedPrep != null)
            {
                var def = CookingCatalog.GetPrep(focusedPrep.ActiveRecipeId);
                string title = def != null ? CookingState.LocalizeName(def.titleEn, def.titleTa) : focusedPrep.name;
                int cleanPct = Mathf.RoundToInt(focusedPrep.Cleanliness * 100f);

                if (titleText != null) titleText.text = title;
                if (statsText != null)
                {
                    statsText.text = CookingState.L("cooking.hud.prep_stats",
                        "Ammi-Kallu Step {0}/3 | Hygiene: {1}% | Ready: x{2}",
                        focusedPrep.StepProgress, cleanPct, focusedPrep.ReadyBatchCount);
                }
                if (detailsText != null)
                {
                    detailsText.text = CookingState.L("cooking.hud.prep_actions",
                        "[E] Prep Step | [Q] Switch Prep | [F] Wash Stone");
                }
                if (progressFillBar != null)
                {
                    progressFillBar.fillAmount = focusedPrep.ReadyBatchCount > 0 ? 1f : focusedPrep.StepProgress / 3f;
                }
                if (hazardIndicator != null) hazardIndicator.SetActive(cleanPct < 55);
                return;
            }

            if (focusedHearth != null)
            {
                RecipeData r = GameDataCatalog.GetRecipe(focusedHearth.ActiveRecipeId);
                string title = r != null ? CookingState.LocalizeName(r.titleEn, r.titleTa) : focusedHearth.name;
                WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
                bool rainRisk = !focusedHearth.ShelterCovered && (weather == WeatherType.LightRain || weather == WeatherType.HeavyRain || weather == WeatherType.Thunderstorm);

                if (titleText != null) titleText.text = title;
                if (statsText != null)
                {
                    statsText.text = CookingState.L("cooking.hud.hearth_stats",
                        "Stage: {0} ({1}%) | Wood Fuel: {2}% | Quality: {3}",
                        focusedHearth.Stage,
                        Mathf.RoundToInt(focusedHearth.CookProgress * 100f),
                        Mathf.RoundToInt(focusedHearth.FuelLevel * 100f),
                        CookingState.LocalizedQuality(focusedHearth.PendingQuality));
                }
                if (detailsText != null)
                {
                    detailsText.text = CookingState.L("cooking.hud.hearth_actions",
                        "[E] Cook/Tend/Serve | [Q] Recipe/Canopy | [F] Add Firewood");
                }
                if (progressFillBar != null)
                {
                    progressFillBar.fillAmount = focusedHearth.Stage == CookingHearthStage.Ready
                        ? 1f
                        : (focusedHearth.Stage == CookingHearthStage.Cooking ? focusedHearth.CookProgress : focusedHearth.FuelLevel);
                }
                if (hazardIndicator != null)
                {
                    hazardIndicator.SetActive(rainRisk || focusedHearth.Stage == CookingHearthStage.Burned);
                }
                return;
            }

            if (focusedStorage != null)
            {
                int stored = CookingState.GetStoredCount(focusedStorage.StorageId);
                if (titleText != null) titleText.text = CookingState.L("cooking.hud.storage_title", "Earthen Cool-Pot Pantry");
                if (statsText != null)
                {
                    statsText.text = CookingState.L("cooking.hud.storage_stats",
                        "Stored Portions: {0}/{1} (0.35x Slow Spoilage)",
                        stored, CookingState.MaxStorageSlots);
                }
                if (detailsText != null)
                {
                    detailsText.text = CookingState.L("cooking.hud.storage_actions",
                        "[E] Store Dish | [Q] Withdraw | [F] Compost Spoiled");
                }
                if (progressFillBar != null)
                {
                    progressFillBar.fillAmount = Mathf.Clamp01((float)stored / CookingState.MaxStorageSlots);
                }
                if (hazardIndicator != null) hazardIndicator.SetActive(false);
                return;
            }

            if (focusedVendor != null)
            {
                bool buyMode = focusedVendor.Mode == CookingVendorInteractable.CounterMode.BuyPantrySpices;
                if (titleText != null)
                {
                    titleText.text = buyMode
                        ? CookingState.L("cooking.hud.vendor_buy_title", "Pantry Spices & Dal Stall")
                        : CookingState.L("cooking.hud.vendor_sell_title", "Regional Eatery Counter");
                }
                if (statsText != null)
                {
                    int coins = focusedVendor.VendorInteraction?.Wallet?.CoinBalance ?? 0;
                    statsText.text = CookingState.L("cooking.hud.vendor_stats",
                        "Merchant Coins: {0} | Region: {1}", coins, focusedVendor.RegionId);
                }
                if (detailsText != null)
                {
                    detailsText.text = buyMode
                        ? CookingState.L("cooking.hud.vendor_buy_hint", "[E] Restock Black Gram, Tamarind, Masala & Pot Water")
                        : CookingState.L("cooking.hud.vendor_sell_hint", "[E] Sell Fresh Dishes (Quality & Regional Bonus)");
                }
                if (progressFillBar != null) progressFillBar.fillAmount = 1f;
                if (hazardIndicator != null) hazardIndicator.SetActive(false);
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

            GameObject root = new GameObject("CookingHUDPanel", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(transform, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.02f, 0.25f);
            rect.anchorMax = new Vector2(0.02f, 0.25f);
            rect.pivot = new Vector2(0f, 0f);
            rect.sizeDelta = new Vector2(390f, 118f);

            root.GetComponent<Image>().color = new Color(0.11f, 0.08f, 0.06f, 0.86f);

            titleText = CreateText(root.transform, "Title", new Vector2(12f, -10f), new Vector2(366f, 24f), 15, FontStyle.Bold, new Color(1f, 0.92f, 0.72f));
            statsText = CreateText(root.transform, "Stats", new Vector2(12f, -38f), new Vector2(366f, 22f), 13, FontStyle.Normal, new Color(0.90f, 0.95f, 0.88f));
            detailsText = CreateText(root.transform, "Details", new Vector2(12f, -64f), new Vector2(366f, 22f), 12, FontStyle.Italic, new Color(0.95f, 0.82f, 0.54f));

            var barBg = new GameObject("BarBg", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(root.transform, false);
            var barRect = barBg.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0f, 1f);
            barRect.anchorMax = new Vector2(0f, 1f);
            barRect.pivot = new Vector2(0f, 1f);
            barRect.anchoredPosition = new Vector2(12f, -94f);
            barRect.sizeDelta = new Vector2(340f, 10f);
            barBg.GetComponent<Image>().color = new Color(0.22f, 0.18f, 0.16f, 1f);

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
            progressFillBar.color = new Color(0.95f, 0.56f, 0.22f, 1f);

            var warn = new GameObject("Hazard", typeof(RectTransform), typeof(Image));
            warn.transform.SetParent(root.transform, false);
            var wRect = warn.GetComponent<RectTransform>();
            wRect.anchorMin = new Vector2(0f, 1f);
            wRect.anchorMax = new Vector2(0f, 1f);
            wRect.pivot = new Vector2(0f, 1f);
            wRect.anchoredPosition = new Vector2(360f, -91f);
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
