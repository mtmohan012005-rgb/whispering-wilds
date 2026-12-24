using System;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Inventory;
using WhisperingWilds.Persistence;
using WhisperingWilds.Player;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Persistent survival vitals manager for Phase 2 Cooking &amp; Food Production:
    /// Energy (stamina), Hunger (nourishment/fullness), Hydration, and Warmth/Cold Resistance.
    /// Event-driven on in-game hour/batch transitions with lightweight sprint drain; avoids
    /// expensive per-frame allocations cleanly for i3-N305 target hardware.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerVitalsManager : MonoBehaviour
    {
        public static PlayerVitalsManager Instance { get; private set; }

        public const float MaxVitalValue = 100f;

        [Header("Player Vitals")]
        [Range(0f, MaxVitalValue)][SerializeField] private float energy = 100f;
        [Range(0f, MaxVitalValue)][SerializeField] private float hunger = 88f;
        [Range(0f, MaxVitalValue)][SerializeField] private float hydration = 90f;
        [SerializeField] private float warmthBuffSeconds = 0f;

        public float Energy => energy;
        public float Hunger => hunger;
        public float Hydration => hydration;
        public float WarmthBuffSeconds => warmthBuffSeconds;
        public bool HasWarmthBuff => warmthBuffSeconds > 0.5f;

        /// <summary>
        /// Sprint speed penalty factor consumed cleanly by <see cref="PlayerMovement"/>.
        /// Never soft-locks movement: 1.0 normally, 0.72 if completely exhausted.
        /// </summary>
        public float MovementSprintMultiplier
        {
            get
            {
                if (energy <= 2f) return 0.70f;
                if (hunger <= 5f) return 0.85f;
                return 1.0f;
            }
        }

        public bool CanSprint => energy > 3f;

        public event Action OnVitalsChanged;

        private bool subscribed;
        private float lastNotifiedEnergy = -1f;
        private float lastNotifiedHunger = -1f;
        private float lastNotifiedHydration = -1f;
        private int lastNotifiedWarmthSec = -1;

        public static PlayerVitalsManager EnsureInstance()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<PlayerVitalsManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject host = GameManagerHost();
            return host.AddComponent<PlayerVitalsManager>();
        }

        private static GameObject GameManagerHost()
        {
            if (WorldTimeSystem.Instance != null) return WorldTimeSystem.Instance.gameObject;
            if (InventoryManager.Instance != null) return InventoryManager.Instance.gameObject;
            var managers = GameObject.Find("--- MANAGERS ---");
            if (managers != null) return managers;
            return new GameObject("PlayerVitalsManager");
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            if (Application.isPlaying && transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }
        }

        private void OnEnable() => SubscribeEvents();
        private void OnDisable() => UnsubscribeEvents();

        private void Start()
        {
            SubscribeEvents();
            EmitIfSignificantChange(force: true);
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
            if (WorldTimeSystem.Instance != null)
            {
                WorldTimeSystem.Instance.OnHourChanged += HandleHourChanged;
                WorldTimeSystem.Instance.OnWorldTimeAdvanced += HandleWorldTimeAdvanced;
            }
        }

        private void UnsubscribeEvents()
        {
            if (!subscribed) return;
            subscribed = false;
            if (WorldTimeSystem.Instance != null)
            {
                WorldTimeSystem.Instance.OnHourChanged -= HandleHourChanged;
                WorldTimeSystem.Instance.OnWorldTimeAdvanced -= HandleWorldTimeAdvanced;
            }
        }

        public void ResetToDefaults()
        {
            energy = 100f;
            hunger = 88f;
            hydration = 90f;
            warmthBuffSeconds = 0f;
            EmitIfSignificantChange(force: true);
        }

        public void CaptureToWorldState(WorldStateData data)
        {
            if (data == null) return;
            data.playerEnergy = Mathf.Clamp(energy, 0f, MaxVitalValue);
            data.playerHunger = Mathf.Clamp(hunger, 0f, MaxVitalValue);
            data.playerHydration = Mathf.Clamp(hydration, 0f, MaxVitalValue);
            data.playerWarmthSeconds = Mathf.Max(0f, warmthBuffSeconds);
        }

        public void RestoreFromWorldState(WorldStateData data)
        {
            if (data == null) return;
            if (data.schemaVersion < 8)
            {
                energy = 100f;
                hunger = 88f;
                hydration = 90f;
                warmthBuffSeconds = 0f;
            }
            else
            {
                energy = Mathf.Clamp(data.playerEnergy, 0f, MaxVitalValue);
                hunger = Mathf.Clamp(data.playerHunger, 0f, MaxVitalValue);
                hydration = Mathf.Clamp(data.playerHydration, 0f, MaxVitalValue);
                warmthBuffSeconds = Mathf.Max(0f, data.playerWarmthSeconds);
            }
            EmitIfSignificantChange(force: true);
        }

        public void SetVitalsForTests(float newEnergy, float newHunger, float newHydration, float newWarmthSeconds = 0f)
        {
            energy = Mathf.Clamp(newEnergy, 0f, MaxVitalValue);
            hunger = Mathf.Clamp(newHunger, 0f, MaxVitalValue);
            hydration = Mathf.Clamp(newHydration, 0f, MaxVitalValue);
            warmthBuffSeconds = Mathf.Max(0f, newWarmthSeconds);
            EmitIfSignificantChange(force: true);
        }

        public void SpendSprintStamina(float dt, bool isMovingFast)
        {
            if (dt <= 0f) return;
            if (isMovingFast && CanSprint)
            {
                energy = Mathf.Clamp(energy - 7.5f * dt, 0f, MaxVitalValue);
            }
            else
            {
                // Gentle passive recovery only up to baseline when well-fed
                float regenCap = hunger >= 35f ? 75f : 45f;
                if (energy < regenCap)
                {
                    float regenRate = hydration >= 25f ? 2.5f : 1.1f;
                    energy = Mathf.Min(regenCap, energy + regenRate * dt);
                }
            }
            EmitIfSignificantChange(force: false);
        }

        public void SpendWorkEnergy(float amount)
        {
            if (amount <= 0f) return;
            energy = Mathf.Clamp(energy - amount, 0f, MaxVitalValue);
            WorldPersistenceManager.Instance?.MarkDirty();
            EmitIfSignificantChange(force: true);
        }

        private void Update()
        {
            if (warmthBuffSeconds > 0f)
            {
                float dt = Time.deltaTime;
                if (dt > 0f)
                {
                    warmthBuffSeconds = Mathf.Max(0f, warmthBuffSeconds - dt);
                    EmitIfSignificantChange(force: false);
                }
            }
        }

        private void HandleHourChanged(int _)
        {
            if (WorldTimeSystem.Instance != null && WorldTimeSystem.Instance.IsBatchAdvancing) return;
            AdvanceInGameHours(1f);
        }

        private void HandleWorldTimeAdvanced(double elapsedHours)
        {
            if (elapsedHours > 0.05)
            {
                AdvanceInGameHours((float)elapsedHours);
            }
        }

        /// <summary>
        /// Advances natural hunger, thirst, climate chill/heat stress, and cooked-food freshness over game hours.
        /// </summary>
        public void AdvanceInGameHours(float hours)
        {
            if (hours <= 0f) return;

            var climate = RegionalClimateSystem.Instance;
            float tempC = climate != null ? climate.CurrentTemperatureCelsius : 30f;

            // Advance food spoilage across carried & cooled storage alongside player vitals
            CookingState.AdvanceFoodFreshness(hours, tempC);

            // Hunger drains ~3.0 pts per game hour (full to hungry across ~24-30 hours if unfed)
            hunger = Mathf.Clamp(hunger - 3.0f * hours, 0f, MaxVitalValue);

            // Hydration drains faster in warm Tamil plains (~4.5 in summer vs 2.8 in cool hills)
            float heatThirstFactor = tempC >= 32f ? 1.35f : (tempC <= 20f ? 0.75f : 1.0f);
            hydration = Mathf.Clamp(hydration - 3.4f * heatThirstFactor * hours, 0f, MaxVitalValue);

            // Mountain / storm chill drains extra energy unless Warmth Buff is active
            bool coldExposure = tempC <= 18f ||
                                (WeatherSystem.Instance != null && WeatherSystem.Instance.CurrentWeather == WeatherType.Thunderstorm);
            if (coldExposure && !HasWarmthBuff)
            {
                energy = Mathf.Clamp(energy - 2.5f * hours, 0f, MaxVitalValue);
            }

            if (warmthBuffSeconds > 0f)
            {
                // Advance buff countdown proportionally when sleeping/skipping shifts (~150 real s per hour)
                warmthBuffSeconds = Mathf.Max(0f, warmthBuffSeconds - hours * 45f);
            }

            WorldPersistenceManager.Instance?.MarkDirty();
            EmitIfSignificantChange(force: true);
        }

        public bool TryConsumeFromInventory(string itemId, out string message)
        {
            CookingContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            if (inv == null)
            {
                message = string.Empty;
                return false;
            }

            ItemData item = GameDataCatalog.GetItem(itemId);
            if (item == null || !item.isConsumable)
            {
                message = CookingState.L("cooking.consume.not_edible", "This item cannot be eaten or drunk directly.");
                return false;
            }

            if (!inv.HasItem(item, 1))
            {
                message = CookingState.L("cooking.consume.missing", "You do not have any {0} left.",
                    CookingState.LocalizeItemName(item, itemId));
                return false;
            }

            CulinaryQuality quality = CulinaryQuality.Home;
            float freshness = 1.0f;
            if (CookingContent.IsCookedDish(item.itemId))
            {
                CookingState.PeekBestCarriedBatch(item.itemId, out quality, out freshness);
                if (CookingCatalog.IsSpoiled(freshness))
                {
                    message = CookingState.L("cooking.consume.spoiled",
                        "{0} has spoiled! Compost spoiled food at the cool-pot storage instead of eating it.",
                        CookingState.LocalizeItemName(item, itemId));
                    return false;
                }
            }

            if (!inv.TryConsumeItem(item, out _))
            {
                message = CookingState.L("cooking.consume.missing", "Unable to consume item.");
                return false;
            }

            if (CookingContent.IsCookedDish(item.itemId))
            {
                CookingState.ConsumeCarriedBatch(item.itemId, out quality, out freshness);
            }

            float qualityFactor = CookingCatalog.QualityMultiplier(quality);
            float freshnessFactor = freshness >= 0.45f ? 1.0f : 0.65f;
            float effectScale = qualityFactor * freshnessFactor;

            var dishDef = CookingCatalog.GetDishByItem(item.itemId);
            float hungerGain = dishDef != null
                ? dishDef.hungerRestore * effectScale
                : Mathf.Max(item.staminaRestore * 0.9f, item.baseValue * 0.35f) * effectScale;

            float energyGain = item.staminaRestore * effectScale;
            float hydrationGain = item.hydrationRestore * effectScale;
            float warmthSecs = item.coldResistanceDuration * effectScale;

            energy = Mathf.Clamp(energy + energyGain, 0f, MaxVitalValue);
            hunger = Mathf.Clamp(hunger + hungerGain, 0f, MaxVitalValue);
            hydration = Mathf.Clamp(hydration + hydrationGain, 0f, MaxVitalValue);
            if (warmthSecs > 0f)
            {
                warmthBuffSeconds = Mathf.Min(600f, Mathf.Max(warmthBuffSeconds, warmthSecs));
            }

            WorldPersistenceManager.Instance?.MarkDirty();
            EmitIfSignificantChange(force: true);

            message = CookingState.L("cooking.consume.ate",
                "Enjoyed {0} ({1}): +{2} Energy, +{3} Fullness, +{4} Hydration.",
                CookingState.LocalizeItemName(item, itemId),
                CookingState.LocalizedQuality(quality),
                Mathf.RoundToInt(energyGain),
                Mathf.RoundToInt(hungerGain),
                Mathf.RoundToInt(hydrationGain));
            return true;
        }

        public bool TryConsumeBestAvailableFood(out string message)
        {
            CookingContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            if (inv == null)
            {
                message = string.Empty;
                return false;
            }

            // Pick best consumable prioritising hunger/energy need, avoiding spoiled dishes
            string bestId = null;
            float bestScore = -1f;
            bool needHydrationFirst = hydration < hunger - 15f;

            var slots = inv.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot == null || slot.item == null || slot.count <= 0 || !slot.item.isConsumable) continue;

                float freshness = 1.0f;
                if (CookingContent.IsCookedDish(slot.item.itemId))
                {
                    CookingState.PeekBestCarriedBatch(slot.item.itemId, out _, out freshness);
                    if (CookingCatalog.IsSpoiled(freshness)) continue;
                }

                float score = needHydrationFirst
                    ? slot.item.hydrationRestore * 2f + slot.item.staminaRestore
                    : slot.item.staminaRestore * 1.5f + slot.item.hydrationRestore * 0.5f;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestId = slot.item.itemId;
                }
            }

            if (string.IsNullOrEmpty(bestId))
            {
                message = CookingState.L("cooking.consume.none_carried",
                    "You carry no fresh cooked meals or drinks. Prepare ingredients and cook at a clay hearth.");
                return false;
            }

            return TryConsumeFromInventory(bestId, out message);
        }

        private void EmitIfSignificantChange(bool force)
        {
            int curWarmth = Mathf.CeilToInt(warmthBuffSeconds);
            if (!force &&
                Mathf.Abs(energy - lastNotifiedEnergy) < 0.5f &&
                Mathf.Abs(hunger - lastNotifiedHunger) < 0.5f &&
                Mathf.Abs(hydration - lastNotifiedHydration) < 0.5f &&
                curWarmth == lastNotifiedWarmthSec)
            {
                return;
            }

            lastNotifiedEnergy = energy;
            lastNotifiedHunger = hunger;
            lastNotifiedHydration = hydration;
            lastNotifiedWarmthSec = curWarmth;
            OnVitalsChanged?.Invoke();
        }
    }
}
