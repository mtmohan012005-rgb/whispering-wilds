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
using WhisperingWilds.UI;
using WhisperingWilds.World;

namespace WhisperingWilds.Tests.Editor
{
    public class MultiplayerSocialPhase5Tests
    {
        private GameObject testRoot;
        private WorldTimeSystem worldTime;
        private WeatherSystem weather;
        private InventoryManager inventory;
        private WorldPersistenceManager worldPersistence;
        private LocalizationManager localization;
        private MarketEconomyManager market;
        private PlayerTradeManager tradeManager;
        private MultiplayerSocialManager socialManager;
        private string tempDir;
        private string tempWorldFile;

        [SetUp]
        public void SetUp()
        {
            GameplayContentRegistry.EnsureAllInitialized();

            tempDir = Path.Combine(Path.GetTempPath(), "ww_phase5_tests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            tempWorldFile = Path.Combine(tempDir, "world_state_p5.json");
            WorldPersistenceManager.WorldSaveFilePathOverride = tempWorldFile;

            testRoot = new GameObject("Phase5TestHarness");
            worldTime = testRoot.AddComponent<WorldTimeSystem>();
            weather = testRoot.AddComponent<WeatherSystem>();
            inventory = testRoot.AddComponent<InventoryManager>();
            worldPersistence = testRoot.AddComponent<WorldPersistenceManager>();
            localization = testRoot.AddComponent<LocalizationManager>();
            market = testRoot.AddComponent<MarketEconomyManager>();
            tradeManager = testRoot.AddComponent<PlayerTradeManager>();
            socialManager = testRoot.AddComponent<MultiplayerSocialManager>();

            ForceSingleton(worldTime);
            ForceSingleton(weather);
            ForceSingleton(inventory);
            ForceSingleton(worldPersistence);
            ForceSingleton(localization);
            ForceSingleton(market);
            ForceSingleton(tradeManager);
            ForceSingleton(socialManager);

            socialManager.ResetForTests();
            market.ResetForTests();
            worldTime.SetCalendarAndClock(2026, 10, 15, 10.0f);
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
            ForceSingleton<InventoryManager>(null);
            ForceSingleton<WorldPersistenceManager>(null);
            ForceSingleton<LocalizationManager>(null);
            ForceSingleton<MarketEconomyManager>(null);
            ForceSingleton<PlayerTradeManager>(null);
            ForceSingleton<MultiplayerSocialManager>(null);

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

        [Test]
        public void SpatialNearbyChat_EnforcesSameRegionAnd25MeterRadius()
        {
            // Nearby within 25m in same region ("delta" normalizes to "thanjavur")
            Assert.IsTrue(MultiplayerSocialManager.IsWithinNearbyChatRange(
                new Vector3(0f, 0f, 0f), "thanjavur",
                new Vector3(18f, 0f, 12f), "delta", 25f));

            // Boundary at exactly 25m -> allowed
            Assert.IsTrue(MultiplayerSocialManager.IsWithinNearbyChatRange(
                Vector3.zero, "pichavaram",
                new Vector3(25f, 0f, 0f), "pichavaram", 25f));

            // Outside 25m in same region -> rejected
            Assert.IsFalse(MultiplayerSocialManager.IsWithinNearbyChatRange(
                Vector3.zero, "thanjavur",
                new Vector3(26f, 0f, 0f), "thanjavur", 25f));

            // Cross-region even at 0m distance -> rejected
            Assert.IsFalse(MultiplayerSocialManager.IsWithinNearbyChatRange(
                Vector3.zero, "thanjavur",
                Vector3.zero, "madurai", 25f));
        }

        [Test]
        public void ChatChannels_HistoryCapSanitizationAndOfflineGroupGuardWork()
        {
            // Group chat rejected when not in any party
            Assert.IsFalse(socialManager.SendChatMessage("Hello team!", ChatChannel.Group));
            Assert.AreEqual(0, socialManager.ChatHistory.Count);

            // Empty/whitespace message rejected
            Assert.IsFalse(socialManager.SendChatMessage("   \t\n ", ChatChannel.Nearby));

            // Nearby & Room messages recorded cleanly and capped at MaxChatHistory (64)
            for (int i = 0; i < 72; i++)
            {
                Assert.IsTrue(socialManager.SendChatMessage($"Vanakkam #{i}", i % 2 == 0 ? ChatChannel.Nearby : ChatChannel.Room));
            }
            Assert.AreEqual(MultiplayerSocialManager.MaxChatHistory, socialManager.ChatHistory.Count);

            // Whisper target updates preferred channel
            socialManager.SetWhisperTarget("peer_kavitha");
            Assert.AreEqual(ChatChannel.Whisper, socialManager.PreferredChannel);
            Assert.AreEqual("peer_kavitha", socialManager.WhisperTargetId);

            // Creating a group unlocks group chat
            Assert.IsTrue(socialManager.CreateGroup("Delta Growers", "thanjavur", "Harvest Samba Paddy"));
            Assert.IsTrue(socialManager.SendChatMessage("Heading to paddy canal!", ChatChannel.Group));
            Assert.AreEqual(ChatChannel.Group, socialManager.ChatHistory[socialManager.ChatHistory.Count - 1].channel);

            socialManager.MarkChatRead();
            Assert.AreEqual(0, socialManager.UnreadChatCount);
        }

        [Test]
        public void FriendsRoster_AndSchemaV11PersistenceRoundtripAndV10CompatPass()
        {
            // Validation & duplicate prevention
            Assert.IsFalse(socialManager.SendFriendRequest("A", out _));
            Assert.IsTrue(socialManager.SendFriendRequest("Kavitha", out _));
            Assert.IsFalse(socialManager.SendFriendRequest("kavitha", out _)); // Duplicate handle guard
            Assert.IsTrue(socialManager.SendFriendRequest("Murugan", out _));
            Assert.AreEqual(2, socialManager.Friends.Count);

            socialManager.SetPreferredChannel(ChatChannel.Group);

            // Save v11+ snapshot
            worldPersistence.SaveWorldState();
            Assert.IsTrue(File.Exists(tempWorldFile));
            string savedJson = File.ReadAllText(tempWorldFile);
            var parsedWorld = JsonUtility.FromJson<WorldStateData>(savedJson);
            Assert.IsNotNull(parsedWorld);
            Assert.GreaterOrEqual(parsedWorld.schemaVersion, 11);
            StringAssert.Contains("kavitha", savedJson);

            // Reset & restore
            socialManager.ResetForTests();
            Assert.AreEqual(0, socialManager.Friends.Count);

            worldPersistence.LoadAndApplyWorldState();
            Assert.AreEqual(2, socialManager.Friends.Count);
            Assert.AreEqual(ChatChannel.Group, socialManager.PreferredChannel);

            // Remove friend
            Assert.IsTrue(socialManager.RemoveFriend("Murugan", out _));
            Assert.AreEqual(1, socialManager.Friends.Count);

            // Backward compatibility: load an older v10 world state cleanly
            var v10 = new WorldStateData { schemaVersion = 10, worldDay = 18, currentRegionId = "madurai" };
            File.WriteAllText(tempWorldFile, JsonUtility.ToJson(v10, true));
            socialManager.ResetForTests();
            worldPersistence.LoadAndApplyWorldState();
            Assert.IsNotNull(socialManager.Friends);
            Assert.AreEqual(0, socialManager.Friends.Count);
        }

        [Test]
        public void ExpeditionGroup_LifecycleReadyStateAndTradeHandoffGuardWork()
        {
            Assert.IsTrue(socialManager.CreateGroup("Cauvery Co-op", "delta", "Trade Red Rice"));
            Assert.IsNotNull(socialManager.ActiveGroup);
            Assert.AreEqual("thanjavur", socialManager.ActiveGroup.targetRegionId);
            Assert.AreEqual(5, socialManager.ActiveGroup.maxPlayers);
            Assert.IsTrue(socialManager.IsLocalGroupLeader());
            Assert.IsTrue(socialManager.ActiveGroup.members[0].ready);

            // Toggle Ready -> false -> true
            socialManager.ToggleReady();
            Assert.IsFalse(socialManager.ActiveGroup.members[0].ready);
            socialManager.ToggleReady();
            Assert.IsTrue(socialManager.ActiveGroup.members[0].ready);

            // Update Objective
            socialManager.UpdateGroupObjective("madurai", "Sell Malli Garlands");
            Assert.AreEqual("madurai", socialManager.ActiveGroup.targetRegionId);
            Assert.AreEqual("Sell Malli Garlands", socialManager.ActiveGroup.objective);

            // Cannot create duplicate group while in one
            Assert.IsFalse(socialManager.CreateGroup("Duplicate Group"));

            // Offline trade invite cleanly warns instead of throwing or altering inventory
            Assert.IsFalse(socialManager.TryInvitePeerToTrade("peer_99", out string tradeStatus));
            Assert.IsFalse(string.IsNullOrEmpty(tradeStatus));

            // Leave Group
            socialManager.LeaveGroup();
            Assert.IsNull(socialManager.ActiveGroup);
        }

        [Test]
        public void Localization_Phase5Keys_HaveEnglishAndValidTamilTranslations()
        {
            string[] keys =
            {
                "chat.title", "chat.nearby", "chat.group", "chat.room", "chat.whisper", "chat.send",
                "chat.need_group", "chat.need_whisper_target", "chat.placeholder",
                "chat.callout_vanakkam", "chat.callout_trade", "chat.callout_help",
                "friends.title", "friends.add", "friends.request_sent", "friends.accepted",
                "friends.removed", "friends.invite_room", "friends.need_room_invite", "friends.empty",
                "group.title", "group.create", "group.leave", "group.ready", "group.not_ready",
                "group.leader", "group.objective", "group.created", "group.left", "group.empty",
                "social.hub_title", "social.peers_tab", "social.friends_tab", "social.group_tab",
                "social.trade_btn", "social.whisper_btn", "social.friend_btn", "social.party_btn"
            };

            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                Assert.IsTrue(LocalizationDatabase.TryGetEntryForTests(key, out var entry), $"Missing key {key}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.english), $"Empty EN for {key}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.tamil), $"Empty TA for {key}");
                StringAssert.DoesNotContain("missing.", entry.english);
                Assert.IsTrue(HasTamilUnicode(entry.tamil), $"Expected Tamil script characters in '{entry.tamil}' for {key}");
            }
        }

        private static bool HasTamilUnicode(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c >= '\u0B80' && c <= '\u0BFF') return true;
            }
            return false;
        }
    }
}
