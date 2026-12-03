using System;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Persistence;
using WhisperingWilds.Player;
using WhisperingWilds.UI;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Interactive coastal/mangrove fishing spot implementing cast -> wait for bite -> reel catch
    /// simulation driven by world tide, Tamil Nadu seasons, weather, equipped gear, and bait.
    /// Zero per-frame Update() overhead; bite readiness evaluates lazily from realtime clock.
    /// </summary>
    [DisallowMultipleComponent]
    public class FishingSpotInteractable : MonoBehaviour, IInteractable
    {
        public static event Action<FishingSpotInteractable> OnAnyFishingSpotChanged;

        [Header("Fishing Spot Identity")]
        [SerializeField] private string spotId = FishingWaterCatalog.SpotEastCreek;
        [SerializeField] private string regionId = "pichavaram";
        [SerializeField] private float interactionRange = 3.6f;

        [Header("Stock & Cast State")]
        [SerializeField] private int remainingStock = 4;
        [SerializeField] private float replenishProgress = 0f;
        [SerializeField] private int catchSequence = 0;

        private FishingSpotStage spotStage = FishingSpotStage.Idle;
        private double castStartRealtime = -1.0;
        private double biteReadyRealtime = -1.0;
        private double biteExpireRealtime = -1.0;
        private string activeCastGearId = string.Empty;
        private string activeCastBaitId = string.Empty;

        public string SpotId => spotId;
        public string RegionId => regionId;
        public int RemainingStock => remainingStock;
        public float ReplenishProgress => replenishProgress;
        public int CatchSequence => catchSequence;
        public FishingSpotStage SpotStage
        {
            get
            {
                RefreshRealtimeCastState();
                return spotStage;
            }
        }

        public FishingSpotDefinition Definition => FishingWaterCatalog.GetDefinition(spotId);
        public string InteractionPrompt => GetPromptText();
        public InteractionType Type => InteractionType.Collect;

        public void ConfigureForBootstrap(string newSpotId, string newRegionId)
        {
            spotId = string.IsNullOrEmpty(newSpotId) ? FishingWaterCatalog.SpotEastCreek : newSpotId;
            regionId = string.IsNullOrEmpty(newRegionId) ? "pichavaram" : newRegionId;
            var def = Definition;
            remainingStock = def.maxFishStock;
            replenishProgress = 0f;
            catchSequence = 0;
            spotStage = FishingSpotStage.Idle;
        }

        public string GetPromptText()
        {
            RefreshRealtimeCastState();
            var def = Definition;
            string name = LocalizeSpotName(def);

            if (remainingStock <= 0 || spotStage == FishingSpotStage.Depleted)
            {
                int pct = Mathf.RoundToInt(Mathf.Clamp01(replenishProgress) * 100f);
                return L("fish.spot.prompt_depleted", "{0} — Waters Resting ({1}% restocked)", name, pct);
            }

            if (spotStage == FishingSpotStage.WaitingForBite)
            {
                return L("fish.spot.prompt_waiting", "{0} — Line in water... Wait for float dip", name);
            }

            if (spotStage == FishingSpotStage.BiteHooked)
            {
                return L("fish.spot.prompt_bite", "{0} — BITE! Pull in catch [E]", name);
            }

            return L("fish.spot.prompt_cast", "Cast at {0} [E] | Gear [Q] | Bait/Care [F]", name);
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return interactor == null || Vector3.Distance(transform.position, interactor.transform.position) <= interactionRange;
        }

        public void Interact(PlayerInteractor interactor)
        {
            bool changed = TryCastOrReel(out string msg);
            if (!string.IsNullOrEmpty(msg) && HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowNotification(msg, changed ? 3.5f : 3.0f);
            }
            FishermanStatusHUD.Instance?.RefreshHUD();
        }

        public void OnFocusEnter()
        {
            FishermanStatusHUD.EnsureAttachedToHUDCanvas()?.SetFocusedSpot(this);
        }

        public void OnFocusExit()
        {
            FishermanStatusHUD.Instance?.ClearFocusedSpot(this);
        }

        public void RefreshRealtimeCastState()
        {
            if (remainingStock <= 0)
            {
                spotStage = FishingSpotStage.Depleted;
                return;
            }

            if (spotStage == FishingSpotStage.WaitingForBite && biteReadyRealtime > 0.0)
            {
                double now = Time.realtimeSinceStartupAsDouble;
                if (now >= biteReadyRealtime)
                {
                    spotStage = FishingSpotStage.BiteHooked;
                    OnAnyFishingSpotChanged?.Invoke(this);
                }
            }
            else if (spotStage == FishingSpotStage.BiteHooked && biteExpireRealtime > 0.0)
            {
                double now = Time.realtimeSinceStartupAsDouble;
                if (now >= biteExpireRealtime)
                {
                    spotStage = FishingSpotStage.Idle;
                    castStartRealtime = -1.0;
                    biteReadyRealtime = -1.0;
                    biteExpireRealtime = -1.0;
                    if (HUDManager.Instance != null)
                    {
                        HUDManager.Instance.ShowNotification(
                            L("fish.bite.slipped", "The bite slipped free before the line was hauled."),
                            2.5f);
                    }
                    OnAnyFishingSpotChanged?.Invoke(this);
                }
            }
        }

        /// <summary>
        /// Advances an active cast straight to BiteHooked (used by automated tests or fast-time checks
        /// after casting so realistic cast -> hook -> reel flow runs deterministically).
        /// </summary>
        public bool TryCompleteCastBiteForTest()
        {
            if (spotStage != FishingSpotStage.WaitingForBite) return false;
            biteReadyRealtime = Time.realtimeSinceStartupAsDouble;
            biteExpireRealtime = biteReadyRealtime + 18.0;
            spotStage = FishingSpotStage.BiteHooked;
            OnAnyFishingSpotChanged?.Invoke(this);
            return true;
        }

        public bool TryCastOrReel(out string message)
        {
            FishermanContent.EnsureInitialized();
            RefreshRealtimeCastState();
            var def = Definition;
            string spotName = LocalizeSpotName(def);

            if (remainingStock <= 0 || spotStage == FishingSpotStage.Depleted)
            {
                int pct = Mathf.RoundToInt(Mathf.Clamp01(replenishProgress) * 100f);
                message = L("fish.spot.depleted_msg", "{0} is fished out for now ({1}% recovered). Wait for the next tide.", spotName, pct);
                return false;
            }

            if (spotStage == FishingSpotStage.WaitingForBite)
            {
                double remaining = Math.Max(0.0, biteReadyRealtime - Time.realtimeSinceStartupAsDouble);
                message = L("fish.cast.still_waiting", "Float is still drifting ({0:F1}s)... Watch for ripples before hauling.", remaining);
                return false;
            }

            if (spotStage == FishingSpotStage.BiteHooked)
            {
                return TryReelCatch(out message);
            }

            // Starting a fresh cast: verify gear, rough channel safety, and tackle condition.
            string gearId = FishermanState.ResolveActiveOwnedGearId();
            if (string.IsNullOrEmpty(gearId))
            {
                message = L("fish.gear.missing", "You need a Bamboo Rod or Cast Net. Visit Mani's dock rack.");
                return false;
            }

            if (FishermanState.GearCondition < 0.20f)
            {
                message = L("fish.gear.frayed", "Line knots are too frayed ({0}%). Mend tackle with [F] or at the net bench.", Mathf.RoundToInt(FishermanState.GearCondition * 100f));
                return false;
            }

            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            if (def.requiresCastNetInChannel &&
                !string.Equals(gearId, FishermanContent.GearCastNet, StringComparison.OrdinalIgnoreCase) &&
                (weather == WeatherType.HeavyRain || weather == WeatherType.Thunderstorm || FishermanState.GetCurrentTidePhase() == TidePhase.HighTide))
            {
                message = L("fish.channel.need_net", "Currents at {0} are too strong for a light bamboo rod right now. Use a Weighted Cast Net [Q] or fish a sheltered creek.", spotName);
                return false;
            }

            // Optional bait attachment boosts catch quality & bite speed.
            string baitId = FishermanState.ResolveActiveBaitIfAvailable();
            if (!string.IsNullOrEmpty(baitId))
            {
                var baitItem = GameDataCatalog.GetItem(baitId);
                if (baitItem != null && InventoryManager.Instance != null && InventoryManager.Instance.HasItem(baitItem, 1))
                {
                    InventoryManager.Instance.RemoveItem(baitItem, 1);
                }
                else
                {
                    baitId = string.Empty;
                }
            }

            activeCastGearId = gearId;
            activeCastBaitId = baitId;

            TidePhase tide = FishermanState.GetCurrentTidePhase();
            float delay = 2.0f / FishermanState.GetTideBiteMultiplier(tide);
            if (!string.IsNullOrEmpty(baitId)) delay *= 0.72f;
            if (weather == WeatherType.HeavyRain || weather == WeatherType.Thunderstorm) delay *= 1.35f;
            delay = Mathf.Clamp(delay, 0.9f, 4.2f);

            castStartRealtime = Time.realtimeSinceStartupAsDouble;
            biteReadyRealtime = castStartRealtime + delay;
            biteExpireRealtime = biteReadyRealtime + 18.0;
            spotStage = FishingSpotStage.WaitingForBite;

            // Advance 10 in-game minutes slightly for authentic time-spent fishing.
            WorldTimeSystem.Instance?.AdvanceWorldSimulation(0.15);
            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_fishing_cast", transform.position, 0.2f, 0.9f);
            OnAnyFishingSpotChanged?.Invoke(this);

            string tideName = FishermanState.LocalizeTide(tide);
            message = string.IsNullOrEmpty(baitId)
                ? L("fish.cast.started", "Cast line into {0} ({1}). Wait for a nibble (~{2:F1}s).", spotName, tideName, delay)
                : L("fish.cast.baited", "Cast baited line into {0} ({1}). Wait for a bite (~{2:F1}s).", spotName, tideName, delay);
            return true;
        }

        private bool TryReelCatch(out string message)
        {
            var inv = InventoryManager.Instance;
            if (inv == null)
            {
                message = L("fish.catch.inventory_full", "Basket is full or overweight — store or sell catch first.");
                return false;
            }

            var def = Definition;
            TidePhase tide = FishermanState.GetCurrentTidePhase();
            TamilNaduSeason season = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.CurrentSeason : TamilNaduSeason.NortheastMonsoon;
            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;

            string gearUsed = string.IsNullOrEmpty(activeCastGearId) ? FishermanState.ResolveActiveOwnedGearId() : activeCastGearId;
            string catchItemId = FishingWaterCatalog.ResolveCatchItemId(def, tide, season, weather, gearUsed, activeCastBaitId, catchSequence);
            ItemData catchItem = GameDataCatalog.GetItem(catchItemId);
            if (catchItem == null)
            {
                message = L("fish.catch.inventory_full", "Unable to store catch right now.");
                return false;
            }

            int amount = string.Equals(gearUsed, FishermanContent.GearCastNet, StringComparison.OrdinalIgnoreCase) && remainingStock >= 2 ? 2 : 1;
            inv.TryAddItem(catchItem, amount, InventoryManager.ItemGrantSource.Collected, out int added);
            if (added <= 0)
            {
                message = L("fish.catch.inventory_full", "Carry weight full — cure or sell fish at Mani's basket first.");
                return false;
            }

            FishermanState.ApplyCastWear(def.stormExposed && (weather == WeatherType.HeavyRain || weather == WeatherType.Thunderstorm));

            remainingStock = Mathf.Max(0, remainingStock - 1);
            catchSequence++;
            castStartRealtime = -1.0;
            biteReadyRealtime = -1.0;
            biteExpireRealtime = -1.0;
            activeCastGearId = string.Empty;
            activeCastBaitId = string.Empty;
            spotStage = remainingStock <= 0 ? FishingSpotStage.Depleted : FishingSpotStage.Idle;

            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_fishing_reel", transform.position, 0.2f, 0.92f);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnAnyFishingSpotChanged?.Invoke(this);

            string catchName = FishermanState.LocalizeItemName(catchItem, catchItemId);
            message = L("fish.catch.landed", "Reeled in {0}x {1}! ({2} left in spot)", added, catchName, remainingStock);
            return true;
        }

        public bool TryQuickCare(out string message)
        {
            bool changed = FishermanState.TryQuickCareOrBait(out message, allowNetBenchRepair: false);
            FishermanStatusHUD.Instance?.RefreshHUD();
            return changed;
        }

        /// <summary>
        /// Phase 6 occupational Fisherman routine: casts & lands 1 regional catch ONLY when spot stock > 1
        /// so the spot respects natural population bounds and never steals the player's last fish.
        /// </summary>
        public bool NPCPerformFishingWork(out string producedItemId, out int producedQty)
        {
            FishermanContent.EnsureInitialized();
            producedItemId = string.Empty;
            producedQty = 0;
            if (remainingStock <= 1) return false;

            var def = Definition;
            TidePhase tide = FishermanState.GetCurrentTidePhase();
            TamilNaduSeason season = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.CurrentSeason : TamilNaduSeason.NortheastMonsoon;
            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;

            string gear = def.requiresCastNetInChannel ? FishermanContent.GearCastNet : FishermanContent.GearBambooRod;
            producedItemId = FishingWaterCatalog.ResolveCatchItemId(def, tide, season, weather, gear, string.Empty, catchSequence);
            if (string.IsNullOrEmpty(producedItemId)) producedItemId = FishermanContent.FishPearlspot;

            remainingStock = Mathf.Max(0, remainingStock - 1);
            catchSequence++;
            producedQty = 1;
            if (remainingStock <= 0) spotStage = FishingSpotStage.Depleted;
            OnAnyFishingSpotChanged?.Invoke(this);
            return true;
        }

        public void AdvanceDailySimulation(float daysElapsed, TamilNaduSeason season, WeatherType weather)
        {
            var def = Definition;
            if (remainingStock >= def.maxFishStock)
            {
                replenishProgress = 0f;
                return;
            }

            float days = Mathf.Max(0f, daysElapsed);
            if (days <= 0f) return;

            float stepPerUnit = days / Mathf.Max(0.25f, def.replenishDays);
            if (season == TamilNaduSeason.NortheastMonsoon || season == TamilNaduSeason.SouthwestMonsoon) stepPerUnit *= 1.30f;
            else if (season == TamilNaduSeason.Summer && weather == WeatherType.HotClear) stepPerUnit *= 0.70f;

            if (weather == WeatherType.LightRain) stepPerUnit *= 1.15f;

            replenishProgress += stepPerUnit;
            while (replenishProgress >= 1.0f && remainingStock < def.maxFishStock)
            {
                replenishProgress -= 1.0f;
                remainingStock++;
            }

            if (remainingStock >= def.maxFishStock)
            {
                replenishProgress = 0f;
            }

            if (remainingStock > 0 && spotStage == FishingSpotStage.Depleted)
            {
                spotStage = FishingSpotStage.Idle;
            }

            OnAnyFishingSpotChanged?.Invoke(this);
        }

        public SavedFishingSpotState ExportSaveState()
        {
            return new SavedFishingSpotState
            {
                spotId = spotId,
                regionId = regionId,
                remainingStock = remainingStock,
                replenishProgress = replenishProgress,
                catchSequence = catchSequence
            };
        }

        public void RestoreState(SavedFishingSpotState saved)
        {
            if (saved == null) return;
            if (!string.IsNullOrEmpty(saved.spotId)) spotId = saved.spotId;
            if (!string.IsNullOrEmpty(saved.regionId)) regionId = saved.regionId;
            remainingStock = Mathf.Clamp(saved.remainingStock, 0, Definition.maxFishStock);
            replenishProgress = Mathf.Clamp01(saved.replenishProgress);
            catchSequence = Mathf.Max(0, saved.catchSequence);
            castStartRealtime = -1.0;
            biteReadyRealtime = -1.0;
            biteExpireRealtime = -1.0;
            spotStage = remainingStock <= 0 ? FishingSpotStage.Depleted : FishingSpotStage.Idle;
            OnAnyFishingSpotChanged?.Invoke(this);
        }

        public static string LocalizeSpotName(FishingSpotDefinition def)
        {
            if (def == null) return string.Empty;
            if (LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil && !string.IsNullOrEmpty(def.tamilName))
            {
                return def.tamilName;
            }
            return def.englishName;
        }

        private static string L(string key, string fallback, params object[] args) => FishermanState.L(key, fallback, args);
    }
}
