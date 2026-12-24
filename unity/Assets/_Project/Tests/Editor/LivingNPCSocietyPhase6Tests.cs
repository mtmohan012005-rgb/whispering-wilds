using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Economy;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.NPC;
using WhisperingWilds.Persistence;
using WhisperingWilds.Vegetation;
using WhisperingWilds.World;

namespace WhisperingWilds.Tests.Editor
{
    public class LivingNPCSocietyPhase6Tests
    {
        private GameObject testRoot;
        private WorldTimeSystem worldTime;
        private WeatherSystem weather;
        private VegetationManager vegetation;
        private InventoryManager inventory;
        private WorldPersistenceManager worldPersistence;
        private LocalizationManager localization;
        private MarketEconomyManager market;
        private NPCScheduleManager scheduleManager;
        private NPCSocialManager socialManager;
        private NPCSocietyManager societyManager;
        private string tempDir;
        private string tempWorldFile;

        [SetUp]
        public void SetUp()
        {
            NPCMemoryStore.Clear();
            NPCSocialCatalog.EnsureInitialized();
            GameplayContentRegistry.EnsureAllInitialized();

            tempDir = Path.Combine(Path.GetTempPath(), "ww_phase6_tests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            tempWorldFile = Path.Combine(tempDir, "world_state_p6.json");
            WorldPersistenceManager.WorldSaveFilePathOverride = tempWorldFile;

            testRoot = new GameObject("Phase6TestHarness");
            worldTime = testRoot.AddComponent<WorldTimeSystem>();
            weather = testRoot.AddComponent<WeatherSystem>();
            vegetation = testRoot.AddComponent<VegetationManager>();
            inventory = testRoot.AddComponent<InventoryManager>();
            worldPersistence = testRoot.AddComponent<WorldPersistenceManager>();
            localization = testRoot.AddComponent<LocalizationManager>();
            market = testRoot.AddComponent<MarketEconomyManager>();
            scheduleManager = testRoot.AddComponent<NPCScheduleManager>();
            socialManager = testRoot.AddComponent<NPCSocialManager>();
            societyManager = testRoot.AddComponent<NPCSocietyManager>();

            ForceSingleton(worldTime);
            ForceSingleton(weather);
            ForceSingleton(vegetation);
            ForceSingleton(inventory);
            ForceSingleton(worldPersistence);
            ForceSingleton(localization);
            ForceSingleton(market);
            ForceSingleton(scheduleManager);
            ForceSingleton(socialManager);
            ForceSingleton(societyManager);

            socialManager.ResetForTests();
            societyManager.ResetForTests();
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
            ForceSingleton<NPCScheduleManager>(null);
            ForceSingleton<NPCSocialManager>(null);
            ForceSingleton<NPCSocietyManager>(null);

            NPCMemoryStore.Clear();

            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        private static void ForceSingleton<T>(T instance) where T : Component
        {
            PropertyInfo prop = typeof(T).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
            MethodInfo setter = prop?.GetSetMethod(true);
            setter?.Invoke(null, new object[] { instance });
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"Expected field '{fieldName}' on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private NPCCharacter CreateNpc(string npcId, string nameEn, string nameTa, NPCOccupation occupation)
        {
            var go = new GameObject("NPC_" + npcId);
            go.transform.SetParent(testRoot.transform);
            go.AddComponent<NPCNavigationController>();
            var npc = go.AddComponent<NPCCharacter>();
            npc.ConfigureCommunityProfile(npcId, nameEn, nameTa, occupation, occupation.ToString(), "Phase 6 test villager");
            return npc;
        }

        [Test]
        public void OccupationWork_AllEightOccupationsExecuteRealWork_AndProtectPlayerPlotsAndHearths()
        {
            // 1. Farmer: tends village plot & harvests ready crop into NPCWallet, never mutating player plot
            var villagePlotGo = new GameObject("VillagePlot");
            villagePlotGo.transform.SetParent(testRoot.transform);
            var cropGo = new GameObject("Crop");
            cropGo.transform.SetParent(villagePlotGo.transform);
            var crop = cropGo.AddComponent<CropInstance>();
            var villagePlot = villagePlotGo.AddComponent<FarmPlot>();
            SetField(villagePlot, "crop", crop);
            villagePlot.EnsureConfiguration();
            crop.Initialize("crop_paddy", 10, GrowthStage.Harvestable);
            SetField(villagePlot, "hasActiveCrop", true);

            var playerPlotGo = new GameObject("PlayerPlot");
            playerPlotGo.transform.SetParent(testRoot.transform);
            var playerPlot = playerPlotGo.AddComponent<FarmPlot>();
            playerPlot.EnsureConfiguration();
            SetField(playerPlot, "ownerId", "player");

            var farmerNpc = CreateNpc("arumugam_farmer", "Arumugam", "ஆறுமுகம்", NPCOccupation.Farmer);
            Assert.IsFalse(societyManager.TryExecuteOccupationTask(farmerNpc, playerPlot, null, null, null, null, null, out _),
                "NPC Farmer must never mutate player-claimed FarmPlot.");
            Assert.IsTrue(societyManager.TryExecuteOccupationTask(farmerNpc, villagePlot, null, null, null, null, null, out string farmItem),
                "NPC Farmer should harvest ready village plot cleanly.");
            Assert.IsFalse(string.IsNullOrEmpty(farmItem));
            Assert.Greater(societyManager.GetAgent("arumugam_farmer").Wallet.GetStock(farmItem), 0);

            // 2. Woodcutter: gathers fallen timber from mature stand without felling tree
            var treeGo = new GameObject("TimberTree");
            treeGo.transform.SetParent(testRoot.transform);
            var tree = treeGo.AddComponent<TimberTreeInstance>();
            var woodcutter = CreateNpc("maruthan_woodcutter", "Maruthan", "மருதன்", NPCOccupation.Woodcutter);
            Assert.IsTrue(societyManager.TryExecuteOccupationTask(woodcutter, null, tree, null, null, null, null, out string woodItem));
            Assert.IsTrue(tree.IsMature, "NPC forestry must not cut down mature standing trees.");
            Assert.Greater(societyManager.GetAgent("maruthan_woodcutter").Wallet.GetStock(woodItem), 0);

            // 3. Fisherman: catches 1 fish while leaving remaining stock > 0
            var spotGo = new GameObject("FishingSpot");
            spotGo.transform.SetParent(testRoot.transform);
            var spot = spotGo.AddComponent<FishingSpotInteractable>();
            spot.ConfigureForBootstrap(FishingWaterCatalog.SpotEastCreek, "pichavaram");
            int stockBeforeFish = spot.RemainingStock;
            var fisher = CreateNpc("mani_boatman", "Mani", "மணி", NPCOccupation.Fisherman);
            Assert.IsTrue(societyManager.TryExecuteOccupationTask(fisher, null, null, spot, null, null, null, out string fishItem));
            Assert.AreEqual(stockBeforeFish - 1, spot.RemainingStock);
            Assert.Greater(societyManager.GetAgent("mani_boatman").Wallet.GetStock(fishItem), 0);

            // 4. LivestockFarmer: hydrates & collects ready milk
            var penGo = new GameObject("CowPen");
            penGo.transform.SetParent(testRoot.transform);
            var pen = penGo.AddComponent<LivestockPenInteractable>();
            pen.ConfigureForBootstrap(LivestockCatalog.PenKangayamCow, "thanjavur", LivestockCatalog.SpeciesCow);
            SetField(pen, "readyYieldCount", 2);
            var herder = CreateNpc("selvam_herder", "Selvam", "செல்வம்", NPCOccupation.LivestockFarmer);
            Assert.IsTrue(societyManager.TryExecuteOccupationTask(herder, null, null, null, pen, null, null, out string dairyItem));
            Assert.Greater(societyManager.GetAgent("selvam_herder").Wallet.GetStock(dairyItem), 0);

            // 5. CraftWorker: shelters curing kiln under rain and collects cured/crafted craft ware
            var artisanGo = new GameObject("ArtisanStation");
            artisanGo.transform.SetParent(testRoot.transform);
            var artisan = artisanGo.AddComponent<ArtisanStationInteractable>();
            artisan.ConfigureCuring(ArtisanCatalog.CuringChettinadWaterTank, "chettinad");
            SetField(artisan, "shelterCovered", false);
            SetField(artisan, "readyOutputCount", 1);
            weather.ApplyPersistedWeather(WeatherType.LightRain);
            var craftNpc = CreateNpc("velu_artisan", "Velu", "வேலு", NPCOccupation.CraftWorker);
            Assert.IsTrue(societyManager.TryExecuteOccupationTask(craftNpc, null, null, null, null, artisan, null, out string craftItem));
            Assert.IsTrue(artisan.ShelterCovered, "Artisan NPC should close protective rain shelter cover when light rain begins.");
            Assert.Greater(societyManager.GetAgent("velu_artisan").Wallet.GetStock(craftItem), 0);

            // 6. Cook: cooks on Idle hearth cleanly, respects active player batch
            var hearthGo = new GameObject("CookingHearth");
            hearthGo.transform.SetParent(testRoot.transform);
            var hearth = hearthGo.AddComponent<CookingHearthInteractable>();
            hearth.ConfigureForBootstrap("thanjavur_hearth", "thanjavur", startSheltered: false, CookingContent.RecipeCookIdliSambar);
            var cookNpc = CreateNpc("annalakshmi_cook", "Annalakshmi", "அன்னலட்சுமி", NPCOccupation.Cook);
            Assert.IsTrue(societyManager.TryExecuteOccupationTask(cookNpc, null, null, null, null, null, hearth, out string dishItem));
            Assert.IsTrue(hearth.ShelterCovered, "Cook closes rain cover during wet weather.");
            Assert.Greater(societyManager.GetAgent("annalakshmi_cook").Wallet.GetStock(dishItem), 0);

            SetField(hearth, "stage", CookingHearthStage.Cooking);
            SetField(hearth, "activeBatchCount", 1);
            Assert.IsFalse(societyManager.TryExecuteOccupationTask(cookNpc, null, null, null, null, null, hearth, out _),
                "Cook must NEVER take over an active cooking hearth pot.");

            // 7 & 8. Shopkeeper & MarketSeller bounded restocking + daily production cap check
            weather.ApplyPersistedWeather(WeatherType.Clear);
            var shopNpc = CreateNpc("murugan_shopkeeper", "Murugan", "முருகன்", NPCOccupation.Shopkeeper);
            var sellerNpc = CreateNpc("thangam_vendor", "Thangam", "தங்கம்", NPCOccupation.MarketSeller);
            Assert.IsTrue(societyManager.TryExecuteOccupationTask(shopNpc, null, null, null, null, null, null, out _));
            Assert.IsTrue(societyManager.TryExecuteOccupationTask(sellerNpc, null, null, null, null, null, null, out _));

            // Daily production cap (MaxDailyProductionPerNpc = 4) cannot be bypassed indefinitely
            for (int i = 0; i < 6; i++)
            {
                societyManager.TryExecuteOccupationTask(sellerNpc, null, null, null, null, null, null, out _);
            }
            Assert.AreEqual(NPCSocietyManager.MaxDailyProductionPerNpc,
                societyManager.GetAgent("thangam_vendor").dailyProductionCount);
        }

        [Test]
        public void DailyLifecycle_SchedulesWeatherHeatSeasonsAndRegions_WorkEndToEnd()
        {
            var farmer = societyManager.GetOrRegisterAgent("arumugam_farmer", NPCOccupation.Farmer, "thanjavur");
            societyManager.GetOrRegisterAgent("annalakshmi_cook", NPCOccupation.Cook, "thanjavur");
            var chennaiShop = societyManager.GetOrRegisterAgent("chennai_spice_merchant", NPCOccupation.Shopkeeper, "chennai");
            var deltaShop = societyManager.GetOrRegisterAgent("delta_shopkeeper", NPCOccupation.Shopkeeper, "thanjavur");

            // Give farmer some hunger deficit + check work -> eat -> shop -> socialize -> sleep cycle
            farmer.hunger = 60f;
            weather.ApplyPersistedWeather(WeatherType.Clear);

            worldTime.SetCalendarAndClock(2026, 4, 10, 5.0f); // Summer morning early shift in Thanjavur
            societyManager.AdvanceSimulationHour(5, "thanjavur");
            Assert.AreEqual(NPCState.Working, farmer.currentActivity);

            // Summer HotClear midday siesta (14:00) shelters farmer indoors
            weather.ApplyPersistedWeather(WeatherType.HotClear);
            societyManager.AdvanceSimulationHour(14, "thanjavur");
            Assert.AreEqual(NPCState.Resting, farmer.currentActivity);

            // Lunch hour (12:00) triggers Eating and satisfies hunger from Cook / Pantry
            weather.ApplyPersistedWeather(WeatherType.Clear);
            farmer.hunger = 45f;
            societyManager.AdvanceSimulationHour(12, "thanjavur");
            Assert.AreEqual(NPCState.Eating, farmer.currentActivity);
            Assert.Greater(farmer.hunger, 45f, "Eating during midday break should replenish hunger via carried or purchased meal.");

            // Regional Bazaar evening hours (19:00): Chennai keeps Serving while Thanjavur shifts to Socializing
            worldTime.SetCalendarAndClock(2026, 10, 15, 19.0f);
            societyManager.AdvanceSimulationHour(19, "chennai");
            Assert.AreEqual(NPCState.Serving, chennaiShop.currentActivity);
            Assert.AreEqual(NPCState.Socializing, deltaShop.currentActivity);

            // Winter Harvest season extends evening socializing earlier at 17:00
            worldTime.SetCalendarAndClock(2026, 1, 15, 17.0f); // Winter (Jan)
            Assert.AreEqual(NPCState.Socializing,
                NPCSocialCatalog.ResolveContextualScheduleState(NPCOccupation.Farmer, 17, WeatherType.Clear, TamilNaduSeason.Winter, "thanjavur"));

            // Night rest (23:00) sleeps & restores energy
            farmer.energy = 60f;
            float energyBeforeSleep = farmer.energy;
            societyManager.AdvanceSimulationHour(23, "thanjavur");
            Assert.AreEqual(NPCState.Sleeping, farmer.currentActivity);
            Assert.Greater(farmer.energy, energyBeforeSleep);
        }

        [Test]
        public void NpcEconomy_BoundedWallets_BuyFromSanthaiStall_SellSurplus_AndRejectDuplicatesOrCaps()
        {
            var farmer = societyManager.GetOrRegisterAgent("arumugam_farmer", NPCOccupation.Farmer, "thanjavur");
            var shop = societyManager.GetOrRegisterAgent("thanjavur_shopkeeper", NPCOccupation.Shopkeeper, "thanjavur");
            int totalCoinsStart = societyManager.GetTotalCirculatingNpcCoins();

            // 1. Farmer buys directly from regional Shopkeeper (coin conservation!)
            int farmerCoinsBefore = farmer.Wallet.CoinBalance;
            int shopCoinsBefore = shop.Wallet.CoinBalance;
            Assert.IsTrue(societyManager.TryNpcShopForNeeds(farmer, 16, 15, forceFoodNeed: true));
            Assert.Less(farmer.Wallet.CoinBalance, farmerCoinsBefore);
            Assert.Greater(shop.Wallet.CoinBalance, shopCoinsBefore);
            Assert.AreEqual(totalCoinsStart, societyManager.GetTotalCirculatingNpcCoins(),
                "Direct NPC-to-NPC trades must conserve total coin mass.");

            // 2. Duplicate txId & invalid cap guards
            Assert.IsFalse(societyManager.TryRecordOrApplyTransaction(
                "tx_stock_test", "arumugam_farmer", "thanjavur_shopkeeper",
                CookingContent.DishMasalaChai, 10, 5, "thanjavur", "stock_check", out string stockFail),
                "Excess quantity exceeding merchant stock must fail cleanly.");
            Assert.AreEqual("INSUFFICIENT_STOCK", stockFail);

            shop.Wallet.Restock(FarmContent.ProduceRice, 2, 12, 4);
            Assert.IsTrue(societyManager.TryRecordOrApplyTransaction(
                "tx_dup_test", "arumugam_farmer", "thanjavur_shopkeeper",
                FarmContent.ProduceRice, 1, 10, "thanjavur", "rice_buy", out _));
            Assert.IsFalse(societyManager.TryRecordOrApplyTransaction(
                "tx_dup_test", "arumugam_farmer", "thanjavur_shopkeeper",
                FarmContent.ProduceRice, 1, 10, "thanjavur", "rice_buy", out string dupFail));
            Assert.AreEqual("DUPLICATE_TX", dupFail);

            // 3. Player Santhai stall sale using buyer's bounded NPCWallet
            Assert.IsTrue(market.ClaimStarterShop("thanjavur", out _));
            CookingState.ResetForTests();
            CookingState.RecordPreparedOrCookedBatch(CookingContent.DishIdliSambar, CulinaryQuality.Home, 3, 1.0f);
            inventory.AddItem(GameDataCatalog.GetItem(CookingContent.DishIdliSambar), 3, InventoryManager.ItemGrantSource.Crafted);
            Assert.IsTrue(market.TryListItemFromInventory(CookingContent.DishIdliSambar, 3, PricingTier.Fair, out _, "thanjavur"));

            farmer.Wallet.AddCoins(200);
            int farmerCoinsPreStall = farmer.Wallet.CoinBalance;
            Assert.IsTrue(societyManager.TryNpcShopForNeeds(farmer, 16, 15, forceFoodNeed: false),
                "Living NPC shopper should prioritize player's fairly priced Santhai stall.");
            Assert.Less(farmer.Wallet.CoinBalance, farmerCoinsPreStall);
            Assert.Greater(market.PendingRevenueCoins, 0);

            // 4. Producer wholesale surplus sale
            farmer.Wallet.AddStockPublic(FarmContent.ProduceRice, 4, 12);
            int shopCoinsPreWholesale = shop.Wallet.CoinBalance;
            Assert.IsTrue(societyManager.TryProducerSellSurplus(farmer, 17, 15));
            Assert.Less(shop.Wallet.CoinBalance, shopCoinsPreWholesale);
        }

        [Test]
        public void PersistenceSchemaV12_RoundTripsSocietyState_AndHandlesLegacyV11Safely()
        {
            var farmer = societyManager.GetOrRegisterAgent("arumugam_farmer", NPCOccupation.Farmer, "thanjavur");
            var shop = societyManager.GetOrRegisterAgent("murugan_shopkeeper", NPCOccupation.Shopkeeper, "chennai");
            farmer.hunger = 52.5f;
            farmer.energy = 74.0f;
            farmer.Wallet.AddStockPublic(FarmContent.ProduceRice, 3, 12);

            Assert.IsTrue(societyManager.TryRecordOrApplyTransaction(
                "tx_persist_v12", "arumugam_farmer", "murugan_shopkeeper",
                CookingContent.DishMasalaChai, 1, 15, "chennai", "chai_break", out _));

            int savedFarmerCoins = farmer.Wallet.CoinBalance;
            int savedShopCoins = shop.Wallet.CoinBalance;

            worldPersistence.SaveWorldState();
            Assert.IsTrue(File.Exists(tempWorldFile));
            string rawJson = File.ReadAllText(tempWorldFile);
            StringAssert.Contains("\"schemaVersion\": 12", rawJson);

            // Wipe runtime & reload
            societyManager.ResetForTests();
            Assert.AreEqual(0, societyManager.Agents.Count);

            worldPersistence.LoadAndApplyWorldState();
            var restoredFarmer = societyManager.GetAgent("arumugam_farmer");
            var restoredShop = societyManager.GetAgent("murugan_shopkeeper");
            Assert.IsNotNull(restoredFarmer);
            Assert.IsNotNull(restoredShop);
            Assert.AreEqual(savedFarmerCoins, restoredFarmer.Wallet.CoinBalance);
            Assert.AreEqual(savedShopCoins, restoredShop.Wallet.CoinBalance);
            Assert.AreEqual(3, restoredFarmer.Wallet.GetStock(FarmContent.ProduceRice));
            Assert.AreEqual(52.5f, restoredFarmer.hunger, 0.05f);
            Assert.AreEqual(74.0f, restoredFarmer.energy, 0.05f);
            Assert.GreaterOrEqual(societyManager.RecentTransactions.Count, 1);

            // Duplicate txId remains blocked across save/load!
            Assert.IsFalse(societyManager.TryRecordOrApplyTransaction(
                "tx_persist_v12", "arumugam_farmer", "murugan_shopkeeper",
                CookingContent.DishMasalaChai, 1, 15, "chennai", "replay", out string replayReason));
            Assert.AreEqual("DUPLICATE_TX", replayReason);

            // Legacy Schema v11 JSON without npcSociety lists loads safely
            var legacyData = new WorldStateData
            {
                schemaVersion = 11,
                currentRegionId = "chennai",
                worldDay = 12,
                worldMonth = 10,
                worldYear = 2026,
                worldHour = 10f
            };
            File.WriteAllText(tempWorldFile, JsonUtility.ToJson(legacyData));
            societyManager.ResetForTests();
            Assert.DoesNotThrow(() => worldPersistence.LoadAndApplyWorldState());
            Assert.AreEqual(0, societyManager.Agents.Count);
        }

        [Test]
        public void Localization_Phase6SocietyKeys_HaveNonEmptyEnglishAndTamilStrings()
        {
            string[] keys =
            {
                "social.society.ui_tab",
                "social.society.hud_line",
                "social.society.economy_summary",
                "social.society.no_transactions",
                "social.society.tx_row",
                "social.society.shift_summary"
            };

            for (int i = 0; i < keys.Length; i++)
            {
                string en = LocalizationDatabase.GetEntryString(keys[i], "English");
                string ta = LocalizationDatabase.GetEntryString(keys[i], "Tamil");

                Assert.IsFalse(string.IsNullOrWhiteSpace(en), $"Missing EN localization for {keys[i]}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(ta), $"Missing TA localization for {keys[i]}");
                Assert.AreNotEqual(keys[i], en, $"Key echoed verbatim in EN for {keys[i]}");
                Assert.AreNotEqual(en, ta, $"Expected distinct Tamil translation for {keys[i]}");
            }
        }
    }
}
