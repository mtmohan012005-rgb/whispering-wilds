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
    public enum CrabTrapStage
    {
        Unset = 0,
        Baited = 1,
        ReadyToHaul = 2
    }

    /// <summary>
    /// Interactive mangrove mud-crab basket trap anchored near submerged roots.
    /// Player baits and lowers the trap, lets tide hours/days pass via WorldTimeSystem,
    /// then hauls live mud crabs into inventory.
    /// </summary>
    [DisallowMultipleComponent]
    public class CrabTrapInteractable : MonoBehaviour, IInteractable
    {
        public static event Action<CrabTrapInteractable> OnAnyTrapChanged;

        [SerializeField] private string trapId = "pichavaram_crab_trap_01";
        [SerializeField] private string regionId = "pichavaram";
        [SerializeField] private CrabTrapStage stage = CrabTrapStage.Unset;
        [SerializeField] private float soakProgress = 0f;
        [SerializeField] private int caughtCount = 0;

        public string TrapId => trapId;
        public string RegionId => regionId;
        public CrabTrapStage Stage => stage;
        public float SoakProgress => soakProgress;
        public int CaughtCount => caughtCount;

        public string InteractionPrompt => GetPromptText();
        public InteractionType Type => InteractionType.Collect;

        public void Configure(string newTrapId, string newRegionId)
        {
            trapId = string.IsNullOrEmpty(newTrapId) ? "pichavaram_crab_trap_01" : newTrapId;
            regionId = string.IsNullOrEmpty(newRegionId) ? "pichavaram" : newRegionId;
            stage = CrabTrapStage.Unset;
            soakProgress = 0f;
            caughtCount = 0;
        }

        public string GetPromptText()
        {
            if (stage == CrabTrapStage.ReadyToHaul)
            {
                return FishermanState.L("fish.trap.prompt_haul", "Haul Mangrove Crab Trap ({0} crabs) [E]", Mathf.Max(1, caughtCount));
            }
            if (stage == CrabTrapStage.Baited)
            {
                int pct = Mathf.RoundToInt(Mathf.Clamp01(soakProgress) * 100f);
                return FishermanState.L("fish.trap.prompt_soaking", "Crab Trap Soaking ({0}%) — Check after tide shifts", pct);
            }
            return FishermanState.L("fish.trap.prompt_set", "Bait & Set Crab Trap [E]");
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return interactor == null || Vector3.Distance(transform.position, interactor.transform.position) <= 3.5f;
        }

        public void Interact(PlayerInteractor interactor)
        {
            bool changed = TryInteractTrap(out string msg);
            if (!string.IsNullOrEmpty(msg) && HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowNotification(msg, changed ? 3.5f : 3.0f);
            }
            FishermanStatusHUD.Instance?.RefreshHUD();
        }

        public void OnFocusEnter()
        {
            FishermanStatusHUD.EnsureAttachedToHUDCanvas()?.SetFocusedTrap(this);
        }

        public void OnFocusExit()
        {
            FishermanStatusHUD.Instance?.ClearFocusedTrap(this);
        }

        public bool TryInteractTrap(out string message)
        {
            FishermanContent.EnsureInitialized();
            var inv = InventoryManager.Instance;

            if (stage == CrabTrapStage.ReadyToHaul)
            {
                if (inv == null)
                {
                    message = FishermanState.L("fish.catch.inventory_full", "Basket full or unavailable.");
                    return false;
                }

                ItemData crabItem = GameDataCatalog.GetItem(FishermanContent.FishMudCrab);
                if (crabItem == null)
                {
                    message = "Mud crab item definition missing.";
                    return false;
                }

                int want = Mathf.Max(1, caughtCount);
                inv.TryAddItem(crabItem, want, InventoryManager.ItemGrantSource.Collected, out int added);
                if (added <= 0)
                {
                    message = FishermanState.L("fish.catch.inventory_full", "Carry weight full — store or sell catch first.");
                    return false;
                }

                stage = CrabTrapStage.Unset;
                soakProgress = 0f;
                caughtCount = 0;
                WorldPersistenceManager.Instance?.MarkDirty();
                OnAnyTrapChanged?.Invoke(this);

                string crabName = FishermanState.LocalizeItemName(crabItem, FishermanContent.FishMudCrab);
                message = FishermanState.L("fish.trap.hauled", "Hauled trap and collected {0}x {1}!", added, crabName);
                return true;
            }

            if (stage == CrabTrapStage.Baited)
            {
                int pct = Mathf.RoundToInt(Mathf.Clamp01(soakProgress) * 100f);
                message = FishermanState.L("fish.trap.still_soaking", "Crab trap is still soaking in the roots ({0}%). Wait for the next tide.", pct);
                return false;
            }

            // Require either crab trap cage in pack or already anchored on dock plus optional bait.
            if (inv == null)
            {
                message = FishermanState.L("fish.gear.missing", "Cannot access inventory.");
                return false;
            }

            bool hasTrapItem = inv.GetItemCountById(FishermanContent.CrabTrap) > 0;
            ItemData bait = null;
            var prawnBait = GameDataCatalog.GetItem(FishermanContent.BaitPrawnPaste);
            var wormBait = GameDataCatalog.GetItem(FishermanContent.BaitEarthworm);
            if (prawnBait != null && inv.HasItem(prawnBait, 1)) bait = prawnBait;
            else if (wormBait != null && inv.HasItem(wormBait, 1)) bait = wormBait;

            if (!hasTrapItem && bait == null)
            {
                message = FishermanState.L("fish.trap.need_gear", "Buy a Woven Crab Trap or Bait from Mani's dock rack before setting.");
                return false;
            }

            if (bait != null) inv.RemoveItem(bait, 1);

            stage = CrabTrapStage.Baited;
            soakProgress = 0f;
            caughtCount = bait != null && string.Equals(bait.itemId, FishermanContent.BaitPrawnPaste, StringComparison.OrdinalIgnoreCase) ? 2 : 1;
            WorldPersistenceManager.Instance?.MarkDirty();
            OnAnyTrapChanged?.Invoke(this);

            message = FishermanState.L("fish.trap.set", "Baited and lowered the crab trap beside the mangrove roots.");
            return true;
        }

        public void AdvanceDailySimulation(float daysElapsed, TamilNaduSeason season, WeatherType weather)
        {
            if (stage != CrabTrapStage.Baited) return;

            float days = Mathf.Max(0f, daysElapsed);
            if (days <= 0f) return;

            // Traps soak ready in ~0.4 days (~9.6 in-game hours, matching morning -> evening tide shift).
            float rate = days / 0.40f;
            if (season == TamilNaduSeason.NortheastMonsoon || season == TamilNaduSeason.SouthwestMonsoon) rate *= 1.25f;
            if (weather == WeatherType.LightRain) rate *= 1.1f;

            soakProgress = Mathf.Clamp01(soakProgress + rate);
            if (soakProgress >= 1.0f)
            {
                stage = CrabTrapStage.ReadyToHaul;
                soakProgress = 1.0f;
                if (caughtCount <= 0) caughtCount = 1;
            }

            OnAnyTrapChanged?.Invoke(this);
        }

        public SavedCrabTrapState ExportSaveState()
        {
            return new SavedCrabTrapState
            {
                trapId = trapId,
                regionId = regionId,
                stage = (int)stage,
                soakProgress = soakProgress,
                caughtCount = caughtCount
            };
        }

        public void RestoreState(SavedCrabTrapState saved)
        {
            if (saved == null) return;
            if (!string.IsNullOrEmpty(saved.trapId)) trapId = saved.trapId;
            if (!string.IsNullOrEmpty(saved.regionId)) regionId = saved.regionId;
            stage = Enum.IsDefined(typeof(CrabTrapStage), saved.stage) ? (CrabTrapStage)saved.stage : CrabTrapStage.Unset;
            soakProgress = Mathf.Clamp01(saved.soakProgress);
            caughtCount = Mathf.Max(0, saved.caughtCount);
            OnAnyTrapChanged?.Invoke(this);
        }
    }
}
