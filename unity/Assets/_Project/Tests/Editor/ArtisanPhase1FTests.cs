#if UNITY_EDITOR
using System;
using System.Collections.Generic;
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
    public class ArtisanPhase1FTests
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
                "ww_phase1f_test_" + Guid.NewGuid().ToString("N"),
                "world_state.json");
            Directory.CreateDirectory(Path.GetDirectoryName(isolatedWorldSavePath));
            WorldPersistenceManager.WorldSaveFilePathOverride = isolatedWorldSavePath;

            ArtisanContent.EnsureInitialized();
            ArtisanState.ResetForTests();

            managersHost = new GameObject("Phase1F_TestManagers");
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
            worldTime.SetCalendarAndClock(2026, 10, 15, 7.5f);
            weatherSystem.ApplyPersistedWeather(WeatherType.Clear);
            inventoryManager.RestoreFromSave(null, 400);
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
            ForceSingleton<ArtisanStatusHUD>(null);
            ArtisanState.ResetForTests();

            PlayerPrefs.SetInt(LocalizationManager.PlayerPrefsKey, (int)savedLanguagePref);
            PlayerPrefs.Save();
        }

        private static void ForceSingleton<T>(T instance) where T : Component
        {
            PropertyInfo prop = typeof(T).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
            MethodInfo setter = prop?.GetSetMethod(true);
            setter?.Invoke(null, new object[] { instance });
        }

        private static ArtisanResourceNodeInteractable CreateNode(Transform parent, string nodeId, string regionId)
        {
            var go = new GameObject(nodeId);
            if (parent != null) go.transform.SetParent(parent, false);
            var node = go.AddComponent<ArtisanResourceNodeInteractable>();
            node.ConfigureForBootstrap(nodeId, regionId);
            return node;
        }

        private static ArtisanStationInteractable CreateBench(Transform parent, string id, string region, ArtisanOccupationKind kind, params string[] recipes)
        {
            var go = new GameObject(id);
            if (parent != null) go.transform.SetParent(parent, false);
            var station = go.AddComponent<ArtisanStationInteractable>();
            station.ConfigureBench(id, region, kind, recipes);
            return station;
        }

        private static ArtisanStationInteractable CreateCuring(Transform parent, string curingId, string region)
        {
            var go = new GameObject(curingId);
            if (parent != null) go.transform.SetParent(parent, false);
            var station = go.AddComponent<ArtisanStationInteractable>();
            station.ConfigureCuring(curingId, region);
            return station;
        }

        private static VendorInteraction CreateVendor(Transform parent, string npcId, string name,
            List<VendorStockItem> sellStock, List<VendorStockItem> buyStock)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<NPCNavigationController>();
            go.AddComponent<NPCCharacter>();
            var vs = go.AddComponent<VendorSystem>();
            vs.vendorId = npcId;
            vs.vendorName = name;
            var vi = go.AddComponent<VendorInteraction>();
            vi.ApplyConfiguration(2500, 8000, sellStock, buyStock);
            return vi;
        }

        [Test]
        public void MamallapuramStoneCarver_QuarryHoneSculptOilCureAndSellWithSundaram()
        {
            var host = new GameObject("MamallapuramTestHost");
            try
            {
                ArtisanResourceNodeInteractable granite = CreateNode(host.transform, ArtisanCatalog.NodeMamallapuramGranite1, "mamallapuram");
                ArtisanStationInteractable bench = CreateBench(host.transform, "mamallapuram_bench", "mamallapuram", ArtisanOccupationKind.StoneCarver,
                    ArtisanContent.RecipeCarveStoneLamp, ArtisanContent.RecipeShapeRelief);
                ArtisanStationInteractable oilBed = CreateCuring(host.transform, ArtisanCatalog.CuringMamallapuramOilBed, "mamallapuram");
                vegetationManager.DiscoverVegetationInScene();

                // Quarrying granite requires a Tempered Chisel.
                Assert.IsFalse(granite.TryGather(out string needChisel));
                Assert.IsTrue(needChisel.Contains("Chisel") || needChisel.Contains("need"));

                inventoryManager.AddItem(GameDataCatalog.GetItem(ArtisanContent.TemperedChisel), 1, InventoryManager.ItemGrantSource.Rewarded);
                inventoryManager.AddItem(GameDataCatalog.GetItem(ArtisanContent.CarvingOil), 2, InventoryManager.ItemGrantSource.Rewarded);
                inventoryManager.AddItem(GameDataCatalog.GetItem(ArtisanContent.WhetstoneBlock), 1, InventoryManager.ItemGrantSource.Rewarded);

                // Quarry 4 granite blocks -> sharpness drops noticeably.
                for (int i = 0; i < 4; i++)
                {
                    Assert.IsTrue(granite.TryGather(out _), $"Granite quarry step {i} should succeed.");
                }
                Assert.AreEqual(4, inventoryManager.GetItemCountById(ArtisanContent.RawGranite));
                Assert.AreEqual(0, granite.RemainingStock);
                Assert.Less(ArtisanState.ChiselSharpness, 0.6f);

                // Hone with whetstone [F] -> restores sharpness to 100%.
                Assert.IsTrue(granite.TryQuickCare(out string honedMsg));
                Assert.IsTrue(honedMsg.Contains("Honed"));
                Assert.AreEqual(1.0f, ArtisanState.ChiselSharpness, 0.001f);
                Assert.AreEqual(0, inventoryManager.GetItemCountById(ArtisanContent.WhetstoneBlock));

                // Carve Granite Vilakku -> switch to Shape Oiled Relief Slab -> Load Sesame-Oil Bed (non-instant).
                Assert.IsTrue(bench.TryCraftActiveRecipe(out _));
                Assert.AreEqual(1, inventoryManager.GetItemCountById(ArtisanContent.StoneLamp));

                Assert.IsTrue(bench.CycleRecipe(out _));
                Assert.IsTrue(bench.TryCraftActiveRecipe(out _));
                Assert.AreEqual(1, inventoryManager.GetItemCountById(ArtisanContent.WetReliefSlab));

                Assert.IsTrue(oilBed.TryUseCuringStation(out _));
                Assert.AreEqual(1, oilBed.ActiveBatchCount);
                Assert.AreEqual(0, oilBed.ReadyOutputCount, "Oil seasoning must not finish instantaneously.");

                worldTime.AdvanceWorldSimulation(12.0); // 0.5 days >= 0.45 requiredDays
                Assert.AreEqual(0, oilBed.ActiveBatchCount);
                Assert.AreEqual(1, oilBed.ReadyOutputCount);

                Assert.IsTrue(oilBed.TryUseCuringStation(out _));
                Assert.AreEqual(1, inventoryManager.GetItemCountById(ArtisanContent.CuredNandiRelief));

                // Sell lamp & cured relief via Sundaram's export crate.
                var sundaram = CreateVendor(host.transform, MamallapuramShoreContent.NpcSundaram, "Sundaram",
                    new List<VendorStockItem>
                    {
                        new VendorStockItem { itemId = ArtisanContent.WhetstoneBlock, unitPrice = 14, quantity = 10, maxQuantity = 30 }
                    },
                    new List<VendorStockItem>
                    {
                        new VendorStockItem { itemId = ArtisanContent.StoneLamp, unitPrice = 88, quantity = 0, maxQuantity = 40 },
                        new VendorStockItem { itemId = ArtisanContent.CuredNandiRelief, unitPrice = 195, quantity = 0, maxQuantity = 40 }
                    });

                var depotGo = new GameObject("CarverExportCrate");
                depotGo.transform.SetParent(host.transform, false);
                var exportDepot = depotGo.AddComponent<ArtisanVendorInteractable>();
                exportDepot.Configure(ArtisanVendorInteractable.DepotAction.SellGoods, ArtisanOccupationKind.StoneCarver, sundaram);

                int coinsBefore = inventoryManager.Currency;
                int expectedPayout = sundaram.VendorSystem.CalculateBarterPayout(88) + sundaram.VendorSystem.CalculateBarterPayout(195);
                Assert.IsTrue(exportDepot.SellRegionalGoods(out _));
                Assert.AreEqual(coinsBefore + expectedPayout, inventoryManager.Currency);
                Assert.AreEqual(2500 - expectedPayout, sundaram.Wallet.CoinBalance);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void ChettinadTileArtisan_GatherPressWeatherSensitiveCureRinseAndSellWithVelu()
        {
            var host = new GameObject("ChettinadTestHost");
            try
            {
                ArtisanResourceNodeInteractable oxidePit = CreateNode(host.transform, ArtisanCatalog.NodeChettinadOxidePit, "chettinad");
                ArtisanResourceNodeInteractable teakStack = CreateNode(host.transform, ArtisanCatalog.NodeChettinadTeakStack, "chettinad");
                ArtisanStationInteractable bench = CreateBench(host.transform, "chettinad_bench", "chettinad", ArtisanOccupationKind.ChettinadTile,
                    ArtisanContent.RecipePressTile, ArtisanContent.RecipeCarveTeak);
                ArtisanStationInteractable waterTank = CreateCuring(host.transform, ArtisanCatalog.CuringChettinadWaterTank, "chettinad");
                vegetationManager.DiscoverVegetationInScene();

                inventoryManager.AddItem(GameDataCatalog.GetItem(ArtisanContent.MineralOxide), 2, InventoryManager.ItemGrantSource.Rewarded);
                inventoryManager.AddItem(GameDataCatalog.GetItem(ArtisanContent.TeakPolish), 1, InventoryManager.ItemGrantSource.Rewarded);

                Assert.IsTrue(oxidePit.TryGather(out _)); // RiverSandLime x2
                Assert.IsTrue(teakStack.TryGather(out _)); // TeakScrap x1
                Assert.IsTrue(teakStack.TryGather(out _)); // TeakScrap x2

                // Press Wet Tile + Carve Teak Rosette -> Mould Cleanliness decreases, rinse [F] restores to 100%.
                Assert.IsTrue(bench.TryCraftActiveRecipe(out _));
                Assert.AreEqual(1, inventoryManager.GetItemCountById(ArtisanContent.WetAthangudiTile));
                Assert.IsTrue(bench.CycleRecipe(out _));
                Assert.IsTrue(bench.TryCraftActiveRecipe(out _));
                Assert.AreEqual(1, inventoryManager.GetItemCountById(ArtisanContent.TeakDoorRosette));

                Assert.Less(ArtisanState.MouldCleanliness, 0.9f);
                Assert.IsTrue(oxidePit.TryQuickCare(out _));
                Assert.AreEqual(1.0f, ArtisanState.MouldCleanliness, 0.001f);

                // Weather sensitivity: open tarp in HeavyRain severely slows curing compared to covered tarp.
                Assert.IsTrue(waterTank.TryUseCuringStation(out _));
                Assert.AreEqual(1, waterTank.ActiveBatchCount);
                Assert.IsTrue(waterTank.ToggleShelter(out _)); // Open Air
                Assert.IsFalse(waterTank.ShelterCovered);

                weatherSystem.ApplyPersistedWeather(WeatherType.HeavyRain);
                worldTime.AdvanceWorldSimulation(6.0); // 0.25 days * (0.15 / 0.50) = 0.075 progress
                Assert.Less(waterTank.CuringProgress, 0.15f, "Uncovered curing in HeavyRain should crawl slowly.");

                Assert.IsTrue(waterTank.ToggleShelter(out _)); // Close protective tarp
                Assert.IsTrue(waterTank.ShelterCovered);
                worldTime.AdvanceWorldSimulation(12.0); // 0.5 days covered completes curing
                Assert.AreEqual(1, waterTank.ReadyOutputCount);

                Assert.IsTrue(waterTank.TryUseCuringStation(out _));
                Assert.AreEqual(1, inventoryManager.GetItemCountById(ArtisanContent.AthangudiFloralTile));

                var velu = CreateVendor(host.transform, ChettinadMansionContent.NpcVelu, "Velu",
                    new List<VendorStockItem>(),
                    new List<VendorStockItem>
                    {
                        new VendorStockItem { itemId = ArtisanContent.AthangudiFloralTile, unitPrice = 135, quantity = 0, maxQuantity = 40 },
                        new VendorStockItem { itemId = ArtisanContent.TeakDoorRosette, unitPrice = 110, quantity = 0, maxQuantity = 40 }
                    });

                var ledgerGo = new GameObject("ChettinadExportLedger");
                ledgerGo.transform.SetParent(host.transform, false);
                var ledger = ledgerGo.AddComponent<ArtisanVendorInteractable>();
                ledger.Configure(ArtisanVendorInteractable.DepotAction.SellGoods, ArtisanOccupationKind.ChettinadTile, velu);

                int coinsBefore = inventoryManager.Currency;
                int expected = velu.VendorSystem.CalculateBarterPayout(135) + velu.VendorSystem.CalculateBarterPayout(110);
                Assert.IsTrue(ledger.SellRegionalGoods(out _));
                Assert.AreEqual(coinsBefore + expected, inventoryManager.Currency);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void MaduraiJasmineWeaver_DawnBloomBonusMistHydrateSteepWeaveAndSellWithMeenakshi()
        {
            var host = new GameObject("MaduraiTestHost");
            try
            {
                ArtisanResourceNodeInteractable malliCrate = CreateNode(host.transform, ArtisanCatalog.NodeMaduraiMalliCrate, "madurai");
                ArtisanResourceNodeInteractable marigoldCrate = CreateNode(host.transform, ArtisanCatalog.NodeMaduraiMarigoldCrate, "madurai");
                ArtisanStationInteractable loom = CreateBench(host.transform, "madurai_loom", "madurai", ArtisanOccupationKind.MaduraiGarland,
                    ArtisanContent.RecipeWeaveMalli, ArtisanContent.RecipeWeaveMarigold, ArtisanContent.RecipePrepPetalBundle);
                ArtisanStationInteractable coolerTray = CreateCuring(host.transform, ArtisanCatalog.CuringMaduraiCoolerTray, "madurai");
                vegetationManager.DiscoverVegetationInScene();

                inventoryManager.AddItem(GameDataCatalog.GetItem(ArtisanContent.CottonTwine), 4, InventoryManager.ItemGrantSource.Rewarded);

                // Dawn flower harvest at 07:30 with high MistHydration yields bonus (+1 => 3 buds instead of 2).
                worldTime.SetCalendarAndClock(2026, 10, 15, 7.5f);
                Assert.IsTrue(ArtisanState.IsDawnMorningBloomWindow(worldTime.HourOfDay));
                Assert.IsTrue(malliCrate.TryGather(out _));
                Assert.AreEqual(3, inventoryManager.GetItemCountById(ArtisanContent.MalliBuds));

                Assert.IsTrue(marigoldCrate.TryGather(out _));
                Assert.AreEqual(3, inventoryManager.GetItemCountById(ArtisanContent.TempleMarigold));

                // Dry afternoon flower mist decay -> [F] atomizer restores mist hydration to 100%.
                ArtisanState.AdvanceDailyWear(3.0f, TamilNaduSeason.Summer, WeatherType.HotClear);
                Assert.Less(ArtisanState.MistHydration, 0.9f);
                Assert.IsTrue(malliCrate.TryQuickCare(out _));
                Assert.AreEqual(1.0f, ArtisanState.MistHydration, 0.001f);

                // Weave Malli String, switch twice to Steep Kadambam Petals, load Cooler Tray -> cure over time.
                Assert.IsTrue(loom.TryCraftActiveRecipe(out _));
                Assert.AreEqual(1, inventoryManager.GetItemCountById(ArtisanContent.MalliGarland));

                Assert.IsTrue(loom.CycleRecipe(out _)); // Marigold
                Assert.IsTrue(loom.CycleRecipe(out _)); // SteepedPetalBundle
                Assert.IsTrue(loom.TryCraftActiveRecipe(out _));
                Assert.AreEqual(1, inventoryManager.GetItemCountById(ArtisanContent.SteepedPetalBundle));

                Assert.IsTrue(coolerTray.TryUseCuringStation(out _));
                worldTime.AdvanceWorldSimulation(10.0); // ~0.417 days >= 0.35 requiredDays
                Assert.AreEqual(1, coolerTray.ReadyOutputCount);
                Assert.IsTrue(coolerTray.TryUseCuringStation(out _));
                Assert.AreEqual(1, inventoryManager.GetItemCountById(ArtisanContent.KadambamStrand));

                // Sell garlands via Meenakshi & verify Shift Bell advances Dawn -> Afternoon -> Evening -> Next Dawn.
                var meenakshi = CreateVendor(host.transform, SangamHorizonsContent.NpcMeenakshiWeaver, "Meenakshi",
                    new List<VendorStockItem>(),
                    new List<VendorStockItem>
                    {
                        new VendorStockItem { itemId = ArtisanContent.MalliGarland, unitPrice = 64, quantity = 0, maxQuantity = 50 },
                        new VendorStockItem { itemId = ArtisanContent.KadambamStrand, unitPrice = 145, quantity = 0, maxQuantity = 50 }
                    });

                var counterGo = new GameObject("MaduraiTempleCounter");
                counterGo.transform.SetParent(host.transform, false);
                var counter = counterGo.AddComponent<ArtisanVendorInteractable>();
                counter.Configure(ArtisanVendorInteractable.DepotAction.SellGoods, ArtisanOccupationKind.MaduraiGarland, meenakshi);

                int coinsBefore = inventoryManager.Currency;
                int expected = meenakshi.VendorSystem.CalculateBarterPayout(64) + meenakshi.VendorSystem.CalculateBarterPayout(145);
                Assert.IsTrue(counter.SellRegionalGoods(out _));
                Assert.AreEqual(coinsBefore + expected, inventoryManager.Currency);

                var bellGo = new GameObject("MaduraiBell");
                bellGo.transform.SetParent(host.transform, false);
                var bell = bellGo.AddComponent<ArtisanVendorInteractable>();
                bell.Configure(ArtisanVendorInteractable.DepotAction.ShiftBell, ArtisanOccupationKind.MaduraiGarland, meenakshi);

                worldTime.SetCalendarAndClock(2026, 10, 15, 7.5f);
                Assert.IsTrue(bell.AdvanceWorkshopShift(out _));
                Assert.AreEqual(13.0f, worldTime.HourOfDay, 0.25f);
                Assert.IsTrue(bell.AdvanceWorkshopShift(out _));
                Assert.AreEqual(18.0f, worldTime.HourOfDay, 0.25f);
                int dayBeforeRest = worldTime.Day;
                Assert.IsTrue(bell.AdvanceWorkshopShift(out _));
                Assert.AreEqual(dayBeforeRest + 1, worldTime.Day);
                Assert.AreEqual(6.0f, worldTime.HourOfDay, 0.25f);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void WorldPersistenceV7_SavesAndRestoresArtisanNodesCuringToolsAndLegacyV6Saves()
        {
            var host = new GameObject("ArtisanPersistenceHost");
            try
            {
                ArtisanResourceNodeInteractable granite = CreateNode(host.transform, ArtisanCatalog.NodeMamallapuramGranite2, "mamallapuram");
                ArtisanStationInteractable tank = CreateCuring(host.transform, ArtisanCatalog.CuringChettinadWaterTank, "chettinad");
                vegetationManager.DiscoverVegetationInScene();

                inventoryManager.AddItem(GameDataCatalog.GetItem(ArtisanContent.TemperedChisel), 1, InventoryManager.ItemGrantSource.Rewarded);
                inventoryManager.AddItem(GameDataCatalog.GetItem(ArtisanContent.WetAthangudiTile), 2, InventoryManager.ItemGrantSource.Rewarded);

                Assert.IsTrue(granite.TryGather(out _));
                Assert.IsTrue(tank.TryUseCuringStation(out _));
                Assert.IsTrue(tank.ToggleShelter(out _));
                ArtisanState.ConsumeToolWear(ArtisanOccupationKind.ChettinadTile, 0.25f);
                worldTime.AdvanceWorldSimulation(6.0); // Partial cure

                int savedStock = granite.RemainingStock;
                int savedBatch = tank.ActiveBatchCount;
                float savedProgress = tank.CuringProgress;
                bool savedShelter = tank.ShelterCovered;
                float savedChisel = ArtisanState.ChiselSharpness;
                float savedMould = ArtisanState.MouldCleanliness;

                persistenceManager.SaveWorldState();
                Assert.IsTrue(File.Exists(isolatedWorldSavePath));

                // Reset scene state & tool conditions, then reload from v7 save.
                granite.ConfigureForBootstrap(ArtisanCatalog.NodeMamallapuramGranite2, "mamallapuram");
                tank.ConfigureCuring(ArtisanCatalog.CuringChettinadWaterTank, "chettinad");
                ArtisanState.ResetForTests();

                persistenceManager.LoadAndApplyWorldState();
                Assert.AreEqual(savedStock, granite.RemainingStock);
                Assert.AreEqual(savedBatch, tank.ActiveBatchCount);
                Assert.AreEqual(savedProgress, tank.CuringProgress, 0.001f);
                Assert.AreEqual(savedShelter, tank.ShelterCovered);
                Assert.AreEqual(savedChisel, ArtisanState.ChiselSharpness, 0.001f);
                Assert.AreEqual(savedMould, ArtisanState.MouldCleanliness, 0.001f);

                // Backward compatibility: legacy v6 save defaults schema v7 artisan tool states cleanly to 1.0f.
                string legacyV6 = "{\"schemaVersion\":6,\"worldYear\":2026,\"worldMonth\":10,\"worldDay\":20,\"worldHour\":8.0}";
                File.WriteAllText(isolatedWorldSavePath, legacyV6);
                persistenceManager.LoadAndApplyWorldState();
                Assert.AreEqual(1.0f, ArtisanState.ChiselSharpness, 0.001f);
                Assert.AreEqual(1.0f, ArtisanState.MouldCleanliness, 0.001f);
                Assert.AreEqual(1.0f, ArtisanState.MistHydration, 0.001f);
                Assert.IsFalse(persistenceManager.IsArtisanCarverKitGranted);
                Assert.IsFalse(persistenceManager.IsArtisanTileKitGranted);
                Assert.IsFalse(persistenceManager.IsArtisanWeaverKitGranted);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void ArtisanLocalization_BothEnglishAndTamilCompleteWithoutPlaceholders()
        {
            string[] keys =
            {
                "talk.sundaram", "talk.meenakshi_weaver",
                "artisan.starter.carver", "artisan.starter.tile", "artisan.starter.weaver",
                "artisan.node.depleted", "artisan.node.quarry", "artisan.node.gather",
                "artisan.node.empty_wait", "artisan.node.need_tool", "artisan.node.gathered",
                "artisan.inventory_full", "artisan.care.hint_hone", "artisan.care.hint_rinse",
                "artisan.care.hint_mist", "artisan.care.chisel_whetstone", "artisan.care.chisel_dry",
                "artisan.care.chisel_dull", "artisan.care.mould_cleaned", "artisan.care.flower_misted",
                "artisan.bench.default", "artisan.bench.prompt", "artisan.bench.switched",
                "artisan.bench.missing", "artisan.bench.crafted", "artisan.curing.covered",
                "artisan.curing.open", "artisan.curing.ready_prompt", "artisan.curing.progress_prompt",
                "artisan.curing.load_prompt", "artisan.curing.tarp_on", "artisan.curing.tarp_off",
                "artisan.curing.collected", "artisan.curing.still_curing", "artisan.curing.need_input",
                "artisan.curing.loaded", "artisan.depot.buy_carver", "artisan.depot.sell_carver",
                "artisan.depot.buy_tile", "artisan.depot.sell_tile", "artisan.depot.buy_garland",
                "artisan.depot.sell_garland", "artisan.supply.bought", "artisan.supply.full",
                "artisan.sell.result", "artisan.sell.none", "artisan.bell.morning",
                "artisan.bell.afternoon", "artisan.bell.evening", "artisan.shift.afternoon",
                "artisan.shift.evening", "artisan.shift.dawn", "artisan.hud.node_stats",
                "artisan.hud.node_actions", "artisan.hud.bench_stats", "artisan.hud.bench_actions",
                "artisan.hud.curing_stats", "artisan.hud.curing_actions"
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
