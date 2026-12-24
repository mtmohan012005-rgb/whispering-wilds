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
    public class FishermanPhase1DTests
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
                "ww_phase1d_test_" + Guid.NewGuid().ToString("N"),
                "world_state.json");
            Directory.CreateDirectory(Path.GetDirectoryName(isolatedWorldSavePath));
            WorldPersistenceManager.WorldSaveFilePathOverride = isolatedWorldSavePath;

            FishermanContent.EnsureInitialized();
            FishermanState.ResetForTests();

            managersHost = new GameObject("Phase1D_TestManagers");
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
            worldTime.SetCalendarAndClock(2026, 10, 15, 7.0f); // Flood/High morning window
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
            ForceSingleton<FishermanStatusHUD>(null);
            FishermanState.ResetForTests();

            PlayerPrefs.SetInt(LocalizationManager.PlayerPrefsKey, (int)savedLanguagePref);
            PlayerPrefs.Save();
        }

        private static void ForceSingleton<T>(T instance) where T : Component
        {
            PropertyInfo prop = typeof(T).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
            MethodInfo setter = prop?.GetSetMethod(true);
            setter?.Invoke(null, new object[] { instance });
        }

        private static FishingSpotInteractable CreateSpot(Transform parent, string spotId)
        {
            var go = new GameObject(spotId);
            if (parent != null) go.transform.SetParent(parent, false);
            var spot = go.AddComponent<FishingSpotInteractable>();
            spot.ConfigureForBootstrap(spotId, "pichavaram");
            return spot;
        }

        [Test]
        public void FullFishingLoop_RequiresGearCastWaitBiteReelAndNeverReplenishesInstantly()
        {
            var host = new GameObject("FishingLoopHost");
            try
            {
                FishingSpotInteractable spot = CreateSpot(host.transform, FishingWaterCatalog.SpotEastCreek);
                Assert.AreEqual(4, spot.RemainingStock);
                Assert.AreEqual(FishingSpotStage.Idle, spot.SpotStage);

                // Without fishing gear, casting must fail clearly.
                Assert.IsFalse(spot.TryCastOrReel(out string noGearMsg));
                Assert.IsTrue(noGearMsg.Contains("Bamboo Rod") || noGearMsg.Contains("Cast Net"));

                // Add Bamboo Rod + Worm Bait + Salt Pack.
                inventoryManager.AddItem(GameDataCatalog.GetItem(FishermanContent.GearBambooRod), 1, InventoryManager.ItemGrantSource.Rewarded);
                inventoryManager.AddItem(GameDataCatalog.GetItem(FishermanContent.BaitEarthworm), 2, InventoryManager.ItemGrantSource.Rewarded);
                Assert.IsTrue(FishermanState.CycleEquippedGear(out _, requireOwnedGear: true));
                Assert.IsTrue(FishermanState.TryQuickCareOrBait(out _)); // equips earthworm bait
                Assert.AreEqual(FishermanContent.BaitEarthworm, FishermanState.ActiveBaitId);

                // Cast enters WaitingForBite (never instant fish) & consumes 1 bait.
                Assert.IsTrue(spot.TryCastOrReel(out string castMsg));
                Assert.AreEqual(FishingSpotStage.WaitingForBite, spot.SpotStage);
                Assert.AreEqual(1, inventoryManager.GetItemCountById(FishermanContent.BaitEarthworm));
                Assert.IsTrue(castMsg.Contains("Cast"));

                // Trying to pull immediately while float is waiting must fail cleanly.
                Assert.IsFalse(spot.TryCastOrReel(out string earlyMsg));
                Assert.IsTrue(earlyMsg.Contains("drifting") || earlyMsg.Contains("Wait"));

                // Complete bite -> reel in real fish into inventory -> stock decrements.
                Assert.IsTrue(spot.TryCompleteCastBiteForTest());
                Assert.AreEqual(FishingSpotStage.BiteHooked, spot.SpotStage);
                Assert.IsTrue(spot.TryCastOrReel(out string catchMsg));
                Assert.AreEqual(3, spot.RemainingStock);
                Assert.Less(FishermanState.GearCondition, 1.0f, "Fishing must wear down line condition.");
                int rawCatchCount = inventoryManager.GetItemCountById(FishermanContent.FishMullet) +
                                    inventoryManager.GetItemCountById(FishermanContent.FishPearlspot) +
                                    inventoryManager.GetItemCountById(FishermanContent.FishTigerPrawn);
                Assert.GreaterOrEqual(rawCatchCount, 1);
                Assert.IsTrue(catchMsg.Contains("Reeled"));

                // Fish remaining 3 catches to deplete spot completely -> enters Depleted stage.
                for (int i = 0; i < 3; i++)
                {
                    Assert.IsTrue(spot.TryCastOrReel(out _));
                    Assert.IsTrue(spot.TryCompleteCastBiteForTest());
                    Assert.IsTrue(spot.TryCastOrReel(out _));
                }

                Assert.AreEqual(0, spot.RemainingStock);
                Assert.AreEqual(FishingSpotStage.Depleted, spot.SpotStage);
                Assert.IsFalse(spot.TryCastOrReel(out string depletedMsg));
                Assert.IsTrue(depletedMsg.Contains("fished out"));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void TideWeatherNetChannelCrabTrapAndDryingRack_FollowsSimulationRules()
        {
            var host = new GameObject("SimAndRackHost");
            try
            {
                FishingSpotInteractable channel = CreateSpot(host.transform, FishingWaterCatalog.SpotSouthChannel);
                var trapGo = new GameObject("CrabTrap");
                trapGo.transform.SetParent(host.transform, false);
                var trap = trapGo.AddComponent<CrabTrapInteractable>();
                trap.Configure("pichavaram_crab_trap_01", "pichavaram");
                vegetationManager.DiscoverVegetationInScene();

                // Heavy rain in deep channel requires Cast Net (Bamboo Rod fails safely).
                weatherSystem.ApplyPersistedWeather(WeatherType.HeavyRain);
                inventoryManager.AddItem(GameDataCatalog.GetItem(FishermanContent.GearBambooRod), 1, InventoryManager.ItemGrantSource.Rewarded);
                inventoryManager.AddItem(GameDataCatalog.GetItem(FishermanContent.GearCastNet), 1, InventoryManager.ItemGrantSource.Rewarded);
                FishermanState.RestoreSaveState(FishermanContent.GearBambooRod, string.Empty, 1.0f);

                Assert.IsFalse(channel.TryCastOrReel(out string roughMsg));
                Assert.IsTrue(roughMsg.Contains("Cast Net"));

                // Switch to Cast Net -> succeeds & reels Hilsa Shad!
                Assert.IsTrue(FishermanState.CycleEquippedGear(out _));
                Assert.AreEqual(FishermanContent.GearCastNet, FishermanState.EquippedGearId);
                Assert.IsTrue(channel.TryCastOrReel(out _));
                Assert.IsTrue(channel.TryCompleteCastBiteForTest());
                Assert.IsTrue(channel.TryCastOrReel(out _));
                Assert.GreaterOrEqual(inventoryManager.GetItemCountById(FishermanContent.FishHilsa), 1);

                // Crab trap: set with trap item/bait -> soak over simulated tidal hours -> haul Mud Crab!
                inventoryManager.AddItem(GameDataCatalog.GetItem(FishermanContent.CrabTrap), 1, InventoryManager.ItemGrantSource.Rewarded);
                inventoryManager.AddItem(GameDataCatalog.GetItem(FishermanContent.BaitPrawnPaste), 1, InventoryManager.ItemGrantSource.Rewarded);
                Assert.IsTrue(trap.TryInteractTrap(out _));
                Assert.AreEqual(CrabTrapStage.Baited, trap.Stage);

                // Trying to haul before tide soak finishes fails safely.
                Assert.IsFalse(trap.TryInteractTrap(out _));

                // Pass 12 hours + 1 full monsoon day -> trap ready to haul AND depleted channel recovers stock!
                worldTime.AdvanceWorldSimulation(12.0);
                Assert.AreEqual(CrabTrapStage.ReadyToHaul, trap.Stage);
                Assert.IsTrue(trap.TryInteractTrap(out _));
                Assert.AreEqual(CrabTrapStage.Unset, trap.Stage);
                Assert.GreaterOrEqual(inventoryManager.GetItemCountById(FishermanContent.FishMudCrab), 1);

                // Deplete channel then verify advancing 1.5 days replenishes stock naturally.
                while (channel.RemainingStock > 0)
                {
                    if (FishermanState.GearCondition < 0.25f) FishermanState.RepairFullAtBench(out _);
                    Assert.IsTrue(channel.TryCastOrReel(out _));
                    Assert.IsTrue(channel.TryCompleteCastBiteForTest());
                    Assert.IsTrue(channel.TryCastOrReel(out _));
                }
                Assert.AreEqual(0, channel.RemainingStock);
                worldTime.AdvanceWorldSimulation(48.0);
                Assert.Greater(channel.RemainingStock, 0, "Passing tidal days should gradually replenish estuary fish stock.");

                // Drying Rack cures 2x FishMullet + 1x SaltPack -> 1x CuredMullet via CraftingManager.
                int mulletBefore = inventoryManager.GetItemCountById(FishermanContent.FishMullet);
                inventoryManager.AddItem(GameDataCatalog.GetItem(FishermanContent.FishMullet), 2, InventoryManager.ItemGrantSource.Collected);
                inventoryManager.AddItem(GameDataCatalog.GetItem(FishermanContent.SaltPack), 1, InventoryManager.ItemGrantSource.Rewarded);
                var rackGo = new GameObject("DryingRack");
                rackGo.transform.SetParent(host.transform, false);
                var rack = rackGo.AddComponent<FishermanDryingRackInteractable>();

                Assert.IsTrue(rack.TryCureSelectedRecipe(out _));
                Assert.AreEqual(mulletBefore, inventoryManager.GetItemCountById(FishermanContent.FishMullet));
                Assert.AreEqual(0, inventoryManager.GetItemCountById(FishermanContent.SaltPack));
                Assert.AreEqual(1, inventoryManager.GetItemCountById(FishermanContent.CuredMullet));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void DockRoutineAndManiTrade_SellSeafoodAndValidateCoins()
        {
            var host = new GameObject("DockVendorRoutineHost");
            try
            {
                var npcGo = new GameObject("ManiNpc");
                npcGo.transform.SetParent(host.transform, false);
                npcGo.AddComponent<NPCNavigationController>();
                npcGo.AddComponent<NPCCharacter>();
                var vs = npcGo.AddComponent<VendorSystem>();
                vs.vendorId = FishermanGameplayBootstrap.FishermanNpcId;
                vs.vendorName = "Mani";
                var vendor = npcGo.AddComponent<VendorInteraction>();
                vendor.ApplyConfiguration(1800, 6500,
                    new System.Collections.Generic.List<VendorStockItem>
                    {
                        new VendorStockItem { itemId = FishermanContent.GearCastNet, unitPrice = 120, quantity = 2, maxQuantity = 4 },
                        new VendorStockItem { itemId = FishermanContent.SaltPack, unitPrice = 10, quantity = 10, maxQuantity = 20 }
                    },
                    new System.Collections.Generic.List<VendorStockItem>
                    {
                        new VendorStockItem { itemId = FishermanContent.FishMullet, unitPrice = 24, quantity = 0, maxQuantity = 50 },
                        new VendorStockItem { itemId = FishermanContent.CuredMullet, unitPrice = 68, quantity = 0, maxQuantity = 50 }
                    });

                var basketGo = new GameObject("CatchBasket");
                basketGo.transform.SetParent(host.transform, false);
                var basket = basketGo.AddComponent<FishermanVendorInteractable>();
                basket.Configure(FishermanVendorInteractable.DockVendorMode.SellSeafood, vendor);

                inventoryManager.AddItem(GameDataCatalog.GetItem(FishermanContent.CuredMullet), 2, InventoryManager.ItemGrantSource.Crafted);
                int coinsBefore = inventoryManager.Currency;
                Assert.IsTrue(basket.SellSeafood());
                Assert.AreEqual(0, inventoryManager.GetItemCountById(FishermanContent.CuredMullet));
                Assert.Greater(inventoryManager.Currency, coinsBefore);
                Assert.Less(vendor.Wallet.CoinBalance, 1800);

                // Buy Weighted Cast Net cleanly.
                int coinsAfterSell = inventoryManager.Currency;
                Assert.IsTrue(vendor.TryBuyItem(FishermanContent.GearCastNet, 1, out _));
                Assert.AreEqual(1, inventoryManager.GetItemCountById(FishermanContent.GearCastNet));
                Assert.AreEqual(coinsAfterSell - 120, inventoryManager.Currency);

                // Daily routine TideBellShelter progression (Morning -> Afternoon -> Evening -> Next Dawn).
                var shelterGo = new GameObject("TideBellShelter");
                shelterGo.transform.SetParent(host.transform, false);
                var shelter = shelterGo.AddComponent<FishermanRoutineInteractable>();
                shelter.Configure(FishermanRoutineInteractable.RoutineAction.TideBellShelter);

                worldTime.SetCalendarAndClock(2026, 10, 15, 7.0f);
                Assert.IsTrue(shelter.ExecuteRoutineAction(out _));
                Assert.AreEqual(14.0f, worldTime.HourOfDay, 0.25f);
                Assert.IsTrue(shelter.ExecuteRoutineAction(out _));
                Assert.AreEqual(18.5f, worldTime.HourOfDay, 0.25f);
                int dayBeforeSleep = worldTime.Day;
                Assert.IsTrue(shelter.ExecuteRoutineAction(out _));
                Assert.AreEqual(dayBeforeSleep + 1, worldTime.Day);
                Assert.AreEqual(6.0f, worldTime.HourOfDay, 0.25f);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void WorldPersistence_SavesAndRestoresFishingSpotsTrapsGearAndLegacySaves()
        {
            var host = new GameObject("PersistenceTestHost");
            try
            {
                FishingSpotInteractable spot = CreateSpot(host.transform, FishingWaterCatalog.SpotEastCreek);
                var trapGo = new GameObject("CrabTrap");
                trapGo.transform.SetParent(host.transform, false);
                var trap = trapGo.AddComponent<CrabTrapInteractable>();
                trap.Configure("pichavaram_crab_trap_01", "pichavaram");
                vegetationManager.DiscoverVegetationInScene();

                inventoryManager.AddItem(GameDataCatalog.GetItem(FishermanContent.GearCastNet), 1, InventoryManager.ItemGrantSource.Rewarded);
                inventoryManager.AddItem(GameDataCatalog.GetItem(FishermanContent.CrabTrap), 1, InventoryManager.ItemGrantSource.Rewarded);
                FishermanState.RestoreSaveState(FishermanContent.GearCastNet, FishermanContent.BaitPrawnPaste, 0.72f);

                Assert.IsTrue(spot.TryCastOrReel(out _));
                Assert.IsTrue(spot.TryCompleteCastBiteForTest());
                Assert.IsTrue(spot.TryCastOrReel(out _));
                Assert.IsTrue(trap.TryInteractTrap(out _));

                int stockBeforeSave = spot.RemainingStock;
                float gearCondBeforeSave = FishermanState.GearCondition;
                Assert.Less(stockBeforeSave, 4);
                Assert.AreEqual(CrabTrapStage.Baited, trap.Stage);

                persistenceManager.SaveWorldState();
                Assert.IsTrue(File.Exists(isolatedWorldSavePath));

                // Reset runtime values then reload from isolated save.
                spot.ConfigureForBootstrap(FishingWaterCatalog.SpotEastCreek, "pichavaram");
                trap.Configure("pichavaram_crab_trap_01", "pichavaram");
                FishermanState.ResetForTests();
                Assert.AreEqual(4, spot.RemainingStock);
                Assert.AreEqual(CrabTrapStage.Unset, trap.Stage);
                Assert.AreEqual(1.0f, FishermanState.GearCondition, 0.001f);

                persistenceManager.LoadAndApplyWorldState();
                Assert.AreEqual(stockBeforeSave, spot.RemainingStock);
                Assert.AreEqual(CrabTrapStage.Baited, trap.Stage);
                Assert.AreEqual(gearCondBeforeSave, FishermanState.GearCondition, 0.001f);
                Assert.AreEqual(FishermanContent.GearCastNet, FishermanState.EquippedGearId);

                // Backward compatibility: legacy v4 save without Phase 1D fields must default gearCondition safely to 1.0f.
                string legacyV4 = "{\"schemaVersion\":4,\"worldYear\":2026,\"worldMonth\":10,\"worldDay\":18,\"worldHour\":10.0}";
                File.WriteAllText(isolatedWorldSavePath, legacyV4);
                persistenceManager.LoadAndApplyWorldState();
                Assert.AreEqual(1.0f, FishermanState.GearCondition, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void FishermanLocalization_BothEnglishAndTamilCompleteWithoutPlaceholders()
        {
            string[] keys =
            {
                "talk.mani_fisher", "fish.starter.kit", "fish.tide.low", "fish.tide.flood",
                "fish.tide.high", "fish.tide.ebb", "fish.gear.missing", "fish.gear.equipped",
                "fish.gear.frayed", "fish.repair.bench", "fish.repair.field", "fish.repair.already",
                "fish.bait.selected", "fish.bait.none", "fish.spot.prompt_cast", "fish.spot.prompt_waiting",
                "fish.spot.prompt_bite", "fish.spot.prompt_depleted", "fish.spot.depleted_msg",
                "fish.cast.started", "fish.cast.baited", "fish.cast.still_waiting", "fish.bite.slipped",
                "fish.channel.need_net", "fish.catch.landed", "fish.catch.inventory_full",
                "fish.trap.prompt_set", "fish.trap.prompt_soaking", "fish.trap.prompt_haul",
                "fish.trap.set", "fish.trap.still_soaking", "fish.trap.hauled", "fish.trap.need_gear",
                "fish.rack.prompt", "fish.rack.cycled", "fish.rack.need_materials", "fish.rack.crafted",
                "fish.rack.full", "fish.bench.prompt", "fish.shelter.afternoon", "fish.shelter.evening",
                "fish.shelter.morning", "fish.shelter.advanced", "fish.supply.buy", "fish.supply.bought",
                "fish.supply.none", "fish.sell.basket", "fish.sell.result", "fish.sell.none",
                "fish.hud.no_bait", "fish.hud.bite_ready", "fish.hud.waiting", "fish.hud.hints",
                "fish.hud.frayed_warn", "fish.hud.net_warn", "fish.hud.crab_trap", "fish.hud.trap_ready",
                "fish.hud.trap_unset", "fish.hud.rack", "fish.hud.rack_hints", "fish.routine.morning",
                "fish.routine.afternoon", "fish.routine.evening", "fish.routine.night"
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
