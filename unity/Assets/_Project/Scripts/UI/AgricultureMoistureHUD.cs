using System;
using UnityEngine;
using UnityEngine.UI;
using WhisperingWilds.Data;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Localization;
using WhisperingWilds.Loops;
using WhisperingWilds.Vegetation;
using WhisperingWilds.World;

namespace WhisperingWilds.UI
{
    /// <summary>
    /// Runtime HUD widget for field agriculture and crop irrigation monitoring.
    /// Tracks both the live <see cref="FarmPlot"/> system (soil moisture, fertility, mulch
    /// protection, weather hazards, growth stage, and daily routine phase) and the legacy
    /// <see cref="AgricultureSystem"/> controller.
    /// </summary>
    [DisallowMultipleComponent]
    public class AgricultureMoistureHUD : MonoBehaviour
    {
        public static AgricultureMoistureHUD Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private GameObject hudRoot;
        [SerializeField] private Text cropNameText;
        [SerializeField] private Text climateText;
        [SerializeField] private Text moistureValueText;
        [SerializeField] private Image moistureFillBar;
        [SerializeField] private Image growthProgressBar;
        [SerializeField] private GameObject droughtWarningIndicator;

        [Header("Agriculture Reference")]
        public AgricultureSystem agricultureSystem;

        public const float DroughtThreshold = 30f;

        private FarmPlot focusedPlot;
        private bool subscribed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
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
            if (agricultureSystem == null)
            {
                agricultureSystem = FindFirstObjectByType<AgricultureSystem>();
            }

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
            if (agricultureSystem != null)
            {
                agricultureSystem.OnCropStateChanged -= OnCropStateChanged;
                agricultureSystem.OnCropStateChanged += OnCropStateChanged;
            }

            if (subscribed) return;
            subscribed = true;

            FarmPlot.OnAnyPlotChanged += OnPlotChanged;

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
            if (agricultureSystem != null)
            {
                agricultureSystem.OnCropStateChanged -= OnCropStateChanged;
            }

            if (!subscribed) return;
            subscribed = false;

            FarmPlot.OnAnyPlotChanged -= OnPlotChanged;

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

        public void BindSystem(AgricultureSystem system)
        {
            if (agricultureSystem != null)
            {
                agricultureSystem.OnCropStateChanged -= OnCropStateChanged;
            }

            agricultureSystem = system;

            if (agricultureSystem != null)
            {
                agricultureSystem.OnCropStateChanged += OnCropStateChanged;
            }

            RefreshHUD();
        }

        public void SetFocusedPlot(FarmPlot plot)
        {
            focusedPlot = plot;
            RefreshHUD();
        }

        public void ClearFocusedPlot(FarmPlot plot)
        {
            if (focusedPlot == plot)
            {
                focusedPlot = null;
                RefreshHUD();
            }
        }

        private void OnCropStateChanged(string cropId, CropState state) => RefreshHUD();
        private void OnPlotChanged(FarmPlot plot) => RefreshHUD();
        private void OnHourChanged(int hour) => RefreshHUD();
        private void OnDayPhaseChanged(DayPhase phase) => RefreshHUD();
        private void OnWeatherChanged(WeatherType weather) => RefreshHUD();

        private void OnLanguageChanged(Language language)
        {
            ApplyFonts();
            RefreshHUD();
        }

        private void ApplyFonts()
        {
            LocalizedFontProvider.Apply(cropNameText);
            LocalizedFontProvider.Apply(climateText);
            LocalizedFontProvider.Apply(moistureValueText);
            if (droughtWarningIndicator != null)
            {
                LocalizedFontProvider.Apply(droughtWarningIndicator.GetComponentInChildren<Text>(true));
            }
        }

        public void RefreshHUD()
        {
            // Legacy AgricultureSystem path (preserved for test & backward compatibility)
            if (agricultureSystem != null && agricultureSystem.activeCrop != null)
            {
                if (hudRoot != null) hudRoot.SetActive(true);

                var crop = agricultureSystem.activeCrop;
                if (cropNameText != null) cropNameText.text = crop.cropId;
                if (climateText != null) climateText.text = crop.targetClimate.ToString();

                float moistureRatio = Mathf.Clamp01(crop.currentWaterLevel / Mathf.Max(1f, crop.requiredWaterLevel));
                if (moistureValueText != null) moistureValueText.text = $"{crop.currentWaterLevel:F0}%";

                if (moistureFillBar != null)
                {
                    moistureFillBar.fillAmount = moistureRatio;
                    moistureFillBar.color = crop.currentWaterLevel < DroughtThreshold ? Color.red : Color.cyan;
                }

                if (growthProgressBar != null)
                {
                    growthProgressBar.fillAmount = Mathf.Clamp01(crop.growthProgress / 100f);
                }

                if (droughtWarningIndicator != null)
                {
                    bool isDrought = crop.currentWaterLevel < DroughtThreshold && crop.currentState != CropState.Withered;
                    droughtWarningIndicator.SetActive(isDrought);
                }

                ApplyFonts();
                return;
            }

            // Live FarmPlot path (Phase 1B farmer daily-life HUD)
            FarmPlot activePlot = ResolveActivePlot();
            if (activePlot == null)
            {
                if (hudRoot != null) hudRoot.SetActive(false);
                return;
            }

            RenderFarmPlotHUD(activePlot);
        }

        private FarmPlot ResolveActivePlot()
        {
            if (focusedPlot != null) return focusedPlot;
            if (!Application.isPlaying) return null;

            var plots = FindObjectsByType<FarmPlot>();
            FarmPlot firstClaimed = null;
            for (int i = 0; i < plots.Length; i++)
            {
                var p = plots[i];
                if (p == null || !p.IsClaimedByPlayer) continue;
                if (firstClaimed == null) firstClaimed = p;
                if (p.HasActiveCrop) return p;
            }
            return firstClaimed;
        }

        private void RenderFarmPlotHUD(FarmPlot plot)
        {
            if (hudRoot != null) hudRoot.SetActive(true);

            var lm = LocalizationManager.Instance;
            bool tamil = lm != null && lm.CurrentLanguage == Language.Tamil;

            if (cropNameText != null)
            {
                cropNameText.text = BuildHeaderLabel(plot, lm, tamil);
            }

            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            TamilNaduSeason season = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.CurrentSeason : TamilNaduSeason.NortheastMonsoon;
            DayPhase phase = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.CurrentDayPhase : DayPhase.Morning;

            if (climateText != null)
            {
                string routineLabel = LocalizedWeatherAndSeason.RoutineName(phase);
                string seasonLabel = LocalizedWeatherAndSeason.SeasonName(season);
                string weatherLabel = LocalizedWeatherAndSeason.WeatherName(weather);
                string mulchLabel = plot.WeatherProtected
                    ? T(lm, "farm.plot.protected_yes", "Protected (Mulch)")
                    : T(lm, "farm.plot.protected_no", "Exposed");
                int fertPct = Mathf.RoundToInt(plot.SoilFertility * 100f);
                string fertWord = tamil ? "வளம்" : "Fertility";
                string seedName = GetLocalizedSeedName(plot.SelectedSeedItemId, tamil);
                string hints = lm != null && LocalizationDatabase.Has("farm.plot.care_hints")
                    ? lm.Get("farm.plot.care_hints", seedName)
                    : $"[Q] Seed: {seedName} | [F] Compost/Mulch";

                climateText.text = $"{routineLabel}\n{seasonLabel} | {weatherLabel} | {fertWord} {fertPct}% | {mulchLabel}\n{hints}";
            }

            float moisturePct = plot.SoilMoisture * 100f;
            if (moistureValueText != null)
            {
                string moistureWord = tamil ? "ஈரம்" : "Moisture";
                moistureValueText.text = $"{moistureWord} {moisturePct:F0}%";
            }

            if (moistureFillBar != null)
            {
                moistureFillBar.fillAmount = Mathf.Clamp01(plot.SoilMoisture);
                moistureFillBar.color = moisturePct < DroughtThreshold ? Color.red : new Color(0.18f, 0.78f, 0.92f);
            }

            if (growthProgressBar != null)
            {
                growthProgressBar.fillAmount = ComputeGrowthRatio(plot);
            }

            if (droughtWarningIndicator != null)
            {
                bool drought = plot.HasActiveCrop && moisturePct < DroughtThreshold;
                bool weatherHazard = plot.HasActiveCrop && !plot.WeatherProtected && IsHarshWeather(weather);
                bool showWarning = drought || weatherHazard;

                droughtWarningIndicator.SetActive(showWarning);
                if (showWarning)
                {
                    var warnText = droughtWarningIndicator.GetComponentInChildren<Text>(true);
                    if (warnText != null)
                    {
                        warnText.text = drought
                            ? T(lm, "farm.plot.water_low", "Dry Soil (<30%) - Water Needed!")
                            : T(lm, "farm.plot.weather_risk", "Harsh Weather - Apply Mulch [F]!");
                    }
                }
            }

            ApplyFonts();
        }

        private static string BuildHeaderLabel(FarmPlot plot, LocalizationManager lm, bool tamil)
        {
            if (!plot.IsClaimedByPlayer)
            {
                return $"{plot.PlotId}: {T(lm, "farm.plot.claim", "Claim this plot")}";
            }
            if (!plot.SoilPrepared)
            {
                return $"{plot.PlotId}: {T(lm, "farm.plot.prepare", "Prepare the soil")}";
            }
            if (!plot.HasActiveCrop)
            {
                string seedName = GetLocalizedSeedName(plot.SelectedSeedItemId, tamil);
                return $"{T(lm, "farm.plot.plant", "Plant selected seed")}: {seedName}";
            }

            var crop = plot.Crop;
            var def = PlantCatalog.GetDefinition(crop.PlantId);
            string plantName = tamil ? def.tamilName : def.englishName;
            string stageName = GetLocalizedStage(lm, crop.CurrentStage);
            return $"{plantName} ({stageName})";
        }

        private static string GetLocalizedSeedName(string seedId, bool tamil)
        {
            var item = GameDataCatalog.GetItem(seedId);
            if (item == null) return seedId;
            return tamil && !string.IsNullOrEmpty(item.itemNameTa) ? item.itemNameTa : item.itemNameEn;
        }

        private static string GetLocalizedStage(LocalizationManager lm, GrowthStage stage)
        {
            string key = stage switch
            {
                GrowthStage.Seed => "veg.stage.seed",
                GrowthStage.Sprout => "veg.stage.sprout",
                GrowthStage.Young => "veg.stage.young",
                GrowthStage.Mature => "veg.stage.mature",
                GrowthStage.Flowering => "veg.stage.flowering",
                GrowthStage.Fruiting => "veg.stage.fruiting",
                GrowthStage.Harvestable => "veg.stage.harvestable",
                GrowthStage.Regrowing => "veg.stage.regrowing",
                _ => "veg.stage.sprout"
            };
            return T(lm, key, stage.ToString());
        }

        private static float ComputeGrowthRatio(FarmPlot plot)
        {
            if (plot == null || !plot.HasActiveCrop) return 0f;
            var crop = plot.Crop;
            if (crop.CurrentStage == GrowthStage.Harvestable) return 1f;
            if (crop.CurrentStage == GrowthStage.Regrowing)
            {
                return Mathf.Clamp01((4f + crop.GrowthProgress) / 6f);
            }
            return Mathf.Clamp01(((int)crop.CurrentStage + crop.GrowthProgress) / 6f);
        }

        private static bool IsHarshWeather(WeatherType weather)
        {
            return weather == WeatherType.HeavyRain ||
                   weather == WeatherType.Thunderstorm ||
                   weather == WeatherType.HotClear ||
                   weather == WeatherType.Windy;
        }

        private static string T(LocalizationManager lm, string key, string fallback)
        {
            if (lm == null || !LocalizationDatabase.Has(key)) return fallback;
            return lm.Get(key);
        }
    }
}
