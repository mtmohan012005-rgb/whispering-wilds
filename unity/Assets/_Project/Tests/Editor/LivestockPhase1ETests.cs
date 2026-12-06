#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Economy;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.NPC;
using WhisperingWilds.Persistence;
using WhisperingWilds.UI;
using WhisperingWilds.Vegetation;
using WhisperingWilds.World;
using Object = UnityEngine.Object;

namespace WhisperingWilds.Tests.Editor
{
    [TestFixture]
    public class LivestockPhase1ETests
    {
        private GameObject managersHost;
        private WorldTimeSystem worldTime;
        private WeatherSystem weatherSystem;
        private VegetationManager vegetationManager;
        private WorldPersistenceManager persistenceManager;
        private InventoryManager inventoryManager;
        private CraftingManager craftingManager;
        private LocalizationManager localizationManager;
        private Language savedLanguagePref;
        private string isolatedWorldSavePath;

        [SetUp]
        public void SetUp()
        {
            savedLanguagePref = PlayerPrefs.HasKey(LocalizationManager.PlayerPrefsKey)
                ? (Language)PlayerPrefs.GetInt(LocalizationManager.PlayerPrefsKey, (int)Language.English)
                : Language.English;

            isolatedWorldSavePath = Path.Combine(
                Path.GetTempPath(),
                "ww_phase1e_test_" + Guid.NewGuid().ToString("N"),
                "world_state.json");
            Directory.CreateDirectory(Path.GetDirectoryName(isolatedWorldSavePath));
            WorldPersistenceManager.WorldSaveFilePathOverride = isolatedWorldSavePath;

            LivestockContent.EnsureInitialized();
            LivestockState.ResetForTests();

            managersHost = new GameObject("Phase1E_TestManagers");
            worldTime = managersHost.AddComponent<WorldTimeSystem>();
            weatherSystem = managersHost.AddComponent<WeatherSystem>();
            vegetationManager = managersHost.AddComponent<VegetationManager>();
            persistenceManager = managersHost.AddComponent<WorldPersistenceManager>();
            inventoryManager = managersHost.AddComponent<InventoryManager>();
            craftingManager = managersHost.AddComponent<CraftingManager>();
            localizationManager = managersHost.AddComponent<LocalizationManager>();

            ForceSingleton(worldTime);
            ForceSingleton(weatherSystem);
            ForceSingleton(vegetationManager);
            ForceSingleton(persistenceManager);
            ForceSingleton(inventoryManager);
            ForceSingleton(craftingManager);
            ForceSingleton(localizationManager);

            localizationManager.SetLanguage(Language.English);
            worldTime.SetCalendarAndClock(2026, 10, 15, 7.0f);
            weatherSystem.ApplyPersistedWeather(WeatherType.Clear);
            inventoryManager.RestoreFromSave(null, 300);
        }

        [TearDown]
        public void TearDown()
        {
            WorldPersistenceManager.WorldSaveFilePathOverride = null;
            if (!string.IsNullOrEmpty(isolatedWorldSavePath))
            {
                string dir = Path.GetDirectoryName(isolatedWorldSavePath);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }

            if (managersHost != null) Object.DestroyImmediate(managersHost);

            ForceSingleton<WorldTimeSystem>(null);
            ForceSingleton<WeatherSystem>(null);
            ForceSingleton<VegetationManager>(null);
            ForceSingleton<WorldPersistenceManager>(null);
            ForceSingleton<InventoryManager>(null);
            ForceSingleton<CraftingManager>(null);
            ForceSingleton<LocalizationManager>(null);
            ForceSingleton<LivestockStatusHUD>(null);
            LivestockState.ResetForTests();

            PlayerPrefs.SetInt(LocalizationManager.PlayerPrefsKey, (int)savedLanguagePref);
            PlayerPrefs.Save();
        }

        private static void ForceSingleton<T>(T instance) where T : Component
        {
            PropertyInfo prop = typeof(T).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
            MethodInfo setter = prop?.GetSetMethod(true);
            setter?.Invoke(null, new object[] { instance });
        }

        private static LivestockPenInteractable CreatePen(Transform parent, string penId, string speciesId)
        {
            var go = new GameObject(penId);
            if (parent != null) go.transform.SetParent(parent, false);
            var pen = go.AddComponent<LivestockPenInteractable>();
            pen.ConfigureForBootstrap(penId, "delta", speciesId);
            return pen;
        }

        [Test]
        public void HusbandryCareFeedWaterAndMilkCycle_RequiresTimeAndMilkPail()
        {
            var host = new GameObject("HusbandryHost");
            try
            {
                LivestockPenInteractable cowPen = CreatePen(host.transform, LivestockCatalog.PenKangayamCow, LivestockCatalog.SpeciesCow);
                LivestockPenInteractable henPen = CreatePen(host.transform, LivestockCatalog.PenCountryHenCoop, LivestockCatalog.SpeciesHen);
                vegetationManager.DiscoverVegetationInScene();

                Assert.AreEqual(0, cowPen.ReadyYieldCount);
                Assert.AreEqual(0, henPen.ReadyYieldCount);

                // Without fodder, feeding fails cleanly.
                Assert.IsFalse(cowPen.TryFeedAnimal(out string noFodderMsg));
                Assert.IsTrue(noFodderMsg.Contains("Fodder") || noFodderMsg.Contains("fodder"));

                // Feed & water -> production never unlocks instantaneously!
                inventoryManager.AddItem(GameDataCatalog.GetItem(LivestockContent.FodderBundle), 2, InventoryManager.ItemGrantSource.Rewarded);
                inventoryManager.AddItem(GameDataCatalog.GetItem(LivestockContent.PoultryGrain), 2, InventoryManager.ItemGrantSource.Rewarded);

                Assert.IsTrue(cowPen.TryFeedAnimal(out _));
                Assert.IsTrue(cowPen.TryWaterAnimal(out _));
                Assert.IsTrue(henPen.TryFeedAnimal(out _));
                Assert.AreEqual(0, cowPen.ReadyYieldCount, "Milk must never generate instantly on feed.");
                Assert.AreEqual(0, henPen.ReadyYieldCount, "Eggs must never generate instantly on feed.");

                // Advance realistic world time (24 hours + 12 hours) via authoritative WorldTimeSystem.
                worldTime.AdvanceWorldSimulation(36.0);
                Assert.Greater(cowPen.ReadyYieldCount, 0, "Cared Kangayam cow should yield milk after 1.5 game days.");
                Assert.Greater(cowPen.ManureReadyCount, 0, "Cattle shed should accumulate organic manure.");
                Assert.Greater(henPen.ReadyYieldCount, 0, "Fed country hens should lay eggs after 1.5 game days.");

                // Harvesting cow milk requires Brass Milk Kudam (MilkPail); hens do not.
                Assert.IsFalse(cowPen.TryHarvestProduce(out string needPailMsg));
                Assert.IsTrue(needPailMsg.Contains("Kudam") || needPailMsg.Contains("milk"));
                Assert.IsTrue(henPen.TryHarvestProduce(out _));
                Assert.GreaterOrEqual(inventoryManager.GetItemCountById(LivestockContent.CountryEggs), 1);

                inventoryManager.AddItem(GameDataCatalog.GetItem(LivestockContent.MilkPail), 1, InventoryManager.ItemGrantSource.Rewarded);
                Assert.IsTrue(cowPen.TryHarvestProduce(out string milkMsg));
                Assert.IsTrue(milkMsg.Contains("Collected"));
                Assert.GreaterOrEqual(inventoryManager.GetItemCountById(LivestockContent.FreshMilk), 1);
                Assert.GreaterOrEqual(inventoryManager.GetItemCountById(LivestockContent.ShedManure), 1);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void ShelterWeatherProtectionTonicTroughAndDairyChurn_WorkEndToEnd()
        {
            var host = new GameObject("ShelterChurnHost");
            try
            {
                LivestockPenInteractable cowPasture = CreatePen(host.transform, LivestockCatalog.PenKangayamCow, LivestockCatalog.SpeciesCow);
                LivestockPenInteractable goatShed = CreatePen(host.transform, LivestockCatalog.PenKodiyaduGoat, LivestockCatalog.SpeciesGoat);
                vegetationManager.DiscoverVegetationInScene();

                // Put cow out in pasture while goat stays sheltered inside shed, then hit HeavyRain.
                Assert.IsTrue(cowPasture.ToggleShelter(out _));
                Assert.IsFalse(cowPasture.InShed);
                Assert.IsTrue(goatShed.InShed);

                float cowHealthBefore = cowPasture.Health;
                float goatHealthBefore = goatShed.Health;

                weatherSystem.ApplyPersistedWeather(WeatherType.HeavyRain);
                Assert.IsTrue(LivestockState.IsWeatherStressfulForPasture(worldTime.CurrentSeason, WeatherType.HeavyRain));
                worldTime.AdvanceWorldSimulation(36.0);

                Assert.Less(cowPasture.Health, cowHealthBefore, "Unsheltered livestock in heavy rain should lose health.");
                Assert.GreaterOrEqual(goatShed.Health, cowPasture.Health, "Sheltered livestock in shed should stay healthier than unsheltered.");

                // Apply Siddha Herbal Tonic -> restores animal health to 100%.
                cowPasture.AdvanceDailySimulation(2.0f, TamilNaduSeason.Summer, WeatherType.HotClear);
                Assert.Less(cowPasture.Health, 0.78f);
                inventoryManager.AddItem(GameDataCatalog.GetItem(LivestockContent.HerbalTonic), 1, InventoryManager.ItemGrantSource.Rewarded);
                Assert.IsTrue(cowPasture.TryQuickCare(out string tonicMsg));
                Assert.IsTrue(tonicMsg.Contains("Tonic") || tonicMsg.Contains("Health"));
                Assert.AreEqual(1.0f, cowPasture.Health, 0.001f);

                // Water Trough depletion & refill.
                LivestockState.RestoreSaveState(0.25f);
                var troughGo = new GameObject("WaterTrough");
                troughGo.transform.SetParent(host.transform, false);
                var trough = troughGo.AddComponent<LivestockRoutineInteractable>();
                trough.Configure(LivestockRoutineInteractable.LivestockRoutineAction.WaterTrough);
                Assert.IsTrue(trough.ExecuteRoutineAction(out _));
                Assert.AreEqual(1.0f, LivestockState.TroughWaterLevel, 0.001f);

                // Dairy Churn crafts Curd, Butter -> Ghee, and Shed Field Compost (for Phase 1B farm plots).
                var churnGo = new GameObject("DairyChurn");
                churnGo.transform.SetParent(host.transform, false);
                var churn = churnGo.AddComponent<DairyChurnInteractable>();

                inventoryManager.AddItem(GameDataCatalog.GetItem(LivestockContent.FreshMilk), 2, InventoryManager.ItemGrantSource.Collected);
                inventoryManager.AddItem(GameDataCatalog.GetItem(LivestockContent.BuffaloMilk), 4, InventoryManager.ItemGrantSource.Collected);
                inventoryManager.AddItem(GameDataCatalog.GetItem(LivestockContent.ShedManure), 2, InventoryManager.ItemGrantSource.Collected);
                inventoryManager.AddItem(GameDataCatalog.GetItem(LivestockContent.FodderBundle), 1, InventoryManager.ItemGrantSource.Rewarded);

                Assert.IsTrue(churn.TryChurnSelectedRecipe(out _)); // Clay-Pot Curd
                Assert.AreEqual(1, inventoryManager.GetItemCountById(LivestockContent.ClayPotCurd));

                Assert.IsTrue(churn.CycleRecipe(out _)); // switches to craftable Churn Butter
                Assert.IsTrue(churn.TryChurnSelectedRecipe(out _));
                Assert.IsTrue(churn.TryChurnSelectedRecipe(out _)); // 2 butter -> can simmer ghee!
                Assert.AreEqual(2, inventoryManager.GetItemCountById(LivestockContent.ChurnedButter));

                Assert.IsTrue(churn.CycleRecipe(out _)); // Simmer Golden Ghee
                Assert.IsTrue(churn.TryChurnSelectedRecipe(out _));
                Assert.AreEqual(1, inventoryManager.GetItemCountById(LivestockContent.GoldenGhee));

                Assert.IsTrue(churn.CycleRecipe(out _)); // Blend Shed Field Compost
                Assert.IsTrue(churn.TryChurnSelectedRecipe(out _));
                Assert.AreEqual(2, inventoryManager.GetItemCountById(FarmContent.FertilizerCompost));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void ShedRoutineAndKalaiyarasiBullockCartTrade_ValidateCoinsAndDailyPhases()
        {
            var host = new GameObject("VendorRoutineHost");
            try
            {
                var npcGo = new GameObject("KalaiyarasiNpc");
                npcGo.transform.SetParent(host.transform, false);
                npcGo.AddComponent<NPCNavigationController>();
                npcGo.AddComponent<NPCCharacter>();
                var vs = npcGo.AddComponent<VendorSystem>();
                vs.vendorId = LivestockGameplayBootstrap.HerderNpcId;
                vs.vendorName = "Kalaiyarasi";
                var vendor = npcGo.AddComponent<VendorInteraction>();
                vendor.ApplyConfiguration(2000, 7500,
                    new System.Collections.Generic.List<VendorStockItem>
                    {
                        new VendorStockItem { itemId = LivestockContent.FodderBundle, unitPrice = 10, quantity = 10, maxQuantity = 30 }
                    },
                    new System.Collections.Generic.List<VendorStockItem>
                    {
                        new VendorStockItem { itemId = LivestockContent.GoldenGhee, unitPrice = 185, quantity = 0, maxQuantity = 40 },
                        new VendorStockItem { itemId = LivestockContent.ClayPotCurd, unitPrice = 64, quantity = 0, maxQuantity = 40 }
                    });

                var cartGo = new GameObject("BullockCart");
                cartGo.transform.SetParent(host.transform, false);
                var cart = cartGo.AddComponent<LivestockVendorInteractable>();
                cart.Configure(LivestockVendorInteractable.LivestockDepotMode.SellDairyAndProduce, vendor);

                inventoryManager.AddItem(GameDataCatalog.GetItem(LivestockContent.GoldenGhee), 1, InventoryManager.ItemGrantSource.Crafted);
                inventoryManager.AddItem(GameDataCatalog.GetItem(LivestockContent.ClayPotCurd), 1, InventoryManager.ItemGrantSource.Crafted);

                int coinsBefore = inventoryManager.Currency;
                int expectedPayout = vs.CalculateBarterPayout(185) + vs.CalculateBarterPayout(64);
                Assert.IsTrue(cart.SellDairyProduce());
                Assert.AreEqual(0, inventoryManager.GetItemCountById(LivestockContent.GoldenGhee));
                Assert.AreEqual(0, inventoryManager.GetItemCountById(LivestockContent.ClayPotCurd));
                Assert.AreEqual(coinsBefore + expectedPayout, inventoryManager.Currency);
                Assert.AreEqual(2000 - expectedPayout, vendor.Wallet.CoinBalance);

                // Buy fodder bundle through Kalaiyarasi's vendor.
                int coinsAfterSell = inventoryManager.Currency;
                Assert.IsTrue(vendor.TryBuyItem(LivestockContent.FodderBundle, 2, out _));
                Assert.AreEqual(2, inventoryManager.GetItemCountById(LivestockContent.FodderBundle));
                Assert.AreEqual(coinsAfterSell - 20, inventoryManager.Currency);

                // Shed Routine Lantern: Morning (7:00) -> Afternoon (12:30) -> Evening (17:30) -> Next Dawn (06:00)
                var lanternGo = new GameObject("ShedRoutineLantern");
                lanternGo.transform.SetParent(host.transform, false);
                var lantern = lanternGo.AddComponent<LivestockRoutineInteractable>();
                lantern.Configure(LivestockRoutineInteractable.LivestockRoutineAction.ShedRoutineLantern);

                worldTime.SetCalendarAndClock(2026, 10, 15, 7.0f);
                Assert.IsTrue(lantern.ExecuteRoutineAction(out _));
                Assert.AreEqual(12.5f, worldTime.HourOfDay, 0.25f);
                Assert.IsTrue(lantern.ExecuteRoutineAction(out _));
                Assert.AreEqual(17.5f, worldTime.HourOfDay, 0.25f);
                int dayBeforeSleep = worldTime.Day;
                Assert.IsTrue(lantern.ExecuteRoutineAction(out _));
                Assert.AreEqual(dayBeforeSleep + 1, worldTime.Day);
                Assert.AreEqual(6.0f, worldTime.HourOfDay, 0.25f);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void WorldPersistenceV6_SavesAndRestoresPensTroughAndLegacyV5Saves()
        {
            var host = new GameObject("PersistenceTestHost");
            try
            {
                LivestockPenInteractable pen = CreatePen(host.transform, LivestockCatalog.PenMurrahBuffalo, LivestockCatalog.SpeciesBuffalo);
                vegetationManager.DiscoverVegetationInScene();

                inventoryManager.AddItem(GameDataCatalog.GetItem(LivestockContent.FodderBundle), 1, InventoryManager.ItemGrantSource.Rewarded);
                Assert.IsTrue(pen.TryFeedAnimal(out _));
                Assert.IsTrue(pen.ToggleShelter(out _)); // false (Open Pasture)
                LivestockState.RestoreSaveState(0.42f);
                worldTime.AdvanceWorldSimulation(24.0);

                float satietySaved = pen.Satiety;
                float healthSaved = pen.Health;
                float progressSaved = pen.ProductionProgress;
                int yieldSaved = pen.ReadyYieldCount;
                bool inShedSaved = pen.InShed;
                Assert.IsFalse(inShedSaved);

                persistenceManager.SaveWorldState();
                Assert.IsTrue(File.Exists(isolatedWorldSavePath));

                // Reset runtime values then reload from isolated save.
                pen.ConfigureForBootstrap(LivestockCatalog.PenMurrahBuffalo, "delta", LivestockCatalog.SpeciesBuffalo);
                LivestockState.ResetForTests();
                Assert.IsTrue(pen.InShed);
                Assert.AreEqual(0.85f, LivestockState.TroughWaterLevel, 0.001f);

                persistenceManager.LoadAndApplyWorldState();
                Assert.AreEqual(satietySaved, pen.Satiety, 0.001f);
                Assert.AreEqual(healthSaved, pen.Health, 0.001f);
                Assert.AreEqual(progressSaved, pen.ProductionProgress, 0.001f);
                Assert.AreEqual(yieldSaved, pen.ReadyYieldCount);
                Assert.AreEqual(inShedSaved, pen.InShed);
                Assert.AreEqual(0.42f, LivestockState.TroughWaterLevel, 0.001f);

                // Backward compatibility: legacy v5 save without Phase 1E fields defaults trough level safely to 0.85f.
                string legacyV5 = "{\"schemaVersion\":5,\"worldYear\":2026,\"worldMonth\":10,\"worldDay\":19,\"worldHour\":9.0}";
                File.WriteAllText(isolatedWorldSavePath, legacyV5);
                persistenceManager.LoadAndApplyWorldState();
                Assert.AreEqual(0.85f, LivestockState.TroughWaterLevel, 0.001f);
                Assert.IsFalse(persistenceManager.IsLivestockStarterKitGranted);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void LivestockLocalization_BothEnglishAndTamilCompleteWithoutPlaceholders()
        {
            string[] keys =
            {
                "talk.kalaiyarasi_herder", "livestock.starter.kit", "livestock.pen.prompt_harvest",
                "livestock.pen.prompt_feed", "livestock.pen.prompt_tend", "livestock.harvest.not_ready",
                "livestock.harvest.ok", "livestock.harvest.with_manure", "livestock.bag_full",
                "livestock.need_pail", "livestock.feed.full", "livestock.feed.missing",
                "livestock.feed.ok", "livestock.water.full", "livestock.trough.empty",
                "livestock.water.ok", "livestock.groom.ok", "livestock.shelter.in",
                "livestock.shelter.out", "livestock.tonic.ok", "livestock.churn.prompt",
                "livestock.churn.cycled", "livestock.churn.need_materials", "livestock.churn.crafted",
                "livestock.trough.prompt", "livestock.trough.refilled", "livestock.routine.morning",
                "livestock.routine.afternoon", "livestock.routine.evening", "livestock.shed.afternoon",
                "livestock.shed.evening", "livestock.shed.morning", "livestock.supply.buy",
                "livestock.supply.bought", "livestock.supply.none", "livestock.sell.cart",
                "livestock.sell.result", "livestock.sell.none", "livestock.hud.in_shed",
                "livestock.hud.pasture", "livestock.hud.ready", "livestock.hud.harvest_hint",
                "livestock.hud.hints", "livestock.hud.storm_warn", "livestock.hud.sick_warn",
                "livestock.hud.trough_warn", "livestock.hud.churn", "livestock.hud.churn_hints"
            };

            foreach (string key in keys)
            {
                Assert.IsTrue(LocalizationDatabase.TryGetEntryForTests(key, out var entry), $"Missing key {key}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.english), $"Empty English for {key}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.tamil), $"Empty Tamil for {key}");
                Assert.IsFalse(entry.english.Contains(LocalizationDatabase.FallbackKeyPrefix));
                Assert.IsTrue(Regex.IsMatch(entry.tamil, @"[\u0B80-\u0BFF]"), $"Missing Tamil glyphs for {key}: {entry.tamil}");
            }
        }
    }
}
#endif
