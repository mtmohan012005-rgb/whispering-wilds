using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WhisperingWilds.Online;
using WhisperingWilds.Player;
using WhisperingWilds.Photography;
using WhisperingWilds.NPC;
using WhisperingWilds.Inventory;
using WhisperingWilds.PhysicsZones;

namespace WhisperingWilds.Core
{
    /// <summary>
    /// Single authoritative Save Governor coordinating local versioned JSON persistence
    /// and non-blocking asynchronous cloud synchronization without frame hiccups.
    /// Strictly guarantees the 5-permanent-change ceiling cannot be bypassed.
    /// </summary>
    [DisallowMultipleComponent]
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        public event Action<GameSaveData> OnGameSaved;
        public event Action<GameSaveData> OnGameLoaded;

        public static GameSaveData PendingSaveToRestore { get; set; }

        [Header("Periodic Progress Sync")]
        [Tooltip("Seconds between automatic checkpoint saves (local write + cloud sync). 0 disables autosave. Only runs during active gameplay.")]
        [SerializeField] private float autosaveIntervalSeconds = 120f;

        private float autosaveTimer;

        /// <summary>Latest compact fallback snapshot (map + stage checkpoint), if any.</summary>
        public ProgressSnapshot LatestProgressSnapshot => ProgressSnapshotStore.Latest;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // Destroy only the duplicate component. Destroy(gameObject) here would take
                // every sibling manager on the shared '--- MANAGERS ---' object with it.
                Destroy(this);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
            autosaveTimer = 0f;
        }

        private void Update()
        {
            if (autosaveIntervalSeconds <= 0f) return;
            if (PendingSaveToRestore != null) return; // Never autosave over a pending restore.
            if (GameObject.FindWithTag("Player") == null) return; // Menu / loading screens.
            if (WhisperingWilds.Inventory.InventoryManager.Instance == null ||
                WhisperingWilds.Quests.QuestManager.Instance == null) return; // Systems not ready.

            autosaveTimer += Time.unscaledDeltaTime;
            if (autosaveTimer < autosaveIntervalSeconds) return;
            autosaveTimer = 0f;
            SaveGame(0);
            Debug.Log($"[SaveManager] Periodic progress checkpoint saved after {autosaveIntervalSeconds:F0}s.");
        }

        private void OnDisable()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (PendingSaveToRestore != null)
            {
                ApplySaveDataToGame(PendingSaveToRestore);
                PendingSaveToRestore = null;
            }
        }

        public void ApplySaveDataToGame(GameSaveData save)
        {
            if (save == null) return;

            if (WhisperingWilds.Inventory.InventoryManager.Instance != null)
            {
                var inv = WhisperingWilds.Inventory.InventoryManager.Instance;
                inv.RestoreFromSave(save.inventoryItems, save.currency);
            }

            // The compact world-state file is the authority for full calendar, season, weather,
            // crops, trees, vendor ledgers, and wildlife. Older main saves still restore their
            // hour when no world state exists, so backward compatibility is preserved.
            if (WhisperingWilds.Persistence.WorldPersistenceManager.Instance != null)
            {
                WhisperingWilds.Persistence.WorldPersistenceManager.Instance.LoadAndApplyWorldState();
            }

            // Zero-g props are restored after the player transform and before anything
            // else reads physics state, so no frame runs with stale prop positions.
            int restoredBodies = AntigravityPhysicsPersistence.Restore(save);

            var player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = new Vector3(save.posX, save.posY, save.posZ);
                player.transform.rotation = Quaternion.Euler(0f, save.rotY, 0f);
                if (cc != null) cc.enabled = true;

                var appearance = player.GetComponent<PlayerAppearanceManager>();
                if (appearance != null)
                {
                    appearance.RestoreState(save.remainingPermanentAppearanceChanges, save.appearanceProfile, save.equippedOutfit);
                }

                var playerMgr = player.GetComponent<PlayerManager>();
                if (playerMgr != null)
                {
                    playerMgr.SetRemainingPermanentChanges(save.remainingPermanentAppearanceChanges);
                    playerMgr.EquipRegionalOutfit(save.equippedOutfit);
                }
            }

            if (WhisperingWilds.Quests.QuestManager.Instance != null)
            {
                var qm = WhisperingWilds.Quests.QuestManager.Instance;
                qm.RestoreProgress(save.questProgress, save.activeQuestIds, save.completedQuestIds);
            }

            if (WhisperingWilds.Investigation.InvestigationManager.Instance != null)
            {
                var im = WhisperingWilds.Investigation.InvestigationManager.Instance;
                im.RestoreState(save.discoveredClueIds, save.unlockedDeductions);
            }

            // Restore v2 history silently. Replaying Record() would re-fire capture, craft, and
            // talk events and double-advance objectives the player already satisfied, and it would
            // accumulate any history left over from the previous session.
            WhisperingWilds.Photography.PhotoJournal.Restore(save.photographedTargets, save.currentRegionId);

            if (save.craftedRecipeIds != null && save.craftedRecipeCounts != null)
            {
                var counts = new List<KeyValuePair<string, int>>(save.craftedRecipeIds.Count);
                int countPairs = Mathf.Min(save.craftedRecipeIds.Count, save.craftedRecipeCounts.Count);
                for (int i = 0; i < countPairs; i++)
                {
                    if (string.IsNullOrEmpty(save.craftedRecipeIds[i])) continue;
                    counts.Add(new KeyValuePair<string, int>(save.craftedRecipeIds[i], save.craftedRecipeCounts[i]));
                }
                WhisperingWilds.Inventory.CraftingHistory.Restore(counts);
            }
            else
            {
                WhisperingWilds.Inventory.CraftingHistory.Clear();
            }

            WhisperingWilds.NPC.NPCInteractionLog.Restore(save.interactedNpcIds);

            // Schema v4 static stores. Region unlocks and the discovery log restore silently, firing no
            // notifications at all. Puzzle restore does re-notify scene mechanisms so an already-open
            // wall stays open after a Continue, but that notification carries no gameplay event, so
            // no quest objective is re-satisfied and nothing the player already earned is replayed.
            WhisperingWilds.World.RegionUnlocks.Restore(save.unlockedRegionIds);
            WhisperingWilds.Investigation.PuzzleStateStore.RestoreSolvedPuzzleIds(save.solvedPuzzleIds);
            WhisperingWilds.Investigation.DiscoveryLog.RestoreRecordedIds(save.recordedDiscoveryIds);

            // Schema v5: Restore NPC trust, faction affinities, durable memories, and applied choices
            if (WhisperingWilds.Campaign.EndingController.Instance != null)
            {
                WhisperingWilds.Campaign.EndingController.Instance.RestoreRelationships(save.npcTrustScores, save.factionAffinities);
            }

            WhisperingWilds.NPC.NPCMemoryStore.RestoreMemories(save.npcMemories);
            WhisperingWilds.NPC.NPCMemoryStore.RestoreAppliedChoices(save.appliedChoiceIds);

            if (WhisperingWilds.Localization.LocalizationManager.Instance != null && save.languagePreference >= 0)
            {
                var lang = (WhisperingWilds.Localization.Language)Mathf.Clamp(save.languagePreference, 0, 1);
                WhisperingWilds.Localization.LocalizationManager.Instance.SetLanguage(lang);
            }

            bool hasAuthoritativeWorldState = WhisperingWilds.Persistence.WorldPersistenceManager.Instance != null &&
                                              WhisperingWilds.Persistence.WorldPersistenceManager.Instance.HasLoadedWorldState;
            if (!hasAuthoritativeWorldState && WhisperingWilds.World.WorldTimeSystem.Instance != null)
            {
                WhisperingWilds.World.WorldTimeSystem.Instance.SetTime(save.timeOfDayHours);
            }

            if (WhisperingWilds.NPC.NPCScheduleManager.Instance != null)
            {
                WhisperingWilds.NPC.NPCScheduleManager.Instance.ForceEvaluateAllSchedules();
            }

            if (WhisperingWilds.Wildlife.WildlifeManager.Instance != null)
            {
                WhisperingWilds.Wildlife.WildlifeManager.Instance.AdvanceLogicalEcologySimulation(0);
            }

            if (WhisperingWilds.UI.IntroductionTutorialUI.Instance != null)
            {
                WhisperingWilds.UI.IntroductionTutorialUI.Instance.SetTutorialCompletedState(save.tutorialCompleted);
            }
            else
            {
                PlayerPrefs.SetInt(WhisperingWilds.UI.IntroductionTutorialUI.PrefKeyTutorialCompleted, save.tutorialCompleted ? 1 : 0);
                PlayerPrefs.Save();
            }
            if (WhisperingWilds.UI.ObjectiveTrackerHUD.Instance != null)
            {
                WhisperingWilds.UI.ObjectiveTrackerHUD.Instance.RefreshDisplay();
            }

            Debug.Log($"<color=#00FF99><b>[SaveManager]</b></color> Game state successfully restored into scene (Player: {save.posX:F1}, {save.posY:F1}, {save.posZ:F1}, Time: {save.timeOfDayHours:F1}, ZeroGBodies: {restoredBodies}).");
        }

        public void SaveGame(int slot = 0)
        {
            GameSaveData data = SaveSystem.SaveGame();
            if (data != null)
            {
                // Compact local fallback first: even if cloud sync fails during a
                // backend switch, map + stage checkpoint survive on disk.
                int cloudRevision = CloudSaveManager.Instance != null ? CloudSaveManager.Instance.CurrentCloudRevision : 0;
                ProgressSnapshotStore.Capture(
                    data,
                    AuthService.Instance != null && AuthService.Instance.CurrentUser != null
                        ? AuthService.Instance.CurrentUser.id
                        : null,
                    cloudRevision,
                    AuthService.Instance != null && AuthService.Instance.CurrentUser != null
                        ? AuthService.Instance.CurrentUser.email
                        : null);

                // Trigger asynchronous non-blocking cloud backup if online
                if (CloudSaveManager.Instance != null)
                {
                    CloudSaveManager.Instance.SynchronizeSaveToCloud(data);
                }
                OnGameSaved?.Invoke(data);
                Debug.Log("<color=#00FF99><b>[SaveManager]</b></color> Game saved and queued for cloud synchronization.");
            }
        }

        /// <summary>
        /// Applies a downloaded cloud save ONLY if it is at least as new as local
        /// progress (primary save or fallback snapshot). After a backend switch a
        /// stale cloud document must never rewind the player to an earlier map or
        /// stage, so an older cloud payload is refused and local state stays.
        /// </summary>
        public bool TryApplyCloudSavePreservingNewerLocal(GameSaveData cloudData, out string detail)
        {
            detail = string.Empty;
            if (cloudData == null)
            {
                detail = "No cloud save data.";
                return false;
            }

            if (ProgressSnapshotStore.LocalProgressIsNewerThan(cloudData, out detail))
            {
                Debug.LogWarning($"<color=#FFAA00><b>[SaveManager]</b></color> Refusing stale cloud save ({detail}). Keeping local map/stage progress.");
                return false;
            }

            if (GameObject.FindWithTag("Player") != null)
            {
                ApplySaveDataToGame(cloudData);
                detail = "Cloud save applied to the current scene.";
            }
            else
            {
                PendingSaveToRestore = cloudData;
                detail = "Cloud save queued for the next scene load.";
            }

            // Persist the applied payload locally so a crash cannot lose it, and
            // refresh the fallback snapshot to match.
            if (SaveSystem.OverwriteLocalSave(cloudData))
            {
                ProgressSnapshotStore.Capture(cloudData);
            }
            return true;
        }

        public GameSaveData LoadGame()
        {
            GameSaveData data = SaveSystem.LoadGame();
            if (data != null)
            {
                OnGameLoaded?.Invoke(data);
                Debug.Log("<color=#00D2FF><b>[SaveManager]</b></color> Game state loaded successfully.");
            }
            return data;
        }

        public bool SaveExists() => SaveSystem.SaveExists();

        public void DeleteSave() => SaveSystem.DeleteSave();
    }
}
