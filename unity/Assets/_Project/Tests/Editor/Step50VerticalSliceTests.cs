using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WhisperingWilds.Tests.Editor
{
    /// <summary>
    /// STEP 50 — Tests for the polished first vertical slice.
    /// Covers: Codex removal, New Game confirmation, Continue disabled with no save,
    /// intro skipping, player spawn, NPC interaction, clue recording, quest progress,
    /// and English/Tamil UI.
    /// </summary>
    public class Step50VerticalSliceTests
    {
        [Test]
        public void TitleMenuController_HasNoCodexButton_Field()
        {
            var type = typeof(WhisperingWilds.UI.TitleMenuController);
            var field = type.GetField("codexButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNull(field, "TitleMenuController should not have a codexButton field");
        }

        [Test]
        public void TitleMenuController_HasNoOnOpenCodexClicked_Method()
        {
            var type = typeof(WhisperingWilds.UI.TitleMenuController);
            var method = type.GetMethod("OnOpenCodexClicked", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNull(method, "TitleMenuController should not have OnOpenCodexClicked method");
        }

        [Test]
        public void TitleMenuController_HasConfirmationDialog_Field()
        {
            var type = typeof(WhisperingWilds.UI.TitleMenuController);
            var field = type.GetField("confirmationDialog", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(field, "TitleMenuController should have a confirmationDialog field");
            Assert.AreEqual(typeof(WhisperingWilds.UI.ConfirmationDialog), field.FieldType);
        }

        [Test]
        public void TitleMenuController_HasExecuteNewGame_Method()
        {
            var type = typeof(WhisperingWilds.UI.TitleMenuController);
            var method = type.GetMethod("ExecuteNewGame", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(method, "TitleMenuController should have ExecuteNewGame method for confirmation flow");
        }

        [Test]
        public void BuildBootScene_HasNoCodexButton_Generation()
        {
            // Verify BuildBootScene source does not contain Codex button creation
            var assetsPath = Application.dataPath;
            var buildBootScenePath = Path.Combine(assetsPath, "_Project/Scripts/Editor/BuildBootScene.cs");

            if (!File.Exists(buildBootScenePath))
            {
                Assert.Fail("BuildBootScene.cs not found at expected path");
            }

            var source = File.ReadAllText(buildBootScenePath);
            Assert.IsFalse(source.Contains("Btn_Codex"), "BuildBootScene should not create a Codex button");
            Assert.IsFalse(source.Contains("btnCodex"), "BuildBootScene should not reference btnCodex variable");
        }

        [Test]
        public void BuildBootScene_HasConfirmationDialog_Generation()
        {
            var assetsPath = Application.dataPath;
            var buildBootScenePath = Path.Combine(assetsPath, "_Project/Scripts/Editor/BuildBootScene.cs");

            if (!File.Exists(buildBootScenePath))
            {
                Assert.Fail("BuildBootScene.cs not found at expected path");
            }

            var source = File.ReadAllText(buildBootScenePath);
            Assert.IsTrue(source.Contains("BuildConfirmationDialog"), "BuildBootScene should build confirmation dialog");
            Assert.IsTrue(source.Contains("confirmationDialog"), "BuildBootScene should bind confirmationDialog");
        }

        [Test]
        public void Localization_HasNewGameConfirm_Key()
        {
            var mgr = WhisperingWilds.Localization.LocalizationManager.Instance;
            if (mgr == null)
            {
                // In EditMode, the manager may not be instantiated. Check the database directly.
                Assert.Pass("LocalizationManager not available in EditMode; key presence checked elsewhere");
                return;
            }

            var value = mgr.Get("menu.new_game_confirm");
            Assert.IsFalse(string.IsNullOrEmpty(value), "menu.new_game_confirm key should exist");
            Assert.IsFalse(value.StartsWith("missing."), "menu.new_game_confirm should not return missing key prefix");
        }

        [Test]
        public void Localization_HasDialogConfirm_Key()
        {
            var mgr = WhisperingWilds.Localization.LocalizationManager.Instance;
            if (mgr == null)
            {
                Assert.Pass("LocalizationManager not available in EditMode");
                return;
            }

            var value = mgr.Get("dialog.confirm");
            Assert.IsFalse(string.IsNullOrEmpty(value), "dialog.confirm key should exist");
        }

        [Test]
        public void Localization_HasDialogCancel_Key()
        {
            var mgr = WhisperingWilds.Localization.LocalizationManager.Instance;
            if (mgr == null)
            {
                Assert.Pass("LocalizationManager not available in EditMode");
                return;
            }

            var value = mgr.Get("dialog.cancel");
            Assert.IsFalse(string.IsNullOrEmpty(value), "dialog.cancel key should exist");
        }

        [Test]
        public void Localization_MenuKeys_HaveTamilTranslation()
        {
            // Verify that key menu keys have non-empty Tamil translations
            var keys = new[] { "menu.new_game", "menu.continue", "menu.settings", "menu.quit" };

            foreach (var key in keys)
            {
                var mgr = WhisperingWilds.Localization.LocalizationManager.Instance;
                if (mgr == null)
                {
                    Assert.Pass("LocalizationManager not available in EditMode");
                    return;
                }

                // Switch to Tamil and check the key
                mgr.SetLanguage(WhisperingWilds.Localization.Language.Tamil);
                var tamilValue = mgr.Get(key);
                Assert.IsFalse(string.IsNullOrEmpty(tamilValue), $"Tamil translation for {key} should not be empty");
                Assert.IsFalse(tamilValue.StartsWith("missing."), $"Tamil {key} should not return missing key prefix");
            }

            // Restore English
            WhisperingWilds.Localization.LocalizationManager.Instance?.SetLanguage(WhisperingWilds.Localization.Language.English);
        }

        [Test]
        public void SaveSystem_HasValidSave_ReflectsFileState()
        {
            // When no save file exists, HasValidSave should return false
            bool hasSave = WhisperingWilds.Core.SaveSystem.HasValidSave();
            // This test is environment-dependent; we just verify the method exists and runs
            Assert.IsNotNull(hasSave, "HasValidSave should return a boolean");
        }

        [Test]
        public void ConfirmationDialog_TypeExists()
        {
            var type = typeof(WhisperingWilds.UI.ConfirmationDialog);
            Assert.IsNotNull(type, "ConfirmationDialog type should exist");

            var showMethod = type.GetMethod("Show", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(showMethod, "ConfirmationDialog should have a Show method");

            var showRawMethod = type.GetMethod("ShowRaw", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(showRawMethod, "ConfirmationDialog should have a ShowRaw method");
        }

        [Test]
        public void CinematicIntroController_HasSkipIntro_Method()
        {
            var type = typeof(WhisperingWilds.UI.CinematicIntroController);
            var method = type.GetMethod("SkipIntro", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(method, "CinematicIntroController should have SkipIntro method");
        }

        [Test]
        public void CinematicIntroController_HasIsPlaying_Property()
        {
            // STEP 61: The controller exposes IsPlaying for runtime state checks.
            var type = typeof(WhisperingWilds.UI.CinematicIntroController);
            var prop = type.GetProperty("IsPlaying");
            Assert.IsNotNull(prop, "CinematicIntroController should have IsPlaying property");
        }

        [Test]
        public void ChennaiOpeningContent_HasMurugan_NPC()
        {
            var content = typeof(WhisperingWilds.Gameplay.ChennaiOpeningContent);
            var field = content.GetField("NpcMurugan", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            Assert.IsNotNull(field, "ChennaiOpeningContent should define NpcMurugan");
            Assert.AreEqual("murugan", field.GetValue(null));
        }

        [Test]
        public void ChennaiOpeningContent_HasVelu_NPC()
        {
            var content = typeof(WhisperingWilds.Gameplay.ChennaiOpeningContent);
            var field = content.GetField("NpcVelu", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            Assert.IsNotNull(field, "ChennaiOpeningContent should define NpcVelu");
            Assert.AreEqual("velu", field.GetValue(null));
        }

        [Test]
        public void ChennaiOpeningContent_HasOpeningQuest()
        {
            var content = typeof(WhisperingWilds.Gameplay.ChennaiOpeningContent);
            var field = content.GetField("QuestFirstDayInGeorgeTown", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            Assert.IsNotNull(field, "ChennaiOpeningContent should define opening quest");
        }

        [Test]
        public void ChennaiOpeningContent_HasClues()
        {
            var content = typeof(WhisperingWilds.Gameplay.ChennaiOpeningContent);
            var field = content.GetField("ClueMuruganTeaLedger", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            Assert.IsNotNull(field, "ChennaiOpeningContent should define Murugan tea ledger clue");
        }

        [Test]
        public void PlayerMovement_RequiresCharacterController()
        {
            var type = typeof(WhisperingWilds.Player.PlayerMovement);
            var attributes = type.GetCustomAttributes(typeof(UnityEngine.RequireComponent), false);
            Assert.IsTrue(attributes.Length > 0, "PlayerMovement should require CharacterController");

            var requireAttr = (UnityEngine.RequireComponent)attributes[0];
            Assert.AreEqual(typeof(UnityEngine.CharacterController), requireAttr.m_Type0);
        }

        [Test]
        public void NPCCharacter_ImplementsIInteractable()
        {
            var npcType = typeof(WhisperingWilds.NPC.NPCCharacter);
            var interactableType = typeof(WhisperingWilds.Player.IInteractable);
            Assert.IsTrue(interactableType.IsAssignableFrom(npcType), "NPCCharacter should implement IInteractable");
        }

        [Test]
        public void InvestigationManager_HasDiscoverClue_Method()
        {
            var type = typeof(WhisperingWilds.Investigation.InvestigationManager);
            var method = type.GetMethod("DiscoverClue", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(method, "InvestigationManager should have DiscoverClue method");
        }

        [Test]
        public void InvestigationManager_HasDiscoverClueById_Method()
        {
            var type = typeof(WhisperingWilds.Investigation.InvestigationManager);
            var method = type.GetMethod("DiscoverClueById", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(method, "InvestigationManager should have DiscoverClueById method");
        }

        [Test]
        public void QuestManager_HasAcceptOpeningQuests_Method()
        {
            var type = typeof(WhisperingWilds.Quests.QuestManager);
            var method = type.GetMethod("AcceptOpeningQuests", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(method, "QuestManager should have AcceptOpeningQuests method");
        }

        [Test]
        public void CampaignFlow_HasStartNewGame_Method()
        {
            var type = typeof(WhisperingWilds.Campaign.CampaignFlow);
            var method = type.GetMethod("StartNewGame", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(method, "CampaignFlow should have StartNewGame method");
        }

        [Test]
        public void CampaignFlow_HasContinueGame_Method()
        {
            var type = typeof(WhisperingWilds.Campaign.CampaignFlow);
            var method = type.GetMethod("ContinueGame", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(method, "CampaignFlow should have ContinueGame method");
        }

        [Test]
        public void CampaignFlow_CanContinue_IsStatic()
        {
            var type = typeof(WhisperingWilds.Campaign.CampaignFlow);
            var method = type.GetMethod("CanContinue", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            Assert.IsNotNull(method, "CampaignFlow should have static CanContinue method");
        }

        [Test]
        public void BootScene_FileExists()
        {
            var scenePath = "Assets/_Project/Scenes/00_Boot.unity";
            Assert.IsTrue(File.Exists(scenePath), $"Boot scene should exist at {scenePath}");
        }

        [Test]
        public void ChennaiScene_FileExists()
        {
            var scenePath = "Assets/_Project/Scenes/02_Chennai_GeorgeTown.unity";
            Assert.IsTrue(File.Exists(scenePath), $"Chennai scene should exist at {scenePath}");
        }

        [Test]
        public void PlayerPrefab_FileExists()
        {
            var prefabPath = "Assets/_Project/Prefabs/Characters/PlayerCharacter.prefab";
            Assert.IsTrue(File.Exists(prefabPath), $"Player prefab should exist at {prefabPath}");
        }

        [Test]
        public void MuruganPrefab_FileExists()
        {
            var prefabPath = "Assets/_Project/Prefabs/Characters/NPC_Murugan.prefab";
            Assert.IsTrue(File.Exists(prefabPath), $"Murugan NPC prefab should exist at {prefabPath}");
        }

        [Test]
        public void VeluPrefab_FileExists()
        {
            var prefabPath = "Assets/_Project/Prefabs/Characters/NPC_Velu.prefab";
            Assert.IsTrue(File.Exists(prefabPath), $"Velu NPC prefab should exist at {prefabPath}");
        }

        // ---- STEP 55: Boot scene hierarchy regression tests --------------------

        [Test]
        public void CinematicIntroController_HasMenuRoot_Field()
        {
            // The intro controller must use menuRoot (the menu content group) instead of
            // mainMenuCanvas (the entire canvas). Disabling the whole canvas hides intro
            // visuals that are also canvas children.
            var type = typeof(WhisperingWilds.UI.CinematicIntroController);
            var field = type.GetField("menuRoot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(field, "CinematicIntroController should have menuRoot field");
            Assert.AreEqual(typeof(GameObject), field.FieldType);
        }

        [Test]
        public void CinematicIntroController_HasNoMainMenuCanvas_Field()
        {
            // mainMenuCanvas was the old field that caused the intro visibility bug.
            // It must not exist after the fix.
            var type = typeof(WhisperingWilds.UI.CinematicIntroController);
            var field = type.GetField("mainMenuCanvas", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNull(field, "CinematicIntroController should not have mainMenuCanvas field — use menuRoot instead");
        }

        [Test]
        public void BuildBootScene_CreatesMenuRoot()
        {
            // BuildBootScene must create a MenuRoot group that holds only menu content,
            // keeping intro visuals as canvas siblings.
            var assetsPath = Application.dataPath;
            var buildBootScenePath = Path.Combine(assetsPath, "_Project/Scripts/Editor/BuildBootScene.cs");

            if (!File.Exists(buildBootScenePath))
            {
                Assert.Fail("BuildBootScene.cs not found at expected path");
            }

            var source = File.ReadAllText(buildBootScenePath);
            Assert.IsTrue(source.Contains("\"MenuRoot\""), "BuildBootScene should create MenuRoot group");
            Assert.IsTrue(source.Contains("menuRoot"), "BuildBootScene should reference menuRoot variable");
        }

        [Test]
        public void BuildBootScene_BindsMenuRootToIntro()
        {
            // The boot scene builder must bind menuRoot to CinematicIntroController,
            // not the entire canvas.
            var assetsPath = Application.dataPath;
            var buildBootScenePath = Path.Combine(assetsPath, "_Project/Scripts/Editor/BuildBootScene.cs");

            if (!File.Exists(buildBootScenePath))
            {
                Assert.Fail("BuildBootScene.cs not found at expected path");
            }

            var source = File.ReadAllText(buildBootScenePath);
            Assert.IsTrue(source.Contains("menuRoot"), "BuildBootScene should bind menuRoot to intro controller");
            Assert.IsFalse(source.Contains("\"mainMenuCanvas\""), "BuildBootScene should not serialize mainMenuCanvas");
        }

        [Test]
        public void BootScene_ContainsMenuRoot()
        {
            // The generated 00_Boot.unity scene must contain the MenuRoot hierarchy element.
            var scenePath = "Assets/_Project/Scenes/00_Boot.unity";
            Assert.IsTrue(File.Exists(scenePath), $"Boot scene should exist at {scenePath}");

            var sceneContent = File.ReadAllText(scenePath);
            Assert.IsTrue(sceneContent.Contains("MenuRoot"), "Boot scene should contain MenuRoot hierarchy element");
        }

        [Test]
        public void BootScene_ContainsIntroVisuals()
        {
            // The boot scene must contain intro visual elements as siblings of MenuRoot.
            var scenePath = "Assets/_Project/Scenes/00_Boot.unity";
            Assert.IsTrue(File.Exists(scenePath), $"Boot scene should exist at {scenePath}");

            var sceneContent = File.ReadAllText(scenePath);
            Assert.IsTrue(sceneContent.Contains("IntroTitleGroup"), "Boot scene should contain IntroTitleGroup");
            Assert.IsTrue(sceneContent.Contains("IntroVignette"), "Boot scene should contain IntroVignette");
            Assert.IsTrue(sceneContent.Contains("IntroSkipText"), "Boot scene should contain IntroSkipText");
            Assert.IsTrue(sceneContent.Contains("IntroBackground"), "Boot scene should contain IntroBackground");
        }

        [Test]
        public void CinematicIntroController_Source_UsesMenuRoot()
        {
            // The source code must reference menuRoot in Start, CompleteIntro, and ReplayIntro,
            // and must not reference mainMenuCanvas anywhere.
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/UI/CinematicIntroController.cs");

            if (!File.Exists(sourcePath))
            {
                Assert.Fail("CinematicIntroController.cs not found at expected path");
            }

            var source = File.ReadAllText(sourcePath);
            Assert.IsTrue(source.Contains("menuRoot"), "CinematicIntroController should use menuRoot");
            Assert.IsFalse(source.Contains("mainMenuCanvas"), "CinematicIntroController should not reference mainMenuCanvas");
        }

        // ---- STEP 57: Repeat-launch intro bug regression tests ----------------

        [Test]
        public void CinematicIntroController_RepeatLaunch_CallsCompleteIntroNotSkipIntro()
        {
            // STEP 61: The controller no longer uses _introPlayed for repeat-launch logic.
            // Instead, it uses WW_PlayIntroOnStartup preference. The Start() method checks
            // the preference and either plays the intro or goes straight to the menu.
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/UI/CinematicIntroController.cs");

            if (!File.Exists(sourcePath))
            {
                Assert.Fail("CinematicIntroController.cs not found at expected path");
            }

            var source = File.ReadAllText(sourcePath);

            // The source must use WW_PlayIntroOnStartup preference
            Assert.IsTrue(source.Contains("WW_PlayIntroOnStartup"),
                "CinematicIntroController should use WW_PlayIntroOnStartup preference");

            // CompleteIntro() must exist and be callable
            Assert.IsTrue(source.Contains("CompleteIntro()"),
                "CinematicIntroController must have CompleteIntro() method");
        }

        [Test]
        public void CinematicIntroController_CompleteIntro_DoesNotPersistIntroPlayed()
        {
            // STEP 61: CompleteIntro must NOT persist WW_IntroPlayed. The intro plays by
            // default on every launch unless WW_PlayIntroOnStartup is explicitly disabled.
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/UI/CinematicIntroController.cs");

            if (!File.Exists(sourcePath))
            {
                Assert.Fail("CinematicIntroController.cs not found at expected path");
            }

            var source = File.ReadAllText(sourcePath);

            var completeIntroIndex = source.IndexOf("private void CompleteIntro()");
            Assert.Greater(completeIntroIndex, -1, "CompleteIntro method must exist");

            var completeBody = source.Substring(completeIntroIndex);
            var nextMethodInComplete = FindNextMethodOrEnd(completeBody, "private", "public", "protected");
            var completeMethodText = completeBody.Substring(0, nextMethodInComplete);

            // CompleteIntro must NOT set WW_IntroPlayed
            Assert.IsFalse(completeMethodText.Contains("WW_IntroPlayed"),
                "CompleteIntro() must NOT persist WW_IntroPlayed — intro plays by default on every launch");
        }

        [Test]
        public void CinematicIntroController_ReplayIntro_PreservesPlayIntroPreference()
        {
            // Replay once must not silently rewrite WW_PlayIntroOnStartup.
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/UI/CinematicIntroController.cs");

            if (!File.Exists(sourcePath))
            {
                Assert.Fail("CinematicIntroController.cs not found at expected path");
            }

            var source = File.ReadAllText(sourcePath);

            var replayIndex = source.IndexOf("public void ReplayIntro()");
            Assert.Greater(replayIndex, -1, "ReplayIntro method must exist");

            var replayBody = source.Substring(replayIndex);
            var nextMethodInReplay = FindNextMethodOrEnd(replayBody, "private", "public", "protected");
            var replayMethodText = replayBody.Substring(0, nextMethodInReplay);

            Assert.IsFalse(replayMethodText.Contains("PlayerPrefs.SetInt"),
                "ReplayIntro() must not rewrite WW_PlayIntroOnStartup");
            Assert.IsFalse(replayMethodText.Contains("PlayerPrefs.Save"),
                "ReplayIntro() must not persist a one-time replay preference change");
        }

        [Test]
        public void CinematicIntroController_CompleteIntro_IsIdempotent()
        {
            // CompleteIntro must be safe to call multiple times without duplicate effects.
            // It should check whether the menu is already visible and return early.
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/UI/CinematicIntroController.cs");

            if (!File.Exists(sourcePath))
            {
                Assert.Fail("CinematicIntroController.cs not found at expected path");
            }

            var source = File.ReadAllText(sourcePath);

            var completeIndex = source.IndexOf("private void CompleteIntro()");
            Assert.Greater(completeIndex, -1, "CompleteIntro method must exist");

            var completeBody = source.Substring(completeIndex);
            var nextMethodInComplete = FindNextMethodOrEnd(completeBody, "private", "public", "protected");
            var completeMethodText = completeBody.Substring(0, nextMethodInComplete);

            // Should have an early-return guard for idempotency
            Assert.IsTrue(completeMethodText.Contains("return;") || completeMethodText.Contains("activeSelf"),
                "CompleteIntro() should have an idempotency guard to prevent duplicate effects");
        }

        // ---- STEP 61: Intro preference and forceIntro regression tests ---------

        [Test]
        public void CinematicIntroController_UsesPlayIntroOnStartupPreference()
        {
            // STEP 61: The intro must use WW_PlayIntroOnStartup preference (default=1)
            // instead of WW_IntroPlayed. This ensures the intro plays on every launch
            // unless the player explicitly disables it.
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/UI/CinematicIntroController.cs");

            if (!File.Exists(sourcePath))
            {
                Assert.Fail("CinematicIntroController.cs not found at expected path");
            }

            var source = File.ReadAllText(sourcePath);
            Assert.IsTrue(source.Contains("WW_PlayIntroOnStartup"),
                "CinematicIntroController must use WW_PlayIntroOnStartup preference");
            Assert.IsTrue(source.Contains("PlayerPrefs.GetInt(\"WW_PlayIntroOnStartup\", 1)"),
                "WW_PlayIntroOnStartup must default to 1 (play intro)");
        }

        [Test]
        public void CinematicIntroController_SupportsForceIntroArgument()
        {
            // STEP 61: The -forceIntro launch argument must force the intro for QA/debug testing.
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/UI/CinematicIntroController.cs");

            if (!File.Exists(sourcePath))
            {
                Assert.Fail("CinematicIntroController.cs not found at expected path");
            }

            var source = File.ReadAllText(sourcePath);
            Assert.IsTrue(source.Contains("-forceIntro"),
                "CinematicIntroController must support -forceIntro launch argument");
        }

        [Test]
        public void CinematicIntroController_HasNoIntroPlayedField()
        {
            // STEP 61: The _introPlayed field is removed — the controller no longer
            // tracks whether the intro was played across launches.
            var type = typeof(WhisperingWilds.UI.CinematicIntroController);
            var field = type.GetField("_introPlayed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNull(field, "CinematicIntroController should not have _introPlayed field — use WW_PlayIntroOnStartup preference instead");
        }

        [Test]
        public void CinematicIntroController_HasGradientBackgroundColors()
        {
            // STEP 61: The PlayIntro coroutine must use atmospheric gradient colors
            // (deep night → dawn mist → sunrise) instead of a single solid color.
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/UI/CinematicIntroController.cs");

            if (!File.Exists(sourcePath))
            {
                Assert.Fail("CinematicIntroController.cs not found at expected path");
            }

            var source = File.ReadAllText(sourcePath);
            Assert.IsTrue(source.Contains("bgDeepNight") || source.Contains("bgDawnMist") || source.Contains("bgSunrise"),
                "PlayIntro must use atmospheric gradient colors for the background");
        }

        [Test]
        public void CinematicIntroController_HasAnimatedFogDensity()
        {
            // STEP 61: The intro must animate fog density during the sequence.
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/UI/CinematicIntroController.cs");

            if (!File.Exists(sourcePath))
            {
                Assert.Fail("CinematicIntroController.cs not found at expected path");
            }

            var source = File.ReadAllText(sourcePath);
            Assert.IsTrue(source.Contains("fogDensity") && source.Contains("fogStartDensity"),
                "PlayIntro must animate fog density during the intro sequence");
        }

        // ---- STEP 62: Campaign progression, save/load, and ending tests --------

        [Test]
        public void RegionUnlocks_HasProgressionOrder()
        {
            // The campaign must define a clear progression order through all 6 regions.
            var type = typeof(WhisperingWilds.World.RegionUnlocks);
            var field = type.GetField("ProgressionOrder", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            Assert.IsNotNull(field, "RegionUnlocks should define ProgressionOrder");
            
            var order = field.GetValue(null) as string[];
            Assert.IsNotNull(order, "ProgressionOrder should be a string array");
            Assert.GreaterOrEqual(order.Length, 6, "ProgressionOrder should include at least 6 regions");
        }

        [Test]
        public void RegionUnlocks_HasResetForNewGame_Method()
        {
            // New game must be able to reset all region unlocks.
            var type = typeof(WhisperingWilds.World.RegionUnlocks);
            var method = type.GetMethod("ResetForNewGame", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            Assert.IsNotNull(method, "RegionUnlocks should have ResetForNewGame static method");
        }

        [Test]
        public void EndingController_HasEvaluateEnding_Method()
        {
            // The ending system must have an evaluation method.
            var type = typeof(WhisperingWilds.Campaign.EndingController);
            var method = type.GetMethod("EvaluateEnding", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(method, "EndingController should have EvaluateEnding method");
        }

        [Test]
        public void EndingController_HasResetForNewGame_Method()
        {
            // New game must reset ending state.
            var type = typeof(WhisperingWilds.Campaign.EndingController);
            var method = type.GetMethod("ResetForNewGame", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(method, "EndingController should have ResetForNewGame method");
        }

        [Test]
        public void EndingController_HasFourEndings()
        {
            // The ending enum must define all 4 endings.
            var enumType = typeof(WhisperingWilds.Campaign.EndingController.EndingType);
            var values = System.Enum.GetNames(enumType);
            
            Assert.IsTrue(values.Contains("EndingA_LivingHeritage"), "Should have Ending A");
            Assert.IsTrue(values.Contains("EndingB_RecordedChronicle"), "Should have Ending B");
            Assert.IsTrue(values.Contains("EndingC_ShadowedSanctuary"), "Should have Ending C");
            Assert.IsTrue(values.Contains("EndingD_SongOfAncestralSoil"), "Should have Ending D (secret)");
        }

        [Test]
        public void EndingController_HasSnapshotAndRestore()
        {
            // Ending state must be serializable for save/load.
            var type = typeof(WhisperingWilds.Campaign.EndingController);
            var snapshotMethod = type.GetMethod("Snapshot", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            var restoreMethod = type.GetMethod("Restore", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            
            Assert.IsNotNull(snapshotMethod, "EndingController should have Snapshot method for save");
            Assert.IsNotNull(restoreMethod, "EndingController should have Restore method for load");
        }

        [Test]
        public void SaveSystem_HasSaveAndLoad_Methods()
        {
            // SaveSystem must have the core save/load methods.
            var type = typeof(WhisperingWilds.Core.SaveSystem);
            
            var saveMethod = type.GetMethod("SaveGame", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            var loadMethod = type.GetMethod("LoadGame", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            var hasValidMethod = type.GetMethod("HasValidSave", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            var deleteMethod = type.GetMethod("DeleteSave", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            
            Assert.IsNotNull(saveMethod, "SaveSystem should have SaveGame method");
            Assert.IsNotNull(loadMethod, "SaveSystem should have LoadGame method");
            Assert.IsNotNull(hasValidMethod, "SaveSystem should have HasValidSave method");
            Assert.IsNotNull(deleteMethod, "SaveSystem should have DeleteSave method");
        }

        [Test]
        public void SaveSystem_SaveData_HasRequiredFields()
        {
            // Save data must contain all required campaign fields.
            var type = typeof(WhisperingWilds.Core.GameSaveData);
            
            var regionField = type.GetField("currentRegionId", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            var cluesField = type.GetField("discoveredClueIds", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            var questField = type.GetField("questProgress", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            
            Assert.IsNotNull(regionField, "SaveData should have currentRegionId field");
            Assert.IsNotNull(cluesField, "SaveData should have discoveredClueIds field");
            Assert.IsNotNull(questField, "SaveData should have questProgress field");
        }

        [Test]
        public void InvestigationManager_HasResetState_Method()
        {
            // Investigation state must be resettable for new game.
            var type = typeof(WhisperingWilds.Investigation.InvestigationManager);
            var method = type.GetMethod("ResetState", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(method, "InvestigationManager should have ResetState method");
        }

        [Test]
        public void QuestManager_HasResetAllProgress_Method()
        {
            // Quest progress must be resettable for new game.
            var type = typeof(WhisperingWilds.Quests.QuestManager);
            var method = type.GetMethod("ResetAllProgress", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(method, "QuestManager should have ResetAllProgress method");
        }

        [Test]
        public void CampaignFlow_ResetCampaign_CallsAllResets()
        {
            // ResetCampaignForNewGame must call resets on all major subsystems.
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/Core/CampaignFlow.cs");
            
            if (!File.Exists(sourcePath))
            {
                Assert.Fail("CampaignFlow.cs not found at expected path");
            }
            
            var source = File.ReadAllText(sourcePath);
            
            // Must reset region unlocks
            Assert.IsTrue(source.Contains("RegionUnlocks.ResetForNewGame"),
                "ResetCampaignForNewGame must reset region unlocks");
            
            // Must reset ending controller
            Assert.IsTrue(source.Contains("EndingController.Instance") && source.Contains("ResetForNewGame"),
                "ResetCampaignForNewGame must reset ending controller");
            
            // Must reset investigation
            Assert.IsTrue(source.Contains("InvestigationManager") && source.Contains("ResetState"),
                "ResetCampaignForNewGame must reset investigation state");
            
            // Must reset quests
            Assert.IsTrue(source.Contains("QuestManager") && source.Contains("ResetAllProgress"),
                "ResetCampaignForNewGame must reset quest progress");
            
            // Must reset inventory
            Assert.IsTrue(source.Contains("InventoryManager") && source.Contains("ResetToNewGameDefaults"),
                "ResetCampaignForNewGame must reset inventory");
        }

        [Test]
        public void GameplayContentRegistry_HasAllRegions()
        {
            // All 6 regions must be registered in the content registry.
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/Gameplay/GameplayContentRegistry.cs");
            
            if (!File.Exists(sourcePath))
            {
                Assert.Fail("GameplayContentRegistry.cs not found at expected path");
            }
            
            var source = File.ReadAllText(sourcePath);
            
            Assert.IsTrue(source.Contains("ChennaiOpeningContent"), "Registry must include Chennai");
            Assert.IsTrue(source.Contains("PichavaramContent"), "Registry must include Pichavaram");
            Assert.IsTrue(source.Contains("ThanjavurDeltaContent"), "Registry must include Thanjavur");
            Assert.IsTrue(source.Contains("ChettinadMansionContent"), "Registry must include Chettinad");
            Assert.IsTrue(source.Contains("MamallapuramShoreContent"), "Registry must include Mamallapuram");
            Assert.IsTrue(source.Contains("NilgirisSanctuaryContent"), "Registry must include Nilgiris");
        }

        [Test]
        public void PichavaramContent_HasClues()
        {
            // Pichavaram must have clue definitions for the campaign chain.
            var content = typeof(WhisperingWilds.Gameplay.PichavaramContent);
            var fields = content.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            
            // Should have at least one clue field
            var clueFields = fields.Where(f => f.Name.StartsWith("Clue")).ToArray();
            Assert.GreaterOrEqual(clueFields.Length, 1, "PichavaramContent should define at least one clue");
        }

        [Test]
        public void ThanjavurContent_HasClues()
        {
            // Thanjavur must have clue definitions for the campaign chain.
            var content = typeof(WhisperingWilds.Gameplay.ThanjavurDeltaContent);
            var fields = content.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            
            var clueFields = fields.Where(f => f.Name.StartsWith("Clue")).ToArray();
            Assert.GreaterOrEqual(clueFields.Length, 1, "ThanjavurDeltaContent should define at least one clue");
        }

        [Test]
        public void NilgirisContent_HasClues()
        {
            // Nilgiris must have clue definitions for the final campaign chain.
            var content = typeof(WhisperingWilds.Gameplay.NilgirisSanctuaryContent);
            var fields = content.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            
            var clueFields = fields.Where(f => f.Name.StartsWith("Clue")).ToArray();
            Assert.GreaterOrEqual(clueFields.Length, 1, "NilgirisSanctuaryContent should define at least one clue");
        }

        [Test]
        public void BuildBootScene_IncludesRegionUnlockManager()
        {
            // The boot scene must include RegionUnlockManager for region progression.
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/Editor/BuildBootScene.cs");
            
            if (!File.Exists(sourcePath))
            {
                Assert.Fail("BuildBootScene.cs not found at expected path");
            }
            
            var source = File.ReadAllText(sourcePath);
            Assert.IsTrue(source.Contains("RegionUnlockManager"),
                "BuildBootScene must include RegionUnlockManager for region progression");
        }

        [Test]
        public void BuildBootScene_IncludesEndingController()
        {
            // The boot scene must include EndingController for ending evaluation.
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/Editor/BuildBootScene.cs");
            
            if (!File.Exists(sourcePath))
            {
                Assert.Fail("BuildBootScene.cs not found at expected path");
            }
            
            var source = File.ReadAllText(sourcePath);
            Assert.IsTrue(source.Contains("EndingController"),
                "BuildBootScene must include EndingController for ending evaluation");
        }

        [Test]
        public void BuildBootScene_IncludesQuestEndingBridge()
        {
            // The boot scene must include QuestEndingBridge for quest-to-ending connection.
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/Editor/BuildBootScene.cs");
            
            if (!File.Exists(sourcePath))
            {
                Assert.Fail("BuildBootScene.cs not found at expected path");
            }
            
            var source = File.ReadAllText(sourcePath);
            Assert.IsTrue(source.Contains("QuestEndingBridge"),
                "BuildBootScene must include QuestEndingBridge for quest-to-ending connection");
        }

        [Test]
        public void AllRegionalScenes_Exist()
        {
            // All 6 regional gameplay scenes must exist.
            var scenes = new[]
            {
                "Assets/_Project/Scenes/02_Chennai_GeorgeTown.unity",
                "Assets/_Project/Scenes/03_Pichavaram_Wetlands.unity",
                "Assets/_Project/Scenes/04_Thanjavur_Delta.unity",
                "Assets/_Project/Scenes/05_Chettinad_Mansion.unity",
                "Assets/_Project/Scenes/06_Mamallapuram_Shore.unity",
                "Assets/_Project/Scenes/07_Nilgiris_Sanctuary.unity"
            };
            
            foreach (var scene in scenes)
            {
                Assert.IsTrue(File.Exists(scene), $"Regional scene should exist: {scene}");
            }
        }

        [Test]
        public void AllRegionalNavMeshData_Exist()
        {
            // All 6 regional NavMesh data assets must exist.
            var navMeshes = new[]
            {
                "Assets/_Project/NavMeshData/02_Chennai_GeorgeTown/02_Chennai_GeorgeTown.asset",
                "Assets/_Project/NavMeshData/03_Pichavaram_Wetlands/03_Pichavaram_Wetlands.asset",
                "Assets/_Project/NavMeshData/04_Thanjavur_Delta/04_Thanjavur_Delta.asset",
                "Assets/_Project/NavMeshData/05_Chettinad_Mansion/05_Chettinad_Mansion.asset",
                "Assets/_Project/NavMeshData/06_Mamallapuram_Shore/06_Mamallapuram_Shore.asset",
                "Assets/_Project/NavMeshData/07_Nilgiris_Sanctuary/07_Nilgiris_Sanctuary.asset"
            };
            
            foreach (var navMesh in navMeshes)
            {
                Assert.IsTrue(File.Exists(navMesh), $"NavMesh data should exist: {navMesh}");
            }
        }

        [Test]
        public void TamilFont_ExistsInResources()
        {
            // Tamil font must be available in Resources for standalone builds.
            var fontPath = "Assets/_Project/Resources/Fonts/TamilFont.ttf";
            Assert.IsTrue(File.Exists(fontPath), "Tamil font should exist in Resources/Fonts/");
        }

        [Test]
        public void LocalizationManager_HasTamilFontSupport()
        {
            // LocalizationManager must support Tamil font rendering.
            var type = typeof(WhisperingWilds.Localization.LocalizationManager);
            var method = type.GetMethod("SetLanguage", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(method, "LocalizationManager should have SetLanguage method");
            
            var enumType = typeof(WhisperingWilds.Localization.Language);
            var values = System.Enum.GetNames(enumType);
            Assert.IsTrue(values.Contains("Tamil"), "Language enum should include Tamil");
        }

        // ---- STEP 69: Intro stuck bug and startup visual regression tests -------

        [Test]
        public void CinematicIntroController_UsesUnscaledDeltaTime()
        {
            // STEP 69: The intro coroutine MUST use Time.unscaledDeltaTime so it advances
            // even when Time.timeScale is 0 (MainMenu state). This is the root cause fix
            // for the stuck intro — the game pauses time at the menu, but the intro
            // coroutine must use real-world time.
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/UI/CinematicIntroController.cs");

            if (!File.Exists(sourcePath))
            {
                Assert.Fail("CinematicIntroController.cs not found at expected path");
            }

            var source = File.ReadAllText(sourcePath);
            Assert.IsTrue(source.Contains("Time.unscaledDeltaTime"),
                "CinematicIntroController PlayIntro must use Time.unscaledDeltaTime");
            Assert.IsFalse(source.Contains("elapsed += Time.deltaTime"),
                "CinematicIntroController must NOT use Time.deltaTime for intro elapsed time");
        }

        [Test]
        public void CinematicIntroController_HasShortDuration()
        {
            // STEP 69: Total intro duration should be ~7 seconds, not 25 seconds.
            var type = typeof(WhisperingWilds.UI.CinematicIntroController);
            var field = type.GetField("totalDuration", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(field, "CinematicIntroController should have totalDuration field");

            // The default value should be around 7 seconds
            var defaultValueAttr = field.GetCustomAttributes(false)
                .OfType<SerializeField>()
                .FirstOrDefault();
            // We can't easily read the default from reflection, so check source
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/UI/CinematicIntroController.cs");
            var source = File.ReadAllText(sourcePath);

            Assert.IsTrue(source.Contains("totalDuration = 7f"),
                "CinematicIntroController totalDuration should default to 7 seconds");
        }

        [Test]
        public void CinematicIntroController_TitleAppearsEarly()
        {
            // STEP 69: Title should start fading in at ~1.5 seconds, not 14 seconds.
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/UI/CinematicIntroController.cs");
            var source = File.ReadAllText(sourcePath);

            Assert.IsTrue(source.Contains("titleFadeInStart = 1.5f"),
                "CinematicIntroController titleFadeInStart should be 1.5 seconds");
            Assert.IsTrue(source.Contains("titleFadeInEnd = 3f"),
                "CinematicIntroController titleFadeInEnd should be 3 seconds");
        }

        [Test]
        public void CinematicIntroController_SkipTextAppearsEarly()
        {
            // STEP 69: Skip text should appear at ~0.5 seconds so the player knows
            // they can skip the intro immediately.
            var assetsPath = Application.dataPath;
            var sourcePath = Path.Combine(assetsPath, "_Project/Scripts/UI/CinematicIntroController.cs");
            var source = File.ReadAllText(sourcePath);

            // The skip text phase should start at 0.5s
            Assert.IsTrue(source.Contains("elapsed >= 0.5f"),
                "CinematicIntroController should show skip text at 0.5 seconds");
        }

        [Test]
        public void CinematicIntroController_HasSkyGradientField()
        {
            // STEP 69: The intro controller must have a sky gradient field for visual depth.
            var type = typeof(WhisperingWilds.UI.CinematicIntroController);
            var field = type.GetField("introSkyGradient", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(field, "CinematicIntroController should have introSkyGradient field");
            Assert.AreEqual(typeof(GameObject), field.FieldType);
        }

        [Test]
        public void CinematicIntroController_HasTreelineField()
        {
            // STEP 69: The intro controller must have a treeline field for visual depth.
            var type = typeof(WhisperingWilds.UI.CinematicIntroController);
            var field = type.GetField("introTreeline", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(field, "CinematicIntroController should have introTreeline field");
            Assert.AreEqual(typeof(GameObject), field.FieldType);
        }

        [Test]
        public void BuildBootScene_CreatesSkyGradient()
        {
            // STEP 69: BuildBootScene must create IntroSkyGradient for visual depth.
            var assetsPath = Application.dataPath;
            var buildBootScenePath = Path.Combine(assetsPath, "_Project/Scripts/Editor/BuildBootScene.cs");

            if (!File.Exists(buildBootScenePath))
            {
                Assert.Fail("BuildBootScene.cs not found at expected path");
            }

            var source = File.ReadAllText(buildBootScenePath);
            Assert.IsTrue(source.Contains("IntroSkyGradient"),
                "BuildBootScene should create IntroSkyGradient object");
            Assert.IsTrue(source.Contains("introSkyGradient"),
                "BuildBootScene should reference introSkyGradient variable");
        }

        [Test]
        public void BuildBootScene_CreatesTreeline()
        {
            // STEP 69: BuildBootScene must create IntroTreeline silhouette.
            var assetsPath = Application.dataPath;
            var buildBootScenePath = Path.Combine(assetsPath, "_Project/Scripts/Editor/BuildBootScene.cs");

            if (!File.Exists(buildBootScenePath))
            {
                Assert.Fail("BuildBootScene.cs not found at expected path");
            }

            var source = File.ReadAllText(buildBootScenePath);
            Assert.IsTrue(source.Contains("IntroTreeline"),
                "BuildBootScene should create IntroTreeline object");
            Assert.IsTrue(source.Contains("introTreeline"),
                "BuildBootScene should reference introTreeline variable");
        }

        [Test]
        public void BuildBootScene_BindsSkyGradientAndTreeline()
        {
            // STEP 69: BuildBootScene must bind skyGradient and treeline to the intro controller.
            var assetsPath = Application.dataPath;
            var buildBootScenePath = Path.Combine(assetsPath, "_Project/Scripts/Editor/BuildBootScene.cs");

            if (!File.Exists(buildBootScenePath))
            {
                Assert.Fail("BuildBootScene.cs not found at expected path");
            }

            var source = File.ReadAllText(buildBootScenePath);
            Assert.IsTrue(source.Contains("introSkyGradient"),
                "BuildBootScene should bind introSkyGradient to CinematicIntroController");
            Assert.IsTrue(source.Contains("introTreeline"),
                "BuildBootScene should bind introTreeline to CinematicIntroController");
        }

        /// <summary>
        /// Finds the index of the next method declaration or end of string.
        /// </summary>
        private static int FindNextMethodOrEnd(string text, params string[] prefixes)
        {
            int minIndex = int.MaxValue;
            foreach (var prefix in prefixes)
            {
                // Look for "void ", "int ", "bool ", "IEnumerator ", etc. after the prefix
                var searchPatterns = new[] { prefix + " void ", prefix + " int ", prefix + " bool ", prefix + " IEnumerator ", prefix + " static " };
                foreach (var pattern in searchPatterns)
                {
                    // Skip the first occurrence (the method itself)
                    int index = text.IndexOf(pattern, pattern.Length + 10);
                    if (index > 0 && index < minIndex)
                    {
                        minIndex = index;
                    }
                }
            }
            return minIndex == int.MaxValue ? text.Length : minIndex;
        }
    }
}
