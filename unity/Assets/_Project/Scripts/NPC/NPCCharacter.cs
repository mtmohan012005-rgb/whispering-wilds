using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using WhisperingWilds.Player;
using WhisperingWilds.World;
using WhisperingWilds.Vegetation;
using WhisperingWilds.Localization;
using WhisperingWilds.Economy;
using WhisperingWilds.Gameplay;

namespace WhisperingWilds.NPC
{
    [Serializable]
    public class DialogueChoice
    {
        /// <summary>Stable unique identifier for this choice to guard against re-applying one-time consequences.</summary>
        public string choiceId;

        public string choiceTextEn;
        public string choiceTextTa;
        public int nextNodeIndex;

        /// <summary>Clue that must already be discovered for this choice to be offered.</summary>
        public string requiredClueId;

        /// <summary>Clue revealed when this choice is taken.</summary>
        public string revealClueId;

        /// <summary>
        /// Legacy clue reference kept for older authored content. Read as a fallback for
        /// <see cref="revealClueId"/> so existing dialogue graphs keep working.
        /// </summary>
        public string questTriggerId;

        // Step 6.1: Consequential dialogue fields
        public int trustDelta;
        public string targetNpcId;
        public string memoryFlag;
        public string factionId;
        public int factionDelta;

        /// <summary>True when this choice carries consequential effects (trust, memory, or faction).</summary>
        public bool hasConsequence => !string.IsNullOrEmpty(choiceId) && (trustDelta != 0 || !string.IsNullOrEmpty(memoryFlag) || factionDelta != 0);
    }

    [Serializable]
    public class DialogueNode
    {
        public int nodeIndex;
        [TextArea(2, 4)] public string speakerTextEn;
        [TextArea(2, 4)] public string speakerTextTa;

        /// <summary>
        /// Optional clue id this node depends on. When set, the node is only ever used as a
        /// conversation entry point if the player has already recorded that clue.
        ///
        /// A region conversation can therefore be authored as one list whose later beats announce
        /// themselves once the evidence behind them exists, instead of the region having to rebuild
        /// or swap the whole list the moment a clue is found. Leave it empty for a node that is
        /// always available.
        ///
        /// Ordering carries meaning: the entry point is the first node in the list whose requirement
        /// is satisfied, so put the most advanced beat first.
        /// </summary>
        public string requiredClueId;

        public List<DialogueChoice> choices = new List<DialogueChoice>();
    }

    [Serializable]
    public struct ScheduleWaypoint
    {
        public int hour24;
        public Vector3 position;
        public string activityDescription;
        public NPCState state;
    }

    /// <summary>
    /// Autonomous community resident implementing 11-state FSM, living daily routines,
    /// authentic occupation actions (farming, fishing, tea plucking, shopkeeping, artisan carving),
    /// throttled AI ticks, and branching bilingual dialogue with player memory.
    /// Completely eliminates direct transform teleportation for ordinary movement.
    /// </summary>
    [RequireComponent(typeof(NPCNavigationController))]
    [DisallowMultipleComponent]
    public class NPCCharacter : MonoBehaviour, IInteractable
    {
        [Header("Identity & Occupation")]
        [SerializeField] private string npcId = "resident";
        [SerializeField] private string displayNameEn = "Villager";
        [SerializeField] private string displayNameTa = "ஊரார்";
        [SerializeField] private NPCOccupation occupation = NPCOccupation.Resident;
        [SerializeField] private string profession = "Resident";
        [SerializeField] private string profileDescription = "Local resident";

        public void SetCharacterProfile(string nameEn, string nameTa, string location, string description)
        {
            displayNameEn = nameEn;
            displayNameTa = nameTa;
            profileDescription = description;
            npcId = nameEn.ToLowerInvariant().Replace(" ", "_").Replace("(", "").Replace(")", "");
        }

        public void SetDisplayNameTa(string nameTa)
        {
            if (!string.IsNullOrWhiteSpace(nameTa))
            {
                displayNameTa = nameTa;
            }
        }

        public void ConfigureCommunityProfile(
            string id,
            string nameEn,
            string nameTa,
            NPCOccupation npcOccupation,
            string prof,
            string description)
        {
            if (!string.IsNullOrWhiteSpace(id)) npcId = id;
            if (!string.IsNullOrWhiteSpace(nameEn)) displayNameEn = nameEn;
            if (!string.IsNullOrWhiteSpace(nameTa)) displayNameTa = nameTa;
            occupation = npcOccupation;
            if (!string.IsNullOrWhiteSpace(prof)) profession = prof;
            if (!string.IsNullOrWhiteSpace(description)) profileDescription = description;
        }

        public void SetAnchors(Transform work, Transform home, Transform social)
        {
            workAnchor = work;
            homeAnchor = home;
            socialAnchor = social;
        }

        public void SetStructuredSchedule(List<NPCScheduleAction> schedule)
        {
            structuredSchedule = schedule ?? new List<NPCScheduleAction>();
        }

        [Header("State Machine")]
        [SerializeField] private NPCState currentState = NPCState.Idle;
        [SerializeField] private NPCState scheduledState = NPCState.Idle;
        [SerializeField] private NPCTier currentTier = NPCTier.Near;
        [SerializeField] private Vector3 targetDestination;
        [SerializeField] private float stateActionTimer = 0f;

        [Header("Daily Schedule")]
        [SerializeField] private List<NPCScheduleAction> structuredSchedule = new List<NPCScheduleAction>();
        [SerializeField] private List<ScheduleWaypoint> legacySchedule = new List<ScheduleWaypoint>();

        [Header("Dialogue Content")]
        [SerializeField] private List<DialogueNode> dialogueNodes = new List<DialogueNode>();

        /// <summary>Dialogue graph for this resident. Exposed so UI can traverse node indices.</summary>
        public IReadOnlyList<DialogueNode> DialogueNodes => dialogueNodes;

        /// <summary>
        /// Replaces the dialogue graph from code. Used by the region bootstrap so the opening
        /// conversation lives beside the other opening content instead of being hand-authored into
        /// the scene, where its clue ids would silently drift from the catalogue.
        /// </summary>
        public void SetDialogueNodes(List<DialogueNode> nodes)
        {
            dialogueNodes = nodes ?? new List<DialogueNode>();
        }

        [Header("Work & Living Anchors")]
        [SerializeField] private Transform workAnchor;
        [SerializeField] private Transform homeAnchor;
        [SerializeField] private Transform socialAnchor;

        // Subsystems
        private NPCNavigationController navController;
        private NPCStateMachine stateMachine;
        private Animator animator;
        private Collider interactionCollider;

        // Cached nearby work interactables (resolved once on Start to avoid per-frame FindObjectsByType)
        private FarmPlot cachedFarmPlot;
        private TimberTreeInstance cachedTimberTree;
        private FishingSpotInteractable cachedFishingSpot;
        private LivestockPenInteractable cachedLivestockPen;
        private ArtisanStationInteractable cachedArtisanStation;
        private CookingHearthInteractable cachedCookingHearth;
        private bool stationsCached;
        private float lastOccupationWorkTime = -999f;

        // NPC Memory: Stores choices, favors, clues discussed
        private readonly HashSet<string> memoryFlags = new HashSet<string>();

        // Public getters
        public string NpcId => npcId;
        public string DisplayNameEn => displayNameEn;
        public string DisplayNameTa => displayNameTa;
        public string Profession => profession;
        public NPCOccupation Occupation => occupation;
        public NPCState CurrentState => stateMachine != null ? stateMachine.CurrentState : currentState;
        public NPCState ScheduledState => scheduledState;
        public NPCTier CurrentTier => currentTier;
        public NPCNavigationController NavController => navController;
        public NPCScheduleAction ActiveSchedule { get; private set; }
        public NPCActivityAnchor CurrentAnchor { get; private set; }
        public bool HasStructuredSchedule => structuredSchedule != null && structuredSchedule.Count > 0;

        public string GetCurrentActivitySummary(bool tamil)
        {
            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            NPCSocialCatalog.GetStateActivitySummary(CurrentState, occupation, weather, out string en, out string ta);
            return tamil ? ta : en;
        }

        public void InteractWithAnchor(NPCActivityAnchor anchor)
        {
            if (anchor == null) return;
            if (CurrentAnchor != null && CurrentAnchor != anchor)
            {
                CurrentAnchor.Release(this);
            }
            CurrentAnchor = anchor;
            anchor.Occupy(this);
            transform.position = anchor.DockPosition;
            transform.rotation = anchor.DockRotation;
        }

        // IInteractable implementation
        public string InteractionPrompt
        {
            get
            {
                LocalizationManager loc = LocalizationManager.Instance;
                if (loc == null) return string.Empty;

                // Prefer the NPC's own prompt key (e.g. talk.meenakshi).
                if (loc.HasKey("talk." + npcId))
                {
                    return loc.GetForDisplay("talk." + npcId);
                }

                // Get()/GetForDisplay() return the missing-key placeholder or an empty string for an
                // unknown key, so an unknown NPC used to surface "missing.talk.<id>" to the player.
                // It now falls back to the bilingual talk.default template with the NPC's already
                // localized display name, which stays readable in both languages and still reports
                // the gap to the log.
                string displayName = loc.CurrentLanguage == Language.Tamil && !string.IsNullOrEmpty(displayNameTa)
                    ? displayNameTa
                    : displayNameEn;
                return loc.GetForDisplay("talk.default", displayName).Replace("{0}", displayName);
            }
        }
        public InteractionType Type => InteractionType.Talk;

        public event Action<NPCCharacter, DialogueNode> OnDialogueStarted;
        public event Action<NPCCharacter, NPCState> OnStateChanged;

        private void Awake()
        {
            navController = GetComponent<NPCNavigationController>();
            animator = GetComponentInChildren<Animator>();
            interactionCollider = GetComponent<Collider>();

            if (!TryGetComponent<Characters.CharacterIdleVariationController>(out _))
            {
                gameObject.AddComponent<Characters.CharacterIdleVariationController>();
            }
            if (!TryGetComponent<Characters.CharacterLookAtController>(out _))
            {
                gameObject.AddComponent<Characters.CharacterLookAtController>();
            }

            stateMachine = new NPCStateMachine();
            stateMachine.Initialize(currentState);
            stateMachine.OnStateTransition += HandleStateTransition;

            if (navController != null)
            {
                navController.OnDestinationReached += HandleDestinationReached;
                navController.OnStuckRecovered += HandleStuckRecovered;
                navController.OnPathFailed += HandlePathFailed;
            }

            if (string.IsNullOrEmpty(npcId))
            {
                npcId = displayNameEn.ToLowerInvariant().Replace(" ", "_");
            }
        }

        private void Start()
        {
            RefreshNearbyStations();

            if (NPCScheduleManager.Instance != null)
            {
                NPCScheduleManager.Instance.RegisterNPC(this);
            }

            if (NPCSocietyManager.Instance != null)
            {
                string reg = NPCRoutineBootstrap.ResolveActiveRegionId();
                NPCSocietyManager.Instance.GetOrRegisterAgent(npcId, occupation, reg);
            }

            if (WorldTimeSystem.Instance != null)
            {
                WorldTimeSystem.Instance.OnHourChanged += HandleHourChanged;
                EvaluateScheduleForHour(WorldTimeSystem.Instance.CurrentHour);
            }
            else if (TimeOfDayManager.Instance != null)
            {
                TimeOfDayManager.Instance.OnHourChanged += HandleHourChanged;
                EvaluateScheduleForHour((int)TimeOfDayManager.Instance.CurrentTime24);
            }
            else
            {
                EvaluateScheduleForHour(8);
            }
        }

        public void RefreshNearbyStations()
        {
            stationsCached = true;
            Vector3 anchorPos = workAnchor != null ? workAnchor.position : transform.position;
            const float radius = 16.0f;

            cachedFarmPlot = GetComponentInParent<FarmPlot>() ?? FindClosestComponent<FarmPlot>(anchorPos, radius);
            cachedTimberTree = GetComponentInParent<TimberTreeInstance>() ?? FindClosestComponent<TimberTreeInstance>(anchorPos, radius);
            cachedFishingSpot = GetComponentInParent<FishingSpotInteractable>() ?? FindClosestComponent<FishingSpotInteractable>(anchorPos, radius);
            cachedLivestockPen = GetComponentInParent<LivestockPenInteractable>() ?? FindClosestComponent<LivestockPenInteractable>(anchorPos, radius);
            cachedArtisanStation = GetComponentInParent<ArtisanStationInteractable>() ?? FindClosestComponent<ArtisanStationInteractable>(anchorPos, radius);
            cachedCookingHearth = GetComponentInParent<CookingHearthInteractable>() ?? FindClosestComponent<CookingHearthInteractable>(anchorPos, radius);
        }

        private T FindClosestComponent<T>(Vector3 origin, float maxDist) where T : Component
        {
            var items = FindObjectsByType<T>();
            T closest = null;
            float bestDist = maxDist;
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                if (item == null) continue;
                float d = Vector3.Distance(origin, item.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    closest = item;
                }
            }
            return closest;
        }

        private void OnDestroy()
        {
            if (NPCScheduleManager.Instance != null)
            {
                NPCScheduleManager.Instance.UnregisterNPC(this);
            }

            if (WorldTimeSystem.Instance != null)
            {
                WorldTimeSystem.Instance.OnHourChanged -= HandleHourChanged;
            }
            if (TimeOfDayManager.Instance != null)
            {
                TimeOfDayManager.Instance.OnHourChanged -= HandleHourChanged;
            }

            if (navController != null)
            {
                navController.OnDestinationReached -= HandleDestinationReached;
                navController.OnStuckRecovered -= HandleStuckRecovered;
                navController.OnPathFailed -= HandlePathFailed;
            }
        }

        /// <summary>
        /// Centralized throttled AI tick invoked by NPCPerformanceTierManager.
        /// Eliminates hundreds of unbudgeted per-frame Update() loops.
        /// </summary>
        public void TickAI(float dt)
        {
            if (currentTier == NPCTier.Hibernating)
            {
                // In hibernation, update only logical schedule progression
                return;
            }

            stateMachine.Tick(dt);
            stateActionTimer = stateMachine.StateTimer;

            // Tick active navigation controller
            if (navController != null)
            {
                navController.TickNavigation(dt);
            }

            switch (stateMachine.CurrentState)
            {
                case NPCState.GoToTarget:
                case NPCState.ReturningHome:
                    // Movement is driven by navController
                    break;

                case NPCState.Working:
                case NPCState.Serving:
                    PerformOccupationWork(dt);
                    break;

                case NPCState.Shopping:
                    if (stateActionTimer - lastOccupationWorkTime >= 18f)
                    {
                        lastOccupationWorkTime = stateActionTimer;
                        var society = NPCSocietyManager.EnsureInstance();
                        var agent = society.GetOrRegisterAgent(npcId, occupation, NPCRoutineBootstrap.ResolveActiveRegionId());
                        int hour = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.WholeHour : 16;
                        int day = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.Day : 15;
                        society.TryNpcShopForNeeds(agent, hour, day, forceFoodNeed: false);
                    }
                    break;

                case NPCState.Talking:
                case NPCState.Interrupted:
                    // Await player dialogue completion or auto-resume on timeout
                    if (stateActionTimer > 25.0f)
                    {
                        ResumeScheduledActivity();
                    }
                    break;

                case NPCState.Eating:
                case NPCState.Resting:
                case NPCState.Socializing:
                case NPCState.Sleeping:
                case NPCState.Idle:
                default:
                    // Periodic idle activity variation
                    if (stateActionTimer > 8.0f)
                    {
                        TriggerSubtleStateAction();
                    }
                    break;
            }
        }

        public void SetTier(NPCTier tier)
        {
            currentTier = tier;

            if (animator != null)
            {
                switch (tier)
                {
                    case NPCTier.Near:
                        animator.enabled = true;
                        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        break;
                    case NPCTier.Medium:
                        animator.enabled = true;
                        animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                        break;
                    case NPCTier.Far:
                        animator.enabled = true;
                        animator.cullingMode = AnimatorCullingMode.CullCompletely;
                        break;
                    case NPCTier.Hibernating:
                        // Suspend animator execution in hibernation without breaking state
                        animator.enabled = false;
                        break;
                }
            }

            if (navController != null && tier == NPCTier.Hibernating)
            {
                navController.StopNavigation();
            }

            if (interactionCollider != null)
            {
                // Disable collision in far/hibernating tiers to accelerate physics queries
                interactionCollider.enabled = (tier == NPCTier.Near || tier == NPCTier.Medium);
            }
        }

        private void HandleDestinationReached()
        {
            if (stateMachine.CurrentState == NPCState.GoToTarget)
            {
                stateMachine.TransitionTo(scheduledState);
            }
            else if (stateMachine.CurrentState == NPCState.ReturningHome)
            {
                stateMachine.TransitionTo(NPCState.Sleeping);
            }
        }

        private void HandleStuckRecovered()
        {
            // Successfully shifted off collision obstacle; continue towards destination
            if (stateMachine.CurrentState == NPCState.GoToTarget || stateMachine.CurrentState == NPCState.ReturningHome)
            {
                navController.SetDestination(targetDestination);
            }
        }

        private void HandlePathFailed(Vector3 failedDest)
        {
            // Safe fallback: Do not teleport. Transition to resting or idle at current valid location.
            navController.StopNavigation();
            stateMachine.TransitionTo(NPCState.Resting);
        }

        private void PerformOccupationWork(float dt)
        {
            if (stateActionTimer < 15.0f || stateActionTimer - lastOccupationWorkTime < 15.0f)
            {
                return;
            }

            lastOccupationWorkTime = stateActionTimer;
            if (!stationsCached) RefreshNearbyStations();

            var society = NPCSocietyManager.EnsureInstance();
            bool worked = society.TryExecuteOccupationTask(
                this,
                cachedFarmPlot,
                cachedTimberTree,
                cachedFishingSpot,
                cachedLivestockPen,
                cachedArtisanStation,
                cachedCookingHearth,
                out _);

            if ((worked || occupation == NPCOccupation.TeaWorker) && animator != null && currentTier == NPCTier.Near)
            {
                animator.SetTrigger("WorkAction");
            }
        }

        private void TriggerSubtleStateAction()
        {
            if (animator != null && currentTier == NPCTier.Near)
            {
                animator.SetTrigger("IdleAction");
            }
        }

        public void HandleHourChanged(int currentHour)
        {
            EvaluateScheduleForHour(currentHour);
        }

        private void EnsureStateMachineInitialized()
        {
            if (stateMachine == null)
            {
                stateMachine = new NPCStateMachine();
                stateMachine.Initialize(currentState);
                stateMachine.OnStateTransition += HandleStateTransition;
            }
        }

        public void EvaluateScheduleForHour(int currentHour)
        {
            EnsureStateMachineInitialized();
            lastOccupationWorkTime = -999f;

            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            TamilNaduSeason season = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.CurrentSeason : TamilNaduSeason.NortheastMonsoon;
            string activeRegion = NPCRoutineBootstrap.ResolveActiveRegionId();

            // 1. Check structured schedule actions (with rain/storm shelter & midday heat siesta adaptation)
            foreach (var action in structuredSchedule)
            {
                if (action != null && action.IsActiveAtHour(currentHour))
                {
                    ActiveSchedule = action;
                    bool isOutdoorWorker = occupation == NPCOccupation.Farmer
                        || occupation == NPCOccupation.Woodcutter
                        || occupation == NPCOccupation.Fisherman
                        || occupation == NPCOccupation.LivestockFarmer
                        || occupation == NPCOccupation.CraftWorker
                        || occupation == NPCOccupation.TeaWorker
                        || occupation == NPCOccupation.Resident
                        || occupation == NPCOccupation.Elder;

                    bool stormOverride = !action.isMandatory
                        && action.state == NPCState.Working
                        && (NPCSocialCatalog.IsSevereStorm(weather)
                            || (weather == WeatherType.LightRain
                                && (occupation == NPCOccupation.TeaWorker || occupation == NPCOccupation.CraftWorker || occupation == NPCOccupation.Woodcutter || occupation == NPCOccupation.Resident)));

                    bool heatSiestaOverride = !action.isMandatory
                        && action.state == NPCState.Working
                        && isOutdoorWorker
                        && occupation != NPCOccupation.Resident
                        && occupation != NPCOccupation.Elder
                        && NPCSocialCatalog.IsMiddayHeatRisk(weather, season, currentHour);

                    bool shouldShelter = stormOverride || heatSiestaOverride;
                    scheduledState = shouldShelter
                        ? (stormOverride && occupation == NPCOccupation.Elder ? NPCState.Prayer : NPCState.Resting)
                        : action.state;
                    Vector3 dest = shouldShelter ? GetDestinationForState(scheduledState) : action.ResolvedPosition;
                    stateMachine.SetScheduledState(scheduledState);

                    if (Vector3.Distance(transform.position, dest) > 1.5f)
                    {
                        NavigateToDestination(dest, scheduledState);
                    }
                    else
                    {
                        stateMachine.TransitionTo(scheduledState);
                    }
                    NPCSocietyManager.Instance?.RecordNpcScheduleState(this, scheduledState);
                    return;
                }
            }

            // 2. Check legacy schedule waypoints
            foreach (var waypoint in legacySchedule)
            {
                if (waypoint.hour24 == currentHour)
                {
                    scheduledState = waypoint.state != NPCState.Idle ? waypoint.state : NPCState.Working;
                    ActiveSchedule = new NPCScheduleAction
                    {
                        startHour24 = waypoint.hour24,
                        durationHours = 1f,
                        state = scheduledState,
                        targetPosition = waypoint.position,
                        activityDescriptionEn = waypoint.activityDescription
                    };
                    stateMachine.SetScheduledState(scheduledState);
                    NavigateToDestination(waypoint.position, scheduledState);
                    NPCSocietyManager.Instance?.RecordNpcScheduleState(this, scheduledState);
                    return;
                }
            }

            // 3. Fall back to contextual occupation + weather + season + region routine
            NPCState defaultState = NPCSocialCatalog.ResolveContextualScheduleState(occupation, currentHour, weather, season, activeRegion, false);
            Vector3 fallbackDest = GetDestinationForState(defaultState);
            scheduledState = defaultState;
            NPCSocialCatalog.GetStateActivitySummary(defaultState, occupation, weather, out string actEn, out string actTa);
            ActiveSchedule = new NPCScheduleAction
            {
                startHour24 = currentHour,
                durationHours = 1f,
                state = defaultState,
                targetPosition = fallbackDest,
                activityDescriptionEn = actEn,
                activityDescriptionTa = actTa
            };
            stateMachine.SetScheduledState(scheduledState);

            if (Vector3.Distance(transform.position, fallbackDest) > 1.8f)
            {
                NavigateToDestination(fallbackDest, defaultState);
            }
            else
            {
                stateMachine.TransitionTo(defaultState);
            }
            NPCSocietyManager.Instance?.RecordNpcScheduleState(this, scheduledState);
        }

        private Vector3 GetDestinationForState(NPCState state)
        {
            switch (state)
            {
                case NPCState.Working:
                case NPCState.Serving:
                    if (workAnchor != null) return workAnchor.position;
                    break;
                case NPCState.Sleeping:
                case NPCState.ReturningHome:
                case NPCState.Resting:
                    if (homeAnchor != null) return homeAnchor.position;
                    if (socialAnchor != null) return socialAnchor.position;
                    break;
                case NPCState.Socializing:
                case NPCState.Shopping:
                case NPCState.Eating:
                case NPCState.Prayer:
                    if (socialAnchor != null) return socialAnchor.position;
                    if (workAnchor != null) return workAnchor.position;
                    break;
            }
            return transform.position;
        }

        public void NavigateToDestination(Vector3 dest, NPCState nextState)
        {
            targetDestination = dest;
            scheduledState = nextState;
            stateMachine.SetScheduledState(scheduledState);

            NPCState travelState = (nextState == NPCState.Sleeping) ? NPCState.ReturningHome : NPCState.GoToTarget;
            stateMachine.TransitionTo(travelState);

            if (navController != null && navController.HasValidNavMesh)
            {
                navController.SetDestination(targetDestination);
            }
            else
            {
                // Safe failure: never teleport transform. Transition directly to state in place.
                stateMachine.TransitionTo(nextState);
            }
        }

        private void HandleStateTransition(NPCState oldState, NPCState newState)
        {
            currentState = newState;

            // Stop navigation before stationary states
            if (newState == NPCState.Sleeping || 
                newState == NPCState.Resting || 
                newState == NPCState.Eating || 
                newState == NPCState.Talking || 
                newState == NPCState.Interacting)
            {
                if (navController != null)
                {
                    navController.StopNavigation();
                }
            }

            if (animator != null && currentTier != NPCTier.Hibernating)
            {
                animator.SetInteger("State", (int)newState);
                animator.SetBool("IsWalking", newState == NPCState.GoToTarget || newState == NPCState.ReturningHome);
                animator.SetBool("IsSleeping", newState == NPCState.Sleeping);
                animator.SetBool("IsWorking", newState == NPCState.Working);
                animator.SetBool("IsTalking", newState == NPCState.Talking);

                // Subtle human gesture beats on key social/state transitions.
                if (currentTier == NPCTier.Near)
                {
                    if (newState == NPCState.Talking || newState == NPCState.Socializing)
                    {
                        animator.ResetTrigger("IdleAction");
                        animator.SetTrigger("IdleAction");
                    }
                    else if (newState == NPCState.Working || newState == NPCState.Serving)
                    {
                        animator.ResetTrigger("WorkAction");
                        animator.SetTrigger("WorkAction");
                    }
                }
            }

            // Maintain/clear human eye contact based on social state.
            var lookAt = GetComponent<Characters.CharacterLookAtController>();
            if (lookAt != null)
            {
                if (newState == NPCState.Talking || newState == NPCState.Socializing)
                {
                    if (lookAt.LookTarget == null)
                    {
                        var player = GameObject.FindGameObjectWithTag("Player");
                        if (player != null) lookAt.SetTarget(player.transform, true);
                    }
                    else
                    {
                        lookAt.EnableLookAt = true;
                    }
                }
                else if (newState != NPCState.Interacting)
                {
                    lookAt.ClearTarget();
                    lookAt.EnableLookAt = false;
                }
            }

            OnStateChanged?.Invoke(this, newState);
        }

        public void ResumeScheduledActivity()
        {
            stateMachine.ResumeScheduledState();
        }

        // --- IInteractable Implementation ---

        public bool CanInteract(PlayerInteractor interactor) => stateMachine.CurrentState != NPCState.Sleeping;

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;

            // Stop walking during conversation
            if (navController != null)
            {
                navController.StopNavigation();
            }

            // Face interactor smoothly
            if (interactor != null)
            {
                Vector3 toPlayer = interactor.transform.position - transform.position;
                toPlayer.y = 0;
                if (toPlayer.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.LookRotation(toPlayer);
                }
            }

            // Human-like acknowledgement gesture and eye contact at conversation start.
            if (animator != null && currentTier == NPCTier.Near)
            {
                animator.ResetTrigger("IdleAction");
                animator.SetTrigger("IdleAction");
            }
            var lookAt = GetComponent<Characters.CharacterLookAtController>();
            if (lookAt != null && interactor != null)
            {
                lookAt.SetTarget(interactor.transform, true);
            }

            stateMachine.TransitionTo(NPCState.Talking);

            // Meeting the resident is recorded here as well as in the dialogue UI, so the record
            // survives even if no dialogue view is present in the scene.
            RegisterConversationWithPlayer();

            // Check if this NPC is a vendor and open the vendor UI instead of dialogue
            var vendor = GetComponent<VendorInteraction>();
            if (vendor != null && UI.VendorUI.Instance != null)
            {
                Debug.Log($"<color=#00D2FF><b>[Vendor]</b></color> Opening trade with {displayNameEn}");
                UI.VendorUI.Instance.Open(vendor, this);
                return;
            }

            if (dialogueNodes != null && dialogueNodes.Count > 0)
            {
                var entry = ResolveEntryNode();
                if (entry == null) return;

                Debug.Log($"<color=#00D2FF><b>[Dialogue]</b></color> Speaking with {displayNameEn} ({displayNameTa})");
                OnDialogueStarted?.Invoke(this, entry);
            }
        }

        /// <summary>
        /// Picks where this conversation starts.
        ///
        /// The first node whose <see cref="DialogueNode.requiredClueId"/> is already satisfied wins,
        /// and a node with no requirement is always satisfied. That is what lets a region author its
        /// later beats after the early ones in a single list: the graph is walked here, at the moment
        /// the player actually starts talking, rather than when the scene loaded and before any clue
        /// in this region has been found.
        ///
        /// Falls back to the first node when no requirement matches, so an authored graph whose every
        /// node is gated can never leave the player unable to speak.
        /// </summary>
        private DialogueNode ResolveEntryNode()
        {
            for (int i = 0; i < dialogueNodes.Count; i++)
            {
                var node = dialogueNodes[i];
                if (node == null) continue;

                if (string.IsNullOrEmpty(node.requiredClueId)) return node;
                if (Investigation.InvestigationManager.HasClueStatic(node.requiredClueId)) return node;
            }

            return dialogueNodes[0];
        }

        public void OnFocusEnter()
        {
            UI.NPCSocialHUD.EnsureAttachedToHUDCanvas()?.SetFocusedNpc(this);
        }

        public void OnFocusExit()
        {
            UI.NPCSocialHUD.Instance?.ClearFocusedNpc(this);
        }

public void RecordMemory(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (!memoryFlags.Contains(key))
            {
                memoryFlags.Add(key);
                Debug.Log($"<color=#00FF99><b>[NPC Memory]</b></color> {displayNameEn} remembers: {key}");
            }
            if (!string.IsNullOrEmpty(npcId))
            {
                NPCMemoryStore.RecordMemory(npcId, key);
            }
        }

        public bool HasMemory(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            if (memoryFlags.Contains(key)) return true;
            return !string.IsNullOrEmpty(npcId) && NPCMemoryStore.HasMemory(npcId, key);
        }

        /// <summary>
        /// Records that this resident has met the player and reports the single gameplay event
        /// for this conversation.
        ///
        /// This is the only place a talk event is emitted: it runs exactly once per interaction,
        /// before any dialogue node is rendered. The durable record lives in
        /// <see cref="NPCInteractionLog"/> because scene objects are recreated on travel.
        /// </summary>
        public void RegisterConversationWithPlayer()
        {
            if (string.IsNullOrEmpty(npcId)) return;

            NPCInteractionLog.Record(npcId);
            Gameplay.GameplayEventBus.ReportTalkedToNpc(npcId);
        }
    }
}
