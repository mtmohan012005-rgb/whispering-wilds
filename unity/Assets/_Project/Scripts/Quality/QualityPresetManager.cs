using System;
using UnityEngine;

namespace WhisperingWilds.Quality
{
    public enum QualityTier
    {
        VeryLow = 0,
        Low = 1,
        Medium = 2,
        High = 3,
        Ultra = 4,
        Custom = 5
    }

    [System.Serializable]
    public struct QualityPresetSettings
    {
        public string name;
        public float renderScale;
        public float shadowDistance;
        public int shadowCascades;
        public float vegetationDensity;
        public float npcDensityFactor;
        public float wildlifeDensityFactor;
        public float viewDistance;
        public int textureStreamingBudgetMB;
        public int targetFrameRate;
        public int vSyncCount;
        public int antiAliasing;
        public bool anisotropicFiltering;
        public bool softShadows;
        public bool volumetricEffects;
        public bool postProcessingEnabled;
    }

    /// <summary>
    /// Master quality preset system supporting scalable profiles from low-end laptops to ultra rigs.
    /// Provides granular parameters for renderer, streaming, shadows, and entity density.
    /// </summary>
    [DisallowMultipleComponent]
    public class QualityPresetManager : MonoBehaviour
    {
        public static QualityPresetManager Instance { get; private set; }

        [Header("Current Configuration")]
        [SerializeField] private QualityTier currentTier = QualityTier.High;
        public QualityTier CurrentTier => currentTier;
        public QualityTier CurrentPreset => currentTier;

        public event Action<QualityTier, QualityPresetSettings> OnQualityPresetChanged;
        public event Action<QualityTier> OnPresetApplied;

        /// <summary>
        /// Static, scene-independent tier lookup. This class is the single owner of the preset
        /// table; other systems (notably <see cref="GraphicsPerformanceManager"/>) read tiers
        /// through here instead of keeping a second copy that can drift out of sync.
        /// </summary>
        public static QualityPresetSettings GetPreset(QualityTier tier)
        {
            switch (tier)
            {
                case QualityTier.VeryLow: return VeryLowPreset;
                case QualityTier.Low: return LowPreset;
                case QualityTier.Medium: return MediumPreset;
                case QualityTier.High: return HighPreset;
                case QualityTier.Ultra: return UltraPreset;
                default: return HighPreset;
            }
        }

        private static readonly QualityPresetSettings VeryLowPreset = new QualityPresetSettings
        {
            name = "Very Low",
            renderScale = 0.70f,
            shadowDistance = 20f,
            shadowCascades = 1,
            vegetationDensity = 0.30f,
            npcDensityFactor = 0.40f,
            wildlifeDensityFactor = 0.30f,
            viewDistance = 120f,
            textureStreamingBudgetMB = 256,
            targetFrameRate = 30,
            vSyncCount = 0,
            antiAliasing = 0,
            anisotropicFiltering = false,
            softShadows = false,
            volumetricEffects = false,
            postProcessingEnabled = false
        };

        private static readonly QualityPresetSettings LowPreset = new QualityPresetSettings
        {
            name = "Low",
            renderScale = 1.0f,
            shadowDistance = 40f,
            shadowCascades = 2,
            vegetationDensity = 0.50f,
            npcDensityFactor = 0.60f,
            wildlifeDensityFactor = 0.50f,
            viewDistance = 250f,
            textureStreamingBudgetMB = 512,
            targetFrameRate = 30,
            vSyncCount = 0,
            antiAliasing = 0,
            anisotropicFiltering = true,
            softShadows = false,
            volumetricEffects = false,
            postProcessingEnabled = true
        };

        private static readonly QualityPresetSettings MediumPreset = new QualityPresetSettings
        {
            name = "Medium",
            renderScale = 0.90f,
            shadowDistance = 75f,
            shadowCascades = 2,
            vegetationDensity = 0.75f,
            npcDensityFactor = 0.80f,
            wildlifeDensityFactor = 0.75f,
            viewDistance = 500f,
            textureStreamingBudgetMB = 1024,
            targetFrameRate = 60,
            vSyncCount = 1,
            antiAliasing = 2,
            anisotropicFiltering = true,
            softShadows = true,
            volumetricEffects = false,
            postProcessingEnabled = true
        };

        private static readonly QualityPresetSettings HighPreset = new QualityPresetSettings
        {
            name = "High",
            renderScale = 1.0f,
            shadowDistance = 150f,
            shadowCascades = 4,
            vegetationDensity = 1.0f,
            npcDensityFactor = 1.0f,
            wildlifeDensityFactor = 1.0f,
            viewDistance = 1000f,
            textureStreamingBudgetMB = 2048,
            targetFrameRate = 60,
            vSyncCount = 1,
            antiAliasing = 4,
            anisotropicFiltering = true,
            softShadows = true,
            volumetricEffects = true,
            postProcessingEnabled = true
        };

        private static readonly QualityPresetSettings UltraPreset = new QualityPresetSettings
        {
            name = "Ultra",
            renderScale = 1.0f,
            shadowDistance = 250f,
            shadowCascades = 4,
            vegetationDensity = 1.25f,
            npcDensityFactor = 1.20f,
            wildlifeDensityFactor = 1.20f,
            viewDistance = 1800f,
            textureStreamingBudgetMB = 4096,
            targetFrameRate = 120,
            vSyncCount = 1,
            antiAliasing = 8,
            anisotropicFiltering = true,
            softShadows = true,
            volumetricEffects = true,
            postProcessingEnabled = true
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // Destroy only the duplicate component. Destroy(gameObject) here would take
                // every sibling manager on the shared '--- MANAGERS ---' object with it.
                Destroy(this);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            int savedTier = PlayerPrefs.GetInt("WW_QualityTier", (int)QualityTier.High);
            ApplyPreset((QualityTier)savedTier);
        }

        public QualityPresetSettings GetPresetSettings(QualityTier tier) => GetPreset(tier);

        public void ApplyPreset(QualityTier tier)
        {
            currentTier = tier;
            QualityPresetSettings settings = GetPresetSettings(tier);

            // When the authoritative engine is present, delegate the entire engine-side
            // application to it. GraphicsPerformanceManager is the single owner of the real
            // HDRP dynamic-resolution pipeline (render scale, buffer resize, camera binding).
            // Routing tier changes through this facade guarantees presets change actual
            // rendering cost - previously this path applied shadow/AA/streaming settings only
            // while resolution stayed pinned at 1.0 until the adaptive loop drifted it down.
            //
            // The legacy inline application below is kept ONLY for the run mode where the
            // graphics manager is absent, so QA headless scenes without it still behave.
            if (GraphicsPerformanceManager.Instance != null)
            {
                GraphicsPerformanceManager.Instance.ApplyProfile(tier);
            }
            else
            {
                // Frame pacing
                Application.targetFrameRate = settings.targetFrameRate;
                QualitySettings.vSyncCount = settings.vSyncCount;

                // Shadows
                QualitySettings.shadowDistance = settings.shadowDistance;
                QualitySettings.shadowCascades = settings.shadowCascades;

                // Texture Streaming
                QualitySettings.streamingMipmapsActive = true;
                QualitySettings.streamingMipmapsMemoryBudget = settings.textureStreamingBudgetMB;
                QualitySettings.streamingMipmapsRenderersPerFrame = tier <= QualityTier.Low ? 32 : 512;
                QualitySettings.streamingMipmapsMaxLevelReduction = tier <= QualityTier.Low ? 3 : 2;
                QualitySettings.streamingMipmapsAddAllCameras = true;
                QualitySettings.streamingMipmapsMaxFileIORequests = tier <= QualityTier.Low ? 256 : 1024;


                // Aniso & AA
                QualitySettings.anisotropicFiltering = settings.anisotropicFiltering ? AnisotropicFiltering.Enable : AnisotropicFiltering.Disable;
                QualitySettings.antiAliasing = settings.antiAliasing;
            }

            PlayerPrefs.SetInt("WW_QualityTier", (int)tier);
            PlayerPrefs.Save();

            Debug.Log($"<color=#00FF99><b>[QualityPresetManager]</b></color> Applied preset: {tier} ({settings.name}) - ShadowDist: {settings.shadowDistance}m, Budget: {settings.textureStreamingBudgetMB}MB");

            OnQualityPresetChanged?.Invoke(tier, settings);
            OnPresetApplied?.Invoke(tier);
        }
    }
}
