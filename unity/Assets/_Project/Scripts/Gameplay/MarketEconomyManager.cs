using System;
using System.Collections.Generic;
using UnityEngine;
using WhisperingWilds.Core;
using WhisperingWilds.Data;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Online;
using WhisperingWilds.Persistence;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Authoritative Phase 3 Economy, Player Santhai Shop, NPC Customer Simulation,
    /// and Wholesale Contract manager across all Tamil Nadu regions.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MarketEconomyManager : MonoBehaviour
    {
        public static MarketEconomyManager Instance { get; private set; }

        [Serializable]
        public sealed class ShopStallSlot
        {
            public string itemId;
            public int quantity;
            public int unitPrice;
            public PricingTier pricingTier = PricingTier.Fair;
            public CulinaryQuality culinaryQuality = CulinaryQuality.Home;
            public float freshness = 1.0f;
            public int listedDay;
            public string regionId = "chennai";
        }

        private static readonly string[] NpcCustomerNamesEn =
        {
            "Meenakshi", "Karthik", "Anitha", "Saravanan", "Pavithra", "Muthuvel", "Lakshmi", "Senthil"
        };

        private static readonly string[] NpcCustomerNamesTa =
        {
            "மீனாட்சி", "கார்த்திக்", "அனிதா", "சரவணன்", "பவித்ரா", "முத்துவேல்", "லட்சுமி", "செந்தில்"
        };

        private readonly List<ShopStallSlot> stallSlots = new List<ShopStallSlot>();
        private readonly HashSet<string> fulfilledOrders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> activeOrderIds = new List<string>();
        private readonly List<string> recentCustomerLogs = new List<string>();

        private bool shopOwned;
        private string shopName = "Santhai Trader Stall";
        private ShopTier shopTier = ShopTier.StreetBasket;
        private int reputation;
        private int pendingRevenueCoins;
        private int lifetimeSalesCount;
        private int lifetimeRevenueCoins;
        private int dailyTransactionCount;
        private float realTimeCustomerTimer;
        private bool subscribedToClock;

        public bool ShopOwned => shopOwned;
        public string ShopName => shopName;
        public ShopTier CurrentTier => shopTier;
        public int Reputation => reputation;
        public int PendingRevenueCoins => pendingRevenueCoins;
        public int LifetimeSalesCount => lifetimeSalesCount;
        public int LifetimeRevenueCoins => lifetimeRevenueCoins;
        public int DailyTransactionCount => dailyTransactionCount;
        public int MaxStallSlots => MarketCatalog.GetMaxStallSlots(shopTier);
        public IReadOnlyList<ShopStallSlot> StallSlots => stallSlots;
        public IReadOnlyList<string> ActiveOrderIds => activeOrderIds;
        public IReadOnlyList<string> RecentCustomerLogs => recentCustomerLogs;

        public static event Action OnMarketStateChanged;
        public static event Action<string, string, int, int> OnNpcCustomerBought; // customerName, itemId, qty, netCoins

        public static MarketEconomyManager EnsureInstance()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<MarketEconomyManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject host = GameObject.Find("--- MANAGERS ---") ?? new GameObject("MarketEconomyManager");
            return host.AddComponent<MarketEconomyManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
            EnsureDefaultOrdersPopulated();
        }

        private void OnEnable() => SubscribeClock();
        private void OnDisable() => UnsubscribeClock();

        private void Start()
        {
            GameplayContentRegistry.EnsureAllInitialized();
            SubscribeClock();
            EnsureDefaultOrdersPopulated();
        }

        private void OnDestroy()
        {
            UnsubscribeClock();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!Application.isPlaying || !shopOwned || stallSlots.Count == 0) return;

            var gm = GameManager.Instance;
            if (gm != null && gm.CurrentState != GameState.Gameplay) return;

            // Periodic gentle NPC footfall while browsing or working near the market (~22s real time)
            realTimeCustomerTimer += Time.deltaTime;
            if (realTimeCustomerTimer >= 22f)
            {
                realTimeCustomerTimer = 0f;
                int hour = WorldTimeSystem.Instance != null ? Mathf.FloorToInt(WorldTimeSystem.Instance.HourOfDay) : 10;
                if (hour >= 6 && hour <= 21)
                {
                    SimulateCustomerWave(ActiveRegionId(), 1, hour);
                }
            }
        }

        private void SubscribeClock()
        {
            if (subscribedToClock || WorldTimeSystem.Instance == null) return;
            subscribedToClock = true;
            WorldTimeSystem.Instance.OnHourChanged += HandleHourChanged;
            WorldTimeSystem.Instance.OnDayChanged += HandleDayChanged;
            WorldTimeSystem.Instance.OnWorldTimeAdvanced += HandleBatchTimeAdvanced;
        }

        private void UnsubscribeClock()
        {
            if (!subscribedToClock || WorldTimeSystem.Instance == null) return;
            subscribedToClock = false;
            WorldTimeSystem.Instance.OnHourChanged -= HandleHourChanged;
            WorldTimeSystem.Instance.OnDayChanged -= HandleDayChanged;
            WorldTimeSystem.Instance.OnWorldTimeAdvanced -= HandleBatchTimeAdvanced;
        }

        private void HandleHourChanged(int newHour)
        {
            AdvanceFoodFreshnessOnStall(1.0f);
            if (shopOwned && newHour >= 6 && newHour <= 21 && stallSlots.Count > 0)
            {
                SimulateCustomerWave(ActiveRegionId(), 1, newHour);
            }
            NotifyMarketChanged();
        }

        private void HandleDayChanged(int day, int month, int year)
        {
            dailyTransactionCount = 0;
            RefreshDailyWholesaleOrders();
            NotifyMarketChanged();
        }

        private void HandleBatchTimeAdvanced(double elapsedHours)
        {
            if (elapsedHours <= 0.02) return;

            AdvanceFoodFreshnessOnStall((float)elapsedHours);

            if (!shopOwned || stallSlots.Count == 0)
            {
                NotifyMarketChanged();
                return;
            }

            int hours = Mathf.Clamp(Mathf.FloorToInt((float)elapsedHours), 1, 72);
            int currentHour = WorldTimeSystem.Instance != null ? Mathf.FloorToInt(WorldTimeSystem.Instance.HourOfDay) : 11;
            string region = ActiveRegionId();

            int daytimeHours = 0;
            for (int i = 0; i < hours; i++)
            {
                int simulatedHour = (currentHour - hours + 1 + i + 240) % 24;
                if (simulatedHour >= 6 && simulatedHour <= 21) daytimeHours++;
            }

            if (daytimeHours > 0)
            {
                SimulateCustomerWave(region, Mathf.Min(daytimeHours, 18), currentHour);
            }

            NotifyMarketChanged();
        }

        private void AdvanceFoodFreshnessOnStall(float hours)
        {
            if (hours <= 0f) return;
            for (int i = 0; i < stallSlots.Count; i++)
            {
                var slot = stallSlots[i];
                if (slot == null) continue;
                if (!CookingContent.IsCookedDish(slot.itemId) && !CookingContent.IsPreparedBase(slot.itemId)) continue;
                var dish = CookingCatalog.GetDishByItem(slot.itemId);
                float hourlyDecay = dish != null && dish.shelfLifeHours > 0f ? (1f / dish.shelfLifeHours) : (1f / 24f);
                // Display stalls shade food slightly slower than carried backpack (0.75x)
                slot.freshness = Mathf.Clamp01(slot.freshness - (hourlyDecay * 0.75f * hours));
            }
        }

        public bool ClaimStarterShop(string regionId, out string message)
        {
            if (shopOwned)
            {
                message = L("market.shop.already_owned", "You already hold a Santhai Merchant License ({0}).", MarketCatalog.GetShopTierTitle(shopTier));
                return false;
            }

            shopOwned = true;
            shopTier = ShopTier.StreetBasket;
            shopName = string.IsNullOrEmpty(regionId)
                ? "Tamil Nadu Santhai Stall"
                : $"{char.ToUpperInvariant(regionId[0])}{regionId.Substring(1)} Santhai Stall";
            EnsureDefaultOrdersPopulated();
            WorldPersistenceManager.Instance?.MarkDirty();
            NotifyMarketChanged();

            message = L("market.shop.claimed",
                "Claimed your Santhai Street Basket! Stock regional goods with [E] or [F] to welcome town customers.");
            return true;
        }

        public bool TryUpgradeShopTier(out string message)
        {
            if (!shopOwned)
            {
                return ClaimStarterShop(ActiveRegionId(), out message);
            }

            if (shopTier == ShopTier.GrandHeritageEmporium)
            {
                message = L("market.shop.max_tier", "Your Santhai shop is already a Grand Heritage Emporium (Max Lv.4).");
                return false;
            }

            ShopTier nextTier = shopTier + 1;
            int cost = MarketCatalog.GetUpgradeCost(nextTier);
            int reqRep = MarketCatalog.GetRequiredReputation(nextTier);

            if (reputation < reqRep)
            {
                message = L("market.shop.need_rep",
                    "Need {0} Santhai Reputation to unlock {1} (currently {2}). Sell fairly priced goods or fulfill guild contracts!",
                    reqRep, MarketCatalog.GetShopTierTitle(nextTier), reputation);
                return false;
            }

            var inv = InventoryManager.Instance;
            if (inv == null || !inv.SpendCurrency(cost))
            {
                message = L("market.shop.need_coins",
                    "Need {0} coins to upgrade your stall to {1}.",
                    cost, MarketCatalog.GetShopTierTitle(nextTier));
                return false;
            }

            shopTier = nextTier;
            WorldPersistenceManager.Instance?.MarkDirty();
            NotifyMarketChanged();

            message = L("market.shop.upgraded",
                "Upgraded shop to {0}! ({1} stall slots, {2}% market tax, higher NPC footfall)",
                MarketCatalog.GetShopTierTitle(shopTier),
                MarketCatalog.GetMaxStallSlots(shopTier),
                Mathf.RoundToInt(MarketCatalog.GetMarketTaxRate(shopTier) * 100f));
            return true;
        }

        public bool TryListItemFromInventory(string itemId, int quantity, PricingTier pricingTier, out string message, string regionOverride = null)
        {
            GameplayContentRegistry.EnsureAllInitialized();
            if (!shopOwned)
            {
                ClaimStarterShop(regionOverride ?? ActiveRegionId(), out _);
            }

            var inv = InventoryManager.Instance;
            if (inv == null || string.IsNullOrEmpty(itemId) || quantity <= 0)
            {
                message = L("market.stock.invalid", "Select a valid item and quantity to stock.");
                return false;
            }

            ItemData itemData = GameDataCatalog.GetItem(itemId);
            if (itemData == null)
            {
                message = L("market.stock.unknown", "Unknown merchandise '{0}'.", itemId);
                return false;
            }

            int ownedCount = inv.GetItemCount(itemData);
            if (ownedCount < quantity)
            {
                message = L("market.stock.missing", "You only carry {0} x{1} to stock.", MarketCatalog.GetItemDisplayName(itemData, itemId), ownedCount);
                return false;
            }

            CulinaryQuality quality = CulinaryQuality.Home;
            float freshness = 1.0f;
            bool isCulinary = CookingContent.IsCookedDish(itemId) || CookingContent.IsPreparedBase(itemId);
            if (isCulinary)
            {
                CookingState.PeekBestCarriedBatch(itemId, out quality, out freshness);
                if (CookingCatalog.IsSpoiled(freshness))
                {
                    message = L("market.stock.spoiled", "Cannot put spoiled {0} on a public Santhai stall!", MarketCatalog.GetItemDisplayName(itemData, itemId));
                    return false;
                }
            }

            string region = MarketCatalog.NormalizeRegionId(regionOverride ?? ActiveRegionId());
            int unitPrice = ComputeSuggestedUnitPrice(itemId, region, quality, freshness, pricingTier);
            if (unitPrice <= 0)
            {
                message = L("market.stock.unpriceable", "This item has no market valuation right now.");
                return false;
            }

            // Stack onto existing slot with matching item & pricing tier if available
            ShopStallSlot targetSlot = null;
            for (int i = 0; i < stallSlots.Count; i++)
            {
                var existing = stallSlots[i];
                if (existing != null &&
                    string.Equals(existing.itemId, itemId, StringComparison.OrdinalIgnoreCase) &&
                    existing.pricingTier == pricingTier &&
                    existing.quantity < 99)
                {
                    targetSlot = existing;
                    break;
                }
            }

            int maxSlots = MaxStallSlots;
            if (targetSlot == null && stallSlots.Count >= maxSlots)
            {
                message = L("market.stock.full",
                    "All {0} stall display slots are full. Withdraw stock or upgrade your shop tier.",
                    maxSlots);
                return false;
            }

            // Remove items (plus cooking quality batches if culinary)
            if (!inv.RemoveItem(itemData, quantity))
            {
                message = L("market.stock.missing", "Could not remove {0} from inventory.", MarketCatalog.GetItemDisplayName(itemData, itemId));
                return false;
            }

            if (isCulinary)
            {
                for (int q = 0; q < quantity; q++)
                {
                    CookingState.ConsumeCarriedBatch(itemId, out var poppedQ, out var poppedF);
                    if (q == 0)
                    {
                        quality = poppedQ;
                        freshness = poppedF;
                    }
                    else
                    {
                        freshness = Mathf.Min(freshness, poppedF);
                    }
                }
                unitPrice = ComputeSuggestedUnitPrice(itemId, region, quality, freshness, pricingTier);
            }

            int day = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.Day : 1;
            if (targetSlot != null)
            {
                targetSlot.quantity = Mathf.Min(99, targetSlot.quantity + quantity);
                targetSlot.unitPrice = unitPrice;
                targetSlot.freshness = Mathf.Min(targetSlot.freshness, freshness);
                targetSlot.regionId = region;
            }
            else
            {
                stallSlots.Add(new ShopStallSlot
                {
                    itemId = itemId,
                    quantity = quantity,
                    unitPrice = unitPrice,
                    pricingTier = pricingTier,
                    culinaryQuality = quality,
                    freshness = freshness,
                    listedDay = day,
                    regionId = region
                });
            }

            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_market_coin", transform.position, 0.16f, 0.85f);
            WorldPersistenceManager.Instance?.MarkDirty();
            PublishOnlineStallIfConnected();
            NotifyMarketChanged();

            message = L("market.stock.listed",
                "Stocked {0} x{1} at {2} coins each ({3}).",
                MarketCatalog.GetItemDisplayName(itemData, itemId), quantity, unitPrice, MarketCatalog.GetPricingTierLabel(pricingTier));
            return true;
        }

        public bool TryAutoStockBestItem(PricingTier pricingTier, out string message, string regionOverride = null)
        {
            var inv = InventoryManager.Instance;
            if (inv == null || inv.Slots.Count == 0)
            {
                message = L("market.stock.nothing_tradable", "Carry produce, fish, dairy, timber, crafts, or fresh cooked food in your satchel first.");
                return false;
            }

            string region = MarketCatalog.NormalizeRegionId(regionOverride ?? ActiveRegionId());
            string bestItemId = null;
            int bestQty = 0;
            int bestPrice = 0;

            for (int i = 0; i < inv.Slots.Count; i++)
            {
                var slot = inv.Slots[i];
                if (slot == null || slot.item == null || slot.count <= 0) continue;
                string id = slot.item.itemId;
                if (MarketCatalog.GetSectorForItem(id) == OccupationSector.General) continue;

                CulinaryQuality q = CulinaryQuality.Home;
                float f = 1f;
                if (CookingContent.IsCookedDish(id) || CookingContent.IsPreparedBase(id))
                {
                    CookingState.PeekBestCarriedBatch(id, out q, out f);
                    if (CookingCatalog.IsSpoiled(f)) continue;
                }

                int price = ComputeSuggestedUnitPrice(id, region, q, f, pricingTier);
                if (price > bestPrice)
                {
                    bestPrice = price;
                    bestItemId = id;
                    bestQty = Mathf.Min(slot.count, 5);
                }
            }

            if (string.IsNullOrEmpty(bestItemId) || bestQty <= 0)
            {
                message = L("market.stock.nothing_tradable", "Carry produce, fish, dairy, timber, crafts, or fresh cooked food in your satchel first.");
                return false;
            }

            return TryListItemFromInventory(bestItemId, bestQty, pricingTier, out message, region);
        }

        public bool TryWithdrawStallSlot(int slotIndex, out string message)
        {
            if (slotIndex < 0 || slotIndex >= stallSlots.Count)
            {
                message = L("market.withdraw.empty", "That stall slot is empty.");
                return false;
            }

            var inv = InventoryManager.Instance;
            var slot = stallSlots[slotIndex];
            if (inv == null || slot == null || slot.quantity <= 0)
            {
                message = L("market.withdraw.empty", "That stall slot is empty.");
                return false;
            }

            var itemData = GameDataCatalog.GetItem(slot.itemId);
            if (itemData == null)
            {
                stallSlots.RemoveAt(slotIndex);
                NotifyMarketChanged();
                message = L("market.withdraw.empty", "Removed invalid listing.");
                return false;
            }

            inv.TryAddItem(itemData, slot.quantity, InventoryManager.ItemGrantSource.Restored, out int returned);
            if (returned <= 0)
            {
                message = L("cooking.inventory_full", "Your satchel cannot hold any more weight or slots.");
                return false;
            }

            if (CookingContent.IsCookedDish(slot.itemId) || CookingContent.IsPreparedBase(slot.itemId))
            {
                CookingState.RecordPreparedOrCookedBatch(slot.itemId, slot.culinaryQuality, returned, slot.freshness);
            }

            slot.quantity -= returned;
            if (slot.quantity <= 0) stallSlots.RemoveAt(slotIndex);

            WorldPersistenceManager.Instance?.MarkDirty();
            PublishOnlineStallIfConnected();
            NotifyMarketChanged();

            message = L("market.withdraw.done", "Withdrew {0} x{1} back into your satchel.", MarketCatalog.GetItemDisplayName(itemData, slot.itemId), returned);
            return true;
        }

        public bool CycleSlotPricingTier(int slotIndex, out string message)
        {
            if (slotIndex < 0 || slotIndex >= stallSlots.Count)
            {
                message = L("market.pricing.no_slot", "Stock an item in your stall first before adjusting prices.");
                return false;
            }

            var slot = stallSlots[slotIndex];
            slot.pricingTier = (PricingTier)(((int)slot.pricingTier + 1) % 3);
            slot.unitPrice = ComputeSuggestedUnitPrice(
                slot.itemId,
                string.IsNullOrEmpty(slot.regionId) ? ActiveRegionId() : slot.regionId,
                slot.culinaryQuality,
                slot.freshness,
                slot.pricingTier);

            WorldPersistenceManager.Instance?.MarkDirty();
            PublishOnlineStallIfConnected();
            NotifyMarketChanged();

            var item = GameDataCatalog.GetItem(slot.itemId);
            string itemName = MarketCatalog.GetItemDisplayName(item, slot.itemId);
            message = L("market.pricing.updated",
                "Set {0} pricing to {1} ({2} coins each).",
                itemName, MarketCatalog.GetPricingTierLabel(slot.pricingTier), slot.unitPrice);
            return true;
        }

        public bool CollectRevenue(out int collectedCoins, out string message)
        {
            collectedCoins = 0;
            if (pendingRevenueCoins <= 0)
            {
                message = L("market.cashbox.empty", "Your stall cashbox is empty. Stock goods and welcome NPC buyers!");
                return false;
            }

            var inv = InventoryManager.Instance;
            if (inv == null)
            {
                message = string.Empty;
                return false;
            }

            collectedCoins = pendingRevenueCoins;
            pendingRevenueCoins = 0;
            inv.AddCurrency(collectedCoins);

            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_market_coin", transform.position, 0.14f, 0.92f);
            WorldPersistenceManager.Instance?.MarkDirty();
            NotifyMarketChanged();

            message = L("market.cashbox.collected",
                "Collected {0} coins from your Santhai stall cashbox!", collectedCoins);
            return true;
        }

        /// <summary>
        /// Fulfills a purchase by a real living-society NPC from the player's Santhai stall using
        /// the NPC's bounded <see cref="WhisperingWilds.NPC.NPCWallet"/>, regional demand, freshness,
        /// and price-fairness checks.
        /// </summary>
        public bool TryFulfillNpcBuyerPurchase(
            string buyerNpcId,
            string buyerDisplayName,
            WhisperingWilds.NPC.NPCWallet buyerWallet,
            string regionId,
            out string boughtItemId,
            out int qtyMoved,
            out int unitPrice,
            out int netCoins)
        {
            boughtItemId = null;
            qtyMoved = 0;
            unitPrice = 0;
            netCoins = 0;

            if (!shopOwned || stallSlots.Count == 0 || buyerWallet == null || buyerWallet.CoinBalance <= 0)
            {
                return false;
            }

            string region = MarketCatalog.NormalizeRegionId(regionId);
            var time = WorldTimeSystem.Instance;
            TamilNaduSeason season = time != null ? time.CurrentSeason : TamilNaduSeason.NortheastMonsoon;
            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            int worldDay = time != null ? time.Day : 15;
            float repFactor = Mathf.Clamp(reputation / 150f, 0f, 0.35f);

            int chosenIndex = -1;
            float bestScore = -1f;

            for (int s = 0; s < stallSlots.Count; s++)
            {
                var slot = stallSlots[s];
                if (slot == null || slot.quantity <= 0 || slot.unitPrice <= 0) continue;
                if (buyerWallet.CoinBalance < slot.unitPrice) continue;

                if ((CookingContent.IsCookedDish(slot.itemId) || CookingContent.IsPreparedBase(slot.itemId)) &&
                    CookingCatalog.IsSpoiled(slot.freshness))
                {
                    continue;
                }

                int fairValue = ComputeSuggestedUnitPrice(slot.itemId, region, slot.culinaryQuality, slot.freshness, PricingTier.Fair);
                float demandMult = MarketCatalog.ComputeRegionalDemandMultiplier(slot.itemId, region, season, weather, worldDay);
                float priceRatio = fairValue > 0 ? (float)slot.unitPrice / fairValue : 1.0f;

                float maxToleratedRatio = 1.22f + repFactor * 0.40f;
                if (priceRatio > maxToleratedRatio) continue;

                float score = demandMult * 1.4f - priceRatio;
                if (slot.pricingTier == PricingTier.Bargain) score += 0.35f;
                else if (slot.pricingTier == PricingTier.Boutique && reputation < 20) score -= 0.25f;

                if (score > bestScore)
                {
                    bestScore = score;
                    chosenIndex = s;
                }
            }

            if (chosenIndex < 0 || bestScore <= 0.10f) return false;

            var chosen = stallSlots[chosenIndex];
            int maxAffordable = chosen.unitPrice > 0 ? (buyerWallet.CoinBalance / chosen.unitPrice) : 0;
            if (maxAffordable <= 0) return false;

            int maxWant = chosen.pricingTier == PricingTier.Bargain ? 3 : 2;
            int qtyToBuy = Mathf.Clamp(Mathf.Min(chosen.quantity, Mathf.Min(maxWant, maxAffordable)), 1, chosen.quantity);

            var offer = new WhisperingWilds.NPC.TradeOffer(chosen.itemId, qtyToBuy, chosen.unitPrice);
            var buyRes = buyerWallet.Buy(offer);
            if (!buyRes.success) return false;

            int gross = offer.Total;
            float taxRate = MarketCatalog.GetMarketTaxRate(shopTier);
            int tax = Mathf.RoundToInt(gross * taxRate);
            int net = Mathf.Max(1, gross - tax);

            boughtItemId = chosen.itemId;
            qtyMoved = qtyToBuy;
            unitPrice = chosen.unitPrice;
            netCoins = net;

            chosen.quantity -= qtyToBuy;
            pendingRevenueCoins += net;
            lifetimeSalesCount += qtyToBuy;
            lifetimeRevenueCoins += net;
            dailyTransactionCount++;

            int repGain = chosen.pricingTier == PricingTier.Bargain
                ? 2 * qtyToBuy
                : (chosen.pricingTier == PricingTier.Fair ? qtyToBuy : Mathf.Max(1, qtyToBuy / 2));
            reputation += repGain;

            var itemData = GameDataCatalog.GetItem(chosen.itemId);
            string itemName = MarketCatalog.GetItemDisplayName(itemData, chosen.itemId);
            string label = string.IsNullOrWhiteSpace(buyerDisplayName) ? buyerNpcId : buyerDisplayName;

            RecordCustomerLog($"{label}: {itemName} x{qtyToBuy} (+{net}c)");
            OnNpcCustomerBought?.Invoke(label, chosen.itemId, qtyToBuy, net);

            if (chosen.quantity <= 0)
            {
                stallSlots.RemoveAt(chosenIndex);
            }

            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_market_coin", transform.position, 0.2f, 0.85f);
            WorldPersistenceManager.Instance?.MarkDirty();
            PublishOnlineStallIfConnected();
            NotifyMarketChanged();
            return true;
        }

        /// <summary>
        /// Simulates realistic NPC shoppers browsing and buying from player stall slots based on
        /// region demand, pricing fairness, freshness, shop tier footfall, and market hours.
        /// Prioritizes live <see cref="WhisperingWilds.NPC.NPCSocietyManager"/> shoppers before
        /// falling back to passing district footfall.
        /// </summary>
        public int SimulateCustomerWave(string regionId, int buyerCount, int hourOfDay = 10)
        {
            if (!shopOwned || stallSlots.Count == 0 || buyerCount <= 0) return 0;

            string region = MarketCatalog.NormalizeRegionId(regionId);
            var time = WorldTimeSystem.Instance;
            TamilNaduSeason season = time != null ? time.CurrentSeason : TamilNaduSeason.NortheastMonsoon;
            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            int worldDay = time != null ? time.Day : 15;

            float peakBonus = (hourOfDay >= 7 && hourOfDay <= 11) || (hourOfDay >= 16 && hourOfDay <= 20) ? 1.25f : 0.90f;
            float weatherFootfall = weather == WeatherType.Thunderstorm || weather == WeatherType.HeavyRain
                ? 0.65f
                : (weather == WeatherType.LightRain ? 0.85f : 1.0f);
            float tierFootfall = MarketCatalog.GetFootfallMultiplier(shopTier);
            float repFactor = Mathf.Clamp(reputation / 150f, 0f, 0.35f);
            float socialBoost = WhisperingWilds.NPC.NPCSocialManager.Instance != null
                ? WhisperingWilds.NPC.NPCSocialManager.Instance.GetRegionBuyerBoostFactor(region)
                : 1.0f;

            float overallAppetite = Mathf.Clamp(peakBonus * weatherFootfall * tierFootfall * socialBoost * (1f + repFactor), 0.3f, 2.8f);
            int effectiveBuyers = buyerCount + (socialBoost >= 1.12f ? 1 : 0);
            int totalSoldUnits = 0;
            int remainingBuyerSlots = effectiveBuyers;

            var society = WhisperingWilds.NPC.NPCSocietyManager.Instance;
            if (society != null && society.Agents.Count > 0)
            {
                bool tamil = LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil;
                var candidateList = new List<WhisperingWilds.NPC.NPCSocietyManager.NPCSocietyAgentState>(society.Agents.Values);
                for (int c = 0; c < candidateList.Count && remainingBuyerSlots > 0 && stallSlots.Count > 0; c++)
                {
                    var agent = candidateList[c];
                    if (agent == null || agent.Wallet == null || agent.currentActivity == WhisperingWilds.NPC.NPCState.Sleeping) continue;
                    if (!string.Equals(agent.regionId, region, StringComparison.OrdinalIgnoreCase)) continue;

                    var profile = WhisperingWilds.NPC.NPCSocialCatalog.GetProfile(agent.npcId);
                    string buyerDisplay = profile != null
                        ? (tamil && !string.IsNullOrEmpty(profile.displayNameTa) ? profile.displayNameTa : profile.displayNameEn)
                        : agent.npcId;

                    if (TryFulfillNpcBuyerPurchase(
                        agent.npcId,
                        buyerDisplay,
                        agent.Wallet,
                        region,
                        out string itemId,
                        out int moved,
                        out int price,
                        out _))
                    {
                        totalSoldUnits += moved;
                        remainingBuyerSlots--;
                        string txId = $"wave_{worldDay}_{hourOfDay}_{agent.npcId}_{itemId}_{lifetimeSalesCount}";
                        society.TryRecordOrApplyTransaction(
                            txId, agent.npcId, "player_stall", itemId, moved, price, region,
                            "santhai_stall_purchase", out _, walletsAlreadyAdjusted: true);
                    }
                }
            }

            for (int b = 0; b < remainingBuyerSlots && stallSlots.Count > 0; b++)
            {
                // Pick the highest-attractiveness slot
                int chosenIndex = -1;
                float bestScore = -1f;

                for (int s = 0; s < stallSlots.Count; s++)
                {
                    var slot = stallSlots[s];
                    if (slot == null || slot.quantity <= 0 || slot.unitPrice <= 0) continue;

                    if ((CookingContent.IsCookedDish(slot.itemId) || CookingContent.IsPreparedBase(slot.itemId)) &&
                        CookingCatalog.IsSpoiled(slot.freshness))
                    {
                        continue; // NPCs refuse spoiled dishes
                    }

                    int fairValue = ComputeSuggestedUnitPrice(slot.itemId, region, slot.culinaryQuality, slot.freshness, PricingTier.Fair);
                    float demandMult = MarketCatalog.ComputeRegionalDemandMultiplier(slot.itemId, region, season, weather, worldDay);
                    float priceRatio = fairValue > 0 ? (float)slot.unitPrice / fairValue : 1.0f;

                    float maxToleratedRatio = 1.22f + repFactor * 0.40f;
                    if (priceRatio > maxToleratedRatio) continue; // Overpriced!

                    float score = (demandMult * 1.4f - priceRatio) * overallAppetite;
                    if (slot.pricingTier == PricingTier.Bargain) score += 0.35f;
                    else if (slot.pricingTier == PricingTier.Boutique && reputation < 20) score -= 0.25f;

                    if (score > bestScore)
                    {
                        bestScore = score;
                        chosenIndex = s;
                    }
                }

                if (chosenIndex < 0 || bestScore <= 0.15f) continue;

                var chosen = stallSlots[chosenIndex];
                int maxWant = chosen.pricingTier == PricingTier.Bargain ? 3 : 2;
                int qtyToBuy = Mathf.Clamp(Mathf.Min(chosen.quantity, maxWant), 1, chosen.quantity);

                int gross = chosen.unitPrice * qtyToBuy;
                float taxRate = MarketCatalog.GetMarketTaxRate(shopTier);
                int tax = Mathf.RoundToInt(gross * taxRate);
                int net = Mathf.Max(1, gross - tax);

                chosen.quantity -= qtyToBuy;
                pendingRevenueCoins += net;
                lifetimeSalesCount += qtyToBuy;
                lifetimeRevenueCoins += net;
                dailyTransactionCount++;

                int repGain = chosen.pricingTier == PricingTier.Bargain
                    ? 2 * qtyToBuy
                    : (chosen.pricingTier == PricingTier.Fair ? qtyToBuy : Mathf.Max(1, qtyToBuy / 2));
                reputation += repGain;
                totalSoldUnits += qtyToBuy;

                int idx = Mathf.Abs((worldDay * 7 + hourOfDay + lifetimeSalesCount) % NpcCustomerNamesEn.Length);
                bool tamil = LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil;
                string custName = tamil ? NpcCustomerNamesTa[idx] : NpcCustomerNamesEn[idx];
                var itemData = GameDataCatalog.GetItem(chosen.itemId);
                string itemName = MarketCatalog.GetItemDisplayName(itemData, chosen.itemId);

                RecordCustomerLog($"{custName}: {itemName} x{qtyToBuy} (+{net}c)");
                OnNpcCustomerBought?.Invoke(custName, chosen.itemId, qtyToBuy, net);

                if (chosen.quantity <= 0)
                {
                    stallSlots.RemoveAt(chosenIndex);
                }
            }

            if (totalSoldUnits > 0)
            {
                WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_market_coin", transform.position, 0.25f, 0.85f);
                WorldPersistenceManager.Instance?.MarkDirty();
                PublishOnlineStallIfConnected();
                NotifyMarketChanged();
            }

            return totalSoldUnits;
        }

        public bool IsOrderFulfilled(string orderId) =>
            !string.IsNullOrEmpty(orderId) && fulfilledOrders.Contains(orderId);

        public bool CanFulfillWholesaleOrder(string orderId, out int totalPayout, out string missingReason)
        {
            totalPayout = 0;
            missingReason = string.Empty;

            var order = MarketCatalog.GetWholesaleOrder(orderId);
            if (order == null)
            {
                missingReason = L("market.order.unknown", "Wholesale order does not exist.");
                return false;
            }

            if (IsOrderFulfilled(orderId))
            {
                missingReason = L("market.order.already_done", "This regional guild order is already completed today.");
                return false;
            }

            var inv = InventoryManager.Instance;
            if (inv == null)
            {
                missingReason = "Inventory unavailable.";
                return false;
            }

            int baseSum = 0;
            var time = WorldTimeSystem.Instance;
            TamilNaduSeason season = time != null ? time.CurrentSeason : TamilNaduSeason.NortheastMonsoon;
            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            int day = time != null ? time.Day : 15;

            for (int i = 0; i < order.requirements.Length; i++)
            {
                var req = order.requirements[i];
                int held = inv.GetItemCountById(req.itemId);
                var item = GameDataCatalog.GetItem(req.itemId);
                string itemName = MarketCatalog.GetItemDisplayName(item, req.itemId);

                if (held < req.count)
                {
                    missingReason = L("market.order.missing_item",
                        "Need {0} ({1}/{2}) for {3}.",
                        itemName, held, req.count,
                        LocalizationManager.Instance?.CurrentLanguage == Language.Tamil ? order.titleTa : order.titleEn);
                    return false;
                }

                if (CookingContent.IsCookedDish(req.itemId) || CookingContent.IsPreparedBase(req.itemId))
                {
                    CookingState.PeekBestCarriedBatch(req.itemId, out _, out float freshness);
                    if (CookingCatalog.IsSpoiled(freshness))
                    {
                        missingReason = L("market.order.spoiled",
                            "Guild inspectors refuse spoiled {0}. Cook a fresh batch!", itemName);
                        return false;
                    }
                }

                int unitVal = MarketCatalog.ComputeDynamicMarketUnitPrice(
                    req.itemId, order.regionId, season, weather, day, CulinaryQuality.Home, 1.0f, PricingTier.Fair);
                baseSum += unitVal * req.count;
            }

            totalPayout = Mathf.Max(20, Mathf.RoundToInt(baseSum * order.payoutMultiplier));
            return true;
        }

        public bool TryFulfillWholesaleOrder(string orderId, out string message)
        {
            if (!CanFulfillWholesaleOrder(orderId, out int totalPayout, out string missingReason))
            {
                message = missingReason;
                return false;
            }

            var order = MarketCatalog.GetWholesaleOrder(orderId);
            var inv = InventoryManager.Instance;
            if (order == null || inv == null)
            {
                message = string.Empty;
                return false;
            }

            // Deduct all required items cleanly
            for (int i = 0; i < order.requirements.Length; i++)
            {
                var req = order.requirements[i];
                var item = GameDataCatalog.GetItem(req.itemId);
                if (item == null || !inv.RemoveItem(item, req.count))
                {
                    message = L("market.order.missing_item", "Missing {0}.", req.itemId);
                    return false;
                }

                if (CookingContent.IsCookedDish(req.itemId) || CookingContent.IsPreparedBase(req.itemId))
                {
                    for (int k = 0; k < req.count; k++) CookingState.ConsumeCarriedBatch(req.itemId, out _, out _);
                }
            }

            if (!shopOwned) ClaimStarterShop(order.regionId, out _);

            inv.AddCurrency(totalPayout);
            fulfilledOrders.Add(order.orderId);
            reputation += order.reputationReward;
            lifetimeSalesCount += order.requirements.Length;
            lifetimeRevenueCoins += totalPayout;
            dailyTransactionCount++;

            string title = LocalizationManager.Instance?.CurrentLanguage == Language.Tamil ? order.titleTa : order.titleEn;
            RecordCustomerLog($"Guild [{title}]: +{totalPayout}c (+{order.reputationReward} rep)");

            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_market_coin", transform.position, 0.14f, 0.92f);
            WorldPersistenceManager.Instance?.MarkDirty();
            NotifyMarketChanged();

            message = L("market.order.fulfilled",
                "Fulfilled '{0}' wholesale contract for {1} coins & +{2} Santhai Reputation!",
                title, totalPayout, order.reputationReward);
            return true;
        }

        public void RefreshDailyWholesaleOrders()
        {
            fulfilledOrders.Clear();
            activeOrderIds.Clear();
            var all = MarketCatalog.GetAllWholesaleOrders();
            for (int i = 0; i < all.Count; i++)
            {
                activeOrderIds.Add(all[i].orderId);
            }
            WorldPersistenceManager.Instance?.MarkDirty();
            NotifyMarketChanged();
        }

        public void HandleRemotePlayerStallPurchase(string itemId, int quantity, int totalCoins, string buyerName)
        {
            if (string.IsNullOrEmpty(itemId) || quantity <= 0 || totalCoins <= 0) return;

            for (int i = 0; i < stallSlots.Count; i++)
            {
                var slot = stallSlots[i];
                if (!string.Equals(slot.itemId, itemId, StringComparison.OrdinalIgnoreCase)) continue;

                int deducted = Mathf.Min(slot.quantity, quantity);
                slot.quantity -= deducted;
                if (slot.quantity <= 0) stallSlots.RemoveAt(i);
                break;
            }

            pendingRevenueCoins += totalCoins;
            lifetimeSalesCount += quantity;
            lifetimeRevenueCoins += totalCoins;
            reputation += Mathf.Max(1, quantity);

            RecordCustomerLog($"Online {buyerName}: {itemId} x{quantity} (+{totalCoins}c)");
            WorldPersistenceManager.Instance?.MarkDirty();
            NotifyMarketChanged();
        }

        public int ComputeSuggestedUnitPrice(
            string itemId,
            string regionId,
            CulinaryQuality quality = CulinaryQuality.Home,
            float freshness = 1.0f,
            PricingTier tier = PricingTier.Fair)
        {
            var time = WorldTimeSystem.Instance;
            TamilNaduSeason season = time != null ? time.CurrentSeason : TamilNaduSeason.NortheastMonsoon;
            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            int day = time != null ? time.Day : 15;
            return MarketCatalog.ComputeDynamicMarketUnitPrice(itemId, regionId, season, weather, day, quality, freshness, tier);
        }

        public List<DemandQuote> GetActiveRegionPeakDemand(int maxCount = 3)
        {
            var time = WorldTimeSystem.Instance;
            return MarketCatalog.GetTopDemandItems(
                ActiveRegionId(),
                time != null ? time.CurrentSeason : TamilNaduSeason.NortheastMonsoon,
                WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear,
                time != null ? time.Day : 15,
                maxCount);
        }

        public void CaptureToWorldState(WorldStateData data)
        {
            if (data == null) return;
            var saved = data.playerShop ?? new SavedPlayerShopState();
            saved.shopOwned = shopOwned;
            saved.shopName = shopName ?? "Santhai Stall";
            saved.shopTier = (int)shopTier;
            saved.reputation = reputation;
            saved.pendingRevenueCoins = pendingRevenueCoins;
            saved.lifetimeSalesCount = lifetimeSalesCount;
            saved.lifetimeRevenueCoins = lifetimeRevenueCoins;
            saved.dailyTransactionCount = dailyTransactionCount;

            saved.stallSlots.Clear();
            for (int i = 0; i < stallSlots.Count; i++)
            {
                var slot = stallSlots[i];
                if (slot == null || string.IsNullOrEmpty(slot.itemId) || slot.quantity <= 0) continue;
                saved.stallSlots.Add(new SavedPlayerShopSlot
                {
                    itemId = slot.itemId,
                    quantity = slot.quantity,
                    unitPrice = slot.unitPrice,
                    pricingTier = (int)slot.pricingTier,
                    culinaryQuality = (int)slot.culinaryQuality,
                    freshness = slot.freshness,
                    listedDay = slot.listedDay,
                    regionId = slot.regionId
                });
            }

            saved.fulfilledOrderIds.Clear();
            foreach (string id in fulfilledOrders) saved.fulfilledOrderIds.Add(id);

            saved.activeOrderIds.Clear();
            for (int i = 0; i < activeOrderIds.Count; i++) saved.activeOrderIds.Add(activeOrderIds[i]);

            saved.recentCustomerLogs.Clear();
            for (int i = 0; i < recentCustomerLogs.Count; i++) saved.recentCustomerLogs.Add(recentCustomerLogs[i]);

            data.playerShop = saved;
        }

        public void RestoreFromWorldState(WorldStateData data)
        {
            stallSlots.Clear();
            fulfilledOrders.Clear();
            activeOrderIds.Clear();
            recentCustomerLogs.Clear();

            if (data == null || data.playerShop == null || data.schemaVersion < 9)
            {
                shopOwned = false;
                shopName = "Santhai Trader Stall";
                shopTier = ShopTier.StreetBasket;
                reputation = 0;
                pendingRevenueCoins = 0;
                lifetimeSalesCount = 0;
                lifetimeRevenueCoins = 0;
                dailyTransactionCount = 0;
                EnsureDefaultOrdersPopulated();
                NotifyMarketChanged();
                return;
            }

            var saved = data.playerShop;
            shopOwned = saved.shopOwned;
            shopName = string.IsNullOrWhiteSpace(saved.shopName) ? "Santhai Trader Stall" : saved.shopName;
            shopTier = Enum.IsDefined(typeof(ShopTier), saved.shopTier) ? (ShopTier)saved.shopTier : ShopTier.StreetBasket;
            reputation = Mathf.Max(0, saved.reputation);
            pendingRevenueCoins = Mathf.Max(0, saved.pendingRevenueCoins);
            lifetimeSalesCount = Mathf.Max(0, saved.lifetimeSalesCount);
            lifetimeRevenueCoins = Mathf.Max(0, saved.lifetimeRevenueCoins);
            dailyTransactionCount = Mathf.Max(0, saved.dailyTransactionCount);

            if (saved.stallSlots != null)
            {
                for (int i = 0; i < saved.stallSlots.Count; i++)
                {
                    var s = saved.stallSlots[i];
                    if (s == null || string.IsNullOrEmpty(s.itemId) || s.quantity <= 0) continue;
                    stallSlots.Add(new ShopStallSlot
                    {
                        itemId = s.itemId,
                        quantity = Mathf.Clamp(s.quantity, 1, 99),
                        unitPrice = Mathf.Max(1, s.unitPrice),
                        pricingTier = Enum.IsDefined(typeof(PricingTier), s.pricingTier) ? (PricingTier)s.pricingTier : PricingTier.Fair,
                        culinaryQuality = Enum.IsDefined(typeof(CulinaryQuality), s.culinaryQuality) ? (CulinaryQuality)s.culinaryQuality : CulinaryQuality.Home,
                        freshness = Mathf.Clamp01(s.freshness),
                        listedDay = Mathf.Max(0, s.listedDay),
                        regionId = MarketCatalog.NormalizeRegionId(s.regionId)
                    });
                }
            }

            if (saved.fulfilledOrderIds != null)
            {
                for (int i = 0; i < saved.fulfilledOrderIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(saved.fulfilledOrderIds[i])) fulfilledOrders.Add(saved.fulfilledOrderIds[i]);
                }
            }

            if (saved.activeOrderIds != null)
            {
                for (int i = 0; i < saved.activeOrderIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(saved.activeOrderIds[i])) activeOrderIds.Add(saved.activeOrderIds[i]);
                }
            }

            if (saved.recentCustomerLogs != null)
            {
                for (int i = 0; i < saved.recentCustomerLogs.Count && i < 8; i++)
                {
                    if (!string.IsNullOrEmpty(saved.recentCustomerLogs[i])) recentCustomerLogs.Add(saved.recentCustomerLogs[i]);
                }
            }

            EnsureDefaultOrdersPopulated();
            NotifyMarketChanged();
        }

        public void ResetForTests()
        {
            stallSlots.Clear();
            fulfilledOrders.Clear();
            activeOrderIds.Clear();
            recentCustomerLogs.Clear();
            shopOwned = false;
            shopName = "Santhai Trader Stall";
            shopTier = ShopTier.StreetBasket;
            reputation = 0;
            pendingRevenueCoins = 0;
            lifetimeSalesCount = 0;
            lifetimeRevenueCoins = 0;
            dailyTransactionCount = 0;
            EnsureDefaultOrdersPopulated();
            NotifyMarketChanged();
        }

        private void EnsureDefaultOrdersPopulated()
        {
            if (activeOrderIds.Count > 0) return;
            var all = MarketCatalog.GetAllWholesaleOrders();
            for (int i = 0; i < all.Count; i++) activeOrderIds.Add(all[i].orderId);
        }

        private void RecordCustomerLog(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            recentCustomerLogs.Insert(0, line);
            if (recentCustomerLogs.Count > 8) recentCustomerLogs.RemoveRange(8, recentCustomerLogs.Count - 8);
        }

        private void PublishOnlineStallIfConnected()
        {
            if (PlayerTradeManager.Instance != null)
            {
                PlayerTradeManager.Instance.PublishCurrentShopToRoom();
            }
        }

        private static void NotifyMarketChanged() => OnMarketStateChanged?.Invoke();

        private static string ActiveRegionId()
        {
            return RegionalSceneManager.Instance != null
                ? MarketCatalog.NormalizeRegionId(RegionalSceneManager.Instance.ActiveRegionId)
                : "chennai";
        }

        public static string L(string key, string fallback, params object[] args)
        {
            string template = fallback;
            if (LocalizationManager.Instance != null && LocalizationDatabase.Has(key))
            {
                template = LocalizationManager.Instance.Get(key);
            }
            if (args == null || args.Length == 0) return template;
            try { return string.Format(template, args); }
            catch { return fallback; }
        }
    }
}
