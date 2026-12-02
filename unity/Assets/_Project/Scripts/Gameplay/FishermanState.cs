using System;
using System.Collections.Generic;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Persistence;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Runtime state for the player's fishing gear, active bait, tackle condition, and
    /// deterministic semidiurnal tidal calculations synchronized with <see cref="WorldTimeSystem"/>.
    /// </summary>
    public static class FishermanState
    {
        public static event Action OnStateChanged;

        private static string equippedGearId = FishermanContent.GearBambooRod;
        private static string activeBaitId = string.Empty;
        private static float gearCondition = 1.0f;

        public static string EquippedGearId => equippedGearId;
        public static string ActiveBaitId => activeBaitId;
        public static float GearCondition => gearCondition;

        public static void ResetForTests()
        {
            equippedGearId = FishermanContent.GearBambooRod;
            activeBaitId = string.Empty;
            gearCondition = 1.0f;
            OnStateChanged?.Invoke();
        }

        public static TidePhase GetCurrentTidePhase()
        {
            float hour = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.HourOfDay : 8.0f;
            int day = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.Day : 1;

            // Semidiurnal 12-hour cycle with gradual daily lunar shift (+0.45h/day)
            float shifted = Mathf.Repeat(hour + ((day - 1) * 0.45f), 12.0f);
            if (shifted < 3.0f) return TidePhase.LowTide;
            if (shifted < 6.0f) return TidePhase.FloodTide;
            if (shifted < 9.0f) return TidePhase.HighTide;
            return TidePhase.EbbTide;
        }

        public static float GetTideBiteMultiplier(TidePhase tide)
        {
            switch (tide)
            {
                case TidePhase.FloodTide: return 1.35f;
                case TidePhase.HighTide: return 1.15f;
                case TidePhase.EbbTide: return 1.05f;
                default: return 0.70f; // LowTide slower biting in shallow creeks
            }
        }

        public static string LocalizeTide(TidePhase tide)
        {
            switch (tide)
            {
                case TidePhase.LowTide: return L("fish.tide.low", "Low Tide");
                case TidePhase.FloodTide: return L("fish.tide.flood", "Flood Tide");
                case TidePhase.HighTide: return L("fish.tide.high", "High Tide");
                case TidePhase.EbbTide: return L("fish.tide.ebb", "Ebb Tide");
                default: return tide.ToString();
            }
        }

        public static string ResolveActiveOwnedGearId()
        {
            var inv = InventoryManager.Instance;
            if (inv == null) return string.Empty;

            if (!string.IsNullOrEmpty(equippedGearId) && inv.GetItemCountById(equippedGearId) > 0)
            {
                return equippedGearId;
            }

            IReadOnlyList<string> ordered = FishermanContent.GetOrderedGearIds();
            for (int i = 0; i < ordered.Count; i++)
            {
                if (inv.GetItemCountById(ordered[i]) > 0)
                {
                    equippedGearId = ordered[i];
                    return equippedGearId;
                }
            }

            return string.Empty;
        }

        public static string ResolveActiveBaitIfAvailable()
        {
            var inv = InventoryManager.Instance;
            if (inv == null) return string.Empty;

            if (!string.IsNullOrEmpty(activeBaitId) && inv.GetItemCountById(activeBaitId) > 0)
            {
                return activeBaitId;
            }

            activeBaitId = string.Empty;
            return string.Empty;
        }

        public static bool CycleEquippedGear(out string message, bool requireOwnedGear = true)
        {
            FishermanContent.EnsureInitialized();
            IReadOnlyList<string> ordered = FishermanContent.GetOrderedGearIds();
            var inv = InventoryManager.Instance;

            var candidates = new List<string>();
            for (int i = 0; i < ordered.Count; i++)
            {
                if (!requireOwnedGear || (inv != null && inv.GetItemCountById(ordered[i]) > 0))
                {
                    candidates.Add(ordered[i]);
                }
            }

            if (candidates.Count == 0)
            {
                message = L("fish.gear.missing", "You need a Bamboo Rod or Cast Net. Visit Mani's dock rack.");
                return false;
            }

            int idx = candidates.IndexOf(equippedGearId);
            equippedGearId = candidates[(idx + 1) % candidates.Count];
            var item = GameDataCatalog.GetItem(equippedGearId);
            string gearName = LocalizeItemName(item, equippedGearId);
            message = L("fish.gear.equipped", "Equipped fishing gear: {0}.", gearName);
            OnStateChanged?.Invoke();
            return true;
        }

        public static bool TryQuickCareOrBait(out string message, bool allowNetBenchRepair = false)
        {
            FishermanContent.EnsureInitialized();
            var inv = InventoryManager.Instance;

            if (allowNetBenchRepair || gearCondition < 0.45f)
            {
                if (gearCondition < 0.99f)
                {
                    gearCondition = 1.0f;
                    WorldPersistenceManager.Instance?.MarkDirty();
                    OnStateChanged?.Invoke();
                    message = allowNetBenchRepair
                        ? L("fish.repair.bench", "Re-knotted lines and checked sinkers at the dock net bench (100%).")
                        : L("fish.repair.field", "Retied frayed line knots by hand (+100% tackle condition).");
                    return true;
                }
            }

            if (inv != null)
            {
                IReadOnlyList<string> baits = FishermanContent.GetOrderedBaitIds();
                var ownedBaits = new List<string>();
                for (int i = 0; i < baits.Count; i++)
                {
                    if (inv.GetItemCountById(baits[i]) > 0) ownedBaits.Add(baits[i]);
                }

                if (ownedBaits.Count > 0)
                {
                    int idx = ownedBaits.IndexOf(activeBaitId);
                    activeBaitId = ownedBaits[(idx + 1) % ownedBaits.Count];
                    var baitItem = GameDataCatalog.GetItem(activeBaitId);
                    string baitName = LocalizeItemName(baitItem, activeBaitId);
                    int count = inv.GetItemCountById(activeBaitId);
                    WorldPersistenceManager.Instance?.MarkDirty();
                    OnStateChanged?.Invoke();
                    message = L("fish.bait.selected", "Baited hook with {0} ({1} left).", baitName, count);
                    return true;
                }
            }

            if (gearCondition < 0.99f)
            {
                gearCondition = 1.0f;
                WorldPersistenceManager.Instance?.MarkDirty();
                OnStateChanged?.Invoke();
                message = L("fish.repair.field", "Retied frayed line knots by hand (+100% tackle condition).");
                return true;
            }

            message = L("fish.bait.none", "No bait in pouch — you can still cast unbaited or buy bait from Mani.");
            return false;
        }

        public static void ApplyCastWear(bool heavyChannelOrStorm)
        {
            float wear = heavyChannelOrStorm ? 0.14f : 0.08f;
            gearCondition = Mathf.Clamp01(gearCondition - wear);
            OnStateChanged?.Invoke();
        }

        public static bool RepairFullAtBench(out string message)
        {
            if (gearCondition >= 0.99f)
            {
                message = L("fish.repair.already", "Your rod and net lines are already taut and well-knotted.");
                return false;
            }
            gearCondition = 1.0f;
            WorldPersistenceManager.Instance?.MarkDirty();
            OnStateChanged?.Invoke();
            message = L("fish.repair.bench", "Re-knotted lines and checked sinkers at the dock net bench (100%).");
            return true;
        }

        public static void RestoreSaveState(string savedGearId, string savedBaitId, float savedCondition)
        {
            equippedGearId = string.IsNullOrEmpty(savedGearId) ? FishermanContent.GearBambooRod : savedGearId;
            activeBaitId = savedBaitId ?? string.Empty;
            gearCondition = savedCondition < 0f ? 1.0f : Mathf.Clamp01(savedCondition);
            OnStateChanged?.Invoke();
        }

        public static void CaptureToWorldState(WorldStateData data)
        {
            if (data == null) return;
            data.equippedFishingGearId = equippedGearId ?? string.Empty;
            data.activeFishingBaitId = activeBaitId ?? string.Empty;
            data.fishingGearCondition = Mathf.Clamp01(gearCondition);
        }

        public static void RestoreFromWorldState(WorldStateData data)
        {
            if (data == null) return;
            float cond = data.schemaVersion < 5 && data.fishingGearCondition <= 0f ? 1.0f : data.fishingGearCondition;
            RestoreSaveState(data.equippedFishingGearId, data.activeFishingBaitId, cond);
        }

        public static string LocalizeItemName(ItemData item, string fallbackId)
        {
            if (item == null) return fallbackId ?? string.Empty;
            if (LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil && !string.IsNullOrEmpty(item.itemNameTa))
            {
                return item.itemNameTa;
            }
            return string.IsNullOrEmpty(item.itemNameEn) ? fallbackId : item.itemNameEn;
        }

        public static string L(string key, string englishFallback, params object[] args)
        {
            string template = englishFallback;
            if (LocalizationManager.Instance != null)
            {
                string localized = LocalizationManager.Instance.Get(key);
                if (!string.IsNullOrEmpty(localized) && !localized.StartsWith(LocalizationDatabase.FallbackKeyPrefix, StringComparison.Ordinal))
                {
                    template = localized;
                }
            }
            return (args != null && args.Length > 0) ? string.Format(template, args) : template;
        }
    }
}
