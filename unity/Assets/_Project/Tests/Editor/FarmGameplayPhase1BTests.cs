#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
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
    public class FarmGameplayPhase1BTests
    {
        private GameObject managersHost;
        private WorldTimeSystem worldTime;
        private WeatherSystem weatherSystem;
        private VegetationManager vegetationManager;
        private WorldPersistenceManager persistenceManager;
        private InventoryManager inventoryManager;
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
                "ww_phase1b_test_" + Guid.NewGuid().ToString("N"),
                "world_state.json");
            Directory.CreateDirectory(Path.GetDirectoryName(isolatedWorldSavePath));
            WorldPersistenceManager.WorldSaveFilePathOverride = isolatedWorldSavePath;

            FarmContent.EnsureInitialized();

            managersHost = new GameObject("Phase1B_TestManagers");
            worldTime = managersHost.AddComponent<WorldTimeSystem>();
            weatherSystem = managersHost.AddComponent<WeatherSystem>();
            vegetationManager = managersHost.AddComponent<VegetationManager>();
            persistenceManager = managersHost.AddComponent<WorldPersistenceManager>();
            inventoryManager = managersHost.AddComponent<InventoryManager>();
            localizationManager = managersHost.AddComponent<LocalizationManager>();

            ForceSingleton(worldTime);
            ForceSingleton(weatherSystem);
            ForceSingleton(vegetationManager);
            ForceSingleton(persistenceManager);
            ForceSingleton(inventoryManager);
            ForceSingleton(localizationManager);

            localizationManager.SetLanguage(Language.English);
            worldTime.SetCalendarAndClock(2026, 10, 15, 8.0f); // Oct = NortheastMonsoon, 08:00 AM Morning
            weatherSystem.ApplyPersistedWeather(WeatherType.Clear);
            inventoryManager.RestoreFromSave(null, 200);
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
            ForceSingleton<LocalizationManager>(null);
            ForceSingleton<AgricultureMoistureHUD>(null);

            PlayerPrefs.SetInt(LocalizationManager.PlayerPrefsKey, (int)savedLanguagePref);
            PlayerPrefs.Save();
        }

        private static void ForceSingleton<T>(T instance) where T : Component
        {
            PropertyInfo prop = typeof(T).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
            MethodInfo setter = prop?.GetSetMethod(true);
            setter?.Invoke(null, new object[] { instance });
        }

        private static FarmPlot CreatePlot(Transform parent, string id, string selectedSeed = FarmContent.SeedPaddy)
        {
            var go = new GameObject("TestPlot_" + id);
            if (parent != null) go.transform.SetParent(parent, false);
            var plot = go.AddComponent<FarmPlot>();
            plot.ConfigureForBootstrap(id, "delta", selectedSeed, 0.18f);
            plot.EnsureCropInstance();
            return plot;
        }

        [Test]
        public void FullFarmingLoop_AllSteps_WorkAndNeverGrowInstantlyOnPlanting()
        {
            var host = new GameObject("FarmingLoopHost");
            try
            {
                FarmPlot plot = CreatePlot(host.transform, "delta_plot_01", FarmContent.SeedBrinjal);

                // Give player real seeds, compost, and mulch
                inventoryManager.TryAddItem(GameDataCatalog.GetItem(FarmContent.SeedPaddy), 3, InventoryManager.ItemGrantSource.Rewarded, out _);
                inventoryManager.TryAddItem(GameDataCatalog.GetItem(FarmContent.SeedBrinjal), 2, InventoryManager.ItemGrantSource.Rewarded, out _);
                inventoryManager.TryAddItem(GameDataCatalog.GetItem(FarmContent.FertilizerCompost), 2, InventoryManager.ItemGrantSource.Rewarded, out _);
                inventoryManager.TryAddItem(GameDataCatalog.GetItem(FarmContent.WeatherProtection), 1, InventoryManager.ItemGrantSource.Rewarded, out _);

                // 1 & 2. Find unclaimed plot -> Claim & prepare soil
                Assert.IsFalse(plot.IsClaimedByPlayer);
                Assert.IsTrue(plot.PerformNextAction(out _), "Claim + prepare soil should succeed.");
                Assert.IsTrue(plot.IsClaimedByPlayer);
                Assert.IsTrue(plot.SoilPrepared);

                // 3. Cycle seed in-world to Samba Paddy
                plot.SetSelectedSeed(FarmContent.SeedBrinjal);
                Assert.IsTrue(plot.CycleSelectedSeed(out _, requireOwnedSeed: true));
                Assert.AreEqual(FarmContent.SeedPaddy, plot.SelectedSeedItemId);

                // 4. Plant seed -> must NOT grow instantly!
                Assert.IsTrue(plot.PerformNextAction(out _), "Planting paddy seed should succeed.");
                Assert.IsTrue(plot.HasActiveCrop);
                Assert.AreEqual("crop_paddy", plot.Crop.PlantId);
                Assert.AreEqual(GrowthStage.Seed, plot.Crop.CurrentStage, "Planted crop must start as Seed, never instant harvestable.");
                Assert.IsFalse(plot.Crop.IsHarvestable);
                Assert.AreEqual(2, inventoryManager.GetItemCountById(FarmContent.SeedPaddy));

                // 5. Water dry plot
                float moistureBeforeWater = plot.SoilMoisture;
                Assert.IsTrue(plot.PerformNextAction(out _), "Watering dry plot should succeed.");
                Assert.Greater(plot.SoilMoisture, moistureBeforeWater + 0.3f);

                // 6. Apply compost via [F] quick care
                float fertilityBefore = plot.SoilFertility;
                Assert.IsTrue(plot.TryQuickCare(out _), "Quick care should apply compost when fertility is < 0.95.");
                Assert.Greater(plot.SoilFertility, fertilityBefore + 0.2f);
                Assert.AreEqual(1, inventoryManager.GetItemCountById(FarmContent.FertilizerCompost));

                // 8. Protect crop against harsh weather with straw mulch
                weatherSystem.ApplyPersistedWeather(WeatherType.HeavyRain);
                Assert.IsTrue(plot.TryQuickCare(out _), "Quick care should apply mulch during harsh weather.");
                Assert.IsTrue(plot.WeatherProtected);
                Assert.AreEqual(0, inventoryManager.GetItemCountById(FarmContent.WeatherProtection));

                // 7 & 9 & 10. Advance simulation over multiple days -> mature -> harvest into inventory
                weatherSystem.ApplyPersistedWeather(WeatherType.LightRain);
                for (int d = 0; d < 10 && !plot.Crop.IsHarvestable; d++)
                {
                    plot.WaterPlot(0.45f);
                    plot.AdvanceDailySimulation(0.05f, 0.25f, TamilNaduSeason.NortheastMonsoon, 1.0f, WeatherType.LightRain);
                }

                Assert.IsTrue(plot.Crop.IsHarvestable, "Watered & fertilized paddy should reach Harvestable after multi-day growth.");
                Assert.IsTrue(plot.PerformNextAction(out _), "Harvesting ripe crop should succeed.");
                Assert.GreaterOrEqual(inventoryManager.GetItemCountById(FarmContent.ProduceRice), 4);
                Assert.IsFalse(plot.HasActiveCrop, "Non-regrowing paddy plot should be ready for next planting after harvest.");
                Assert.IsFalse(plot.WeatherProtected);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void CropSimulation_RespondsToSeasonWeatherRainfallMoistureAndRegrowth()
        {
            var host = new GameObject("SimHost");
            try
            {
                FarmPlot wellWatered = CreatePlot(host.transform, "delta_sim_wet", FarmContent.SeedPaddy);
                FarmPlot droughtStricken = CreatePlot(host.transform, "delta_sim_dry", FarmContent.SeedPaddy);

                inventoryManager.TryAddItem(GameDataCatalog.GetItem(FarmContent.SeedPaddy), 4, InventoryManager.ItemGrantSource.Rewarded, out _);
                inventoryManager.TryAddItem(GameDataCatalog.GetItem(FarmContent.SeedBrinjal), 2, InventoryManager.ItemGrantSource.Rewarded, out _);
                inventoryManager.TryAddItem(GameDataCatalog.GetItem(FarmContent.WeatherProtection), 1, InventoryManager.ItemGrantSource.Rewarded, out _);

                wellWatered.ClaimPlot();
                wellWatered.PrepareSoil();
                wellWatered.TryPlant(out _);
                wellWatered.WaterPlot(0.75f);

                droughtStricken.ClaimPlot();
                droughtStricken.PrepareSoil();
                droughtStricken.TryPlant(out _);
                // Keep dry (0.18f moisture) and simulate hot dry weather
                for (int i = 0; i < 4; i++)
                {
                    wellWatered.WaterPlot(0.4f);
                    wellWatered.AdvanceDailySimulation(0.05f, 0.25f, TamilNaduSeason.NortheastMonsoon, 1.15f, WeatherType.LightRain);
                    droughtStricken.AdvanceDailySimulation(0.08f, 0.0f, TamilNaduSeason.Summer, 0.85f, WeatherType.HotClear);
                }

                float wetScore = (int)wellWatered.Crop.CurrentStage + wellWatered.Crop.GrowthProgress;
                float dryScore = (int)droughtStricken.Crop.CurrentStage + droughtStricken.Crop.GrowthProgress;
                Assert.Greater(wetScore, dryScore, "Preferred season + irrigation must significantly outpace droughted summer growth.");
                Assert.Greater(wellWatered.Crop.Health, droughtStricken.Crop.Health, "Drought + hot clear weather must damage unprotected crop health.");

                // Test rainfall increases soil moisture on an unwatered plot
                float beforeRain = droughtStricken.SoilMoisture;
                droughtStricken.AdvanceDailySimulation(0.04f, 0.30f, TamilNaduSeason.NortheastMonsoon, 1.0f, WeatherType.LightRain);
                Assert.Greater(droughtStricken.SoilMoisture, beforeRain);

                // Test mulch protection during Thunderstorm vs unprotected brinjal
                FarmPlot protectedBrinjal = CreatePlot(host.transform, "delta_mulched", FarmContent.SeedBrinjal);
                FarmPlot exposedBrinjal = CreatePlot(host.transform, "delta_exposed", FarmContent.SeedBrinjal);
                protectedBrinjal.ClaimPlot();
                protectedBrinjal.PrepareSoil();
                protectedBrinjal.TryPlant(out _);
                protectedBrinjal.WaterPlot(0.6f);
                protectedBrinjal.TryApplyWeatherProtection(out _);

                exposedBrinjal.ClaimPlot();
                exposedBrinjal.PrepareSoil();
                exposedBrinjal.TryPlant(out _);
                exposedBrinjal.WaterPlot(0.6f);

                protectedBrinjal.AdvanceDailySimulation(0.03f, 0.2f, TamilNaduSeason.Winter, 1f, WeatherType.Thunderstorm);
                exposedBrinjal.AdvanceDailySimulation(0.03f, 0.2f, TamilNaduSeason.Winter, 1f, WeatherType.Thunderstorm);
                Assert.IsTrue(protectedBrinjal.WeatherProtected);
                Assert.Greater(protectedBrinjal.Crop.Health, exposedBrinjal.Crop.Health, "Straw mulch must shield crop health during storms.");

                // Test perennial regrowth cycle for Country Brinjal
                for (int d = 0; d < 8 && !protectedBrinjal.Crop.IsHarvestable; d++)
                {
                    protectedBrinjal.WaterPlot(0.4f);
                    protectedBrinjal.AdvanceDailySimulation(0.04f, 0.1f, TamilNaduSeason.Winter, 1f, WeatherType.CoolClear);
                }
                Assert.IsTrue(protectedBrinjal.Crop.IsHarvestable);
                Assert.IsTrue(protectedBrinjal.TryHarvest(out int count, out string produceId));
                Assert.AreEqual(FarmContent.ProduceBrinjal, produceId);
                Assert.GreaterOrEqual(count, 2);
                Assert.IsTrue(protectedBrinjal.HasActiveCrop, "Regrowing brinjal must stay active on plot after harvest.");
                Assert.AreEqual(GrowthStage.Regrowing, protectedBrinjal.Crop.CurrentStage);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void DailyRoutine_FarmhouseAndSluice_AdvancePhasesAndIrrigateClaimedPlots()
        {
            var host = new GameObject("RoutineHost");
            try
            {
                FarmPlot claimed = CreatePlot(host.transform, "delta_claimed", FarmContent.SeedPaddy);
                FarmPlot unclaimed = CreatePlot(host.transform, "delta_unclaimed", FarmContent.SeedPaddy);
                claimed.ClaimPlot();
                claimed.PrepareSoil();
                inventoryManager.TryAddItem(GameDataCatalog.GetItem(FarmContent.SeedPaddy), 1, InventoryManager.ItemGrantSource.Rewarded, out _);
                claimed.TryPlant(out _);
                float unclaimedInitialMoisture = unclaimed.SoilMoisture;

                vegetationManager.DiscoverVegetationInScene();
                worldTime.OnDayChanged += (_, _, _) =>
                {
                    if (!worldTime.IsBatchAdvancing) vegetationManager.StepDailyBotanicalSimulation(1.0f);
                };
                worldTime.OnWorldTimeAdvanced += hours =>
                {
                    float days = (float)(hours / 24.0);
                    if (days > 0.05f) vegetationManager.StepDailyBotanicalSimulation(days);
                };

                var tomatoPlot = CreatePlot(host.transform, "delta_tomato_check", FarmContent.SeedTomato);
                tomatoPlot.ClaimPlot();
                tomatoPlot.PrepareSoil();
                inventoryManager.TryAddItem(GameDataCatalog.GetItem(FarmContent.SeedTomato), 1, InventoryManager.ItemGrantSource.Rewarded, out _);
                tomatoPlot.TryPlant(out _);
                tomatoPlot.WaterPlot(0.65f);
                vegetationManager.DiscoverVegetationInScene();

                var sluiceObj = new GameObject("irrigation_sluice");
                sluiceObj.transform.SetParent(host.transform, false);
                var sluice = sluiceObj.AddComponent<FarmRoutineInteractable>();
                sluice.Configure(FarmRoutineInteractable.RoutineAction.IrrigationSluice);

                var houseObj = new GameObject("village_house");
                houseObj.transform.SetParent(host.transform, false);
                var house = houseObj.AddComponent<FarmRoutineInteractable>();
                house.Configure(FarmRoutineInteractable.RoutineAction.FarmhouseRest);

                // Morning canal irrigation waters claimed plot only
                Assert.IsTrue(sluice.ExecuteRoutineAction(out _));
                Assert.Greater(claimed.SoilMoisture, 0.7f);
                Assert.AreEqual(unclaimedInitialMoisture, unclaimed.SoilMoisture, 0.001f);

                // Morning (08:00) -> Rest to Afternoon (14:00) on same day
                Assert.AreEqual(DayPhase.Morning, worldTime.CurrentDayPhase);
                Assert.IsTrue(house.ExecuteRoutineAction(out _));
                Assert.AreEqual(15, worldTime.Day);
                Assert.AreEqual(DayPhase.Afternoon, worldTime.CurrentDayPhase);
                Assert.AreEqual(14, worldTime.WholeHour);
                Assert.IsFalse(tomatoPlot.Crop.IsHarvestable, "5h rest within the same day must never make tomato harvestable.");

                // Afternoon (14:00) -> Rest to Evening (18:30) on same day
                Assert.IsTrue(house.ExecuteRoutineAction(out _));
                Assert.AreEqual(15, worldTime.Day);
                Assert.AreEqual(DayPhase.Evening, worldTime.CurrentDayPhase);
                Assert.AreEqual(18.5f, worldTime.HourOfDay, 0.01f);
                Assert.IsFalse(claimed.Crop.IsHarvestable, "Paddy must not mature on the day it was planted.");
                Assert.IsFalse(tomatoPlot.Crop.IsHarvestable, "Tomato must not mature on the day it was planted.");

                // Evening (18:30) -> Sleep until next Morning (07:00, Day 16)
                int dayBeforeSleep = worldTime.Day;
                Assert.IsTrue(house.ExecuteRoutineAction(out _));
                Assert.AreEqual(dayBeforeSleep + 1, worldTime.Day);
                Assert.AreEqual(DayPhase.Morning, worldTime.CurrentDayPhase);
                Assert.AreEqual(7, worldTime.WholeHour);
                Assert.IsFalse(claimed.Crop.IsHarvestable, "Paddy must still be growing on Day 16 morning.");

                // Advance multiple full days -> shorter Tomato (5d) finishes ahead of Paddy (10d)
                for (int d = 0; d < 4; d++)
                {
                    sluice.ExecuteRoutineAction(out _);
                    worldTime.AdvanceWorldSimulation(24.0);
                }
                Assert.IsTrue(tomatoPlot.Crop.IsHarvestable, "Watered Country Tomato should reach Harvestable after multi-day progression.");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void EconomyAndPersistence_BuySuppliesSellProduceAndRestoreIsolatedSave()
        {
            var host = new GameObject("EconomyPersistenceHost");
            try
            {
                // Build Arumugam NPC + VendorSystem + VendorInteraction
                var npcObj = new GameObject("Arumugam (Farmer)", typeof(UnityEngine.AI.NavMeshAgent), typeof(NPCNavigationController), typeof(NPCCharacter), typeof(VendorSystem), typeof(VendorInteraction));
                npcObj.transform.SetParent(host.transform, false);
                var npc = npcObj.GetComponent<NPCCharacter>();
                npc.SetCharacterProfile("Arumugam", "அருமுகம்", "Thanjavur", "Delta farmer");
                var vs = npcObj.GetComponent<VendorSystem>();
                vs.vendorId = "arumugam_farmer";
                vs.vendorName = "Arumugam";
                var vendor = npcObj.GetComponent<VendorInteraction>();
                vendor.ApplyConfiguration(
                    1200, 5000,
                    new System.Collections.Generic.List<VendorStockItem>
                    {
                        new VendorStockItem { itemId = FarmContent.SeedPaddy, displayNameEn = "Samba Paddy Seed", displayNameTa = "சாம்பா நெல் விதை", unitPrice = 12, quantity = 10, maxQuantity = 30 },
                        new VendorStockItem { itemId = FarmContent.FertilizerCompost, displayNameEn = "Field Compost", displayNameTa = "வயல் உரம்", unitPrice = 18, quantity = 8, maxQuantity = 20 }
                    },
                    new System.Collections.Generic.List<VendorStockItem>
                    {
                        new VendorStockItem { itemId = FarmContent.ProduceRice, displayNameEn = "Rice Grain", displayNameTa = "அரிசி", unitPrice = 30, quantity = 0, maxQuantity = 80 }
                    });

                // Player buys 2 paddy seeds (24 coins) and 1 compost (18 coins) = 42 coins
                int startCoins = inventoryManager.Currency; // 200
                Assert.IsTrue(vendor.TryBuyItem(FarmContent.SeedPaddy, 2, out _));
                Assert.IsTrue(vendor.TryBuyItem(FarmContent.FertilizerCompost, 1, out _));
                Assert.AreEqual(startCoins - 42, inventoryManager.Currency);
                Assert.AreEqual(1242, vendor.Wallet.CoinBalance);
                Assert.AreEqual(8, vendor.Wallet.GetStock(FarmContent.SeedPaddy));

                // Plant, grow, harvest rice, then sell to Arumugam
                FarmPlot plot = CreatePlot(host.transform, "delta_plot_01", FarmContent.SeedPaddy);
                plot.ClaimPlot();
                plot.PrepareSoil();
                plot.TryPlant(out _);
                plot.WaterPlot(0.75f);
                plot.TryQuickCare(out _); // compost boosts fertility
                plot.Crop.RestoreState("crop_paddy", worldTime.Day, GrowthStage.Harvestable, 0f, 1f);
                Assert.IsTrue(plot.TryHarvest(out int riceCount, out string riceId));
                Assert.AreEqual(FarmContent.ProduceRice, riceId);

                int coinsBeforeSell = inventoryManager.Currency;
                int expectedUnitPayout = vendor.GetEffectiveSellPayout(vendor.BuyStock[0]);
                Assert.IsTrue(vendor.TrySellItem(FarmContent.ProduceRice, riceCount, out _));
                Assert.AreEqual(coinsBeforeSell + riceCount * expectedUnitPayout, inventoryManager.Currency);
                Assert.AreEqual(1242 - riceCount * expectedUnitPayout, vendor.Wallet.CoinBalance);
                Assert.AreEqual(riceCount, vendor.Wallet.GetStock(FarmContent.ProduceRice));

                // Replant second crop with specific moisture/mulch and save isolated world state
                Assert.IsTrue(plot.TryPlant(out _));
                plot.WaterPlot(0.45f);
                plot.RestoreState(new SavedFarmPlotState
                {
                    plotId = "delta_plot_01",
                    regionId = "delta",
                    ownerId = "player",
                    soilMoisture = 0.72f,
                    soilFertility = 0.88f,
                    soilPrepared = true,
                    weatherProtected = true,
                    selectedSeedItemId = FarmContent.SeedPaddy,
                    lastTendedWorldDay = 15,
                    plantId = "crop_paddy",
                    growthStage = (int)GrowthStage.Flowering,
                    growthProgress = 0.4f,
                    plantedWorldDay = 10,
                    health = 0.91f
                });

                persistenceManager.MarkFarmerStarterKitGranted();
                persistenceManager.SaveWorldState();
                Assert.IsTrue(File.Exists(isolatedWorldSavePath));

                // Corrupt in-memory plot & vendor state to verify real disk reload
                plot.RestoreState(new SavedFarmPlotState { plotId = "delta_plot_01", ownerId = "", soilMoisture = 0.05f, soilFertility = 0.2f, soilPrepared = false, weatherProtected = false, plantId = "none" });
                vendor.ApplyConfiguration(50, 5000, null, null);

                persistenceManager.LoadAndApplyWorldState();

                Assert.IsTrue(plot.IsClaimedByPlayer);
                Assert.IsTrue(plot.SoilPrepared);
                Assert.IsTrue(plot.WeatherProtected);
                Assert.AreEqual(0.72f, plot.SoilMoisture, 0.01f);
                Assert.AreEqual(0.88f, plot.SoilFertility, 0.01f);
                Assert.IsTrue(plot.HasActiveCrop);
                Assert.AreEqual("crop_paddy", plot.Crop.PlantId);
                Assert.AreEqual(GrowthStage.Flowering, plot.Crop.CurrentStage);
                Assert.AreEqual(0.4f, plot.Crop.GrowthProgress, 0.01f);
                Assert.AreEqual(0.91f, plot.Crop.Health, 0.01f);
                Assert.AreEqual(1242 - riceCount * expectedUnitPayout, vendor.Wallet.CoinBalance);
                Assert.AreEqual(8, vendor.Wallet.GetStock(FarmContent.SeedPaddy));
                Assert.AreEqual(riceCount, vendor.Wallet.GetStock(FarmContent.ProduceRice));
                Assert.IsTrue(persistenceManager.IsFarmerStarterKitGranted);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void LocalizationAndHUD_EnglishAndTamilStringsAreValidAndRenderCleanly()
        {
            string[] requiredKeys =
            {
                "region.thanjavur",
                "farm.plot.claim", "farm.plot.prepare", "farm.plot.plant", "farm.plot.water",
                "farm.plot.maintain", "farm.plot.harvest", "farm.plot.harvested_regrow",
                "farm.plot.protected_yes", "farm.plot.protected_no", "farm.plot.weather_risk",
                "farm.plot.water_low", "farm.plot.care_hints", "farm.seed.cycled",
                "farm.sluice.prompt", "farm.sluice.watered", "farm.house.afternoon",
                "farm.house.evening", "farm.house.morning", "farm.house.advanced",
                "farm.routine.morning", "farm.routine.afternoon", "farm.routine.evening",
                "season.ne_monsoon", "weather.heavy_rain", "weather.hot_clear"
            };

            foreach (string key in requiredKeys)
            {
                Assert.IsTrue(LocalizationDatabase.TryGetEntryForTests(key, out var entry), $"Missing key: {key}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.english), $"Empty English for {key}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.tamil), $"Empty Tamil for {key}");
                Assert.IsFalse(entry.english.StartsWith("missing."), $"Placeholder English for {key}");
                Assert.IsFalse(entry.tamil.StartsWith("missing."), $"Placeholder Tamil for {key}");
                Assert.IsTrue(Regex.IsMatch(entry.tamil, @"[\u0B80-\u0BFF]"), $"Expected Tamil script characters in {key}: {entry.tamil}");
            }

            // Test AgricultureMoistureHUD live Plot binding & English <-> Tamil switching
            var hudHost = new GameObject("FarmHUDHost");
            try
            {
                var hudRoot = new GameObject("HudRoot");
                hudRoot.transform.SetParent(hudHost.transform, false);

                var cropName = new GameObject("Crop", typeof(Text)).GetComponent<Text>();
                var climate = new GameObject("Climate", typeof(Text)).GetComponent<Text>();
                var moistureVal = new GameObject("MoistureVal", typeof(Text)).GetComponent<Text>();
                var moistureBar = new GameObject("MoistureBar", typeof(Image)).GetComponent<Image>();
                var growthBar = new GameObject("GrowthBar", typeof(Image)).GetComponent<Image>();
                var warning = new GameObject("Warning", typeof(Text));
                cropName.transform.SetParent(hudRoot.transform, false);
                climate.transform.SetParent(hudRoot.transform, false);
                moistureVal.transform.SetParent(hudRoot.transform, false);
                moistureBar.transform.SetParent(hudRoot.transform, false);
                growthBar.transform.SetParent(hudRoot.transform, false);
                warning.transform.SetParent(hudRoot.transform, false);

                var hud = hudHost.AddComponent<AgricultureMoistureHUD>();
                SetField(hud, "hudRoot", hudRoot);
                SetField(hud, "cropNameText", cropName);
                SetField(hud, "climateText", climate);
                SetField(hud, "moistureValueText", moistureVal);
                SetField(hud, "moistureFillBar", moistureBar);
                SetField(hud, "growthProgressBar", growthBar);
                SetField(hud, "droughtWarningIndicator", warning);

                FarmPlot plot = CreatePlot(hudHost.transform, "delta_hud_plot", FarmContent.SeedPaddy);
                plot.ClaimPlot();
                plot.PrepareSoil();
                inventoryManager.TryAddItem(GameDataCatalog.GetItem(FarmContent.SeedPaddy), 1, InventoryManager.ItemGrantSource.Rewarded, out _);
                plot.TryPlant(out _);

                hud.SetFocusedPlot(plot);
                Assert.IsTrue(hudRoot.activeSelf);
                Assert.IsTrue(warning.activeSelf, "Low soil moisture (<30%) should activate warning banner.");
                Assert.IsTrue(cropName.text.Contains("Samba Rice Paddy"));

                localizationManager.SetLanguage(Language.Tamil);
                hud.RefreshHUD();
                Assert.IsTrue(Regex.IsMatch(cropName.text, @"[\u0B80-\u0BFF]"), "Crop header must switch to Tamil.");
                Assert.IsTrue(Regex.IsMatch(warning.GetComponent<Text>().text, @"[\u0B80-\u0BFF]"), "Warning text must switch to Tamil.");
            }
            finally
            {
                Object.DestroyImmediate(hudHost);
            }
        }

        private static void SetField(object target, string name, object value)
        {
            var f = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            f?.SetValue(target, value);
        }
    }
}
#endif
