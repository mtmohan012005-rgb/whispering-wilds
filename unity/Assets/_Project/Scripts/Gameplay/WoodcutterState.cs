using System;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Persistence;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Authoritative runtime woodcutter equipment and blade-maintenance state for Phase 1C.
    /// Tracks equipped cutting tool (billhook vs iron axe), edge sharpness (0..1), and pine resin
    /// monsoon grip protection, persisting cleanly inside <see cref="WorldStateData"/>.
    /// </summary>
    public static class WoodcutterState
    {
        public static event Action OnStateChanged;

        private static string equippedToolId = WoodcutterContent.ToolBillhook;
        private static float axeSharpness = 1.0f;
        private static bool resinGripActive = false;

        public static string EquippedToolId => equippedToolId;
        public static float AxeSharpness => axeSharpness;
        public static bool ResinGripActive => resinGripActive;

        public static void ResetForTests()
        {
            equippedToolId = WoodcutterContent.ToolBillhook;
            axeSharpness = 1.0f;
            resinGripActive = false;
            OnStateChanged?.Invoke();
        }

        public static string ResolveActiveOwnedToolId()
        {
            WoodcutterContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            if (inv == null) return string.Empty;

            if (!string.IsNullOrEmpty(equippedToolId) && inv.HasItemById(equippedToolId, 1))
            {
                return equippedToolId;
            }

            var ordered = WoodcutterContent.GetOrderedToolIds();
            for (int i = ordered.Count - 1; i >= 0; i--)
            {
                if (inv.HasItemById(ordered[i], 1))
                {
                    equippedToolId = ordered[i];
                    return equippedToolId;
                }
            }

            return string.Empty;
        }

        public static bool CycleEquippedTool(out string message, bool requireOwnedTool = true)
        {
            WoodcutterContent.EnsureInitialized();
            var ordered = WoodcutterContent.GetOrderedToolIds();
            var inv = InventoryManager.Instance;
            var owned = new System.Collections.Generic.List<string>();
            if (inv != null)
            {
                for (int i = 0; i < ordered.Count; i++)
                {
                    if (inv.HasItemById(ordered[i], 1)) owned.Add(ordered[i]);
                }
            }

            if (requireOwnedTool && owned.Count == 0)
            {
                message = Localized("wood.axe.missing", "You need a Forest Billhook or Iron Axe. Visit Maruthan's supply rack.");
                return false;
            }

            var pool = owned.Count > 0 ? owned : ordered;
            int idx = -1;
            for (int i = 0; i < pool.Count; i++)
            {
                if (string.Equals(pool[i], equippedToolId, StringComparison.OrdinalIgnoreCase))
                {
                    idx = i;
                    break;
                }
            }

            equippedToolId = pool[(idx + 1) % pool.Count];
            var item = GameDataCatalog.GetItem(equippedToolId);
            string toolName = LocalizeItemName(item, equippedToolId);
            int sharpPct = Mathf.RoundToInt(axeSharpness * 100f);

            message = Localized("wood.axe.equipped", "Equipped {0} (Sharpness {1}%).", toolName, sharpPct);
            MarkChanged();
            return true;
        }

        public static bool TrySharpenBlade(out string message, bool allowCampWheel = false)
        {
            WoodcutterContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            var whetstone = inv != null ? GameDataCatalog.GetItem(WoodcutterContent.Whetstone) : null;

            if (inv != null && whetstone != null && inv.RemoveItem(whetstone, 1))
            {
                axeSharpness = 1.0f;
                message = Localized("wood.sharpen.stone", "Honed the blade with a whetstone (100% sharpness).");
                MarkChanged();
                return true;
            }

            if (allowCampWheel)
            {
                if (axeSharpness >= 0.90f)
                {
                    message = Localized("wood.sharpen.already", "Blade edge is already keen ({0}%).", Mathf.RoundToInt(axeSharpness * 100f));
                    return false;
                }
                axeSharpness = Mathf.Clamp01(Mathf.Max(axeSharpness, 0.90f));
                message = Localized("wood.sharpen.wheel", "Sharpened axe on the camp whetstone wheel ({0}%).", Mathf.RoundToInt(axeSharpness * 100f));
                MarkChanged();
                return true;
            }

            if (axeSharpness < 0.70f)
            {
                axeSharpness = Mathf.Clamp01(Mathf.Min(0.70f, axeSharpness + 0.20f));
                message = Localized("wood.sharpen.field", "Field-honed the blade ({0}%). Use a whetstone for full edge.", Mathf.RoundToInt(axeSharpness * 100f));
                MarkChanged();
                return true;
            }

            message = Localized("wood.sharpen.no_stone", "Out of whetstones. Buy Silica Whetstones or use the camp stone.");
            return false;
        }

        public static bool TryApplyResinGrip(out string message)
        {
            WoodcutterContent.EnsureInitialized();
            if (resinGripActive)
            {
                message = Localized("wood.resin.already", "Pine resin grip is already sealed onto your handle.");
                return false;
            }

            var inv = InventoryManager.Instance;
            var resin = inv != null ? GameDataCatalog.GetItem(WoodcutterContent.ResinGrip) : null;
            if (inv != null && resin != null && inv.RemoveItem(resin, 1))
            {
                resinGripActive = true;
                message = Localized("wood.resin.applied", "Applied pine resin grip — handle stays steady in rain and wind.");
                MarkChanged();
                return true;
            }

            message = Localized("wood.resin.missing", "No Pine Resin Grip in bag. Buy resin from Maruthan.");
            return false;
        }

        public static bool TryQuickCare(out string message)
        {
            WoodcutterContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            bool hasStone = inv != null && inv.HasItemById(WoodcutterContent.Whetstone, 1);
            bool hasResin = inv != null && inv.HasItemById(WoodcutterContent.ResinGrip, 1);
            bool harshWeather = IsWeatherSlipHazardous();

            if (harshWeather && !resinGripActive && hasResin)
            {
                return TryApplyResinGrip(out message);
            }

            if (axeSharpness < 0.90f && hasStone)
            {
                return TrySharpenBlade(out message, allowCampWheel: false);
            }

            if (!resinGripActive && hasResin)
            {
                return TryApplyResinGrip(out message);
            }

            if (axeSharpness < 0.70f)
            {
                return TrySharpenBlade(out message, allowCampWheel: false);
            }

            message = Localized("wood.care.ready", "Axe edge ({0}%) and grip are ready.", Mathf.RoundToInt(axeSharpness * 100f));
            return false;
        }

        public static bool IsWeatherSlipHazardous()
        {
            if (WeatherSystem.Instance == null) return false;
            WeatherType w = WeatherSystem.Instance.CurrentWeather;
            return w == WeatherType.HeavyRain || w == WeatherType.Thunderstorm || w == WeatherType.Windy;
        }

        public static int ComputeChopDamage(string toolId, float minSharpnessForSpecies, out bool slippedInWeather)
        {
            slippedInWeather = false;
            bool isIron = string.Equals(toolId, WoodcutterContent.ToolIronAxe, StringComparison.OrdinalIgnoreCase);
            int basePower = isIron ? 2 : 1;

            if (IsWeatherSlipHazardous() && !resinGripActive)
            {
                // Rain-slick handles cut effectiveness unless Iron Axe offsets part of it; billhook slips on hard strikes.
                slippedInWeather = true;
                if (!isIron && axeSharpness < 0.55f)
                {
                    return 0;
                }
                basePower = Mathf.Max(1, basePower - 1);
            }

            if (axeSharpness < minSharpnessForSpecies)
            {
                // Dull edge cannot cleave high-density timber effectively until honed.
                return isIron && axeSharpness >= minSharpnessForSpecies * 0.5f ? 1 : 0;
            }

            if (isIron && axeSharpness >= 0.85f)
            {
                return 3;
            }
            return basePower;
        }

        public static void ApplySwingWear(bool isHardwood)
        {
            float baseWear = isHardwood ? 0.14f : 0.08f;
            if (string.Equals(equippedToolId, WoodcutterContent.ToolIronAxe, StringComparison.OrdinalIgnoreCase))
            {
                baseWear *= 0.75f;
            }
            if (resinGripActive)
            {
                baseWear *= 0.80f;
            }
            axeSharpness = Mathf.Clamp01(axeSharpness - baseWear);
            MarkChanged();
        }

        public static void AdvanceDailyMaintenanceWear(float daysElapsed)
        {
            if (resinGripActive && daysElapsed >= 0.9f)
            {
                resinGripActive = false;
                OnStateChanged?.Invoke();
            }
        }

        public static void CaptureToWorldState(WorldStateData data)
        {
            if (data == null) return;
            data.woodcutterSelectedToolId = string.IsNullOrEmpty(equippedToolId) ? WoodcutterContent.ToolBillhook : equippedToolId;
            data.woodcutterAxeSharpness = Mathf.Clamp01(axeSharpness);
            data.woodcutterResinGripActive = resinGripActive;
        }

        public static void RestoreFromWorldState(WorldStateData data)
        {
            if (data == null) return;
            equippedToolId = string.IsNullOrEmpty(data.woodcutterSelectedToolId)
                ? WoodcutterContent.ToolBillhook
                : data.woodcutterSelectedToolId;
            axeSharpness = data.woodcutterAxeSharpness <= 0f && data.schemaVersion < 4
                ? 1.0f
                : Mathf.Clamp01(data.woodcutterAxeSharpness);
            resinGripActive = data.woodcutterResinGripActive;
            OnStateChanged?.Invoke();
        }

        public static string LocalizeItemName(ItemData item, string fallback)
        {
            if (item == null) return fallback ?? string.Empty;
            var lm = LocalizationManager.Instance;
            bool tamil = lm != null && lm.CurrentLanguage == Language.Tamil;
            return tamil && !string.IsNullOrEmpty(item.itemNameTa) ? item.itemNameTa : item.itemNameEn;
        }

        private static void MarkChanged()
        {
            WorldPersistenceManager.Instance?.MarkDirty();
            OnStateChanged?.Invoke();
        }

        private static string Localized(string key, string fallback, params object[] args)
        {
            var lm = LocalizationManager.Instance;
            if (lm == null || !LocalizationDatabase.Has(key))
            {
                return args != null && args.Length > 0 ? string.Format(fallback, args) : fallback;
            }
            return lm.Get(key, args);
        }
    }
}
