using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using WhisperingWilds.NPC;
using WhisperingWilds.Online;
using WhisperingWilds.Persistence;
using WhisperingWilds.UI;

namespace WhisperingWilds.Tests.PlayMode
{
    public class MultiplayerSocialPhase5PlayModeTests
    {
        private string tempDir;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "ww_phase5_pm_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            WorldPersistenceManager.WorldSaveFilePathOverride = Path.Combine(tempDir, "world_state_pm.json");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            WorldPersistenceManager.WorldSaveFilePathOverride = null;
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator RegionalScenes_SpawnPhase5SocialChatAndTrackRegionTravel()
        {
            // 1. Load Chennai GeorgeTown scene
            var op1 = SceneManager.LoadSceneAsync("02_Chennai_GeorgeTown", LoadSceneMode.Single);
            while (!op1.isDone) yield return null;
            yield return null;
            yield return null;

            NPCRoutineBootstrap.EnsureActiveRegionCommunity();
            yield return null;

            var social = MultiplayerSocialManager.EnsureInstance();
            var chatHud = MultiplayerChatHUD.EnsureAttachedToHUDCanvas();
            var socialUi = MultiplayerSocialUI.EnsureInstance();

            Assert.IsNotNull(social, "MultiplayerSocialManager should exist in Chennai PlayMode");
            Assert.IsNotNull(chatHud, "MultiplayerChatHUD should attach in Chennai PlayMode");
            Assert.IsNotNull(socialUi, "MultiplayerSocialUI should instantiate in Chennai PlayMode");
            Assert.IsNotNull(PlayerTradeManager.Instance, "PlayerTradeManager should exist in Chennai PlayMode");
            if (RealtimeManager.Instance != null)
            {
                Assert.AreEqual("chennai", RealtimeManager.Instance.LocalRegionId);
            }

            // Open [T] Chat HUD, send Nearby & Group messages, close cleanly
            chatHud.Open();
            Assert.IsTrue(chatHud.IsOpen);
            Assert.IsTrue(social.SendChatMessage("Vanakkam Chennai explorers!", ChatChannel.Nearby));
            Assert.IsTrue(social.CreateGroup("Coastal Expedition", "chennai", "Gather Silk & Tea"));
            Assert.IsTrue(social.SendChatMessage("Group rally at Parrys!", ChatChannel.Group));
            chatHud.Close();
            Assert.IsFalse(chatHud.IsOpen);

            // Open [G] Social Hub across tabs and add friend
            socialUi.Open(MultiplayerSocialUI.HubTab.Peers);
            Assert.IsTrue(socialUi.IsOpen);
            socialUi.Open(MultiplayerSocialUI.HubTab.Friends);
            Assert.IsTrue(social.SendFriendRequest("Meenakshi", out _));
            socialUi.Open(MultiplayerSocialUI.HubTab.Group);
            socialUi.Close();
            Assert.IsFalse(socialUi.IsOpen);

            // 2. Transition to Thanjavur Delta and verify region sync updates cleanly
            var op2 = SceneManager.LoadSceneAsync("04_Thanjavur_Delta", LoadSceneMode.Single);
            while (!op2.isDone) yield return null;
            yield return null;
            yield return null;

            NPCRoutineBootstrap.EnsureActiveRegionCommunity();
            yield return null;
            if (RealtimeManager.Instance != null)
            {
                Assert.AreEqual("thanjavur", RealtimeManager.Instance.LocalRegionId);
            }

            // 3. Transition to Pichavaram Wetlands and verify region sync updates cleanly
            var op3 = SceneManager.LoadSceneAsync("03_Pichavaram_Wetlands", LoadSceneMode.Single);
            while (!op3.isDone) yield return null;
            yield return null;
            yield return null;

            NPCRoutineBootstrap.EnsureActiveRegionCommunity();
            yield return null;
            if (RealtimeManager.Instance != null)
            {
                Assert.AreEqual("pichavaram", RealtimeManager.Instance.LocalRegionId);
            }

            social.LeaveGroup();
        }
    }
}
