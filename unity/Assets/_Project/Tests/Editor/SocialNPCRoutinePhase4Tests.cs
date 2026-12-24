using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using WhisperingWilds.Campaign;
using WhisperingWilds.Characters;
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
    public class SocialNPCRoutinePhase4Tests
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
        private EndingController endingController;
        private string tempDir;
        private string tempWorldFile;

        [SetUp]
        public void SetUp()
        {
            NPCMemoryStore.Clear();
            NPCSocialCatalog.EnsureInitialized();
            GameplayContentRegistry.EnsureAllInitialized();

            tempDir = Path.Combine(Path.GetTempPath(), "ww_phase4_tests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            tempWorldFile = Path.Combine(tempDir, "world_state_p4.json");
            WorldPersistenceManager.WorldSaveFilePathOverride = tempWorldFile;

            testRoot = new GameObject("Phase4TestHarness");
            worldTime = testRoot.AddComponent<WorldTimeSystem>();
            weather = testRoot.AddComponent<WeatherSystem>();
            vegetation = testRoot.AddComponent<VegetationManager>();
            inventory = testRoot.AddComponent<InventoryManager>();
            worldPersistence = testRoot.AddComponent<WorldPersistenceManager>();
            localization = testRoot.AddComponent<LocalizationManager>();
            market = testRoot.AddComponent<MarketEconomyManager>();
            scheduleManager = testRoot.AddComponent<NPCScheduleManager>();
            socialManager = testRoot.AddComponent<NPCSocialManager>();
            endingController = testRoot.AddComponent<EndingController>();

            ForceSingleton(worldTime);
            ForceSingleton(weather);
            ForceSingleton(vegetation);
            ForceSingleton(inventory);
            ForceSingleton(worldPersistence);
            ForceSingleton(localization);
            ForceSingleton(market);
            ForceSingleton(scheduleManager);
            ForceSingleton(socialManager);
            EndingController.Instance = endingController;

            socialManager.ResetForTests();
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
            EndingController.Instance = null;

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

        private NPCCharacter CreateTestNpc(string npcId, string nameEn, string nameTa, NPCOccupation occupation)
        {
            var npcGo = new GameObject("TestNPC_" + npcId);
            npcGo.transform.SetParent(testRoot.transform);
            npcGo.AddComponent<NPCNavigationController>();
            var npc = npcGo.AddComponent<NPCCharacter>();
            npc.ConfigureCommunityProfile(npcId, nameEn, nameTa, occupation, occupation.ToString(), "Test resident");

            var workGo = new GameObject("Anchor_Work");
            workGo.transform.SetParent(testRoot.transform);
            workGo.transform.position = new Vector3(1f, 0f, 0f);

            var homeGo = new GameObject("Anchor_Home");
            homeGo.transform.SetParent(testRoot.transform);
            homeGo.transform.position = new Vector3(1f, 0f, 0.2f);

            var socialGo = new GameObject("Anchor_Social");
            socialGo.transform.SetParent(testRoot.transform);
            socialGo.transform.position = new Vector3(1f, 0f, 0.4f);

            npc.SetAnchors(workGo.transform, homeGo.transform, socialGo.transform);
            npc.SetStructuredSchedule(new List<NPCScheduleAction>
            {
                new NPCScheduleAction
                {
                    startHour24 = 7, durationHours = 5f, state = NPCState.Working,
                    targetAnchor = workGo.transform, targetPosition = workGo.transform.position
                },
                new NPCScheduleAction
                {
                    startHour24 = 12, durationHours = 2f, state = NPCState.Eating,
                    targetAnchor = socialGo.transform, targetPosition = socialGo.transform.position
                },
                new NPCScheduleAction
                {
                    startHour24 = 18, durationHours = 3f, state = NPCState.Socializing,
                    targetAnchor = socialGo.transform, targetPosition = socialGo.transform.position
                },
                new NPCScheduleAction
                {
                    startHour24 = 21, durationHours = 9f, state = NPCState.Sleeping,
                    targetAnchor = homeGo.transform, targetPosition = homeGo.transform.position
                }
            });

            npc.transform.position = workGo.transform.position;
            return npc;
        }

        [Test]
        public void ContextualRoutine_RespondsToTimeOfDayAndMonsoonStormShelter()
        {
            // Catalog schedule rules across hours and weather
            Assert.AreEqual(NPCState.Working,
                NPCSocialCatalog.ResolveContextualScheduleState(NPCOccupation.Farmer, 9, WeatherType.Clear, TamilNaduSeason.Summer));
            Assert.AreEqual(NPCState.Eating,
                NPCSocialCatalog.ResolveContextualScheduleState(NPCOccupation.Farmer, 13, WeatherType.Clear, TamilNaduSeason.Summer));
            Assert.AreEqual(NPCState.Socializing,
                NPCSocialCatalog.ResolveContextualScheduleState(NPCOccupation.Farmer, 19, WeatherType.Clear, TamilNaduSeason.Summer));
            Assert.AreEqual(NPCState.Sleeping,
                NPCSocialCatalog.ResolveContextualScheduleState(NPCOccupation.Farmer, 23, WeatherType.Clear, TamilNaduSeason.Summer));

            // Monsoon heavy rain shelves outdoor farm work into resting shelter
            Assert.AreEqual(NPCState.Resting,
                NPCSocialCatalog.ResolveContextualScheduleState(NPCOccupation.Farmer, 9, WeatherType.HeavyRain, TamilNaduSeason.NortheastMonsoon));
            Assert.AreEqual(NPCState.Prayer,
                NPCSocialCatalog.ResolveContextualScheduleState(NPCOccupation.Elder, 9, WeatherType.Thunderstorm, TamilNaduSeason.NortheastMonsoon));

            // Live NPCCharacter evaluates structured schedule + storm shelter override
            var farmer = CreateTestNpc("arumugam", "Arumugam", "ஆறுமுகம்", NPCOccupation.Farmer);
            weather.ApplyPersistedWeather(WeatherType.Clear);
            farmer.EvaluateScheduleForHour(9);
            Assert.AreEqual(NPCState.Working, farmer.CurrentState);

            weather.ApplyPersistedWeather(WeatherType.HeavyRain);
            farmer.EvaluateScheduleForHour(9);
            Assert.AreEqual(NPCState.Resting, farmer.CurrentState);
            StringAssert.Contains("shelter", farmer.GetCurrentActivitySummary(tamil: false).ToLowerInvariant());

            // Evening socializing and night sleep
            farmer.EvaluateScheduleForHour(19);
            Assert.AreEqual(NPCState.Socializing, farmer.CurrentState);
            farmer.EvaluateScheduleForHour(22);
            Assert.AreEqual(NPCState.Sleeping, farmer.CurrentState);
        }

        [Test]
        public void DailyGreeting_AndGiftAffinity_SyncTrustWithEndingControllerAndEnforceDailyCaps()
        {
            var murugan = CreateTestNpc("murugan", "Murugan", "முருகன்", NPCOccupation.Shopkeeper);
            murugan.EvaluateScheduleForHour(9); // Serving/Working awake

            // First greeting today awards +3 trust and syncs to EndingController
            Assert.IsTrue(socialManager.TryGreetNpc(murugan, out string greetMsg1));
            Assert.AreEqual(3, socialManager.GetTrust("murugan"));
            Assert.AreEqual(3, endingController.GetTrust("murugan"));
            Assert.IsTrue(socialManager.HasGreetedToday("murugan"));
            StringAssert.Contains("+3", greetMsg1);

            // Second greeting same day succeeds as conversation without extra trust
            Assert.IsTrue(socialManager.TryGreetNpc(murugan, out _));
            Assert.AreEqual(3, socialManager.GetTrust("murugan"));

            // Next day resets greet cap
            worldTime.SetCalendarAndClock(2026, 10, 16, 9.0f);
            Assert.IsFalse(socialManager.HasGreetedToday("murugan"));
            Assert.IsTrue(socialManager.TryGreetNpc(murugan, out _));
            Assert.AreEqual(6, socialManager.GetTrust("murugan"));

            // Favorite gift (Masala Chai) during Clear gives +10 trust; during LightRain gives +12 trust
            inventory.AddItem(GameDataCatalog.GetItem(CookingContent.DishMasalaChai), 2, InventoryManager.ItemGrantSource.Crafted);
            weather.ApplyPersistedWeather(WeatherType.HeavyRain);
            Assert.IsTrue(socialManager.TryGiftItemToNpc(murugan, CookingContent.DishMasalaChai, out string giftMsg));
            Assert.AreEqual(6 + 10 + 2, socialManager.GetTrust("murugan"));
            Assert.IsTrue(socialManager.HasGiftedToday("murugan"));
            Assert.IsTrue(murugan.HasMemory($"gifted_{CookingContent.DishMasalaChai}"));
            StringAssert.Contains("Masala Chai", giftMsg);

            // Same-day second gift blocked cleanly without consuming item
            Assert.IsFalse(socialManager.TryGiftItemToNpc(murugan, CookingContent.DishMasalaChai, out _));
            Assert.AreEqual(1, inventory.GetItemCountById(CookingContent.DishMasalaChai));

            // Sleeping NPC rejects social interactions
            murugan.EvaluateScheduleForHour(23);
            Assert.AreEqual(NPCState.Sleeping, murugan.CurrentState);
            Assert.IsFalse(socialManager.TryGreetNpc(murugan, out _));
            Assert.IsFalse(socialManager.TryGiftItemToNpc(murugan, CookingContent.DishMasalaChai, out _));
        }

        [Test]
        public void AutonomousNpcToNpcSocialExchange_GeneratesBilingualChatterAndLogsFeed()
        {
            var a = CreateTestNpc("murugan", "Murugan", "முருகன்", NPCOccupation.Shopkeeper);
            var b = CreateTestNpc("velu", "Velu", "வேலு", NPCOccupation.Resident);

            a.EvaluateScheduleForHour(19); // Socializing
            b.EvaluateScheduleForHour(19); // Socializing

            bool fired = socialManager.TryFacilitateNpcSocialExchange(a, b, 1, out string chatterEn);
            Assert.IsTrue(fired);
            Assert.IsFalse(string.IsNullOrWhiteSpace(chatterEn));
            Assert.Greater(socialManager.RecentSocialFeed.Count, 0);

            var recA = socialManager.GetOrCreateRecord("murugan");
            var recB = socialManager.GetOrCreateRecord("velu");
            Assert.AreEqual(1, recA.npcToNpcChatsCount);
            Assert.AreEqual(1, recB.npcToNpcChatsCount);

            // Switch to Tamil and verify Tamil chatter output
            localization.SetLanguage(Language.Tamil);
            Assert.IsTrue(socialManager.TryFacilitateNpcSocialExchange(a, b, 2, out string chatterTa));
            Assert.AreNotEqual(chatterEn, chatterTa);
            Assert.Greater(chatterTa.Length, 10);
        }

        [Test]
        public void HighCommunityTrust_BoostsSanthaiStallFootfall_AndFriendlyVendorBarterFavor()
        {
            // Raise Chennai neighborhood trust to Friendly/Trusted (~70)
            foreach (var profile in NPCSocialCatalog.GetRegionalRoster("chennai"))
            {
                socialManager.AdjustTrust(profile.npcId, 70);
            }

            float boost = socialManager.GetRegionBuyerBoostFactor("chennai");
            Assert.Greater(boost, 1.15f);

            market.ClaimStarterShop("chennai", out _);
            inventory.AddItem(GameDataCatalog.GetItem(FarmContent.ProduceRice), 10, InventoryManager.ItemGrantSource.Collected);
            market.TryListItemFromInventory(FarmContent.ProduceRice, 8, PricingTier.Bargain, out _, "chennai");

            // Requesting 1 buyer triggers bonus social neighbor shopper too
            int sold = market.SimulateCustomerWave("chennai", buyerCount: 1, hourOfDay: 9);
            Assert.GreaterOrEqual(sold, 2);

            // Vendor barter favor bonus (+10% at trust 70)
            var vendorGo = new GameObject("FriendlyVendor");
            vendorGo.transform.SetParent(testRoot.transform);
            vendorGo.AddComponent<NPCNavigationController>();
            var vendorNpc = vendorGo.AddComponent<NPCCharacter>();
            vendorNpc.ConfigureCommunityProfile("murugan", "Murugan", "முருகன்", NPCOccupation.Shopkeeper, "Shopkeeper", "");
            var vendor = vendorGo.AddComponent<VendorInteraction>();
            vendor.ApplyConfiguration(
                coins: 1000,
                coinCapacity: 5000,
                itemsToSell: new List<VendorStockItem>(),
                itemsToBuy: new List<VendorStockItem>
                {
                    new VendorStockItem { itemId = FarmContent.ProduceRice, unitPrice = 20, quantity = 0, maxQuantity = 99 }
                });

            Assert.AreEqual(10, vendor.GetFriendBarterBonusPercent());
            int coinsBefore = inventory.Currency;
            Assert.IsTrue(vendor.TrySellItem(FarmContent.ProduceRice, 2, out string saleMsg));
            // Base payout: 2 * 20 = 40; +10% neighbor favor = +4 -> +44 total
            Assert.AreEqual(coinsBefore + 44, inventory.Currency);
            StringAssert.Contains("Neighbor Favor", saleMsg);
        }

        [Test]
        public void WorldPersistence_SchemaV10RoundTrip_PreservesSocialTrustAndLegacyCompatibility()
        {
            var arumugam = CreateTestNpc("arumugam_farmer", "Arumugam", "ஆறுமுகம்", NPCOccupation.Farmer);
            arumugam.EvaluateScheduleForHour(9);

            inventory.AddItem(GameDataCatalog.GetItem(CookingContent.DishThanjavurMeal), 1, InventoryManager.ItemGrantSource.Crafted);
            socialManager.TryGreetNpc(arumugam, out _);
            socialManager.TryGiftItemToNpc(arumugam, CookingContent.DishThanjavurMeal, out _);
            endingController.AdjustAffinity("agrarian", 15);
            NPCMemoryStore.RecordChoiceApplied("choice_test_v10");

            int savedTrust = socialManager.GetTrust("arumugam_farmer");
            Assert.GreaterOrEqual(savedTrust, 13);

            worldPersistence.SaveWorldState();
            Assert.IsTrue(File.Exists(tempWorldFile));

            // Clear live state and restore from disk
            socialManager.ResetForTests();
            NPCMemoryStore.Clear();
            Assert.AreEqual(0, socialManager.GetTrust("arumugam_farmer"));
            Assert.IsFalse(socialManager.HasGreetedToday("arumugam_farmer"));

            worldPersistence.LoadAndApplyWorldState();
            Assert.IsTrue(worldPersistence.HasLoadedWorldState);
            Assert.AreEqual(savedTrust, socialManager.GetTrust("arumugam_farmer"));
            Assert.AreEqual(savedTrust, endingController.GetTrust("arumugam_farmer"));
            Assert.IsTrue(socialManager.HasGreetedToday("arumugam_farmer"));
            Assert.IsTrue(socialManager.HasGiftedToday("arumugam_farmer"));
            Assert.AreEqual(15, endingController.GetAffinity("agrarian"));
            Assert.IsTrue(NPCMemoryStore.IsChoiceApplied("choice_test_v10"));
            Assert.Greater(socialManager.RecentSocialFeed.Count, 0);

            // Legacy v9 snapshot restores safely without errors on fresh state
            socialManager.ResetForTests();
            var v9 = new WorldStateData { schemaVersion = 9, currentRegionId = "chennai" };
            socialManager.RestoreFromWorldState(v9);
            Assert.AreEqual(0, socialManager.GetTrust("arumugam_farmer"));
            Assert.AreEqual(0, socialManager.RecentSocialFeed.Count);
        }

        [Test]
        public void RegionalRosters_AndPhase4Localization_CoverAllNineRegionsInEnglishAndTamil()
        {
            string[] regions =
            {
                "chennai", "thanjavur", "pichavaram", "chettinad",
                "mamallapuram", "nilgiris", "madurai", "agasthyamalai", "kanyakumari"
            };

            foreach (var region in regions)
            {
                var roster = NPCSocialCatalog.GetRegionalRoster(region);
                Assert.IsNotNull(roster, $"Missing roster for {region}");
                Assert.GreaterOrEqual(roster.Count, 2, $"Expected >= 2 villagers for region {region}");

                foreach (var tmpl in roster)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(tmpl.npcId));
                    Assert.IsFalse(string.IsNullOrWhiteSpace(tmpl.displayNameEn));
                    Assert.IsFalse(string.IsNullOrWhiteSpace(tmpl.displayNameTa));
                    Assert.IsNotNull(tmpl.favoriteGifts);
                    Assert.Greater(tmpl.favoriteGifts.Length, 0);

                    foreach (var fav in tmpl.favoriteGifts)
                    {
                        Assert.IsTrue(GameDataCatalog.HasItem(fav),
                            $"Villager {tmpl.npcId} references unknown favorite item '{fav}'.");
                    }
                }
            }

            int socialKeyCount = 0;
            foreach (var key in LocalizationDatabase.AllKeys)
            {
                if (!key.StartsWith("social.")) continue;
                socialKeyCount++;
                string en = LocalizationDatabase.GetEntryString(key, "English");
                string ta = LocalizationDatabase.GetEntryString(key, "Tamil");
                Assert.IsFalse(string.IsNullOrWhiteSpace(en), $"Missing EN for {key}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(ta), $"Missing TA for {key}");
            }

            Assert.GreaterOrEqual(socialKeyCount, 20);
        }
    }
}
