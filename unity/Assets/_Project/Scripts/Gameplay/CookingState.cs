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
    /// Event-driven central ledger for Phase 2 food quality, freshness/spoilage decay,
    /// cooled earthen-pot pantry storage, and culinary localization helpers.
    /// Zero per-frame polling: decays strictly on in-game hour/day ticks and explicit transfers.
    /// </summary>
    public static class CookingState
    {
        public const int MaxStorageSlots = 18;
        public const float StorageDecayMultiplier = 0.35f; // Cool clay-pot storage slows spoilage ~3x

        private static readonly List<SavedCookedBatchEntry> CarriedBatches = new List<SavedCookedBatchEntry>();
        private static readonly List<SavedStoredFoodEntry> StoredFood = new List<SavedStoredFoodEntry>();

        public static IReadOnlyList<SavedCookedBatchEntry> CarriedFoodBatches => CarriedBatches;
        public static IReadOnlyList<SavedStoredFoodEntry> StoredFoodEntries => StoredFood;

        public static event Action OnStateChanged;

        public static void ResetForTests()
        {
            CarriedBatches.Clear();
            StoredFood.Clear();
            OnStateChanged?.Invoke();
        }

        public static void CaptureToWorldState(WorldStateData data)
        {
            if (data == null) return;

            data.carriedFoodBatches ??= new List<SavedCookedBatchEntry>();
            data.carriedFoodBatches.Clear();
            for (int i = 0; i < CarriedBatches.Count; i++)
            {
                var b = CarriedBatches[i];
                if (b == null || string.IsNullOrEmpty(b.itemId) || b.count <= 0) continue;
                data.carriedFoodBatches.Add(new SavedCookedBatchEntry
                {
                    itemId = b.itemId,
                    quality = Mathf.Clamp(b.quality, 0, (int)CulinaryQuality.Masterwork),
                    freshness = Mathf.Clamp01(b.freshness),
                    count = b.count
                });
            }

            data.storedFoodEntries ??= new List<SavedStoredFoodEntry>();
            data.storedFoodEntries.Clear();
            for (int i = 0; i < StoredFood.Count; i++)
            {
                var s = StoredFood[i];
                if (s == null || string.IsNullOrEmpty(s.itemId) || s.count <= 0) continue;
                data.storedFoodEntries.Add(new SavedStoredFoodEntry
                {
                    storageId = s.storageId ?? string.Empty,
                    itemId = s.itemId,
                    quality = Mathf.Clamp(s.quality, 0, (int)CulinaryQuality.Masterwork),
                    freshness = Mathf.Clamp01(s.freshness),
                    count = s.count
                });
            }
        }

        public static void RestoreFromWorldState(WorldStateData data)
        {
            CarriedBatches.Clear();
            StoredFood.Clear();

            if (data == null)
            {
                OnStateChanged?.Invoke();
                return;
            }

            if (data.carriedFoodBatches != null)
            {
                for (int i = 0; i < data.carriedFoodBatches.Count; i++)
                {
                    var b = data.carriedFoodBatches[i];
                    if (b == null || string.IsNullOrEmpty(b.itemId) || b.count <= 0) continue;
                    CarriedBatches.Add(new SavedCookedBatchEntry
                    {
                        itemId = b.itemId,
                        quality = Mathf.Clamp(b.quality, 0, (int)CulinaryQuality.Masterwork),
                        freshness = Mathf.Clamp01(b.freshness),
                        count = b.count
                    });
                }
            }

            if (data.storedFoodEntries != null)
            {
                for (int i = 0; i < data.storedFoodEntries.Count; i++)
                {
                    var s = data.storedFoodEntries[i];
                    if (s == null || string.IsNullOrEmpty(s.itemId) || s.count <= 0) continue;
                    StoredFood.Add(new SavedStoredFoodEntry
                    {
                        storageId = s.storageId ?? string.Empty,
                        itemId = s.itemId,
                        quality = Mathf.Clamp(s.quality, 0, (int)CulinaryQuality.Masterwork),
                        freshness = Mathf.Clamp01(s.freshness),
                        count = s.count
                    });
                }
            }

            OnStateChanged?.Invoke();
        }

        public static void RecordPreparedOrCookedBatch(string itemId, CulinaryQuality quality, int count, float freshness = 1.0f)
        {
            if (string.IsNullOrEmpty(itemId) || count <= 0) return;

            int q = Mathf.Clamp((int)quality, 0, (int)CulinaryQuality.Masterwork);
            float clampedFresh = Mathf.Clamp01(freshness);

            for (int i = 0; i < CarriedBatches.Count; i++)
            {
                var entry = CarriedBatches[i];
                if (entry != null &&
                    string.Equals(entry.itemId, itemId, StringComparison.OrdinalIgnoreCase) &&
                    entry.quality == q &&
                    Mathf.Abs(entry.freshness - clampedFresh) <= 0.12f)
                {
                    entry.count += count;
                    entry.freshness = Mathf.Max(entry.freshness, clampedFresh);
                    WorldPersistenceManager.Instance?.MarkDirty();
                    OnStateChanged?.Invoke();
                    return;
                }
            }

            CarriedBatches.Add(new SavedCookedBatchEntry
            {
                itemId = itemId,
                quality = q,
                freshness = clampedFresh,
                count = count
            });

            WorldPersistenceManager.Instance?.MarkDirty();
            OnStateChanged?.Invoke();
        }

        public static void PeekBestCarriedBatch(string itemId, out CulinaryQuality quality, out float freshness)
        {
            quality = CulinaryQuality.Home;
            freshness = 1.0f;
            if (string.IsNullOrEmpty(itemId)) return;

            int bestIndex = FindBestCarriedIndex(itemId);
            if (bestIndex < 0) return;

            var b = CarriedBatches[bestIndex];
            quality = (CulinaryQuality)Mathf.Clamp(b.quality, 0, (int)CulinaryQuality.Masterwork);
            freshness = Mathf.Clamp01(b.freshness);
        }

        public static void ConsumeCarriedBatch(string itemId, out CulinaryQuality quality, out float freshness)
        {
            quality = CulinaryQuality.Home;
            freshness = 1.0f;
            if (string.IsNullOrEmpty(itemId)) return;

            int idx = FindBestCarriedIndex(itemId);
            if (idx < 0) return;

            var b = CarriedBatches[idx];
            quality = (CulinaryQuality)Mathf.Clamp(b.quality, 0, (int)CulinaryQuality.Masterwork);
            freshness = Mathf.Clamp01(b.freshness);
            b.count--;
            if (b.count <= 0) CarriedBatches.RemoveAt(idx);

            WorldPersistenceManager.Instance?.MarkDirty();
            OnStateChanged?.Invoke();
        }

        private static int FindBestCarriedIndex(string itemId)
        {
            int bestIdx = -1;
            float bestScore = -1f;
            for (int i = 0; i < CarriedBatches.Count; i++)
            {
                var b = CarriedBatches[i];
                if (b == null || b.count <= 0 || !string.Equals(b.itemId, itemId, StringComparison.OrdinalIgnoreCase))
                    continue;

                // Prefer non-spoiled highest quality & freshness
                float spoiledWeight = CookingCatalog.IsSpoiled(b.freshness) ? 0f : 10f;
                float score = spoiledWeight + (b.quality * 2f) + b.freshness;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        public static bool TryStoreFoodFromInventory(string storageId, string itemId, out string message)
        {
            CookingContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            if (inv == null)
            {
                message = string.Empty;
                return false;
            }

            if (string.IsNullOrEmpty(itemId))
            {
                itemId = FindFirstStorableItemInInventory(inv);
            }

            if (string.IsNullOrEmpty(itemId))
            {
                message = L("cooking.storage.nothing_to_store", "Carry cooked dishes or dairy/seafood in your satchel to store in the cool-pot safe.");
                return false;
            }

            ItemData item = GameDataCatalog.GetItem(itemId);
            if (item == null || !inv.HasItem(item, 1))
            {
                message = L("cooking.storage.missing_item", "You do not have that dish to store.");
                return false;
            }

            int storageUsed = CountEntriesForStorage(storageId);
            if (storageUsed >= MaxStorageSlots)
            {
                message = L("cooking.storage.full", "The earthen cool-pot safe is full. Withdraw or sell stored food first.");
                return false;
            }

            inv.RemoveItem(item, 1);
            ConsumeCarriedBatch(itemId, out CulinaryQuality quality, out float freshness);

            AddStoredEntry(storageId, itemId, quality, freshness, 1);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnStateChanged?.Invoke();

            message = L("cooking.storage.stored",
                "Stored {0} ({1}, {2}% fresh) in cool clay-pot storage.",
                LocalizeItemName(item, itemId),
                LocalizedQuality(quality),
                Mathf.RoundToInt(freshness * 100f));
            return true;
        }

        public static bool TryWithdrawFoodToInventory(string storageId, int preferredIndex, out string message)
        {
            CookingContent.EnsureInitialized();
            var inv = InventoryManager.Instance;
            if (inv == null)
            {
                message = string.Empty;
                return false;
            }

            var indices = GetStorageIndices(storageId);
            if (indices.Count == 0)
            {
                message = L("cooking.storage.empty", "This earthen cool-pot safe has no stored food.");
                return false;
            }

            int resolvedPos = Mathf.Clamp(preferredIndex, 0, indices.Count - 1);
            int listIndex = indices[resolvedPos];
            var entry = StoredFood[listIndex];

            if (CookingCatalog.IsSpoiled(entry.freshness))
            {
                message = L("cooking.storage.spoiled_withdraw_hint",
                    "{0} inside storage has spoiled. Press [F] to compost spoiled food into farm fertilizer.",
                    LocalizeItemName(GameDataCatalog.GetItem(entry.itemId), entry.itemId));
                return false;
            }

            ItemData item = GameDataCatalog.GetItem(entry.itemId);
            if (item == null || !inv.TryAddItem(item, 1, InventoryManager.ItemGrantSource.Restored, out int added) || added <= 0)
            {
                message = L("cooking.inventory_full", "Your satchel cannot hold any more weight or slots.");
                return false;
            }

            RecordPreparedOrCookedBatch(entry.itemId, (CulinaryQuality)entry.quality, 1, entry.freshness);
            entry.count--;
            if (entry.count <= 0) StoredFood.RemoveAt(listIndex);

            WorldPersistenceManager.Instance?.MarkDirty();
            OnStateChanged?.Invoke();

            message = L("cooking.storage.withdrew",
                "Took {0} ({1}, {2}% fresh) from cool-pot storage.",
                LocalizeItemName(item, entry.itemId),
                LocalizedQuality((CulinaryQuality)entry.quality),
                Mathf.RoundToInt(entry.freshness * 100f));
            return true;
        }

        public static int TryCompostSpoiledFood(string storageId, out string message)
        {
            CookingContent.EnsureInitialized();
            int spoiledUnits = 0;

            for (int i = StoredFood.Count - 1; i >= 0; i--)
            {
                var entry = StoredFood[i];
                if (entry == null) continue;
                if (!string.IsNullOrEmpty(storageId) && !string.Equals(entry.storageId, storageId, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (CookingCatalog.IsSpoiled(entry.freshness))
                {
                    spoiledUnits += entry.count;
                    StoredFood.RemoveAt(i);
                }
            }

            var inv = InventoryManager.Instance;
            for (int i = CarriedBatches.Count - 1; i >= 0; i--)
            {
                var entry = CarriedBatches[i];
                if (entry == null || !CookingCatalog.IsSpoiled(entry.freshness)) continue;

                ItemData item = GameDataCatalog.GetItem(entry.itemId);
                int removeCount = entry.count;
                if (inv != null && item != null)
                {
                    int held = inv.GetItemCount(item);
                    int actual = Mathf.Min(held, removeCount);
                    if (actual > 0) inv.RemoveItem(item, actual);
                }
                spoiledUnits += removeCount;
                CarriedBatches.RemoveAt(i);
            }

            if (spoiledUnits <= 0)
            {
                message = L("cooking.storage.no_spoiled", "No spoiled food needs composting right now.");
                return 0;
            }

            int compostEarned = Mathf.Max(1, spoiledUnits);
            ItemData compost = GameDataCatalog.GetItem(FarmContent.FertilizerCompost);
            if (inv != null && compost != null)
            {
                inv.TryAddItem(compost, compostEarned, InventoryManager.ItemGrantSource.Crafted, out _);
            }

            WorldPersistenceManager.Instance?.MarkDirty();
            OnStateChanged?.Invoke();

            message = L("cooking.storage.composted",
                "Composted {0} spoiled portions into +{1} Field Compost for your crops.",
                spoiledUnits, compostEarned);
            return compostEarned;
        }

        public static List<int> GetStorageIndices(string storageId)
        {
            var indices = new List<int>();
            for (int i = 0; i < StoredFood.Count; i++)
            {
                var entry = StoredFood[i];
                if (entry == null || entry.count <= 0) continue;
                if (string.IsNullOrEmpty(storageId) ||
                    string.Equals(entry.storageId, storageId, StringComparison.OrdinalIgnoreCase))
                {
                    indices.Add(i);
                }
            }
            return indices;
        }

        public static int GetStoredCount(string storageId)
        {
            int total = 0;
            for (int i = 0; i < StoredFood.Count; i++)
            {
                var entry = StoredFood[i];
                if (entry == null || entry.count <= 0) continue;
                if (string.IsNullOrEmpty(storageId) ||
                    string.Equals(entry.storageId, storageId, StringComparison.OrdinalIgnoreCase))
                {
                    total += entry.count;
                }
            }
            return total;
        }

        /// <summary>
        /// Advances spoilage across carried batches (1.0x) and cooled earthen storage (0.35x).
        /// Called cleanly from game-hour/day ticks rather than Update loops.
        /// </summary>
        public static void AdvanceFoodFreshness(float inGameHoursElapsed, float ambientTempCelsius = 30f)
        {
            if (inGameHoursElapsed <= 0f) return;

            // Tropical midday heat speeds decay slightly; cool hills slow it.
            float tempFactor = Mathf.Clamp(0.75f + (ambientTempCelsius - 20f) * 0.02f, 0.55f, 1.35f);
            bool changed = false;

            for (int i = 0; i < CarriedBatches.Count; i++)
            {
                var entry = CarriedBatches[i];
                if (entry == null || entry.count <= 0) continue;

                var def = CookingCatalog.GetDishByItem(entry.itemId);
                float shelfHours = def != null ? def.shelfLifeHours : 32f;
                float decay = (inGameHoursElapsed / Mathf.Max(6f, shelfHours)) * tempFactor;
                float next = Mathf.Clamp01(entry.freshness - decay);
                if (!Mathf.Approximately(next, entry.freshness))
                {
                    entry.freshness = next;
                    changed = true;
                }
            }

            for (int i = 0; i < StoredFood.Count; i++)
            {
                var entry = StoredFood[i];
                if (entry == null || entry.count <= 0) continue;

                var def = CookingCatalog.GetDishByItem(entry.itemId);
                float shelfHours = def != null ? def.shelfLifeHours : 32f;
                float decay = (inGameHoursElapsed / Mathf.Max(6f, shelfHours)) * StorageDecayMultiplier * tempFactor;
                float next = Mathf.Clamp01(entry.freshness - decay);
                if (!Mathf.Approximately(next, entry.freshness))
                {
                    entry.freshness = next;
                    changed = true;
                }
            }

            if (changed)
            {
                WorldPersistenceManager.Instance?.MarkDirty();
                OnStateChanged?.Invoke();
            }
        }

        public static int ComputeCookedDishPrice(string itemId, int baseVendorPayout, CulinaryQuality quality, float freshness, string regionId)
        {
            if (CookingCatalog.IsSpoiled(freshness)) return 0;

            float qualityMult = CookingCatalog.QualityMultiplier(quality);
            float freshMult = freshness >= 0.60f ? 1.0f : 0.72f;

            string normRegion = CookingCatalog.NormalizeRegionId(regionId);
            var dish = CookingCatalog.GetDishByItem(itemId);
            float regionalMult = (dish != null && !string.IsNullOrEmpty(dish.specialtyRegionId) &&
                                  string.Equals(dish.specialtyRegionId, normRegion, StringComparison.OrdinalIgnoreCase))
                ? 1.20f
                : 1.0f;

            return Mathf.Max(1, Mathf.RoundToInt(baseVendorPayout * qualityMult * freshMult * regionalMult));
        }

        private static string FindFirstStorableItemInInventory(InventoryManager inv)
        {
            var slots = inv.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                if (s == null || s.item == null || s.count <= 0) continue;
                if (CookingContent.IsCookedDish(s.item.itemId) || CookingContent.IsPreparedBase(s.item.itemId))
                {
                    return s.item.itemId;
                }
            }
            return string.Empty;
        }

        private static int CountEntriesForStorage(string storageId)
        {
            int n = 0;
            for (int i = 0; i < StoredFood.Count; i++)
            {
                var e = StoredFood[i];
                if (e != null && e.count > 0 &&
                    (string.IsNullOrEmpty(storageId) || string.Equals(e.storageId, storageId, StringComparison.OrdinalIgnoreCase)))
                {
                    n++;
                }
            }
            return n;
        }

        private static void AddStoredEntry(string storageId, string itemId, CulinaryQuality quality, float freshness, int count)
        {
            int q = Mathf.Clamp((int)quality, 0, (int)CulinaryQuality.Masterwork);
            float f = Mathf.Clamp01(freshness);

            for (int i = 0; i < StoredFood.Count; i++)
            {
                var e = StoredFood[i];
                if (e != null &&
                    string.Equals(e.storageId ?? string.Empty, storageId ?? string.Empty, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(e.itemId, itemId, StringComparison.OrdinalIgnoreCase) &&
                    e.quality == q &&
                    Mathf.Abs(e.freshness - f) <= 0.15f)
                {
                    e.count += count;
                    return;
                }
            }

            StoredFood.Add(new SavedStoredFoodEntry
            {
                storageId = storageId ?? string.Empty,
                itemId = itemId,
                quality = q,
                freshness = f,
                count = count
            });
        }

        public static string LocalizedQuality(CulinaryQuality quality) =>
            L(CookingCatalog.QualityLabelKey(quality), CookingCatalog.QualityFallback(quality));

        public static string LocalizeName(string nameEn, string nameTa)
        {
            if (LocalizationManager.Instance != null &&
                LocalizationManager.Instance.CurrentLanguage == Language.Tamil &&
                !string.IsNullOrEmpty(nameTa))
            {
                return nameTa;
            }
            return nameEn ?? string.Empty;
        }

        public static string LocalizeItemName(ItemData item, string fallbackId)
        {
            if (item == null) return fallbackId ?? string.Empty;
            return LocalizeName(item.itemNameEn, item.itemNameTa);
        }

        public static string L(string key, string fallback, params object[] args)
        {
            var loc = LocalizationManager.Instance;
            if (loc != null)
            {
                string val = args != null && args.Length > 0 ? loc.Get(key, args) : loc.Get(key);
                if (!string.IsNullOrEmpty(val) && !val.StartsWith("missing.", StringComparison.Ordinal))
                    return val;
            }

            if (args == null || args.Length == 0) return fallback;
            try { return string.Format(fallback, args); }
            catch (FormatException) { return fallback; }
        }
    }
}
