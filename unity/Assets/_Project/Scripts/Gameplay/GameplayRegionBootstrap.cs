using System.Collections.Generic;
using UnityEngine;
using WhisperingWilds.Core;
using WhisperingWilds.Campaign;
using WhisperingWilds.NPC;
using WhisperingWilds.Quests;
using WhisperingWilds.UI;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Region-scoped hand-off between the campaign shell (menu, save governor, game state) and the
    /// scene-bound gameplay managers (quests, investigation, inventory, crafting).
    ///
    /// It also pushes catalogue-authored dialogue onto the residents of this region. Dialogue lives
    /// in code next to the clues and quests it references, so a choice cannot reveal a clue id the
    /// quest objectives do not use.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameplayRegionBootstrap : MonoBehaviour
    {
        [Header("Region")]
        [SerializeField] private string regionId = ChennaiOpeningContent.RegionId;

        public string RegionId => regionId;

        private void Awake()
        {
            EnsurePersistentManagers();
        }

        private void Start()
        {
            EnsurePersistentManagers();
            GameplayContentRegistry.EnsureRegionInitialized(regionId);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetRegion(regionId);
                if (FindAnyObjectByType<TitleMenuController>() == null &&
                    (GameManager.Instance.CurrentState == GameState.Boot || GameManager.Instance.CurrentState == GameState.MainMenu))
                {
                    GameManager.Instance.SetGameState(GameState.Gameplay);
                }
            }

            if (HUDManager.Instance != null && World.TamilNaduGeography.TryGetRegion(regionId, out var geo))
            {
                HUDManager.Instance.SetRegionName(geo.englishName, geo.tamilName);
            }

            // The region scene owns QuestManager, so the opening quests are seeded once it exists.
            CampaignFlow.ConsumeNewGameRequest();

            // Accept this region's signature quest on arrival (older registrations were never
            // accepted, so the player could not progress a destination's story). Idempotent for
            // quests already active or completed from a previous visit.
            if (QuestManager.Instance != null)
            {
                QuestManager.Instance.AcceptRegionArrivalQuest(regionId);
            }

            ApplyRegionDialogue();
            EnsureRegionUI();
            EnsureRegionAudioStarted();
        }

        /// <summary>
        /// Ensures essential region UI systems (Pause Menu and Introduction Tutorial) are present.
        /// </summary>
        private void EnsureRegionUI()
        {
            if (FindAnyObjectByType<InGamePauseMenuUI>() == null)
            {
                var pauseObj = new GameObject("InGamePauseMenuUI", typeof(InGamePauseMenuUI));
            }

            if (regionId == ChennaiOpeningContent.RegionId && FindAnyObjectByType<IntroductionTutorialUI>() == null)
            {
                var tutObj = new GameObject("IntroductionTutorialUI", typeof(IntroductionTutorialUI));
            }

            if (FindAnyObjectByType<ObjectiveTrackerHUD>() == null)
            {
                var objHud = new GameObject("ObjectiveTrackerHUD", typeof(ObjectiveTrackerHUD));
            }
        }

        /// <summary>
        /// Gives each resident in this region the opening conversation for its stable npc id.
        /// Residents with no authored graph keep whatever the scene serialized.
        ///
        /// The lookup is region-scoped: a destination's content owns its own dialogue, so an NPC
        /// reused across regions gets the conversation that belongs to where the player actually met
        /// them rather than whichever content module happened to be asked first.
        /// </summary>
        private void ApplyRegionDialogue()
        {
            var residents = FindObjectsByType<NPCCharacter>();
            for (int i = 0; i < residents.Length; i++)
            {
                var resident = residents[i];
                if (resident == null || string.IsNullOrEmpty(resident.NpcId)) continue;

                var nodes = BuildDialogueForRegion(resident.NpcId);
                if (nodes.Count == 0) continue;

                resident.SetDialogueNodes(nodes);
            }
        }

        /// <summary>
        /// Resolves the authored dialogue for a resident in this region, falling back to the Chennai
        /// opening content so a region that has not authored its own conversations yet still gives
        /// its residents the shared opening graph.
        /// </summary>
        private List<DialogueNode> BuildDialogueForRegion(string npcId)
        {
            if (regionId == PichavaramContent.RegionId)
            {
                var pichavaram = PichavaramContent.BuildDialogueFor(npcId);
                if (pichavaram.Count > 0) return pichavaram;
            }
            else if (string.Equals(regionId, ThanjavurDeltaContent.RegionId, System.StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(regionId, "delta", System.StringComparison.OrdinalIgnoreCase))
            {
                var thanjavur = ThanjavurDeltaContent.BuildDialogueFor(npcId);
                if (thanjavur.Count > 0) return thanjavur;
            }
            else if (regionId == ChettinadMansionContent.RegionId)
            {
                var chettinad = ChettinadMansionContent.BuildDialogueFor(npcId);
                if (chettinad.Count > 0) return chettinad;
            }
            else if (regionId == MamallapuramShoreContent.RegionId)
            {
                var shore = MamallapuramShoreContent.BuildDialogueFor(npcId);
                if (shore.Count > 0) return shore;
            }
            else if (regionId == NilgirisSanctuaryContent.RegionId)
            {
                var nilgiris = NilgirisSanctuaryContent.BuildDialogueFor(npcId);
                if (nilgiris.Count > 0) return nilgiris;
            }
            else if (string.Equals(regionId, SangamHorizonsContent.RegionMadurai, System.StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(regionId, "madurai_meenakshi", System.StringComparison.OrdinalIgnoreCase))
            {
                var madurai = ArtisanGameplayBootstrap.BuildMaduraiDialogueFor(npcId);
                if (madurai.Count > 0) return madurai;
            }

            return ChennaiOpeningContent.BuildDialogueFor(npcId);
        }

        /// <summary>
        /// Creates the DontDestroyOnLoad managers if they are not present in this scene. The boot
        /// scene normally owns them; this keeps a direct Chennai scene load playable.
        /// </summary>
        private static void EnsurePersistentManagers()
        {
            EnsureManager<Localization.LocalizationManager>();
            EnsureManager<SaveManager>();
            EnsureManager<GameManager>();
            EnsureManager<CampaignFlow>();
            EnsureManager<World.RegionalSceneManager>();
        }

        private static void EnsureManager<T>() where T : MonoBehaviour
        {
            if (FindAnyObjectByType<T>() != null) return;

            var go = new GameObject(typeof(T).Name);
            go.AddComponent<T>();
            // Each manager marks itself DontDestroyOnLoad in Awake.
        }

        private void EnsureRegionAudioStarted()
        {
            // Ensure core audio systems exist and start the current region's soundscape/BGM.
            if (FindAnyObjectByType<UnityEngine.AudioListener>() == null)
            {
                var mainCam = Camera.main;
                if (mainCam != null)
                {
                    mainCam.gameObject.AddComponent<AudioListener>();
                }
                else
                {
                    var listenerGo = new GameObject("MainAudioListener");
                    listenerGo.AddComponent<AudioListener>();
                }
            }

            if (Audio.AudioManager.Instance == null)
            {
                var audio = FindAnyObjectByType<Audio.AudioManager>();
                if (audio == null)
                {
                    var audioGo = new GameObject("AudioManager");
                    DontDestroyOnLoad(audioGo);
                    audioGo.AddComponent<Audio.AudioManager>();
                }
            }

            var soundscape = Audio.RegionalSoundscapeManager.Instance;
            if (soundscape == null)
            {
                soundscape = FindAnyObjectByType<Audio.RegionalSoundscapeManager>();
                if (soundscape == null)
                {
                    var soundscapeGo = new GameObject("RegionalSoundscapeManager");
                    DontDestroyOnLoad(soundscapeGo);
                    soundscape = soundscapeGo.AddComponent<Audio.RegionalSoundscapeManager>();
                }
            }

            soundscape.EnsureInitialized();

            string targetRegion = !string.IsNullOrEmpty(regionId)
                ? regionId
                : World.RegionalSceneManager.ResolveRegionIdFromSceneName(gameObject.scene.name);

            if (string.IsNullOrEmpty(targetRegion))
            {
                targetRegion = "chennai";
            }

            // Start or refresh regional BGM/ambience for this scene (idempotent if already active).
            soundscape.TransitionToRegion(targetRegion, 1.0f);
        }
    }
}
