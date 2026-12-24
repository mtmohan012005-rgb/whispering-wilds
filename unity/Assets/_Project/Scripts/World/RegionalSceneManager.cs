using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using WhisperingWilds.Audio;
using WhisperingWilds.Core;
using WhisperingWilds.Persistence;
using WhisperingWilds.Quality;
using WhisperingWilds.UI;

namespace WhisperingWilds.World
{
    /// <summary>
    /// Regional streaming controller orchestrating asynchronous additive scene loading,
    /// target preloading, state preservation, validated spawn positioning, and safe reference release.
    /// Never unloads current region before target is safely active; never blindly falls back on invalid region IDs.
    /// </summary>
    [DisallowMultipleComponent]
    public partial class RegionalSceneManager : MonoBehaviour
    {
        public static RegionalSceneManager Instance { get; private set; }

        [Header("State")]
        [SerializeField] private string activeRegionId = "chennai";
        [SerializeField] private bool isLoadingRegion = false;

        public string ActiveRegionId => activeRegionId;
        public bool IsLoadingRegion => isLoadingRegion;
        public bool IsAwaitingArrivalStateRestore { get; private set; }

        /// <summary>
        /// Restores the persisted region id without triggering a scene load or travel events.
        /// Used only by world-state load during boot/in-game continue.
        /// </summary>
        public void RestoreActiveRegionId(string regionId)
        {
            if (TamilNaduGeography.TryGetRegion(regionId, out _))
            {
                activeRegionId = regionId;
            }
        }

        public event Action<string> OnRegionLoadStarted;
        public event Action<string> OnRegionLoadCompleted;
        public event Action<string, string> OnRegionLoadFailed;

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

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Resolves a Unity scene name (e.g. "05_Chettinad_Mansion") to its canonical
        /// region id (e.g. "chettinad") using the authoritative geography catalogue.
        /// Returns null when the scene is not a known region scene, so callers can fail
        /// explicitly instead of silently defaulting to Chennai.
        /// </summary>
        public static string ResolveRegionIdFromSceneName(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return null;

            var regions = TamilNaduGeography.AllRegions;
            if (regions == null) return null;

            for (int i = 0; i < regions.Count; i++)
            {
                if (string.Equals(regions[i].sceneName, sceneName, StringComparison.OrdinalIgnoreCase))
                {
                    return regions[i].regionId;
                }
            }

            return null;
        }

        public void TravelToRegion(string targetRegionId)
        {
            if (isLoadingRegion)
            {
                Debug.LogWarning("[RegionalSceneManager] Scene transition already in progress.");
                return;
            }

            if (string.IsNullOrEmpty(targetRegionId))
            {
                Debug.LogWarning("[RegionalSceneManager] Cannot travel to null or empty region ID.");
                OnRegionLoadFailed?.Invoke(targetRegionId, "Invalid region ID.");
                return;
            }

            if (!TamilNaduGeography.TryGetRegion(targetRegionId, out RegionGeoLocation targetGeo))
            {
                string errorMsg = $"Cannot travel to unknown or invalid region '{targetRegionId}'. Current region '{activeRegionId}' retained.";
                Debug.LogError($"[RegionalSceneManager] {errorMsg}");
                OnRegionLoadFailed?.Invoke(targetRegionId, errorMsg);
                return;
            }

            // Region validity is not permission. Every travel entry point funnels through this one
            // method, so asking RegionUnlocks here is what makes a gated destination unenterable:
            // a caller that only knows the geography catalogue still cannot bypass the gate.
            if (!RegionUnlocks.IsUnlocked(targetRegionId))
            {
                string lockedMsg = RegionUnlocks.IsDeferred(targetRegionId)
                    ? $"{targetGeo.englishName} is not part of this campaign yet."
                    : $"{targetGeo.englishName} has not been opened yet.";
                lockedMsg += $" Current region '{activeRegionId}' retained.";

                Debug.Log($"[RegionalSceneManager] Travel to '{targetRegionId}' refused: {lockedMsg}");
                OnRegionLoadFailed?.Invoke(targetRegionId, lockedMsg);

                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowNotificationKey(
                        RegionUnlocks.IsDeferred(targetRegionId) ? "region.deferred" : "region.locked",
                        4.0f,
                        targetGeo.englishName,
                        targetGeo.tamilName);
                }
                return;
            }

            StartCoroutine(SafeRegionTransitionRoutine(targetGeo));
        }

        /// <summary>
        /// Last-resort campaign entry used only when no RegionalSceneManager instance exists
        /// (standalone test/diagnostic scenes). Kept on this type so that scene loading stays
        /// owned by RegionalSceneManager rather than leaking back into campaign/UI callers.
        /// </summary>
        public static void EnterCampaignRegionFallback(string regionId)
        {
            if (string.IsNullOrEmpty(regionId)) regionId = "chennai";
            if (!RegionUnlocks.IsUnlocked(regionId))
            {
                Debug.LogWarning($"[RegionalSceneManager] Cannot enter locked region '{regionId}' via fallback.");
                return;
            }
            if (TamilNaduGeography.TryGetRegion(regionId, out RegionGeoLocation geo) && !string.IsNullOrEmpty(geo.sceneName))
            {
                Debug.LogWarning($"[RegionalSceneManager] No instance present; direct single-scene load for '{geo.sceneName}'.");
                if (Application.isPlaying)
                {
                    SceneManager.LoadScene(geo.sceneName);
                }
            }
            else
            {
                Debug.LogWarning($"[RegionalSceneManager] Cannot resolve fallback scene for region '{regionId}'.");
            }
        }

        /// <summary>
        /// Cold-start campaign entry (New Game / Continue from the menu). No previous region world
        /// exists yet, so the outgoing-state capture/save and the additive overlap are skipped by
        /// design: the menu scene is the only scene to be replaced, and every caller of this method
        /// has already decided the destination (a New Game target is always unlocked, and a Contin-
        /// ue target was gated when it was entered in play). The region scene's own bootstrapper
        /// performs spawn validation and manager binding on load. This is the ONLY scene-loading
        /// funnel for campaign entry; other code must not call SceneManager directly.
        /// </summary>
        public void EnterCampaignRegion(string regionId)
        {
            if (isLoadingRegion)
            {
                Debug.LogWarning("[RegionalSceneManager] Scene transition already in progress.");
                return;
            }

            if (!TamilNaduGeography.TryGetRegion(regionId, out RegionGeoLocation targetGeo))
            {
                string errorMsg = $"Cannot enter unknown or invalid region '{regionId}'.";
                Debug.LogError($"[RegionalSceneManager] {errorMsg}");
                OnRegionLoadFailed?.Invoke(regionId, errorMsg);
                return;
            }

            if (!RegionUnlocks.IsUnlocked(regionId))
            {
                string lockedMsg = $"Refusing campaign entry: region '{regionId}' is locked.";
                Debug.LogError($"[RegionalSceneManager] {lockedMsg}");
                OnRegionLoadFailed?.Invoke(regionId, lockedMsg);
                return;
            }

            Debug.Log($"<color=#00D2FF><b>[RegionalSceneManager]</b></color> Cold-start campaign entry: {targetGeo.englishName} ({targetGeo.tamilName}) via '{targetGeo.sceneName}'");
            OnRegionLoadStarted?.Invoke(targetGeo.regionId);

            isLoadingRegion = true;
            string sceneName = targetGeo.sceneName;
            string currentSceneName = SceneManager.GetActiveScene().name;

            // Single-mode load is correct here: there is no playable region world to preserve, and
            // running the additive transition over the menu would leave two manager sets alive.
            // Spawn validation and manager binding happen in the arriving scene's bootstrap.
            try
            {
                SceneManager.LoadScene(sceneName);
            }
            catch (Exception ex)
            {
                string err = $"Failed to enter scene '{sceneName}': {ex.Message}";
                Debug.LogError($"[RegionalSceneManager] {err}. Staying in '{currentSceneName}'.");
                isLoadingRegion = false;
                OnRegionLoadFailed?.Invoke(targetGeo.regionId, err);
                return;
            }

            activeRegionId = targetGeo.regionId;
            isLoadingRegion = false;

            // Transition regional soundscape to match the new region
            if (RegionalSoundscapeManager.Instance != null)
            {
                RegionalSoundscapeManager.Instance.TransitionToRegion(targetGeo.regionId);
            }

            OnRegionLoadCompleted?.Invoke(targetGeo.regionId);
        }

        private IEnumerator SafeRegionTransitionRoutine(RegionGeoLocation targetGeo)
        {
            isLoadingRegion = true;
            string previousRegionId = activeRegionId;
            OnRegionLoadStarted?.Invoke(targetGeo.regionId);

            Debug.Log($"<color=#00D2FF><b>[RegionalSceneManager]</b></color> Commencing safe transition: {previousRegionId} -> {targetGeo.englishName} ({targetGeo.tamilName})");

            // 1. Show loading screen / HUD fade
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.SetRegionName(targetGeo.englishName, targetGeo.tamilName);
            }

            // 2. Save important state before transit
            if (WorldPersistenceManager.Instance != null)
            {
                WorldPersistenceManager.Instance.CaptureAndPersistWorldState();
            }
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.SaveGame(0);
            }

            yield return new WaitForSecondsRealtime(0.1f);

            // 3. Preload target region scene additively
            string targetSceneName = targetGeo.sceneName;
            string currentSceneName = SceneManager.GetActiveScene().name;
            IsAwaitingArrivalStateRestore = true;

            // Re-travelling to the already-active region must NOT reload it additively:
            // that duplicates the scene (and its sun) in memory, and the later
            // unload-by-name cannot remove the duplicate, leaving two shadow-casting
            // suns alive for the rest of the session.
            if (string.Equals(targetSceneName, currentSceneName, StringComparison.Ordinal))
            {
                EnforceSingleShadowCastingSun(targetSceneName);
                activeRegionId = targetGeo.regionId;
                IsAwaitingArrivalStateRestore = false;
                isLoadingRegion = false;
                if (RegionalSoundscapeManager.Instance != null)
                {
                    RegionalSoundscapeManager.Instance.TransitionToRegion(targetGeo.regionId);
                }
                OnRegionLoadCompleted?.Invoke(targetGeo.regionId);
                yield break;
            }

            // Demote the outgoing region's sun BEFORE the additive preload activates the
            // incoming scene's objects: both suns casting during the load window is what
            // produced repeated cascade-shadow-atlasing failures. The post-load demote at
            // activation remains as an idempotent safety net.
            DemoteOutgoingRegionSunToShadowless(currentSceneName);

            AsyncOperation preloadOp = null;
            try
            {
                preloadOp = SceneManager.LoadSceneAsync(targetSceneName, LoadSceneMode.Additive);
            }
            catch (Exception ex)
            {
                string err = $"Failed to load scene '{targetSceneName}': {ex.Message}";
                Debug.LogError($"[RegionalSceneManager] {err}. Keeping active region {previousRegionId}.");
                IsAwaitingArrivalStateRestore = false;
                isLoadingRegion = false;
                OnRegionLoadFailed?.Invoke(targetGeo.regionId, err);
                yield break;
            }

            if (preloadOp == null)
            {
                string err = $"Could not initiate asynchronous load for scene '{targetSceneName}'.";
                Debug.LogError($"[RegionalSceneManager] {err}. Keeping active region {previousRegionId}.");
                IsAwaitingArrivalStateRestore = false;
                isLoadingRegion = false;
                OnRegionLoadFailed?.Invoke(targetGeo.regionId, err);
                yield break;
            }

            while (!preloadOp.isDone)
            {
                yield return null;
            }

            // 4. Activate target region
            Scene targetScene = SceneManager.GetSceneByName(targetSceneName);
            if (targetScene.IsValid() && targetScene.isLoaded)
            {
                // Pure additive transitions overlap both directional suns for a window of frames.
                // Keep exactly one shadow-casting sun: the active region's own sun. Anything
                // else still loaded (duplicate copies, stale scenes) is demoted to shadowless.
                EnforceSingleShadowCastingSun(targetSceneName);
                SceneManager.SetActiveScene(targetScene);
            }

            // 5. Move player to validated spawn point
            PositionPlayerAtRegionSpawn(targetScene);

            // 6. Verify and rebind camera / managers
            if (GraphicsPerformanceManager.Instance != null)
            {
                GraphicsPerformanceManager.Instance.ForceRebindCamera();
            }
            var activePlayer = GameObject.FindWithTag("Player");
            WhisperingWilds.Cameras.CameraController.EnsureActiveCameraBound(activePlayer != null ? activePlayer.transform : null);

            // 6b. Restore gameplay input, cursor, and essential region UI
            if (activePlayer != null)
            {
                var inputHandler = activePlayer.GetComponent<WhisperingWilds.Player.PlayerInputHandler>();
                if (inputHandler != null) inputHandler.ClearSimulation();
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetGameState(GameState.Gameplay);
            }
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (FindAnyObjectByType<WhisperingWilds.UI.InGamePauseMenuUI>() == null)
            {
                new GameObject("InGamePauseMenuUI", typeof(WhisperingWilds.UI.InGamePauseMenuUI));
            }
            if (FindAnyObjectByType<WhisperingWilds.UI.ObjectiveTrackerHUD>() == null)
            {
                new GameObject("ObjectiveTrackerHUD", typeof(WhisperingWilds.UI.ObjectiveTrackerHUD));
            }
            if (WhisperingWilds.Quests.QuestManager.Instance != null)
            {
                WhisperingWilds.Quests.QuestManager.Instance.AcceptRegionArrivalQuest(targetGeo.regionId);
            }

            // 7. Safely unload old region
            if (!string.IsNullOrEmpty(currentSceneName) && currentSceneName != targetSceneName && currentSceneName != "00_Boot")
            {
                Scene oldScene = SceneManager.GetSceneByName(currentSceneName);
                if (oldScene.IsValid() && oldScene.isLoaded)
                {
                    AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(oldScene);
                    while (unloadOp != null && !unloadOp.isDone)
                    {
                        yield return null;
                    }
                }
            }

            // 8. Controlled boundary cleanup without forced GC stalls
            if (MemoryManager.Instance != null)
            {
                MemoryManager.Instance.ExecuteControlledBoundaryCleanup(null);
            }

            activeRegionId = targetGeo.regionId;
            IsAwaitingArrivalStateRestore = false;
            isLoadingRegion = false;

            // Transition regional soundscape to match the new region
            if (RegionalSoundscapeManager.Instance != null)
            {
                RegionalSoundscapeManager.Instance.TransitionToRegion(targetGeo.regionId);
            }

            Debug.Log($"<color=#00FF99><b>[RegionalSceneManager]</b></color> Safe transition completed: Arrived at {targetGeo.englishName}");
            OnRegionLoadCompleted?.Invoke(targetGeo.regionId);

            // Final checkpoint after the target scene is active. This records the destination
            // region and player spawn in the main save, and merges target-scene crops/trees into
            // the compact world state without dropping entries cached from the outgoing region.
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.SaveGame(0);
            }
        }

        /// <summary>
        /// While an additive region transition overlaps two scenes, both directional suns are
        /// present. Disable shadow casting on the outgoing region's directional light so the
        /// incoming region's sun is the only shadow caster (HDRP reports cascade shadow atlasing
        /// failure when more than one directional light casts at a time). The outgoing scene is
        /// destroyed shortly after by UnloadSceneAsync, so nothing needs restoring.
        /// </summary>
        private static void DemoteOutgoingRegionSunToShadowless(string outgoingSceneName)
        {
            if (string.IsNullOrEmpty(outgoingSceneName))
            {
                return;
            }

            Scene outgoing = SceneManager.GetSceneByName(outgoingSceneName);
            if (!outgoing.IsValid() || !outgoing.isLoaded)
            {
                return;
            }

            foreach (var root in outgoing.GetRootGameObjects())
            {
                if (root == null) continue;
                foreach (var sun in root.GetComponentsInChildren<Light>(true))
                {
                    if (sun.type == LightType.Directional && sun.shadows != LightShadows.None)
                    {
                        sun.shadows = LightShadows.None;
                    }
                }
            }
        }

        /// <summary>
        /// HDRP allows only ONE directional light to cast shadows at a time. After a region
        /// arrival (or a no-op re-travel), keep the strongest directional light inside the
        /// active region scene as the single shadow caster and demote every other loaded
        /// directional light (duplicate scene copies, stale scenes) to shadowless.
        /// </summary>
        private static void EnforceSingleShadowCastingSun(string activeSceneName)
        {
            Scene active = SceneManager.GetSceneByName(activeSceneName);
            Light keeper = null;
            Light strongestAnywhere = null;

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.IsValid() || !scene.isLoaded) continue;
                bool isActive = active.IsValid() && scene == active;
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (root == null) continue;
                    foreach (var light in root.GetComponentsInChildren<Light>(true))
                    {
                        if (light.type != LightType.Directional) continue;
                        if (strongestAnywhere == null || light.intensity > strongestAnywhere.intensity) strongestAnywhere = light;
                        if (isActive && (keeper == null || light.intensity > keeper.intensity)) keeper = light;
                    }
                }
            }

            Light winner = keeper != null ? keeper : strongestAnywhere;
            if (winner == null) return;

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.IsValid() || !scene.isLoaded) continue;
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (root == null) continue;
                    foreach (var light in root.GetComponentsInChildren<Light>(true))
                    {
                        if (light.type != LightType.Directional || light == winner) continue;
                        if (light.shadows != LightShadows.None) light.shadows = LightShadows.None;
                    }
                }
            }
            if (winner.shadows == LightShadows.None) winner.shadows = LightShadows.Soft;
        }

        private void PositionPlayerAtRegionSpawn(Scene targetScene)
        {
            var player = GameObject.FindWithTag("Player");
            if (player == null)
            {
                Debug.LogError("[RegionalSceneManager] No object tagged 'Player' found; cannot position player at region spawn. Region is still considered loaded.");
                return;
            }

            // The transition runs while the previous region is still loaded, so a global GameObject.Find
            // would happily return the OLD region's marker and drop the player into the new region at
            // the old region's coordinates. The target scene is therefore searched first and by
            // scene scope; the global lookup is only a last resort.
            Transform marker = FindSpawnMarkerInScene(targetScene) ?? FindSpawnMarkerGlobal();

            Vector3 targetSpawn = player.transform.position;
            bool foundMarker = marker != null;
            if (foundMarker)
            {
                targetSpawn = marker.position;
            }

            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            if (foundMarker)
            {
                player.transform.position = targetSpawn;
                Debug.Log($"[RegionalSceneManager] Player positioned at validated spawn marker ({targetSpawn}).");
            }
            else
            {
                Debug.LogError(
                    $"[RegionalSceneManager] Region scene '{targetScene.name}' defines no 'SpawnPoint' or 'PlayerSpawn' marker. " +
                    "The player keeps its previous world position, which belongs to the region being unloaded. " +
                    "This is a scene authoring error, not a load failure - add a SpawnPoint to the region scene.");
            }

            if (cc != null) cc.enabled = true;
        }

        /// <summary>Scene-scoped marker search: exact name match at any depth inside the target scene only.</summary>
        private static Transform FindSpawnMarkerInScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return null;

            foreach (var root in scene.GetRootGameObjects())
            {
                Transform hit = FindMarkerRecursive(root.transform);
                if (hit != null) return hit;
            }
            return null;
        }

        private static Transform FindMarkerRecursive(Transform node)
        {
            if (node.name == "SpawnPoint" || node.name == "PlayerSpawn") return node;
            for (int i = 0; i < node.childCount; i++)
            {
                Transform hit = FindMarkerRecursive(node.GetChild(i));
                if (hit != null) return hit;
            }
            return null;
        }

        private static Transform FindSpawnMarkerGlobal()
        {
            GameObject global = GameObject.Find("SpawnPoint") ?? GameObject.Find("PlayerSpawn");
            return global != null ? global.transform : null;
        }
    }
}
