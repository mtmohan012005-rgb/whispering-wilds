using System;
using UnityEngine;
using WhisperingWilds.Player;
using WhisperingWilds.Inventory;
using WhisperingWilds.Data;
using WhisperingWilds.Gameplay;
using WhisperingWilds.World;
using WhisperingWilds.Localization;

namespace WhisperingWilds.Vegetation
{
    /// <summary>
    /// Represents an individual crop or vegetable plant in the world.
    /// Responds to batched growth advances without per-frame Update overhead.
    /// Implements IInteractable for player harvesting.
    /// </summary>
    [DisallowMultipleComponent]
    public class CropInstance : MonoBehaviour, IInteractable
    {
        [Header("Plant Configuration")]
        [SerializeField] private string plantId = "crop_paddy";
        [SerializeField] private GrowthStage currentStage = GrowthStage.Sprout;
        [SerializeField] private float growthProgress = 0.2f; // 0.0 to 1.0 within stage
        [SerializeField] private float plantHealth = 1.0f;
        [SerializeField] private int plantedWorldDay = 1;

        [Header("Visual Stage References")]
        [SerializeField] private GameObject sproutVisual;
        [SerializeField] private GameObject youngVisual;
        [SerializeField] private GameObject matureVisual;
        [SerializeField] private GameObject harvestableFruitVisual;

        public string PlantId => plantId;
        public GrowthStage CurrentStage => currentStage;
        public float GrowthProgress => growthProgress;
        public float Health => plantHealth;
        public int PlantedWorldDay => plantedWorldDay;
        public bool IsHarvestable => currentStage == GrowthStage.Harvestable;
        public bool HasVisualHierarchy => sproutVisual != null || youngVisual != null || matureVisual != null || harvestableFruitVisual != null;

        /// <summary>The plot that owns this crop, when it was planted by player farming.</summary>
        public FarmPlot Plot { get; set; }

        public event Action<GrowthStage> OnStageChanged;

        private PlantDefinition definition;
        private GameObject regrowingVisual;
        private string visualPlantId;
        private bool visualsVisible = true;

        private void Awake()
        {
            definition = PlantCatalog.GetDefinition(plantId);
            UpdateVisualStage();
        }

        public void Initialize(string id, int currentDay, GrowthStage startingStage = GrowthStage.Seed)
        {
            plantId = id;
            definition = PlantCatalog.GetDefinition(plantId);
            plantedWorldDay = currentDay;
            currentStage = startingStage;
            growthProgress = 0.0f;
            plantHealth = 1.0f;
            visualsVisible = true;

            UpdateVisualStage();
        }

        /// <summary>
        /// Restores the persisted botanical state without replaying growth or re-firing a stage
        /// transition. Used by world-state load so a reloaded crop resumes exactly where it was.
        /// </summary>
        public void RestoreState(string id, int worldDay, GrowthStage stage, float progress, float health)
        {
            plantId = string.IsNullOrEmpty(id) ? plantId : id;
            definition = PlantCatalog.GetDefinition(plantId);
            plantedWorldDay = Mathf.Max(1, worldDay);
            currentStage = stage;
            growthProgress = Mathf.Clamp01(progress);
            plantHealth = Mathf.Clamp01(health);
            visualsVisible = stage != GrowthStage.Harvested || (definition != null && definition.canRegrow);

            UpdateVisualStage();
        }

        public void SetVisualVisible(bool visible)
        {
            visualsVisible = visible;
            UpdateVisualStage();
        }

        /// <summary>
        /// Central simulation tick called by FarmPlot or VegetationManager (no per-frame Update).
        /// </summary>
        public void AdvanceGrowth(float dailyProgressDelta, float soilMoisture, TamilNaduSeason season)
        {
            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            bool protectedPlot = Plot != null && Plot.WeatherProtected;
            AdvanceGrowth(dailyProgressDelta, soilMoisture, season, weather, protectedPlot);
        }

        /// <summary>
        /// Weather- and protection-aware botanical tick driven by authoritative world calendar,
        /// regional season, rainfall, moisture, and mulch protection.
        /// </summary>
        public void AdvanceGrowth(float dailyProgressDelta, float soilMoisture, TamilNaduSeason season,
            WeatherType weather, bool weatherProtected, float daysElapsed = 1.0f)
        {
            if (currentStage == GrowthStage.Harvestable) return; // Awaiting harvest
            if (definition == null) definition = PlantCatalog.GetDefinition(plantId);

            float days = Mathf.Max(0f, daysElapsed);

            // 1. Water stress check
            if (soilMoisture < definition.dailyWaterRequirement * 0.5f)
            {
                plantHealth = Mathf.Max(0.1f, plantHealth - (0.15f * days * (1f - definition.droughtTolerance)));
                dailyProgressDelta *= 0.35f; // Growth stunted
            }
            else
            {
                plantHealth = Mathf.Min(1.0f, plantHealth + (0.08f * days));
            }

            // 2. Seasonal compatibility bonus/penalty
            if (season == definition.preferredSeason)
            {
                dailyProgressDelta *= 1.35f;
            }
            else if (season == TamilNaduSeason.Summer && definition.dailyWaterRequirement >= 0.45f)
            {
                dailyProgressDelta *= weatherProtected ? 0.85f : 0.65f;
            }

            // 3. Regional weather hazard vs mulch protection
            bool harshRain = weather == WeatherType.HeavyRain || weather == WeatherType.Thunderstorm;
            bool harshHeatOrWind = weather == WeatherType.HotClear || weather == WeatherType.Windy;
            if (harshRain || harshHeatOrWind)
            {
                if (weatherProtected)
                {
                    dailyProgressDelta *= 0.92f;
                    plantHealth = Mathf.Min(1.0f, plantHealth + (0.02f * days));
                }
                else
                {
                    float stressScale = harshRain && string.Equals(definition.plantId, "crop_paddy", StringComparison.OrdinalIgnoreCase)
                        ? 0.04f
                        : (harshRain ? 0.14f : 0.12f * (1f - definition.droughtTolerance));
                    plantHealth = Mathf.Max(0.1f, plantHealth - (stressScale * days));
                    dailyProgressDelta *= harshRain ? 0.60f : 0.65f;
                }
            }

            // 4. Advance stage(s) cleanly across multi-day batch ticks
            growthProgress += Mathf.Max(0f, dailyProgressDelta);
            while (growthProgress >= 1.0f && currentStage != GrowthStage.Harvestable)
            {
                growthProgress -= 1.0f;
                AdvanceToNextStage();
            }
            if (currentStage == GrowthStage.Harvestable)
            {
                growthProgress = 0.0f;
            }
        }

        private void AdvanceToNextStage()
        {
            switch (currentStage)
            {
                case GrowthStage.Seed:
                    currentStage = GrowthStage.Sprout;
                    break;
                case GrowthStage.Sprout:
                    currentStage = GrowthStage.Young;
                    break;
                case GrowthStage.Young:
                    currentStage = GrowthStage.Mature;
                    break;
                case GrowthStage.Mature:
                    currentStage = GrowthStage.Flowering;
                    break;
                case GrowthStage.Flowering:
                    currentStage = GrowthStage.Fruiting;
                    break;
                case GrowthStage.Fruiting:
                    currentStage = GrowthStage.Harvestable;
                    break;
                case GrowthStage.Harvested:
                    currentStage = definition.canRegrow ? GrowthStage.Regrowing : GrowthStage.Seed;
                    break;
                case GrowthStage.Regrowing:
                    currentStage = GrowthStage.Fruiting;
                    break;
            }

            UpdateVisualStage();
            OnStageChanged?.Invoke(currentStage);
        }

        public void EnsureVisualRig()
        {
            if (definition == null) definition = PlantCatalog.GetDefinition(plantId);

            // Rebuild runtime procedural visuals if none exist or species changed.
            if (HasVisualHierarchy && string.Equals(visualPlantId, plantId, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // Preserve scene-authored child visuals when visualPlantId was never created by us.
            if (HasVisualHierarchy && string.IsNullOrEmpty(visualPlantId))
            {
                visualPlantId = plantId;
                return;
            }

            DestroyVisualGroup(ref sproutVisual);
            DestroyVisualGroup(ref youngVisual);
            DestroyVisualGroup(ref matureVisual);
            DestroyVisualGroup(ref harvestableFruitVisual);
            DestroyVisualGroup(ref regrowingVisual);

            visualPlantId = plantId;
            BuildProceduralPlantStages(plantId);
        }

        private static void DestroyVisualGroup(ref GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
            go = null;
        }

        private void BuildProceduralPlantStages(string targetPlantId)
        {
            bool isPaddy = string.Equals(targetPlantId, "crop_paddy", StringComparison.OrdinalIgnoreCase);
            bool isBrinjal = string.Equals(targetPlantId, "veg_brinjal", StringComparison.OrdinalIgnoreCase);

            Color stemGreen = isPaddy ? new Color(0.24f, 0.56f, 0.16f) : new Color(0.16f, 0.44f, 0.14f);
            Color leafGreen = isPaddy ? new Color(0.32f, 0.64f, 0.18f) : new Color(0.20f, 0.52f, 0.16f);
            Color ripeColor = isPaddy
                ? new Color(0.88f, 0.72f, 0.22f)
                : (isBrinjal ? new Color(0.36f, 0.10f, 0.42f) : new Color(0.86f, 0.16f, 0.12f));

            // 1. Sprout / Seed mound
            sproutVisual = CreateStageGroup("Visual_Sprout");
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * 0.28f, 0.12f, Mathf.Sin(angle) * 0.28f);
                AddPrimitivePart(sproutVisual.transform, PrimitiveType.Cylinder, pos, new Vector3(0.05f, 0.10f, 0.05f), stemGreen);
            }

            // 2. Young stems
            youngVisual = CreateStageGroup("Visual_Young");
            int tufts = isPaddy ? 6 : 4;
            for (int i = 0; i < tufts; i++)
            {
                float angle = (i / (float)tufts) * Mathf.PI * 2f;
                float r = isPaddy ? 0.36f : 0.32f;
                Vector3 basePos = new Vector3(Mathf.Cos(angle) * r, 0.22f, Mathf.Sin(angle) * r);
                AddPrimitivePart(youngVisual.transform, PrimitiveType.Cylinder, basePos,
                    isPaddy ? new Vector3(0.06f, 0.22f, 0.06f) : new Vector3(0.09f, 0.18f, 0.09f), leafGreen);
                if (!isPaddy)
                {
                    AddPrimitivePart(youngVisual.transform, PrimitiveType.Sphere, basePos + Vector3.up * 0.16f,
                        new Vector3(0.22f, 0.14f, 0.22f), leafGreen);
                }
            }

            // 3. Mature canopy
            matureVisual = CreateStageGroup("Visual_Mature");
            for (int i = 0; i < tufts; i++)
            {
                float angle = (i / (float)tufts) * Mathf.PI * 2f;
                float r = isPaddy ? 0.42f : 0.36f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * r, isPaddy ? 0.34f : 0.28f, Mathf.Sin(angle) * r);
                AddPrimitivePart(matureVisual.transform, PrimitiveType.Cylinder, pos,
                    isPaddy ? new Vector3(0.07f, 0.34f, 0.07f) : new Vector3(0.10f, 0.26f, 0.10f), stemGreen);
                AddPrimitivePart(matureVisual.transform, PrimitiveType.Sphere, pos + Vector3.up * (isPaddy ? 0.24f : 0.22f),
                    isPaddy ? new Vector3(0.16f, 0.12f, 0.16f) : new Vector3(0.32f, 0.22f, 0.32f), leafGreen);
            }

            // 4. Ripe harvestable fruits / golden panicles
            harvestableFruitVisual = CreateStageGroup("Visual_Harvestable");
            for (int i = 0; i < tufts; i++)
            {
                float angle = (i / (float)tufts) * Mathf.PI * 2f;
                float r = isPaddy ? 0.42f : 0.36f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * r, isPaddy ? 0.62f : 0.42f, Mathf.Sin(angle) * r);
                Vector3 scale = isPaddy
                    ? new Vector3(0.13f, 0.20f, 0.13f)
                    : (isBrinjal ? new Vector3(0.12f, 0.18f, 0.12f) : new Vector3(0.13f, 0.13f, 0.13f));
                AddPrimitivePart(harvestableFruitVisual.transform, PrimitiveType.Sphere, pos, scale, ripeColor);
            }

            // 5. Regrowing pruned stems (for brinjal/tomato after harvest)
            regrowingVisual = CreateStageGroup("Visual_Regrowing");
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * 0.34f, 0.16f, Mathf.Sin(angle) * 0.34f);
                AddPrimitivePart(regrowingVisual.transform, PrimitiveType.Cylinder, pos, new Vector3(0.08f, 0.15f, 0.08f), stemGreen);
            }
        }

        private GameObject CreateStageGroup(string groupName)
        {
            var go = new GameObject(groupName);
            go.transform.SetParent(transform, false);
            return go;
        }

        private static void AddPrimitivePart(Transform parent, PrimitiveType primitive, Vector3 localPos, Vector3 localScale, Color color)
        {
            var part = GameObject.CreatePrimitive(primitive);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = localScale;

            var col = part.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }

            var renderer = part.GetComponent<Renderer>();
            if (renderer != null)
            {
                var mat = FarmVisualPalette.GetTintMaterial(color);
                if (mat != null) renderer.sharedMaterial = mat;
            }
        }

        private void UpdateVisualStage()
        {
            bool showCrop = visualsVisible && (Plot == null || Plot.HasActiveCrop);
            if (!showCrop)
            {
                if (sproutVisual != null) sproutVisual.SetActive(false);
                if (youngVisual != null) youngVisual.SetActive(false);
                if (matureVisual != null) matureVisual.SetActive(false);
                if (harvestableFruitVisual != null) harvestableFruitVisual.SetActive(false);
                if (regrowingVisual != null) regrowingVisual.SetActive(false);
                return;
            }

            if (Application.isPlaying || HasVisualHierarchy)
            {
                EnsureVisualRig();
            }

            if (sproutVisual != null) sproutVisual.SetActive(currentStage == GrowthStage.Sprout || currentStage == GrowthStage.Seed);
            if (youngVisual != null) youngVisual.SetActive(currentStage == GrowthStage.Young);
            if (matureVisual != null) matureVisual.SetActive(currentStage == GrowthStage.Mature || currentStage == GrowthStage.Flowering || currentStage == GrowthStage.Fruiting || currentStage == GrowthStage.Harvestable);
            if (harvestableFruitVisual != null) harvestableFruitVisual.SetActive(currentStage == GrowthStage.Harvestable);
            if (regrowingVisual != null) regrowingVisual.SetActive(currentStage == GrowthStage.Regrowing);
        }

        // --- IInteractable Implementation ---

        public string InteractionPrompt
        {
            get
            {
                if (definition == null) return string.Empty;

                if (currentStage == GrowthStage.Harvestable)
                {
                    return $"{Localized("interaction.harvest", "Harvest")} {LocalizedPlantName()}";
                }
                return $"{LocalizedPlantName()} ({LocalizedStage(currentStage)})";
            }
        }

        /// <summary>Plant name follows the active language; English mode shows the English name
        /// only, Tamil mode the Tamil name only.</summary>
        private string LocalizedPlantName()
        {
            var mgr = LocalizationManager.Instance;
            bool tamil = mgr != null && mgr.CurrentLanguage == Language.Tamil;
            return tamil ? definition.tamilName : definition.englishName;
        }

        private static string Localized(string key, string fallback)
        {
            var mgr = LocalizationManager.Instance;
            return mgr != null ? mgr.Get(key) : fallback;
        }

        private static string LocalizedStage(GrowthStage stage)
        {
            switch (stage)
            {
                case GrowthStage.Seed: return Localized("veg.stage.seed", "Seed");
                case GrowthStage.Sprout: return Localized("veg.stage.sprout", "Sprout");
                case GrowthStage.Young: return Localized("veg.stage.young", "Young");
                case GrowthStage.Mature: return Localized("veg.stage.mature", "Mature");
                case GrowthStage.Flowering: return Localized("veg.stage.flowering", "Flowering");
                case GrowthStage.Fruiting: return Localized("veg.stage.fruiting", "Fruiting");
                case GrowthStage.Harvestable: return Localized("veg.stage.harvestable", "Harvestable");
                case GrowthStage.Regrowing: return Localized("veg.stage.regrowing", "Regrowing");
                default: return stage.ToString();
            }
        }

        public InteractionType Type => InteractionType.Collect;

        public bool CanInteract(PlayerInteractor interactor)
        {
            return currentStage == GrowthStage.Harvestable;
        }

        public void OnFocusEnter()
        {
        }

        public void OnFocusExit()
        {
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            if (Plot != null)
            {
                Plot.Interact(interactor);
                return;
            }
            Harvest(out _, out _);
        }

        public bool Harvest(out int storedCount, out string storedItemId)
        {
            float fertility = Plot != null ? Plot.SoilFertility : 0.75f;
            return Harvest(out storedCount, out storedItemId, fertility);
        }

        /// <summary>
        /// Harvests the ripe crop into the persistent item catalogue and the player's inventory.
        /// Returns false without consuming the crop when the item cannot be resolved or stored, so
        /// produce is never silently lost to a full bag.
        /// </summary>
        public bool Harvest(out int storedCount, out string storedItemId, float soilFertility)
        {
            storedCount = 0;
            storedItemId = string.Empty;
            if (!IsHarvestable) return false;

            FarmContent.EnsureInitialized();
            if (definition == null) definition = PlantCatalog.GetDefinition(plantId);

            var item = GameDataCatalog.GetItem(definition.harvestItemId);
            var inventory = InventoryManager.Instance;
            if (item == null || inventory == null)
            {
                Debug.LogError($"[Harvest] Cannot resolve catalog item '{definition.harvestItemId}' or inventory.");
                return false;
            }

            float conditionFactor = Mathf.Clamp01(0.55f * plantHealth + 0.45f * Mathf.Clamp01(soilFertility));
            int yieldSpan = Mathf.Max(0, definition.maxHarvestYield - definition.minHarvestYield);
            int rolledMin = definition.minHarvestYield + Mathf.FloorToInt(yieldSpan * conditionFactor * 0.5f);
            int rolled = UnityEngine.Random.Range(rolledMin, definition.maxHarvestYield + 1);
            inventory.TryAddItem(item, rolled, InventoryManager.ItemGrantSource.Collected, out int added);

            // A full or heavy bag can accept only part of the roll. Consume the ripe crop and
            // report the amount actually stored; leaving it alive would allow duplicate harvests.
            if (added <= 0) return false;

            storedCount = added;
            storedItemId = item.itemId;

            Debug.Log($"<color=#00FF99><b>[Harvest]</b></color> Stored {added}x {item.itemNameEn} ({item.itemNameTa}) from {definition.englishName}.");

            currentStage = definition.canRegrow ? GrowthStage.Regrowing : GrowthStage.Harvested;
            growthProgress = 0f;
            visualsVisible = definition.canRegrow;
            UpdateVisualStage();
            OnStageChanged?.Invoke(currentStage);
            return true;
        }

        /// <summary>
        /// Harvests a ripe crop on an unclaimed village plot for an NPC farmer without
        /// adding produce into the player's inventory.
        /// </summary>
        public bool HarvestForNpc(out string harvestedItemId, out int yieldCount, float soilFertility = 0.75f)
        {
            harvestedItemId = string.Empty;
            yieldCount = 0;
            if (!IsHarvestable) return false;

            FarmContent.EnsureInitialized();
            if (definition == null) definition = PlantCatalog.GetDefinition(plantId);

            harvestedItemId = definition != null && !string.IsNullOrEmpty(definition.harvestItemId)
                ? definition.harvestItemId
                : FarmContent.ProduceRice;

            float conditionFactor = Mathf.Clamp01(0.55f * plantHealth + 0.45f * Mathf.Clamp01(soilFertility));
            int maxNpcYield = definition != null ? Mathf.Clamp(definition.maxHarvestYield, 1, 2) : 1;
            yieldCount = conditionFactor >= 0.65f ? maxNpcYield : 1;

            bool canRegrow = definition != null && definition.canRegrow;
            currentStage = canRegrow ? GrowthStage.Regrowing : GrowthStage.Harvested;
            growthProgress = 0f;
            visualsVisible = canRegrow;
            UpdateVisualStage();
            OnStageChanged?.Invoke(currentStage);
            return true;
        }
    }

    internal static class FarmVisualPalette
    {
        private static readonly System.Collections.Generic.Dictionary<Color32, Material> Cache =
            new System.Collections.Generic.Dictionary<Color32, Material>();

        public static Material GetTintMaterial(Color color)
        {
            Color32 key = color;
            if (Cache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            Shader shader = Shader.Find("HDRP/Lit")
                         ?? Shader.Find("Universal Render Pipeline/Lit")
                         ?? Shader.Find("Standard")
                         ?? Shader.Find("Sprites/Default");
            if (shader == null) return null;

            var mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
            Cache[key] = mat;
            return mat;
        }
    }
}
