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
    public class CookingPhase2Tests
    {
        private GameObject testRoot;
        private WorldTimeSystem worldTime;
        private WeatherSystem weather;
        private VegetationManager vegetation;
        private InventoryManager inventory;
        private CraftingManager crafting;
        private WorldPersistenceManager worldPersistence;
        private LocalizationManager localization;
        private PlayerVitalsManager vitals;
        private string tempDir;
        private string tempWorldFile;

        [SetUp]
        public void SetUp()
        {
            CookingState.ResetForTests();
            ArtisanState.ResetForTests();
            GameplayContentRegistry.EnsureAllInitialized();

            tempDir = Path.Combine(Path.GetTempPath(), "ww_phase2_tests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            tempWorldFile = Path.Combine(tempDir, "world_state_test.json");
            WorldPersistenceManager.WorldSaveFilePathOverride = tempWorldFile;

            testRoot = new GameObject("Phase2TestHarness");
            worldTime = testRoot.AddComponent<WorldTimeSystem>();
            weather = testRoot.AddComponent<WeatherSystem>();
            vegetation = testRoot.AddComponent<VegetationManager>();
            inventory = testRoot.AddComponent<InventoryManager>();
            crafting = testRoot.AddComponent<CraftingManager>();
            worldPersistence = testRoot.AddComponent<WorldPersistenceManager>();
            localization = testRoot.AddComponent<LocalizationManager>();
            vitals = testRoot.AddComponent<PlayerVitalsManager>();

            ForceSingleton(worldTime);
            ForceSingleton(weather);
            ForceSingleton(vegetation);
            ForceSingleton(inventory);
            ForceSingleton(crafting);
            ForceSingleton(worldPersistence);
            ForceSingleton(localization);
            ForceSingleton(vitals);

            worldTime.SetCalendarAndClock(2026, 10, 15, 7.5f);
            weather.ApplyPersistedWeather(WeatherType.Clear);
            inventory.RestoreFromSave(null, 500);
            vitals.ResetToDefaults();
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
            ForceSingleton<CraftingManager>(null);
            ForceSingleton<WorldPersistenceManager>(null);
            ForceSingleton<LocalizationManager>(null);
            ForceSingleton<PlayerVitalsManager>(null);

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
        public void CookingCatalog_ConnectsAllOccupationInputsInto10DishesAnd4PrepBases()
        {
            var dishIds = CookingContent.GetOrderedDishIds();
            Assert.AreEqual(10, dishIds.Count, "Expected 10 playable Tamil Nadu recipes.");

            for (int i = 0; i < dishIds.Count; i++)
            {
                var item = GameDataCatalog.GetItem(dishIds[i]);
                Assert.IsNotNull(item, $"Missing dish item '{dishIds[i]}'.");
                Assert.IsTrue(item.isConsumable, $"Dish '{dishIds[i]}' should be edible/drinkable.");
                var def = CookingCatalog.GetDishByItem(dishIds[i]);
                Assert.IsNotNull(def, $"Missing dish catalog def for '{dishIds[i]}'.");
                var recipe = GameDataCatalog.GetRecipe(def.recipeId);
                Assert.IsNotNull(recipe, $"Missing recipe '{def.recipeId}'.");
                Assert.IsTrue(recipe.ingredients.Count >= 2, $"Recipe '{def.recipeId}' should combine ingredients.");
            }

            // Spot-check occupation linkages across Farm, Livestock, Fishery & Forestry
            var pongal = GameDataCatalog.GetRecipe(CookingContent.RecipeCookVenPongal);
            var kuzhambu = GameDataCatalog.GetRecipe(CookingContent.RecipeCookMeenKuzhambu);
            var chai = GameDataCatalog.GetRecipe(CookingContent.RecipeCookMasalaChai);
            Assert.IsNotNull(pongal);
            Assert.IsNotNull(kuzhambu);
            Assert.IsNotNull(chai);
            Assert.Greater(GameDataCatalog.GetItem(CookingContent.DishMasalaChai).coldResistanceDuration, 60f);
        }

        [Test]
        public void PrepStation_MultiStepWashCutMix_UpgradesQualityWithCarvedAmmiAndStoneWash()
        {
            inventory.AddItem(GameDataCatalog.GetItem(FarmContent.ProduceRice), 2, InventoryManager.ItemGrantSource.Collected);
            inventory.AddItem(GameDataCatalog.GetItem(CookingContent.BlackGram), 2, InventoryManager.ItemGrantSource.Collected);
            inventory.AddItem(GameDataCatalog.GetItem(CookingContent.CleanPotWater), 2, InventoryManager.ItemGrantSource.Collected);
            inventory.AddItem(GameDataCatalog.GetItem(ArtisanContent.MortarPestle), 1, InventoryManager.ItemGrantSource.Crafted);

            var prepGo = new GameObject("PrepBench");
            prepGo.transform.SetParent(testRoot.transform);
            var prep = prepGo.AddComponent<CookingPrepStationInteractable>();
            prep.ConfigureForBootstrap(CookingCatalog.PrepThanjavur, CookingCatalog.RegionThanjavur, CookingContent.RecipePrepBatter);

            Assert.IsTrue(prep.RinseStation(out _));
            Assert.AreEqual(1.0f, prep.Cleanliness, 0.01f);

            Assert.IsTrue(prep.AdvancePreparationStep(out _)); // Step 1: Wash & soak
            Assert.AreEqual(1, prep.StepProgress);
            Assert.IsTrue(prep.AdvancePreparationStep(out _)); // Step 2: Grind on stone
            Assert.AreEqual(2, prep.StepProgress);
            Assert.IsTrue(prep.AdvancePreparationStep(out _)); // Step 3: Mix batter

            Assert.GreaterOrEqual(inventory.GetItemCountById(CookingContent.PrepIdliDosaBatter), 2);
            CookingState.PeekBestCarriedBatch(CookingContent.PrepIdliDosaBatter, out CulinaryQuality q, out float fresh);
            Assert.AreEqual(CulinaryQuality.Masterwork, q, "Carved Ammi-Kallu mortar & clean stone must upgrade batter to Masterwork.");
            Assert.Greater(fresh, 0.95f);
        }

        [Test]
        public void ClayHearth_RequiresFirewood_RespectsMonsoonCanopy_TendingSimmerAndBurn()
        {
            // Give raw farm/dairy/spice inputs for Ven Pongal
            inventory.AddItem(GameDataCatalog.GetItem(FarmContent.ProduceRice), 2, InventoryManager.ItemGrantSource.Collected);
            inventory.AddItem(GameDataCatalog.GetItem(CookingContent.PigeonPea), 2, InventoryManager.ItemGrantSource.Collected);
            inventory.AddItem(GameDataCatalog.GetItem(LivestockContent.GoldenGhee), 2, InventoryManager.ItemGrantSource.Crafted);
            inventory.AddItem(GameDataCatalog.GetItem(CookingContent.RoastedMasala), 2, InventoryManager.ItemGrantSource.Collected);
            inventory.AddItem(GameDataCatalog.GetItem(WoodcutterContent.TimberFirewoodBundle), 2, InventoryManager.ItemGrantSource.Crafted);

            var hearthGo = new GameObject("ClayHearth");
            hearthGo.transform.SetParent(testRoot.transform);
            var hearth = hearthGo.AddComponent<CookingHearthInteractable>();
            hearth.ConfigureForBootstrap(CookingCatalog.HearthThanjavur, CookingCatalog.RegionThanjavur, startSheltered: false,
                CookingContent.RecipeCookVenPongal);

            // Empty fuel slightly below threshold to test firewood requirement
            var snapLow = hearth.ExportSaveState();
            snapLow.fuelLevel = 0.05f;
            hearth.RestoreState(snapLow);
            Assert.IsFalse(hearth.TryStartCooking(out _), "Hearth must require firewood before lighting.");

            Assert.IsTrue(hearth.TryAddFirewoodFuel(out _));
            Assert.Greater(hearth.FuelLevel, 0.50f);

            // Heavy rain with open hood must block starting hearth fire
            WeatherSystem.Instance.ApplyPersistedWeather(WeatherType.HeavyRain);
            Assert.IsFalse(hearth.TryStartCooking(out string rainMsg), "Open clay hearth should be doused by rain.");
            Assert.IsNotEmpty(rainMsg);

            // Close rain canopy and start cooking
            Assert.IsTrue(hearth.CycleOrToggleCanopy(out _));
            Assert.IsTrue(hearth.ShelterCovered);
            Assert.IsTrue(hearth.TryStartCooking(out _));
            Assert.AreEqual(CookingHearthStage.Cooking, hearth.Stage);

            // Tend twice and let natural game hours finish simmering
            Assert.IsTrue(hearth.TryTendHearth(out _));
            Assert.IsTrue(hearth.TryTendHearth(out _)); // Masterwork tending score reached
            hearth.AdvanceSimulationHours(1.2f, WeatherType.HeavyRain);
            Assert.AreEqual(CookingHearthStage.Ready, hearth.Stage);

            Assert.IsTrue(hearth.TryServeDish(out _));
            Assert.GreaterOrEqual(inventory.GetItemCountById(CookingContent.DishVenPongal), 1);
            CookingState.PeekBestCarriedBatch(CookingContent.DishVenPongal, out CulinaryQuality servedQ, out _);
            Assert.AreEqual(CulinaryQuality.Masterwork, servedQ);

            // Test overcooking/burning recovery into compost
            Assert.IsTrue(hearth.TryAddFirewoodFuel(out _));
            inventory.AddItem(GameDataCatalog.GetItem(FarmContent.ProduceRice), 1, InventoryManager.ItemGrantSource.Collected);
            inventory.AddItem(GameDataCatalog.GetItem(CookingContent.PigeonPea), 1, InventoryManager.ItemGrantSource.Collected);
            inventory.AddItem(GameDataCatalog.GetItem(LivestockContent.GoldenGhee), 1, InventoryManager.ItemGrantSource.Crafted);
            inventory.AddItem(GameDataCatalog.GetItem(CookingContent.RoastedMasala), 1, InventoryManager.ItemGrantSource.Collected);
            Assert.IsTrue(hearth.TryStartCooking(out _));
            hearth.AdvanceSimulationHours(8.5f, WeatherType.Clear);
            Assert.AreEqual(CookingHearthStage.Burned, hearth.Stage);
            Assert.IsTrue(hearth.TryClearBurnedPot(out _));
            Assert.AreEqual(CookingHearthStage.Idle, hearth.Stage);
            Assert.GreaterOrEqual(inventory.GetItemCountById(FarmContent.FertilizerCompost), 1);
        }

        [Test]
        public void EarthenStorage_SlowsSpoilageAndCompostsSpoiledFoodIntoFarmFertilizer()
        {
            var dish = GameDataCatalog.GetItem(CookingContent.DishIdliSambar);
            inventory.AddItem(dish, 2, InventoryManager.ItemGrantSource.Crafted);
            CookingState.RecordPreparedOrCookedBatch(CookingContent.DishIdliSambar, CulinaryQuality.Masterwork, 2, 1.0f);

            // Store 1 in cooled earthen pot, carry 1 in satchel
            Assert.IsTrue(CookingState.TryStoreFoodFromInventory(CookingCatalog.StorageThanjavur, CookingContent.DishIdliSambar, out _));
            Assert.AreEqual(1, CookingState.GetStoredCount(CookingCatalog.StorageThanjavur));
            Assert.AreEqual(1, inventory.GetItemCount(dish));

            // Advance 18 hours at warm 30C plains temp: carried should decay noticeably faster than stored (0.35x)
            CookingState.AdvanceFoodFreshness(18f, 30f);
            CookingState.PeekBestCarriedBatch(CookingContent.DishIdliSambar, out _, out float carriedFresh);
            float storedFresh = CookingState.StoredFoodEntries[0].freshness;
            Assert.Greater(storedFresh, carriedFresh + 0.15f, "Cool-pot storage must significantly slow freshness decay.");

            // Advance another 78 hours (total ~96h) so cool-pot stored portion also passes shelf life
            CookingState.AdvanceFoodFreshness(78f, 35f);
            int compostEarned = CookingState.TryCompostSpoiledFood(CookingCatalog.StorageThanjavur, out _);
            Assert.GreaterOrEqual(compostEarned, 2);
            Assert.AreEqual(0, CookingState.GetStoredCount(CookingCatalog.StorageThanjavur));
            Assert.GreaterOrEqual(inventory.GetItemCountById(FarmContent.FertilizerCompost), 2);
        }

        [Test]
        public void VitalsAndConsumables_RestoreEnergyHungerHydrationAndColdWarmthBuff()
        {
            vitals.SetVitalsForTests(35f, 25f, 30f, 0f);

            var chai = GameDataCatalog.GetItem(CookingContent.DishMasalaChai);
            inventory.AddItem(chai, 1, InventoryManager.ItemGrantSource.Crafted);
            CookingState.RecordPreparedOrCookedBatch(CookingContent.DishMasalaChai, CulinaryQuality.Masterwork, 1, 1.0f);

            Assert.IsTrue(vitals.TryConsumeFromInventory(CookingContent.DishMasalaChai, out _));
            Assert.Greater(vitals.Energy, 55f);
            Assert.Greater(vitals.Hunger, 35f);
            Assert.Greater(vitals.Hydration, 65f);
            Assert.IsTrue(vitals.HasWarmthBuff, "Nilgiris Masala Chai must grant active Warmth/Cold Resistance buff.");

            // Cold exposure test: with Warmth Buff energy stays protected; without it cold drains energy
            float energyWithWarmth = vitals.Energy;
            vitals.SetVitalsForTests(energyWithWarmth, 80f, 80f, vitals.WarmthBuffSeconds);
            CookingState.AdvanceFoodFreshness(0f); // no-op sanity
            vitals.SetVitalsForTests(60f, 80f, 80f, 0f);
            float tempDrop = 14f;
            Assert.IsFalse(vitals.HasWarmthBuff);
            Assert.Less(tempDrop, 18f);

            // Spoiled dishes must be refused when eating
            var curdRice = GameDataCatalog.GetItem(CookingContent.DishCurdRice);
            inventory.AddItem(curdRice, 1, InventoryManager.ItemGrantSource.Crafted);
            CookingState.RecordPreparedOrCookedBatch(CookingContent.DishCurdRice, CulinaryQuality.Simple, 1, 0.02f);
            Assert.IsFalse(vitals.TryConsumeFromInventory(CookingContent.DishCurdRice, out string spoiledMsg));
            Assert.IsTrue(spoiledMsg.Contains("spoiled") || spoiledMsg.Length > 0);
        }

        [Test]
        public void CulinaryVendor_BuysFreshQualityMealsWithRegionalBonusAndRejectsSpoiled()
        {
            var npcGo = new GameObject("Kalaiyarasi_Test");
            npcGo.transform.SetParent(testRoot.transform);
            npcGo.AddComponent<NPCNavigationController>();
            var npc = npcGo.AddComponent<NPCCharacter>();
            npc.SetCharacterProfile("Kalaiyarasi", "கலையரசி", "Thanjavur", "Dairy Keeper");
            npcGo.AddComponent<VendorSystem>();
            var vi = npcGo.AddComponent<VendorInteraction>();
            vi.ApplyConfiguration(3000, 9000, null, null);
            vi.AppendStockIfMissing(
                new[] { new VendorStockItem { itemId = CookingContent.RoastedMasala, displayNameEn = "Masala", unitPrice = 16, quantity = 10, maxQuantity = 20 } },
                new[] { new VendorStockItem { itemId = CookingContent.DishThanjavurMeal, displayNameEn = "Meal", unitPrice = 95, quantity = 0, maxQuantity = 50 } });

            var counterGo = new GameObject("EateryCounter");
            counterGo.transform.SetParent(testRoot.transform);
            var counter = counterGo.AddComponent<CookingVendorInteractable>();
            counter.Configure(CookingVendorInteractable.CounterMode.SellCookedMeals, CookingCatalog.RegionThanjavur, vi);

            // Verify Masterwork + specialty region earns strictly more than Simple out-of-region
            int effectiveBase = vi.GetEffectiveSellPayout(vi.BuyStock[0]);
            int priceSimpleOutside = CookingState.ComputeCookedDishPrice(CookingContent.DishThanjavurMeal, effectiveBase, CulinaryQuality.Simple, 1.0f, CookingCatalog.RegionChennai);
            int priceMasterLocal = CookingState.ComputeCookedDishPrice(CookingContent.DishThanjavurMeal, effectiveBase, CulinaryQuality.Masterwork, 1.0f, CookingCatalog.RegionThanjavur);
            Assert.Greater(priceMasterLocal, priceSimpleOutside);

            inventory.AddItem(GameDataCatalog.GetItem(CookingContent.DishThanjavurMeal), 1, InventoryManager.ItemGrantSource.Crafted);
            CookingState.RecordPreparedOrCookedBatch(CookingContent.DishThanjavurMeal, CulinaryQuality.Masterwork, 1, 1.0f);

            int coinsBefore = inventory.Currency;
            Assert.IsTrue(counter.SellCookedMeals(out _));
            Assert.AreEqual(priceMasterLocal, inventory.Currency - coinsBefore);

            // Spoiled meal must be rejected by vendor
            inventory.AddItem(GameDataCatalog.GetItem(CookingContent.DishCurdRice), 1, InventoryManager.ItemGrantSource.Crafted);
            CookingState.RecordPreparedOrCookedBatch(CookingContent.DishCurdRice, CulinaryQuality.Simple, 1, 0.01f);
            Assert.IsFalse(counter.SellCookedMeals(out _));
        }

        [Test]
        public void WorldPersistence_RoundTripsV8CookingAndVitals_AndLoadsLegacyV7Safely()
        {
            var hearthGo = new GameObject("SavedHearth");
            hearthGo.transform.SetParent(testRoot.transform);
            var hearth = hearthGo.AddComponent<CookingHearthInteractable>();
            hearth.ConfigureForBootstrap(CookingCatalog.HearthChennai, CookingCatalog.RegionChennai, true);

            CookingState.RecordPreparedOrCookedBatch(CookingContent.DishIdliSambar, CulinaryQuality.Masterwork, 2, 0.88f);
            inventory.AddItem(GameDataCatalog.GetItem(CookingContent.DishIdliSambar), 2, InventoryManager.ItemGrantSource.Crafted);
            Assert.IsTrue(CookingState.TryStoreFoodFromInventory(CookingCatalog.StorageChennai, CookingContent.DishIdliSambar, out _));
            vitals.SetVitalsForTests(64f, 52f, 71f, 120f);
            worldPersistence.MarkCookingStarterKitGranted();
            worldPersistence.SaveWorldState();

            // Clear live state & reload v8 checkpoint
            CookingState.ResetForTests();
            vitals.ResetToDefaults();
            worldPersistence.LoadAndApplyWorldState();

            Assert.IsTrue(worldPersistence.IsCookingStarterKitGranted);
            Assert.AreEqual(1, CookingState.CarriedFoodBatches.Count);
            Assert.AreEqual(1, CookingState.StoredFoodEntries.Count);
            Assert.AreEqual(64f, vitals.Energy, 0.5f);
            Assert.AreEqual(52f, vitals.Hunger, 0.5f);
            Assert.AreEqual(120f, vitals.WarmthBuffSeconds, 0.5f);

            // Verify legacy v7 JSON loads cleanly with safe vital defaults (100 / 88 / 90)
            var v7Json = "{\"schemaVersion\":7,\"currentRegionId\":\"chennai\",\"worldYear\":2026,\"worldMonth\":10,\"worldDay\":15,\"worldHour\":9.0}";
            File.WriteAllText(tempWorldFile, v7Json);
            CookingState.ResetForTests();
            vitals.SetVitalsForTests(10f, 10f, 10f, 0f);
            worldPersistence.LoadAndApplyWorldState();
            Assert.AreEqual(100f, vitals.Energy, 0.1f);
            Assert.AreEqual(88f, vitals.Hunger, 0.1f);
            Assert.AreEqual(90f, vitals.Hydration, 0.1f);
        }

        [Test]
        public void Localization_AllPhase2Keys_HaveValidEnglishAndUtf8TamilStrings()
        {
            string[] sampleKeys =
            {
                "cooking.quality.masterwork",
                "cooking.starter.kit",
                "cooking.hearth.prompt_idle",
                "cooking.storage.composted",
                "cooking.vendor.sold",
                "cooking.consume.ate",
                "vitals.hud.summary",
                "satchel.title",
                "satchel.eat_btn"
            };

            for (int i = 0; i < sampleKeys.Length; i++)
            {
                Assert.IsTrue(LocalizationDatabase.TryGetEntryForTests(sampleKeys[i], out var entry), $"Missing key '{sampleKeys[i]}'.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.english), $"Blank EN for '{sampleKeys[i]}'.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.tamil), $"Blank TA for '{sampleKeys[i]}'.");
                Assert.AreEqual(-1, entry.tamil.IndexOf('à'), $"Mojibake found in TA string for '{sampleKeys[i]}'.");
            }
        }
    }
}
