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
    public class WoodcutterPhase1CTests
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
                "ww_phase1c_test_" + Guid.NewGuid().ToString("N"),
                "world_state.json");
            Directory.CreateDirectory(Path.GetDirectoryName(isolatedWorldSavePath));
            WorldPersistenceManager.WorldSaveFilePathOverride = isolatedWorldSavePath;

            WoodcutterContent.EnsureInitialized();
            WoodcutterState.ResetForTests();

            managersHost = new GameObject("Phase1C_TestManagers");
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
            worldTime.SetCalendarAndClock(2026, 10, 15, 8.0f);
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
            ForceSingleton<ForestryStatusHUD>(null);
            WoodcutterState.ResetForTests();

            PlayerPrefs.SetInt(LocalizationManager.PlayerPrefsKey, (int)savedLanguagePref);
            PlayerPrefs.Save();
        }

        private static void ForceSingleton<T>(T instance) where T : Component
        {
            PropertyInfo prop = typeof(T).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
            MethodInfo setter = prop?.GetSetMethod(true);
            setter?.Invoke(null, new object[] { instance });
        }

        private static TimberTreeInstance CreateTree(Transform parent, string id, string speciesId)
        {
            var treeGo = new GameObject(id);
            if (parent != null) treeGo.transform.SetParent(parent, false);

            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(treeGo.transform, false);

            var canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            canopy.name = "Canopy";
            canopy.transform.SetParent(treeGo.transform, false);

            var tree = treeGo.AddComponent<TimberTreeInstance>();
            tree.ConfigureForBootstrap(id, "agasthyamalai", speciesId);
            return tree;
        }

        [Test]
        public void FullWoodcuttingLoop_RequiresAxeMultiChopAndNeverRegrowsInstantly()
        {
            var host = new GameObject("WoodcuttingLoopHost");
            try
            {
                TimberTreeInstance teak = CreateTree(host.transform, "agasthya_tree_01", TimberSpeciesCatalog.SpeciesTeak);
                Assert.IsTrue(teak.IsMature);

                // Without an axe, chopping must fail clearly.
                Assert.IsFalse(teak.TryChopOrInspect(out string noAxeMsg));
                Assert.IsTrue(noAxeMsg.Contains("Billhook") || noAxeMsg.Contains("Axe"));
                Assert.AreEqual(TimberGrowthStage.MatureTimber, teak.GrowthStage);

                // Equip billhook + whetstone.
                inventoryManager.AddItem(GameDataCatalog.GetItem(WoodcutterContent.ToolBillhook), 1, InventoryManager.ItemGrantSource.Rewarded);
                inventoryManager.AddItem(GameDataCatalog.GetItem(WoodcutterContent.Whetstone), 2, InventoryManager.ItemGrantSource.Rewarded);
                Assert.IsTrue(WoodcutterState.CycleEquippedTool(out _, requireOwnedTool: true));

                // Multi-chop teak (4 chops required with billhook = 1 per chop).
                int initialLogs = inventoryManager.GetItemCountById(WoodcutterContent.LogTeak);
                Assert.AreEqual(0, initialLogs);

                Assert.IsTrue(teak.TryChopOrInspect(out _));
                Assert.AreEqual(TimberGrowthStage.MatureTimber, teak.GrowthStage);
                Assert.AreEqual(3, teak.RemainingChops);
                Assert.Less(WoodcutterState.AxeSharpness, 1.0f, "Chopping must wear down axe sharpness.");

                Assert.IsTrue(teak.TryChopOrInspect(out _));
                Assert.IsTrue(teak.TryChopOrInspect(out _));
                Assert.IsTrue(teak.TryChopOrInspect(out string fellMsg));

                // Now felled -> Stump, canopy hidden, logs added, NO instant regrowth!
                Assert.AreEqual(TimberGrowthStage.Stump, teak.GrowthStage);
                Assert.IsFalse(teak.IsMature);
                Assert.IsFalse(teak.transform.Find("Canopy").gameObject.activeSelf);
                Assert.GreaterOrEqual(inventoryManager.GetItemCountById(WoodcutterContent.LogTeak), 2);
                Assert.IsTrue(fellMsg.Contains("Teak") || fellMsg.Contains("Gathered"));

                // Trying to chop immediately again only inspects the regenerating stump.
                Assert.IsFalse(teak.TryChopOrInspect(out string inspectMsg));
                Assert.AreEqual(TimberGrowthStage.Stump, teak.GrowthStage);
                Assert.IsTrue(inspectMsg.Contains("regenerating"));

                // Hone with whetstone restores 100% sharpness and consumes 1 whetstone.
                Assert.IsTrue(WoodcutterState.TrySharpenBlade(out _));
                Assert.AreEqual(1.0f, WoodcutterState.AxeSharpness, 0.001f);
                Assert.AreEqual(1, inventoryManager.GetItemCountById(WoodcutterContent.Whetstone));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void SpeciesSeasonWeatherAndSawhorseProcessing_FollowsSimulationRules()
        {
            var host = new GameObject("SimAndSawhorseHost");
            try
            {
                TimberTreeInstance bamboo = CreateTree(host.transform, "agasthya_bamboo", TimberSpeciesCatalog.SpeciesBamboo);
                TimberTreeInstance vengai = CreateTree(host.transform, "agasthya_vengai", TimberSpeciesCatalog.SpeciesVengai);
                vegetationManager.DiscoverVegetationInScene();

                inventoryManager.AddItem(GameDataCatalog.GetItem(WoodcutterContent.ToolIronAxe), 1, InventoryManager.ItemGrantSource.Rewarded);
                inventoryManager.AddItem(GameDataCatalog.GetItem(WoodcutterContent.ResinGrip), 1, InventoryManager.ItemGrantSource.Rewarded);
                WoodcutterState.CycleEquippedTool(out _);

                // Heavy rain slip risk check on Vengai: iron axe loses efficiency without resin, applying resin restores full strikes.
                weatherSystem.ApplyPersistedWeather(WeatherType.HeavyRain);
                Assert.IsTrue(WoodcutterState.TryApplyResinGrip(out _));
                Assert.IsTrue(WoodcutterState.ResinGripActive);

                // Chop bamboo (3 chops; iron axe at 100% sharpness = 3 damage -> fells in 1 strike!).
                Assert.IsTrue(bamboo.TryChopOrInspect(out _));
                Assert.AreEqual(TimberGrowthStage.Stump, bamboo.GrowthStage);

                // Chop vengai partway then advance.
                vengai.TryChopOrInspect(out _);
                int chopsAfterFirst = vengai.RemainingChops;
                Assert.Greater(chopsAfterFirst, 0);
                while (vengai.IsMature)
                {
                    if (WoodcutterState.AxeSharpness < 0.60f) WoodcutterState.TrySharpenBlade(out _, allowCampWheel: true);
                    vengai.TryChopOrInspect(out _);
                }
                Assert.AreEqual(TimberGrowthStage.Stump, vengai.GrowthStage);

                // Advance 3 days in rain: faster bamboo (2.0 days) recovers to MatureTimber while slow vengai (7.0 days) is still regrowing!
                weatherSystem.ApplyPersistedWeather(WeatherType.LightRain);
                worldTime.AdvanceWorldSimulation(3.0 * 24.0);

                Assert.AreEqual(TimberGrowthStage.MatureTimber, bamboo.GrowthStage, "Fast-growing bamboo should mature within 3 rainy days.");
                Assert.AreNotEqual(TimberGrowthStage.MatureTimber, vengai.GrowthStage, "Slow heartwood vengai should not mature in 3 days.");

                // Test Sawhorse timber processing (2x LogBamboo -> 1x TimberBambooPoles via CraftingManager).
                inventoryManager.AddItem(GameDataCatalog.GetItem(WoodcutterContent.LogBamboo), 2, InventoryManager.ItemGrantSource.Collected);
                int bambooLogsBefore = inventoryManager.GetItemCountById(WoodcutterContent.LogBamboo);
                Assert.GreaterOrEqual(bambooLogsBefore, 2);

                var sawhorseGo = new GameObject("Sawhorse");
                sawhorseGo.transform.SetParent(host.transform, false);
                var station = sawhorseGo.AddComponent<WoodcutterStationInteractable>();

                Assert.IsTrue(station.TryProcessSelectedRecipe(out _));
                Assert.AreEqual(bambooLogsBefore - 2, inventoryManager.GetItemCountById(WoodcutterContent.LogBamboo));
                Assert.AreEqual(1, inventoryManager.GetItemCountById(WoodcutterContent.TimberBambooPoles));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void CampRoutineAndMaruthanTrade_SellProcessedTimberAndValidateCoins()
        {
            var host = new GameObject("VendorRoutineHost");
            try
            {
                var npcGo = new GameObject("MaruthanNpc");
                npcGo.transform.SetParent(host.transform, false);
                npcGo.AddComponent<NPCNavigationController>();
                var npc = npcGo.AddComponent<NPCCharacter>();
                var vs = npcGo.AddComponent<VendorSystem>();
                vs.vendorId = WoodcutterGameplayBootstrap.ForesterNpcId;
                vs.vendorName = "Maruthan";
                var vendor = npcGo.AddComponent<VendorInteraction>();
                vendor.ApplyConfiguration(1800, 6000,
                    new System.Collections.Generic.List<VendorStockItem>
                    {
                        new VendorStockItem { itemId = WoodcutterContent.ToolIronAxe, unitPrice = 110, quantity = 2, maxQuantity = 4 },
                        new VendorStockItem { itemId = WoodcutterContent.Whetstone, unitPrice = 16, quantity = 10, maxQuantity = 20 }
                    },
                    new System.Collections.Generic.List<VendorStockItem>
                    {
                        new VendorStockItem { itemId = WoodcutterContent.LogTeak, unitPrice = 48, quantity = 0, maxQuantity = 50 },
                        new VendorStockItem { itemId = WoodcutterContent.TimberTeakPlank, unitPrice = 110, quantity = 0, maxQuantity = 50 }
                    });

                var depotGo = new GameObject("Depot");
                depotGo.transform.SetParent(host.transform, false);
                var depot = depotGo.AddComponent<WoodcutterVendorInteractable>();
                depot.Configure(WoodcutterVendorInteractable.DepotMode.SellTimber, vendor);

                inventoryManager.AddItem(GameDataCatalog.GetItem(WoodcutterContent.TimberTeakPlank), 2, InventoryManager.ItemGrantSource.Crafted);
                int coinsBefore = inventoryManager.Currency;
                Assert.IsTrue(depot.SellTimber());
                Assert.AreEqual(0, inventoryManager.GetItemCountById(WoodcutterContent.TimberTeakPlank));
                Assert.Greater(inventoryManager.Currency, coinsBefore);
                Assert.Less(vendor.Wallet.CoinBalance, 1800);

                // Buy Iron Axe cleanly.
                int coinsAfterSell = inventoryManager.Currency;
                Assert.IsTrue(vendor.TryBuyItem(WoodcutterContent.ToolIronAxe, 1, out _));
                Assert.AreEqual(1, inventoryManager.GetItemCountById(WoodcutterContent.ToolIronAxe));
                Assert.AreEqual(coinsAfterSell - 110, inventoryManager.Currency);

                // Daily routine shelter progression (Morning -> Afternoon -> Evening -> Next Morning).
                var campGo = new GameObject("CampShelter");
                campGo.transform.SetParent(host.transform, false);
                var routine = campGo.AddComponent<WoodcutterRoutineInteractable>();
                routine.Configure(WoodcutterRoutineInteractable.RoutineAction.CampfireRest);

                Assert.IsTrue(routine.ExecuteRoutineAction(out _));
                Assert.AreEqual(14.0f, worldTime.HourOfDay, 0.25f);
                Assert.IsTrue(routine.ExecuteRoutineAction(out _));
                Assert.AreEqual(18.5f, worldTime.HourOfDay, 0.25f);
                int dayBeforeSleep = worldTime.Day;
                Assert.IsTrue(routine.ExecuteRoutineAction(out _));
                Assert.AreEqual(dayBeforeSleep + 1, worldTime.Day);
                Assert.AreEqual(7.0f, worldTime.HourOfDay, 0.25f);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void WorldPersistence_SavesAndRestoresTimberTreesSharpnessAndOldSaves()
        {
            var host = new GameObject("PersistenceTestHost");
            try
            {
                TimberTreeInstance tree = CreateTree(host.transform, "agasthya_tree_08", TimberSpeciesCatalog.SpeciesVengai);
                vegetationManager.DiscoverVegetationInScene();

                inventoryManager.AddItem(GameDataCatalog.GetItem(WoodcutterContent.ToolIronAxe), 1, InventoryManager.ItemGrantSource.Rewarded);
                WoodcutterState.CycleEquippedTool(out _);
                tree.TryChopOrInspect(out _);

                int chopsRemainingBeforeSave = tree.RemainingChops;
                float sharpnessBeforeSave = WoodcutterState.AxeSharpness;
                Assert.Less(chopsRemainingBeforeSave, 6);
                Assert.Less(sharpnessBeforeSave, 1.0f);

                persistenceManager.SaveWorldState();
                Assert.IsTrue(File.Exists(isolatedWorldSavePath));

                // Reset live values then reload from isolated save.
                tree.ConfigureForBootstrap("agasthya_tree_08", "agasthyamalai", TimberSpeciesCatalog.SpeciesVengai);
                WoodcutterState.ResetForTests();
                Assert.AreEqual(6, tree.RemainingChops);
                Assert.AreEqual(1.0f, WoodcutterState.AxeSharpness, 0.001f);

                persistenceManager.LoadAndApplyWorldState();
                Assert.AreEqual(chopsRemainingBeforeSave, tree.RemainingChops);
                Assert.AreEqual(sharpnessBeforeSave, WoodcutterState.AxeSharpness, 0.001f);
                Assert.AreEqual(WoodcutterContent.ToolIronAxe, WoodcutterState.EquippedToolId);

                // Backward-compatibility check: v3 world save without timberTrees/sharpness must load safely with sharpness 1.0f.
                string legacyV3 = "{\"schemaVersion\":3,\"worldYear\":2026,\"worldMonth\":10,\"worldDay\":18,\"worldHour\":10.0}";
                File.WriteAllText(isolatedWorldSavePath, legacyV3);
                persistenceManager.LoadAndApplyWorldState();
                Assert.AreEqual(1.0f, WoodcutterState.AxeSharpness, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void WoodcutterLocalization_BothEnglishAndTamilCompleteWithoutPlaceholders()
        {
            string[] keys =
            {
                "talk.maruthan_forester", "wood.starter.kit", "wood.tree.prompt_chop", "wood.tree.prompt_inspect",
                "wood.tree.regrowing_status", "wood.tree.sap_tended", "wood.stage.stump", "wood.stage.sapling",
                "wood.stage.young", "wood.stage.mature", "wood.axe.missing", "wood.axe.equipped",
                "wood.sharpen.stone", "wood.sharpen.wheel", "wood.sharpen.field", "wood.sharpen.already",
                "wood.sharpen.no_stone", "wood.resin.applied", "wood.resin.already", "wood.resin.missing",
                "wood.care.ready", "wood.chop.slipped", "wood.chop.too_dull", "wood.chop.struck",
                "wood.chop.struck_rain", "wood.chop.felled", "wood.chop.inventory_full", "wood.station.prompt",
                "wood.station.cycled", "wood.station.need_logs", "wood.station.crafted", "wood.station.full",
                "wood.wheel.prompt", "wood.camp.afternoon", "wood.camp.evening", "wood.camp.morning",
                "wood.camp.advanced", "wood.supply.buy", "wood.supply.bought", "wood.supply.none",
                "wood.sell.depot", "wood.sell.result", "wood.sell.none", "wood.hud.resin_on", "wood.hud.resin_off",
                "wood.hud.hints", "wood.hud.dull_warn", "wood.hud.rain_warn", "wood.hud.sawhorse",
                "wood.hud.station_hints", "wood.routine.morning", "wood.routine.afternoon",
                "wood.routine.evening", "wood.routine.night"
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
