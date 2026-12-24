using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Online;
using WhisperingWilds.Persistence;
using WhisperingWilds.Vegetation;
using WhisperingWilds.World;

namespace WhisperingWilds.Tests.Editor
{
    public class EconomyPhase3Tests
    {
        private GameObject testRoot;
        private WorldTimeSystem worldTime;
        private WeatherSystem weather;
        private VegetationManager vegetation;
        private InventoryManager inventory;
        private WorldPersistenceManager worldPersistence;
        private LocalizationManager localization;
        private MarketEconomyManager market;
        private PlayerTradeManager playerTrade;
        private string tempDir;
        private string tempWorldFile;

        [SetUp]
        public void SetUp()
        {
            CookingState.ResetForTests();
            ArtisanState.ResetForTests();
            GameplayContentRegistry.EnsureAllInitialized();

            tempDir = Path.Combine(Path.GetTempPath(), "ww_phase3_tests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            tempWorldFile = Path.Combine(tempDir, "world_state_p3.json");
            WorldPersistenceManager.WorldSaveFilePathOverride = tempWorldFile;

            testRoot = new GameObject("Phase3TestHarness");
            worldTime = testRoot.AddComponent<WorldTimeSystem>();
            weather = testRoot.AddComponent<WeatherSystem>();
            vegetation = testRoot.AddComponent<VegetationManager>();
            inventory = testRoot.AddComponent<InventoryManager>();
            worldPersistence = testRoot.AddComponent<WorldPersistenceManager>();
            localization = testRoot.AddComponent<LocalizationManager>();
            market = testRoot.AddComponent<MarketEconomyManager>();
            playerTrade = testRoot.AddComponent<PlayerTradeManager>();

            ForceSingleton(worldTime);
            ForceSingleton(weather);
            ForceSingleton(vegetation);
            ForceSingleton(inventory);
            ForceSingleton(worldPersistence);
            ForceSingleton(localization);
            ForceSingleton(market);
            ForceSingleton(playerTrade);

            market.ResetForTests();
            worldTime.SetCalendarAndClock(2026, 10, 15, 9.0f);
            weather.ApplyPersistedWeather(WeatherType.Clear);
            inventory.RestoreFromSave(null, 500);
        }

        [TearDown]
        public void TearDown()
        {
            WorldPersistenceManager.WorldSaveFilePathOverride = null;
            if (testRoot != null) Object.DestroyImmediate(testRoot);

            ForceSingleton<WorldTimeSystem>(null);
            ForceSingleton<WeatherSystem>(null);
            ForceSingleton<VegetationManager>(null);
            ForceSingleton<InventoryManager>(null);
            ForceSingleton<WorldPersistenceManager>(null);
            ForceSingleton<LocalizationManager>(null);
            ForceSingleton<MarketEconomyManager>(null);
            ForceSingleton<PlayerTradeManager>(null);

            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
            CookingState.ResetForTests();
        }

        private static void ForceSingleton<T>(T instance) where T : Component
        {
            PropertyInfo prop = typeof(T).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
            MethodInfo setter = prop?.GetSetMethod(true);
            setter?.Invoke(null, new object[] { instance });
        }

        [Test]
        public void MarketCatalog_CoversAllOccupations_AndComputesDynamicDemandCurves()
        {
            Assert.AreEqual(OccupationSector.Farmer, MarketCatalog.GetSectorForItem(FarmContent.ProduceRice));
            Assert.AreEqual(OccupationSector.Woodcutter, MarketCatalog.GetSectorForItem(WoodcutterContent.TimberTeakPlank));
            Assert.AreEqual(OccupationSector.Fisherman, MarketCatalog.GetSectorForItem(FishermanContent.FishTigerPrawn));
            Assert.AreEqual(OccupationSector.Livestock, MarketCatalog.GetSectorForItem(LivestockContent.GoldenGhee));
            Assert.AreEqual(OccupationSector.Artisan, MarketCatalog.GetSectorForItem(ArtisanContent.AthangudiFloralTile));
            Assert.AreEqual(OccupationSector.Cooking, MarketCatalog.GetSectorForItem(CookingContent.DishIdliSambar));

            // Coastal seafood fetches much higher demand inland in Nilgiris than abundant estuary Pichavaram
            float fishNilgiris = MarketCatalog.ComputeRegionalDemandMultiplier(
                FishermanContent.FishTigerPrawn, "nilgiris", TamilNaduSeason.NortheastMonsoon, WeatherType.Clear, 15);
            float fishPichavaram = MarketCatalog.ComputeRegionalDemandMultiplier(
                FishermanContent.FishTigerPrawn, "pichavaram", TamilNaduSeason.NortheastMonsoon, WeatherType.Clear, 15);
            Assert.Greater(fishNilgiris, fishPichavaram + 0.25f);

            // Monsoon heavy rain raises masala chai & firewood value
            float chaiRain = MarketCatalog.ComputeRegionalDemandMultiplier(
                CookingContent.DishMasalaChai, "nilgiris", TamilNaduSeason.NortheastMonsoon, WeatherType.HeavyRain, 15);
            float chaiClear = MarketCatalog.ComputeRegionalDemandMultiplier(
                CookingContent.DishMasalaChai, "nilgiris", TamilNaduSeason.NortheastMonsoon, WeatherType.Clear, 15);
            Assert.Greater(chaiRain, chaiClear);

            // Spoiled dishes have 0 market price
            int spoiledPrice = MarketCatalog.ComputeDynamicMarketUnitPrice(
                CookingContent.DishIdliSambar, "chennai", TamilNaduSeason.Summer, WeatherType.Clear, 15,
                CulinaryQuality.Masterwork, 0.01f, PricingTier.Fair);
            Assert.AreEqual(0, spoiledPrice);
        }

        [Test]
        public void PlayerSanthaiStall_StockingPricingTiersProgressionAndWithdrawWork()
        {
            Assert.IsFalse(market.ShopOwned);
            Assert.IsTrue(market.ClaimStarterShop("thanjavur", out _));
            Assert.IsTrue(market.ShopOwned);
            Assert.AreEqual(ShopTier.StreetBasket, market.CurrentTier);
            Assert.AreEqual(3, market.MaxStallSlots);

            // Reject spoiled food (CookingCatalog.IsSpoiled <= 0.02f)
            inventory.AddItem(GameDataCatalog.GetItem(CookingContent.DishIdliSambar), 2, InventoryManager.ItemGrantSource.Crafted);
            CookingState.RecordPreparedOrCookedBatch(CookingContent.DishIdliSambar, CulinaryQuality.Home, 2, 0.01f);
            Assert.IsFalse(market.TryListItemFromInventory(CookingContent.DishIdliSambar, 1, PricingTier.Fair, out _));

            // Stock fresh dish + rice
            CookingState.ResetForTests();
            CookingState.RecordPreparedOrCookedBatch(CookingContent.DishIdliSambar, CulinaryQuality.Masterwork, 2, 1.0f);
            inventory.AddItem(GameDataCatalog.GetItem(FarmContent.ProduceRice), 6, InventoryManager.ItemGrantSource.Collected);

            Assert.IsTrue(market.TryListItemFromInventory(CookingContent.DishIdliSambar, 1, PricingTier.Fair, out _, "chennai"));
            Assert.IsTrue(market.TryListItemFromInventory(FarmContent.ProduceRice, 4, PricingTier.Bargain, out _, "chennai"));
            Assert.AreEqual(2, market.StallSlots.Count);
            Assert.AreEqual(2, inventory.GetItemCountById(FarmContent.ProduceRice));

            int fairPrice = market.StallSlots[0].unitPrice;
            Assert.IsTrue(market.CycleSlotPricingTier(0, out _)); // Fair -> Boutique
            Assert.AreEqual(PricingTier.Boutique, market.StallSlots[0].pricingTier);
            Assert.Greater(market.StallSlots[0].unitPrice, fairPrice);

            // Withdraw returns rice back to satchel
            Assert.IsTrue(market.TryWithdrawStallSlot(1, out _));
            Assert.AreEqual(6, inventory.GetItemCountById(FarmContent.ProduceRice));
            Assert.AreEqual(1, market.StallSlots.Count);

            // Upgrade requires 25 Reputation first
            Assert.IsFalse(market.TryUpgradeShopTier(out _));
        }

        [Test]
        public void NpcCustomerWave_PurchasesStockPaysCashbox_AndAdvancesShopTierUpgrade()
        {
            Assert.IsTrue(market.ClaimStarterShop("chennai", out _));
            inventory.AddItem(GameDataCatalog.GetItem(ArtisanContent.MalliGarland), 10, InventoryManager.ItemGrantSource.Crafted);
            inventory.AddItem(GameDataCatalog.GetItem(CookingContent.DishMasalaChai), 10, InventoryManager.ItemGrantSource.Crafted);
            CookingState.RecordPreparedOrCookedBatch(CookingContent.DishMasalaChai, CulinaryQuality.Masterwork, 10, 1.0f);

            Assert.IsTrue(market.TryListItemFromInventory(ArtisanContent.MalliGarland, 10, PricingTier.Bargain, out _, "chennai"));
            Assert.IsTrue(market.TryListItemFromInventory(CookingContent.DishMasalaChai, 10, PricingTier.Bargain, out _, "chennai"));

            int sold = market.SimulateCustomerWave("chennai", buyerCount: 14, hourOfDay: 9);
            Assert.Greater(sold, 5, "Morning NPC shoppers should purchase multiple bargain goods.");
            Assert.Greater(market.PendingRevenueCoins, 0);
            Assert.GreaterOrEqual(market.Reputation, 25, "Bargain sales should earn >= 25 Santhai Reputation.");
            Assert.Greater(market.RecentCustomerLogs.Count, 0);

            int beforeCoins = inventory.Currency;
            Assert.IsTrue(market.CollectRevenue(out int collected, out _));
            Assert.Greater(collected, 0);
            Assert.AreEqual(0, market.PendingRevenueCoins);
            Assert.AreEqual(beforeCoins + collected, inventory.Currency);

            // Now upgrade from StreetBasket -> VillageStall (costs 180c, requires 25 rep)
            Assert.IsTrue(market.TryUpgradeShopTier(out _));
            Assert.AreEqual(ShopTier.VillageStall, market.CurrentTier);
            Assert.AreEqual(5, market.MaxStallSlots);
        }

        [Test]
        public void WholesaleContracts_ValidateMultiOccupationSupplies_AndPreventSameDayDoubleDelivery()
        {
            const string orderId = "order_thanjavur_temple";
            Assert.IsFalse(market.CanFulfillWholesaleOrder(orderId, out _, out _));

            inventory.AddItem(GameDataCatalog.GetItem(CookingContent.DishThanjavurMeal), 2, InventoryManager.ItemGrantSource.Crafted);
            CookingState.RecordPreparedOrCookedBatch(CookingContent.DishThanjavurMeal, CulinaryQuality.Home, 2, 1.0f);
            inventory.AddItem(GameDataCatalog.GetItem(ArtisanContent.MalliGarland), 2, InventoryManager.ItemGrantSource.Crafted);
            inventory.AddItem(GameDataCatalog.GetItem(LivestockContent.GoldenGhee), 2, InventoryManager.ItemGrantSource.Crafted);

            Assert.IsTrue(market.CanFulfillWholesaleOrder(orderId, out int quote, out _));
            Assert.Greater(quote, 50);

            int coinsBefore = inventory.Currency;
            Assert.IsTrue(market.TryFulfillWholesaleOrder(orderId, out _));
            Assert.AreEqual(coinsBefore + quote, inventory.Currency);
            Assert.AreEqual(0, inventory.GetItemCountById(CookingContent.DishThanjavurMeal));
            Assert.AreEqual(0, inventory.GetItemCountById(ArtisanContent.MalliGarland));
            Assert.AreEqual(0, inventory.GetItemCountById(LivestockContent.GoldenGhee));
            Assert.GreaterOrEqual(market.Reputation, 24);
            Assert.IsTrue(market.IsOrderFulfilled(orderId));

            // Same-day replay blocked until daily reset
            Assert.IsFalse(market.TryFulfillWholesaleOrder(orderId, out _));
            market.RefreshDailyWholesaleOrders();
            Assert.IsFalse(market.IsOrderFulfilled(orderId));
        }

        [Test]
        public void PlayerTradeManager_AtomicSwap_ValidatesAndRollsBackWithoutDuplication()
        {
            inventory.AddItem(GameDataCatalog.GetItem(FishermanContent.CuredPrawns), 3, InventoryManager.ItemGrantSource.Crafted);

            var outItems = new List<TradeOfferLine> { new TradeOfferLine { itemId = FishermanContent.CuredPrawns, quantity = 2 } };
            var inItems = new List<TradeOfferLine> { new TradeOfferLine { itemId = WoodcutterContent.TimberTeakPlank, quantity = 2 } };

            // Valid atomic barter + coin swap
            Assert.IsTrue(playerTrade.TryApplyAtomicSwap(outItems, 50, inItems, 120, out _));
            Assert.AreEqual(1, inventory.GetItemCountById(FishermanContent.CuredPrawns));
            Assert.AreEqual(2, inventory.GetItemCountById(WoodcutterContent.TimberTeakPlank));
            Assert.AreEqual(570, inventory.Currency);

            // Failure (trying to send 5000 coins) leaves inventory and coins untouched
            var failItems = new List<TradeOfferLine> { new TradeOfferLine { itemId = WoodcutterContent.TimberTeakPlank, quantity = 2 } };
            Assert.IsFalse(playerTrade.TryApplyAtomicSwap(failItems, 5000, outItems, 10, out _));
            Assert.AreEqual(2, inventory.GetItemCountById(WoodcutterContent.TimberTeakPlank));
            Assert.AreEqual(570, inventory.Currency);
        }

        [Test]
        public void WorldPersistence_SchemaV9RoundTrip_AndV8BackwardsCompatibility()
        {
            market.ClaimStarterShop("chennai", out _);
            inventory.AddItem(GameDataCatalog.GetItem(FarmContent.ProduceRice), 5, InventoryManager.ItemGrantSource.Collected);
            market.TryListItemFromInventory(FarmContent.ProduceRice, 3, PricingTier.Fair, out _, "chennai");
            market.SimulateCustomerWave("chennai", 2, 10);

            int repSaved = market.Reputation;
            int revSaved = market.PendingRevenueCoins;
            int qtySaved = market.StallSlots.Count > 0 ? market.StallSlots[0].quantity : 0;

            worldPersistence.SaveWorldState();
            Assert.IsTrue(File.Exists(tempWorldFile));

            // Clear live state & reload from v9 snapshot
            market.ResetForTests();
            Assert.IsFalse(market.ShopOwned);

            worldPersistence.LoadAndApplyWorldState();
            Assert.IsTrue(worldPersistence.HasLoadedWorldState);
            Assert.IsTrue(market.ShopOwned);
            Assert.AreEqual(repSaved, market.Reputation);
            Assert.AreEqual(revSaved, market.PendingRevenueCoins);
            Assert.AreEqual(qtySaved, market.StallSlots.Count > 0 ? market.StallSlots[0].quantity : 0);

            // Simulated legacy Schema v8 save restores gracefully as unclaimed shop without errors
            var v8 = new WorldStateData { schemaVersion = 8, currentRegionId = "thanjavur" };
            market.RestoreFromWorldState(v8);
            Assert.IsFalse(market.ShopOwned);
            Assert.AreEqual(0, market.StallSlots.Count);
            Assert.AreEqual(0, market.Reputation);
        }

        [Test]
        public void Phase3Localization_CoversAllMarketKeysInEnglishAndTamil()
        {
            int count = 0;
            foreach (var key in LocalizationDatabase.AllKeys)
            {
                if (!key.StartsWith("market.")) continue;
                count++;
                string en = LocalizationDatabase.GetEntryString(key, "English");
                string ta = LocalizationDatabase.GetEntryString(key, "Tamil");
                Assert.IsFalse(string.IsNullOrWhiteSpace(en), $"Missing English translation for {key}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(ta), $"Missing Tamil translation for {key}");
            }

            Assert.GreaterOrEqual(count, 40, "Expected comprehensive English & Tamil strings for Phase 3 Santhai economy.");
        }
    }
}
