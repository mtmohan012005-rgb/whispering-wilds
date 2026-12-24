using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WhisperingWilds.Audio;
using WhisperingWilds.Cameras;
using WhisperingWilds.Characters;
using WhisperingWilds.Core;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Inventory;
using WhisperingWilds.Investigation;
using WhisperingWilds.NPC;
using WhisperingWilds.Online;
using WhisperingWilds.Player;
using WhisperingWilds.Profiling;
using WhisperingWilds.Quality;
using WhisperingWilds.Quests;
using WhisperingWilds.UI;
using WhisperingWilds.Wildlife;
using WhisperingWilds.World;
using WhisperingWilds.Vegetation;
using WhisperingWilds.Persistence;
using WhisperingWilds.Localization;

namespace WhisperingWilds.Editor
{
    /// <summary>
    /// Master automated scene generator and assembler for all 8 playable Tamil Nadu regions
    /// plus 4 automated benchmark stress-test scenes with real authored 3D models and lighting.
    /// </summary>
    public static class AssembleAllRegions
    {
        internal const string SceneFolderPath = "Assets/_Project/Scenes";

        [MenuItem("Tools/Whispering Wilds/Build All Regional & Benchmark Scenes")]
        public static void BuildAllScenes()
        {
            if (!Directory.Exists(SceneFolderPath))
            {
                Directory.CreateDirectory(SceneFolderPath);
            }

            try
            {
                Debug.Log("<color=#00D2FF><b>[AssembleAllRegions]</b></color> Starting full production scene generation for all regions...");

                BuildStateMapScene();
                BuildPichavaramScene();
                BuildDeltaScene();
                BuildChettinadScene();
                BuildMamallapuramScene();
                BuildNilgirisScene();
                BuildSangamExpansionScenes.BuildMaduraiScene();
                BuildSangamExpansionScenes.BuildKanyakumariScene();
                BuildSangamExpansionScenes.BuildAgasthyamalaiScene();

                // Benchmarks
                BuildBenchmarkScene("WW_Benchmark_Chennai", "chennai");
                BuildBenchmarkScene("WW_Benchmark_Pichavaram", "pichavaram");
                BuildBenchmarkScene("WW_Benchmark_Delta", "delta");
                BuildBenchmarkScene("WW_Benchmark_Nilgiris", "nilgiris");

                RegisterAllScenesInBuildSettings();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Debug.Log("<color=#00FF88><b>[AssembleAllRegions]</b></color> ALL 12 Production and Benchmark Scenes generated and registered successfully!");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AssembleAllRegions] Fatal scene generation error: {ex}");

                // Batch/CI must not ship the previous, stale scenes when generation aborts
                // halfway through the region list.
                if (Application.isBatchMode) throw;
            }
        }

        public static void RegisterAllScenesInBuildSettings()
        {
            string[] scenePaths = new string[]
            {
                "Assets/_Project/Scenes/00_Boot.unity",
                "Assets/_Project/Scenes/01_StateMap_TamilNadu.unity",
                "Assets/_Project/Scenes/02_Chennai_GeorgeTown.unity",
                "Assets/_Project/Scenes/03_Pichavaram_Wetlands.unity",
                "Assets/_Project/Scenes/04_Thanjavur_Delta.unity",
                "Assets/_Project/Scenes/05_Chettinad_Mansion.unity",
                "Assets/_Project/Scenes/06_Mamallapuram_Shore.unity",
                "Assets/_Project/Scenes/07_Nilgiris_Sanctuary.unity",
                "Assets/_Project/Scenes/WW_Benchmark_Chennai.unity",
                "Assets/_Project/Scenes/WW_Benchmark_Pichavaram.unity",
                "Assets/_Project/Scenes/WW_Benchmark_Delta.unity",
                "Assets/_Project/Scenes/WW_Benchmark_Nilgiris.unity",
                "Assets/_Project/Scenes/08_Ancient_Temple_Ruins.unity",
                "Assets/_Project/Scenes/09_Madurai_Meenakshi.unity",
                "Assets/_Project/Scenes/10_Kanyakumari_Cape.unity",
                "Assets/_Project/Scenes/11_Agasthyamalai_Wilds.unity"
            };

            EditorBuildSettingsScene[] buildScenes = new EditorBuildSettingsScene[scenePaths.Length];
            for (int i = 0; i < scenePaths.Length; i++)
            {
                buildScenes[i] = new EditorBuildSettingsScene(scenePaths[i], true);
            }

            EditorBuildSettings.scenes = buildScenes;
            Debug.Log($"<color=#00D2FF><b>[AssembleAllRegions]</b></color> Registered {scenePaths.Length} scenes into EditorBuildSettings.");
        }

        internal static GameObject SetupCommonManagers(string regionId, string engName, string tamName)
        {
            var managersObj = new GameObject("--- MANAGERS ---");
            if (managersObj.GetComponent<GameManager>() == null) managersObj.AddComponent<GameManager>();
            if (managersObj.GetComponent<GraphicsPerformanceManager>() == null) managersObj.AddComponent<GraphicsPerformanceManager>();
            if (managersObj.GetComponent<MemoryManager>() == null) managersObj.AddComponent<MemoryManager>();
            if (managersObj.GetComponent<WorldStreamingManager>() == null) managersObj.AddComponent<WorldStreamingManager>();
            if (managersObj.GetComponent<AssetManager>() == null) managersObj.AddComponent<AssetManager>();
            if (managersObj.GetComponent<InputManager>() == null) managersObj.AddComponent<InputManager>();
            if (managersObj.GetComponent<SaveManager>() == null) managersObj.AddComponent<SaveManager>();
            if (managersObj.GetComponent<RealtimeManager>() == null) managersObj.AddComponent<RealtimeManager>();
            if (managersObj.GetComponent<RegionalSceneManager>() == null) managersObj.AddComponent<RegionalSceneManager>();
            if (managersObj.GetComponent<InventoryManager>() == null) managersObj.AddComponent<InventoryManager>();
            if (managersObj.GetComponent<CraftingManager>() == null) managersObj.AddComponent<CraftingManager>();
            if (managersObj.GetComponent<QuestManager>() == null) managersObj.AddComponent<QuestManager>();
            if (managersObj.GetComponent<InvestigationManager>() == null) managersObj.AddComponent<InvestigationManager>();
            if (managersObj.GetComponent<WeatherSystem>() == null) managersObj.AddComponent<WeatherSystem>();
            if (managersObj.GetComponent<AudioManager>() == null) managersObj.AddComponent<AudioManager>();
            if (managersObj.GetComponent<TimeOfDayManager>() == null) managersObj.AddComponent<TimeOfDayManager>();
            if (managersObj.GetComponent<SettingsMenuController>() == null) managersObj.AddComponent<SettingsMenuController>();
            if (managersObj.GetComponent<CloudSaveManager>() == null) managersObj.AddComponent<CloudSaveManager>();
            if (managersObj.GetComponent<NPCScheduleManager>() == null) managersObj.AddComponent<NPCScheduleManager>();
            if (managersObj.GetComponent<NPCPerformanceTierManager>() == null) managersObj.AddComponent<NPCPerformanceTierManager>();
            if (managersObj.GetComponent<WildlifeManager>() == null) managersObj.AddComponent<WildlifeManager>();
            if (managersObj.GetComponent<TrafficSystem>() == null) managersObj.AddComponent<TrafficSystem>();
            if (managersObj.GetComponent<PerformanceBenchmarkManager>() == null) managersObj.AddComponent<PerformanceBenchmarkManager>();
            if (managersObj.GetComponent<PerformanceTelemetryOverlay>() == null) managersObj.AddComponent<PerformanceTelemetryOverlay>();

            // Campaign ending system â€” bridges quest completion to ending evaluation
            if (managersObj.GetComponent<WhisperingWilds.Campaign.EndingController>() == null) managersObj.AddComponent<WhisperingWilds.Campaign.EndingController>();
            if (managersObj.GetComponent<WhisperingWilds.Campaign.QuestEndingBridge>() == null) managersObj.AddComponent<WhisperingWilds.Campaign.QuestEndingBridge>();

            // Living World, Ecosystem & Botanical Systems
            if (managersObj.GetComponent<WorldTimeSystem>() == null) managersObj.AddComponent<WorldTimeSystem>();
            if (managersObj.GetComponent<RegionalClimateSystem>() == null) managersObj.AddComponent<RegionalClimateSystem>();
            if (managersObj.GetComponent<VegetationManager>() == null) managersObj.AddComponent<VegetationManager>();
            if (managersObj.GetComponent<WorldPersistenceManager>() == null) managersObj.AddComponent<WorldPersistenceManager>();
            if (managersObj.GetComponent<WorldSimulationDebugOverlay>() == null) managersObj.AddComponent<WorldSimulationDebugOverlay>();

            return managersObj;
        }

        internal static GameObject SetupPlayerAndCamera(Vector3 spawnPos)
        {
            var player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = spawnPos;

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.4f;
            cc.slopeLimit = 45f;

            player.AddComponent<PlayerInputHandler>();
            player.AddComponent<PlayerMovement>();
            player.AddComponent<PlayerAppearanceManager>();
            player.AddComponent<PlayerManager>();
            player.AddComponent<PlayerInteractor>();

            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPrefabCatalog.PlayerPrefabPath);
            if (playerPrefab == null)
            {
                Debug.LogWarning("[AssembleAllRegions] PlayerCharacter.prefab missing - run 'Whispering Wilds/Characters/Build All Characters' first.");
            }
            else
            {
                // Authored STEP 29 rig: animated skinned character with the real locomotion
                // controller and appearance system already wired on the prefab.
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, player.transform);
                visual.name = "VisualModel";
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one;

                // The authored rig carries no colliders; guard anyway so the CharacterController
                // never fights a foreign collider child.
                foreach (var col in visual.GetComponentsInChildren<Collider>())
                {
                    UnityEngine.Object.DestroyImmediate(col);
                }
            }

            var camObj = new GameObject("Main Camera");
            camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
            camObj.tag = "MainCamera";

            var camCtrl = camObj.AddComponent<CameraController>();
            camCtrl.SetTarget(player.transform);

            // Spawn marker consumed by RegionalSceneManager on region transitions. Without it the
            // player keeps the previous region's world coordinates after loading a new region.
            if (GameObject.Find("SpawnPoint") == null && GameObject.Find("PlayerSpawn") == null)
            {
                var marker = new GameObject("SpawnPoint");
                marker.transform.position = spawnPos;
            }

            return player;
        }

        /// <summary>
        /// Builds the shared regional HUD and returns its canvas so a dedicated regional builder can
        /// parent region-specific widgets onto it.
        ///
        /// Every HUDManager field is wired here. Leaving one null does not fail loudly: the manager
        /// silently skips the null branch at runtime and the corresponding widget simply never
        /// appears, which is why a region could previously build a scene that compiled, saved, and
        /// baked without a single prompt or coin counter ever being drawn.
        /// </summary>
        internal static GameObject SetupHUD(string regionEng, string regionTam)
        {
            var canvasObj = new GameObject("HUD_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            var hudManager = canvasObj.AddComponent<HUDManager>();
            canvasObj.AddComponent<DialogueUI>();
            canvasObj.AddComponent<StateMapUI>();
            canvasObj.AddComponent<InGameMiniMapCompass>();

            // Tamil-capable font; the builtin font cannot render Tamil.
            var font = LocalizedFontProvider.Font;

            // Region Banner
            var bannerObj = CreateUIText("RegionBanner", canvasObj.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(600, 50), font, 24, TextAnchor.MiddleCenter);
            bannerObj.GetComponent<Text>().text = regionEng;

            // Clock
            var clockText = CreateUIText("ClockDisplay", canvasObj.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-120f, -40f), new Vector2(200, 40), font, 20, TextAnchor.MiddleRight)
                .GetComponent<Text>();

            // Coins
            var currencyText = CreateUIText("CoinDisplay", canvasObj.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-120f, -80f), new Vector2(200, 40), font, 18, TextAnchor.MiddleRight)
                .GetComponent<Text>();

            // Changes Remaining
            var changesText = CreateUIText("ChangesRemainingText", canvasObj.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(160f, -40f), new Vector2(300, 40), font, 18, TextAnchor.MiddleLeft)
                .GetComponent<Text>();
            // HUDManager refreshes this label from the localized key on Start; the baked value is
            // left empty so a region that never binds the appearance manager cannot show a stale
            // hard-coded "Permanent Changes: 5/5".
            changesText.text = string.Empty;

            // Prompt. HUDManager composes "Press [E] " + IInteractable.InteractionPrompt into
            // interactionPromptText and toggles this container, so the root must be wired too or
            // the prompt text is written into an object that never becomes visible.
            var promptRoot = new GameObject("InteractionPromptRoot", typeof(RectTransform));
            promptRoot.transform.SetParent(canvasObj.transform, false);
            var promptRootRect = promptRoot.GetComponent<RectTransform>();
            promptRootRect.anchorMin = new Vector2(0.5f, 0.5f);
            promptRootRect.anchorMax = new Vector2(0.5f, 0.5f);
            promptRootRect.anchoredPosition = new Vector2(0f, -120f);
            promptRootRect.sizeDelta = new Vector2(700, 60);

            var promptText = CreateUIText("InteractionPromptText", promptRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 60), font, 22, TextAnchor.MiddleCenter)
                .GetComponent<Text>();
            promptRoot.SetActive(false);

            // Toast. Shown by ShowNotificationKey and left inactive so it never covers the view at
            // scene start.
            var toastRoot = new GameObject("ToastRoot", typeof(RectTransform));
            toastRoot.transform.SetParent(canvasObj.transform, false);
            var toastRootRect = toastRoot.GetComponent<RectTransform>();
            toastRootRect.anchorMin = new Vector2(0.5f, 0f);
            toastRootRect.anchorMax = new Vector2(0.5f, 0f);
            toastRootRect.anchoredPosition = new Vector2(0f, 160f);
            toastRootRect.sizeDelta = new Vector2(900, 90);

            var toastText = CreateUIText("ToastText", toastRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 90), font, 22, TextAnchor.MiddleCenter)
                .GetComponent<Text>();
            toastRoot.SetActive(false);

            // Antigravity readout. Inactive by default; the zone manager turns it on only when the
            // player is actually inside a field.
            var antigravityRoot = new GameObject("AntigravityRoot", typeof(RectTransform));
            antigravityRoot.transform.SetParent(canvasObj.transform, false);
            var antigravityRect = antigravityRoot.GetComponent<RectTransform>();
            antigravityRect.anchorMin = new Vector2(0f, 1f);
            antigravityRect.anchorMax = new Vector2(0f, 1f);
            antigravityRect.anchoredPosition = new Vector2(300f, -140f);
            antigravityRect.sizeDelta = new Vector2(420, 110);

            var antigravityTitle = CreateUIText("AntigravityTitle", antigravityRoot.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(420, 34), font, 20, TextAnchor.MiddleLeft)
                .GetComponent<Text>();
            var antigravityPrompt = CreateUIText("AntigravityPrompt", antigravityRoot.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -34f), new Vector2(420, 30), font, 16, TextAnchor.MiddleLeft)
                .GetComponent<Text>();
            var antigravityEnergy = CreateUIText("AntigravityEnergy", antigravityRoot.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 6f), new Vector2(400, 24), font, 16, TextAnchor.MiddleLeft)
                .GetComponent<Text>();

            // The energy bar is an Image, so it needs its own component rather than a Text.
            var energyFillObj = new GameObject("AntigravityEnergyFill", typeof(RectTransform), typeof(Image));
            energyFillObj.transform.SetParent(antigravityRoot.transform, false);
            var energyFillRect = energyFillObj.GetComponent<RectTransform>();
            energyFillRect.anchorMin = new Vector2(0f, 0f);
            energyFillRect.anchorMax = new Vector2(0f, 0f);
            energyFillRect.anchoredPosition = new Vector2(200f, 18f);
            energyFillRect.sizeDelta = new Vector2(400, 16);
            var energyFillImage = energyFillObj.GetComponent<Image>();
            energyFillImage.color = new Color(0.45f, 0.85f, 1f, 1f);

            antigravityRoot.SetActive(false);

            var so = new SerializedObject(hudManager);
            so.FindProperty("regionText").objectReferenceValue = bannerObj.GetComponent<Text>();
            so.FindProperty("clockText").objectReferenceValue = clockText;
            so.FindProperty("currencyText").objectReferenceValue = currencyText;
            so.FindProperty("appearanceChangesText").objectReferenceValue = changesText;
            so.FindProperty("interactionPromptText").objectReferenceValue = promptText;
            so.FindProperty("interactionPromptRoot").objectReferenceValue = promptRoot;
            so.FindProperty("notificationToastRoot").objectReferenceValue = toastRoot;
            so.FindProperty("notificationToastText").objectReferenceValue = toastText;
            so.FindProperty("antigravityRoot").objectReferenceValue = antigravityRoot;
            so.FindProperty("antigravityTitleText").objectReferenceValue = antigravityTitle;
            so.FindProperty("antigravityPromptText").objectReferenceValue = antigravityPrompt;
            so.FindProperty("antigravityEnergyText").objectReferenceValue = antigravityEnergy;
            so.FindProperty("antigravityEnergyFill").objectReferenceValue = energyFillImage;
            so.ApplyModifiedPropertiesWithoutUndo();

            return canvasObj;
        }

        private static GameObject CreateUIText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Font font, int fontSize, TextAnchor alignment)
        {
            var textObj = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObj.transform.SetParent(parent, false);
            var rect = textObj.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var txt = textObj.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = Color.white;
            return textObj;
        }

        private static void BuildStateMapScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string path = $"{SceneFolderPath}/01_StateMap_TamilNadu.unity";

            SetupSun(new Color(1f, 0.95f, 0.85f), 1.2f, Quaternion.Euler(50f, -30f, 0f));
            SetupCommonManagers("statemap", "Tamil Nadu State Map", "à®¤à®®à®¿à®´à¯à®¨à®¾à®Ÿà¯ à®µà®°à¯ˆà®ªà®Ÿà®®à¯");

            // 3D Map Table & Relief Board
            // This board is the MAP SURFACE the real GIS geometry sits on, not the map itself.
            // It must be large enough to underlay the projected state outline, which spans
            // ~450 units east-west by ~607 units north-south at the 1 unit = 1 km scale in
            // TamilNaduGeoReference. The previous 80x100 cube was smaller than the state it was
            // meant to present and hid the real coastline/rivers behind its own edge.
            var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "Map_Relief_Board";
            table.transform.position = new Vector3(0f, -2f, 0f);
            table.transform.localScale = new Vector3(1500f, 2f, 1900f);
            var rend = table.GetComponent<MeshRenderer>();
            // Use the same pre-authored material asset the map layers use. A runtime-created
            // Material here left the board at HDRP/Lit's default base colour (setting .color on
            // HDRP/Lit does not drive _BaseColor), which rendered as a bright warm surface.
            var backdrop = UnityEngine.Resources.Load<Material>("Geography/Materials/Layer_Backdrop");
            if (backdrop != null)
            {
                rend.sharedMaterial = backdrop;
            }
            else
            {
                Shader shader = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");
                var mat = new Material(shader) { name = "MapBoardFallback" };
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.13f, 0.15f, 0.18f));
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.13f, 0.15f, 0.18f));
                rend.sharedMaterial = mat;
            }

            // Camera: TamilNaduStateMapBootstrap reframes this to fit the outline at runtime, so
            // only the initial authoring values matter here.
            var camObj = new GameObject("Main Camera");
            var cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
            camObj.tag = "MainCamera";
            cam.transform.position = new Vector3(0f, 900f, -420f);
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.farClipPlane = 8000f;
            camObj.AddComponent<WhisperingWilds.Geography.StateMapCameraController>();

            var hudObj = new GameObject("StateMapHUD");
            hudObj.AddComponent<WhisperingWilds.Geography.StateMapHUDController>();

            SetupHUD("Tamil Nadu State Map", "à®¤à®®à®¿à®´à¯à®¨à®¾à®Ÿà¯ à®ªà¯†à®°à¯à®µà®´à®¿ à®µà®°à¯ˆà®ªà®Ÿà®®à¯");

            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[AssembleAllRegions] Saved: {path}");
        }

        private static void BuildPichavaramScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string path = $"{SceneFolderPath}/03_Pichavaram_Wetlands.unity";

            SetupSun(new Color(0.9f, 0.95f, 1.0f), 1.1f, Quaternion.Euler(40f, -45f, 0f));
            SetupCommonManagers("pichavaram", "Pichavaram Mangrove Wetlands", "à®ªà®¿à®šà¯à®šà®¾à®µà®°à®®à¯ à®šà®¤à¯à®ªà¯à®ªà¯à®¨à®¿à®²à®•à¯ à®•à®¾à®Ÿà¯");
            SetupPlayerAndCamera(new Vector3(0f, 0.5f, 0f));
            SetupHUD("Pichavaram Wetlands", "à®ªà®¿à®šà¯à®šà®¾à®µà®°à®®à¯ à®šà®¤à¯à®ªà¯à®ªà¯à®¨à®¿à®²à®•à¯ à®•à®¾à®Ÿà¯");

            var envRoot = new GameObject("--- PICHAVARAM_ENVIRONMENT ---");

            // Water Plane (Tidal estuary)
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Tidal_Estuary_Water";
            water.transform.SetParent(envRoot.transform, false);
            water.transform.position = new Vector3(0f, 0f, 0f);
            water.transform.localScale = new Vector3(15f, 1f, 15f);
            Shader waterShader = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");
            water.GetComponent<MeshRenderer>().sharedMaterial = new Material(waterShader) { color = new Color(0.12f, 0.28f, 0.32f, 0.85f) };

            // Mud dock / bank
            var dock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dock.name = "Wooden_Boat_Dock";
            dock.transform.SetParent(envRoot.transform, false);
            dock.transform.position = new Vector3(0f, 0.2f, 0f);
            dock.transform.localScale = new Vector3(8f, 0.4f, 16f);

            // Mangrove trees & clusters
            InstantiateModel("Assets/_Project/Art/Models/Vegetation/trees/rhizophora_mangrove.glb", envRoot.transform, new Vector3(-8f, 0f, 10f), Quaternion.identity, Vector3.one * 1.5f);
            InstantiateModel("Assets/_Project/Art/Models/Vegetation/mangroves/mangrove_cluster.glb", envRoot.transform, new Vector3(10f, 0f, 12f), Quaternion.identity, Vector3.one * 1.3f);
            InstantiateModel("Assets/_Project/Art/Models/Vegetation/trees/rhizophora_mangrove.glb", envRoot.transform, new Vector3(14f, 0f, -8f), Quaternion.identity, Vector3.one * 1.5f);

            // Boats
            InstantiateModel("Assets/_Project/Art/Models/Vehicles/mangrove_boat.glb", envRoot.transform, new Vector3(-3.5f, 0.1f, 4f), Quaternion.Euler(0f, 25f, 0f), Vector3.one);
            InstantiateModel("Assets/_Project/Art/Models/Vehicles/boats/mangrove_rowboat.glb", envRoot.transform, new Vector3(3.5f, 0.1f, 5f), Quaternion.Euler(0f, -20f, 0f), Vector3.one);
            InstantiateModel("Assets/_Project/Art/Models/Vehicles/boat/fishing_boat.glb", envRoot.transform, new Vector3(0f, 0.1f, 12f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);

            // Props
            InstantiateModel("Assets/_Project/Art/Models/Props/fishing/fishing_net.glb", envRoot.transform, new Vector3(-2f, 0.4f, 2f), Quaternion.identity, Vector3.one);
            InstantiateModel("Assets/_Project/Art/Models/Props/cultural/cast_net.glb", envRoot.transform, new Vector3(2f, 0.4f, 1f), Quaternion.identity, Vector3.one);

            // Fisher NPC Mani
            var npcMani = InstantiateModel("Assets/_Project/Art/Models/Characters/NPCs/selvam.glb", envRoot.transform, new Vector3(1.5f, 0.4f, 3f), Quaternion.Euler(0f, -140f, 0f), Vector3.one);
            if (npcMani != null)
            {
                SetupNPC(npcMani, "Mani (Fisher)", "à®®à®£à®¿ (à®®à¯€à®©à®µà®°à¯)", "Pichavaram",
                    "à®ªà®¾à®°à®®à¯à®ªà®°à®¿à®¯ à®µà®²à¯ˆ à®µà¯€à®šà®¿ à®®à¯€à®©à¯à®ªà®¿à®Ÿà®¿à®•à¯à®•à¯à®®à¯ à®ªà®Ÿà®•à¯‹à®Ÿà¯à®Ÿà®¿ à®®à®£à®¿.",
                    "The mangrove water is getting saltier every year. You should see Pichavaram before it's gone.",
                    "à®®à®£à¯à®Ÿà®² à®¨à¯€à®°à¯ à®’à®µà¯à®µà¯Šà®°à¯ à®µà®°à¯à®šà®®à¯à®®à¯ à®‰à®ªà¯à®ªà®¾à®Ÿà®•à®¿à®±à®¤à¯. à®ªà®¿à®šà¯à®šà®¾à®µà®°à®®à¯ à®šà¯‡à®°à®±à®¤à®±à¯à®•à¯ à®®à¯à®©à¯à®©à®¾à®Ÿà®¿ à®ªà®¾à®°à¯à®™à¯à®•.",
                    NPCOccupation.Fisherman, "Fisher", "à®®à¯€à®©à®µà®°à¯");
            }

            SetupWildlifeHabitat(envRoot.transform, "pichavaram", HabitatType.WetlandMarsh);

            // ---- Clue interactables for Pichavaram ----
            GameplayContentRegistry.EnsureAllInitialized();
            PlaceClueInteractable(
                "Clue_KeroseneSheen",
                envRoot.transform,
                new Vector3(-2f, 0.6f, 2f),
                PichavaramContent.ObjectDockEdge,
                PichavaramContent.ClueKeroseneSheen,
                "Examine the sheen on the water",
                "à®¨à¯€à®°à®¿à®²à¯à®³à¯à®•à¯ à®•à¯à®´à¯ˆà®µà¯ˆ à®†à®°à®¾à®¯à¯à®™à¯à®•à®³à¯");
            PlaceClueInteractable(
                "Clue_RootGash",
                envRoot.transform,
                new Vector3(8f, 0.6f, 10f),
                PichavaramContent.ObjectSternCutting,
                PichavaramContent.ClueRootGash,
                "Inspect the rope cut on the mangrove root",
                "à®®à®°à®¤à¯à®•à¯ à®•à¯€à®±à¯à®±à¯ˆ à®†à®°à®¾à®¯à¯à®™à¯à®•à®³à¯");
            PlaceClueInteractable(
                "Clue_NightBundle",
                envRoot.transform,
                new Vector3(12f, 0.6f, -6f),
                PichavaramContent.ObjectRootCache,
                PichavaramContent.ClueNightBundle,
                "Search the hollowed root",
                "à®µà¯†à®±à¯à®±à¯à®ªà¯ à®ªà®Ÿà¯à®Ÿà¯ˆà®• à®†à®°à®¾à®¯à¯à®™à¯à®•à®³à¯");

            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[AssembleAllRegions] Saved: {path}");
        }

        private static void BuildDeltaScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string path = $"{SceneFolderPath}/04_Thanjavur_Delta.unity";

            SetupSun(new Color(1f, 0.98f, 0.88f), 1.3f, Quaternion.Euler(55f, -25f, 0f));
            SetupCommonManagers("delta", "Cauvery Delta & Thanjavur", "à®•à®¾à®µà®¿à®°à®¿ à®Ÿà¯†à®²à¯à®Ÿà®¾ à®®à®±à¯à®±à¯à®®à¯ à®¤à®žà¯à®šà®¾à®µà¯‚à®°à¯");
            SetupPlayerAndCamera(new Vector3(0f, 0.5f, 0f));
            SetupHUD("Cauvery Delta & Thanjavur", "à®•à®¾à®µà®¿à®°à®¿ à®Ÿà¯†à®²à¯à®Ÿà®¾ à®®à®±à¯à®±à¯à®®à¯ à®¤à®žà¯à®šà®¾à®µà¯‚à®°à¯");

            var envRoot = new GameObject("--- DELTA_ENVIRONMENT ---");

            // Paddy plain terrain
            var plain = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plain.name = "Paddy_Basin_Floor";
            plain.transform.SetParent(envRoot.transform, false);
            plain.transform.position = new Vector3(0f, -0.1f, 0f);
            plain.transform.localScale = new Vector3(100f, 0.2f, 100f);
            Shader shader = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");
            plain.GetComponent<MeshRenderer>().sharedMaterial = new Material(shader) { color = new Color(0.32f, 0.42f, 0.22f) };

            // Thanjavur Gopuram (Majestic background landmark)
            InstantiateModel("Assets/_Project/Art/Models/Architecture/thanjavur_gopuram.glb", envRoot.transform, new Vector3(0f, 0f, 45f), Quaternion.identity, Vector3.one * 1.8f);

            // Granary and village architecture
            InstantiateModel("Assets/_Project/Art/Models/Architecture/village/granary.glb", envRoot.transform, new Vector3(-12f, 0f, 10f), Quaternion.Euler(0f, 45f, 0f), Vector3.one);
            InstantiateModel("Assets/_Project/Art/Models/Architecture/village/village_house.glb", envRoot.transform, new Vector3(12f, 0f, 8f), Quaternion.Euler(0f, -45f, 0f), Vector3.one);
            InstantiateModel("Assets/_Project/Art/Models/Architecture/village/cattle_shed.glb", envRoot.transform, new Vector3(14f, 0f, 20f), Quaternion.identity, Vector3.one);

            // Chola Waterwheel & Irrigation Sluice
            InstantiateModel("Assets/_Project/Art/Models/Props/chola_waterwheel.glb", envRoot.transform, new Vector3(-6f, 0f, 15f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            InstantiateModel("Assets/_Project/Art/Models/Props/agriculture/irrigation_sluice.glb", envRoot.transform, new Vector3(-4f, 0f, 12f), Quaternion.identity, Vector3.one);

            // Agriculture & Cultural Props
            InstantiateModel("Assets/_Project/Art/Models/Props/agriculture/paddy_bundle.glb", envRoot.transform, new Vector3(-2f, 0f, 5f), Quaternion.identity, Vector3.one);
            InstantiateModel("Assets/_Project/Art/Models/Props/cultural/agal_lamp.glb", envRoot.transform, new Vector3(2f, 0f, 4f), Quaternion.identity, Vector3.one * 2f);
            InstantiateModel("Assets/_Project/Art/Models/Props/cultural/brass_kudam.glb", envRoot.transform, new Vector3(3f, 0f, 4.5f), Quaternion.identity, Vector3.one);

            // Bullock Cart
            InstantiateModel("Assets/_Project/Art/Models/Vehicles/bullock_cart/bullock_cart.glb", envRoot.transform, new Vector3(6f, 0f, 12f), Quaternion.Euler(0f, -15f, 0f), Vector3.one);

            // Palmyra Palms
            InstantiateModel("Assets/_Project/Art/Models/Vegetation/trees/palmyra_palm.glb", envRoot.transform, new Vector3(-18f, 0f, 5f), Quaternion.identity, Vector3.one);
            InstantiateModel("Assets/_Project/Art/Models/Vegetation/trees/palmyra_palm.glb", envRoot.transform, new Vector3(18f, 0f, -5f), Quaternion.identity, Vector3.one);

            // Farmer NPC Arumugam
            var npcFarmer = InstantiateModel("Assets/_Project/Art/Models/Characters/NPCs/selvam.glb", envRoot.transform, new Vector3(-2f, 0f, 7f), Quaternion.Euler(0f, 180f, 0f), Vector3.one);
            if (npcFarmer != null)
            {
                SetupNPC(npcFarmer, "Arumugam (Farmer)", "à®†à®±à¯à®®à¯à®•à®®à¯ (à®µà®¿à®µà®šà®¾à®¯à®¿)", "CauveryDelta",
                    "à®•à®¾à®µà®¿à®°à®¿ à®Ÿà¯†à®²à¯à®Ÿà®¾ à®ªà®¾à®°à®®à¯à®ªà®°à®¿à®¯ à®¨à¯†à®²à¯ à®µà®¿à®µà®šà®¾à®¯à®¿ à®†à®±à¯à®®à¯à®•à®®à¯.",
                    "The rice grows tall when the river is kind. This year the water came late.",
                    "à®•à®¾à®µà®¿à®°à®¿ à®¨à¯€à®°à¯ à®¤à®¾à®®à®¤à®®à®¾ à®µà®¨à¯à®¤à®¿à®¤à¯. à®¨à¯†à®²à¯à®•à¯à®•à¯ à®¨à¯‡à®°à®®à®¿à®²à¯à®²à®¾à®®à¯à®Ÿà¯ˆà®¯à®¾à®šà¯à®šà¯.",
                    NPCOccupation.Farmer, "Farmer", "à®µà®¿à®µà®šà®¾à®¯à®¿");
            }

            SetupWildlifeHabitat(envRoot.transform, "delta", HabitatType.PastoralFarmBoundary);

            // ---- Clue interactables for Thanjavur/Delta ----
            GameplayContentRegistry.EnsureAllInitialized();
            PlaceClueInteractable(
                "Clue_TempleLedger",
                envRoot.transform,
                new Vector3(2f, 0.6f, 4f),
                ThanjavurDeltaContent.ObjectTempleSteps,
                ThanjavurDeltaContent.ClueTempleLedger,
                "Examine the faded ledger on the temple steps",
                "à®•à¯‹à®µà®¿à®²à¯ à®ªà®Ÿà®¿à®•à®³à®¿à®²à¯à®³à¯à®•à¯ à®ªà®¤à®¿à®•à¯ˆà®¯à¯ˆ à®†à®°à®¾à®¯à¯à®™à¯à®•à®³à¯");
            PlaceClueInteractable(
                "Clue_BrassSeal",
                envRoot.transform,
                new Vector3(-10f, 0.6f, 8f),
                ThanjavurDeltaContent.ObjectLibraryShelf,
                ThanjavurDeltaContent.ClueBrassSeal,
                "Inspect the brass seal in the library",
                "à®ªà¯à®¤à¯à®¤à®•à®šà®¾à®²à¯ˆà®¯à®¿à®²à¯à®³à¯à®•à¯ à®µà¯†à®£à¯à®•à®² à®®à¯‚à®¤à¯à®¤à®¿à®°à¯ˆà®¯à¯ˆ à®†à®°à®¾à®¯à¯à®™à¯à®•à®³à¯");
            PlaceClueInteractable(
                "Clue_UnsentDispatch",
                envRoot.transform,
                new Vector3(-4f, 0.6f, 13f),
                ThanjavurDeltaContent.ObjectWorkshopAnvil,
                ThanjavurDeltaContent.ClueUnsentDispatch,
                "Search the workshop for the unsent dispatch",
                "à®µà¯‡à®²à¯ˆà®šà¯à®šà®¾à®²à¯ˆà®¯à®¿à®²à¯à®³à¯à®•à¯ à®…à®©à¯à®ªà¯à®ªà®ªà¯à®ªà®Ÿà®¾à®¤ à®•à®Ÿà®¿à®¤à®¤à¯à®¤à¯ˆ à®†à®°à®¾à®¯à¯à®™à¯à®•à®³à¯");

            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[AssembleAllRegions] Saved: {path}");
        }

        /// <summary>
        /// Chettinad is built by <see cref="BuildChettinadMansion"/> rather than inline here.
        ///
        /// The shared regional builders produce one open floor plus a decorative facade, which
        /// cannot express a strict eleven-beat investigation order: the mansion needs an interior
        /// the player can only reach after solving a lock, and the return trip has to stay
        /// available afterwards.
        /// </summary>
        private static void BuildChettinadScene()
        {
            BuildChettinadMansion.BuildChettinadMansionScene();
        }

        /// <summary>
        /// Mamallapuram is built by <see cref="BuildMamallapuramShore"/> rather than inline here, for
        /// the same reason as Chettinad: the region has to express a route whose order is a property
        /// of its geometry, and the shared inline builders place a floor, a facade, and some props,
        /// which is the right amount of geometry for a walking-around region but cannot make the
        /// return trip to the seaward end of the causeway a real return trip.
        /// </summary>
        private static void BuildMamallapuramScene()
        {
            BuildMamallapuramShore.BuildMamallapuramShoreScene();
        }

        /// <summary>
        /// The pre-authored Mamallapuram arrangement this replaced, kept for reference. It placed a
        /// single open plane with a facade and one prop on it and had no spawn marker, so travel into
        /// the region left the player at stale coordinates from the previous scene.
        /// </summary>
        private static void BuildMamallapuramSceneLegacy()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string path = $"{SceneFolderPath}/06_Mamallapuram_Shore.unity";

            SetupSun(new Color(1f, 0.95f, 0.85f), 1.3f, Quaternion.Euler(42f, -35f, 0f));
            SetupCommonManagers("mamallapuram", "Mamallapuram Shore & Rock Shrines", "à®®à®¾à®®à®²à¯à®²à®ªà¯à®°à®®à¯ à®•à®Ÿà®±à¯à®•à®°à¯ˆ à®•à¯‹à®µà®¿à®²à¯");
            SetupPlayerAndCamera(new Vector3(0f, 0.5f, 0f));
            SetupHUD("Mamallapuram Shore", "à®®à®¾à®®à®²à¯à®²à®ªà¯à®°à®®à¯ à®•à®Ÿà®±à¯à®•à®°à¯ˆ");

            var envRoot = new GameObject("--- MAMALLAPURAM_ENVIRONMENT ---");

            // Coastal Sand Floor
            var sand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sand.name = "Coastal_Granite_Shore";
            sand.transform.SetParent(envRoot.transform, false);
            sand.transform.position = new Vector3(0f, -0.1f, 0f);
            sand.transform.localScale = new Vector3(80f, 0.2f, 80f);
            Shader shader = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");
            sand.GetComponent<MeshRenderer>().sharedMaterial = new Material(shader) { color = new Color(0.72f, 0.65f, 0.52f) };

            // Shore Temple & Stone Workshops
            InstantiateModel("Assets/_Project/Art/Models/Architecture/mamallapuram/heritage_structure.glb", envRoot.transform, new Vector3(0f, 0f, 25f), Quaternion.identity, Vector3.one * 1.5f);
            InstantiateModel("Assets/_Project/Art/Models/Architecture/mamallapuram/stone_workshop.glb", envRoot.transform, new Vector3(-12f, 0f, 8f), Quaternion.Euler(0f, 75f, 0f), Vector3.one);

            // Sculpting Props
            InstantiateModel("Assets/_Project/Art/Models/Props/craft/stone_sculpture.glb", envRoot.transform, new Vector3(-6f, 0f, 6f), Quaternion.identity, Vector3.one);
            InstantiateModel("Assets/_Project/Art/Models/Props/craft/stone_carving_tools.glb", envRoot.transform, new Vector3(-5f, 0f, 5f), Quaternion.identity, Vector3.one);
            InstantiateModel("Assets/_Project/Art/Models/Props/temple/granite_column.glb", envRoot.transform, new Vector3(8f, 0f, 10f), Quaternion.identity, Vector3.one);

            // Coastal Fishing Boats
            InstantiateModel("Assets/_Project/Art/Models/Vehicles/boat/fishing_boat.glb", envRoot.transform, new Vector3(10f, 0.2f, 2f), Quaternion.Euler(0f, -30f, 0f), Vector3.one);

            // Sculptor NPC Sundaram
            var npcSundaram = InstantiateModel("Assets/_Project/Art/Models/Characters/NPCs/selvam.glb", envRoot.transform, new Vector3(-6.5f, 0f, 7.5f), Quaternion.Euler(0f, 150f, 0f), Vector3.one);
            if (npcSundaram != null)
            {
                SetupNPC(npcSundaram, "Sundaram (Stone Sculptor)", "à®šà¯à®¨à¯à®¤à®°à®®à¯ (à®šà®¿à®±à¯à®ªà®¿)", "Mamallapuram",
                    "à®ªà®²à¯à®²à®µ à®®à®°à®ªà¯à®µà®´à®¿ à®•à®°à¯à®™à¯à®•à®²à¯ à®šà®¿à®±à¯à®ªà®¿ à®šà¯à®¨à¯à®¤à®°à®®à¯.",
                    "The stone remembers what the hands forget. I carve what my grandfather taught me.",
                    "à®•à®²à¯à®²à¯ à®Žà®©à¯à®©à¯ à®¤à®¾à®¤à¯à®¤à®¾ à®•à®±à¯à®±à¯à®¤à¯à®¤à®¨à¯à®¤à®¤à¯ˆà®¤à¯ à®•à®°à®µà¯à®•à®¿à®±à¯‡à®©à¯.",
                    NPCOccupation.CraftWorker, "Sculptor", "à®šà®¿à®±à¯à®ªà®¿");
            }

            SetupWildlifeHabitat(envRoot.transform, "mamallapuram", HabitatType.CoastalShoreline);

            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[AssembleAllRegions] Saved: {path}");
        }

        private static void BuildNilgirisScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string path = $"{SceneFolderPath}/07_Nilgiris_Sanctuary.unity";

            SetupSun(new Color(0.92f, 0.95f, 1.0f), 1.15f, Quaternion.Euler(45f, -20f, 0f));
            SetupCommonManagers("nilgiris", "Nilgiris Shola-Tea Biosphere", "à®¨à¯€à®²à®•à®¿à®°à®¿ à®šà¯‹à®²à¯ˆ - à®¤à¯‡à®¯à®¿à®²à¯ˆ à®µà®©à®®à¯");
            SetupPlayerAndCamera(new Vector3(0f, 0.5f, 0f));
            SetupHUD("Nilgiris Biosphere", "à®¨à¯€à®²à®•à®¿à®°à®¿ à®šà¯‹à®²à¯ˆ - à®¤à¯‡à®¯à®¿à®²à¯ˆ à®µà®©à®®à¯");

            var envRoot = new GameObject("--- NILGIRIS_ENVIRONMENT ---");

            // Hill slope terrain
            var slope = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slope.name = "Montane_Ridge_Slope";
            slope.transform.SetParent(envRoot.transform, false);
            slope.transform.position = new Vector3(0f, -0.1f, 0f);
            slope.transform.localScale = new Vector3(80f, 0.2f, 80f);
            Shader shader = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");
            slope.GetComponent<MeshRenderer>().sharedMaterial = new Material(shader) { color = new Color(0.24f, 0.45f, 0.22f) };

            // Toda Mund Hut & Forest Station
            InstantiateModel("Assets/_Project/Art/Models/Architecture/nilgiris/toda_mund_hut.glb", envRoot.transform, new Vector3(0f, 0f, 15f), Quaternion.identity, Vector3.one);
            InstantiateModel("Assets/_Project/Art/Models/Architecture/nilgiris/forest_station.glb", envRoot.transform, new Vector3(-14f, 0f, 10f), Quaternion.Euler(0f, 60f, 0f), Vector3.one);
            InstantiateModel("Assets/_Project/Art/Models/Architecture/sanctuary/botanical_portal.glb", envRoot.transform, new Vector3(0f, 0f, 32f), Quaternion.identity, Vector3.one);

            // Shola trees and tea rows
            InstantiateModel("Assets/_Project/Art/Models/Vegetation/shola/shola_tree.glb", envRoot.transform, new Vector3(-8f, 0f, 20f), Quaternion.identity, Vector3.one * 1.8f);
            InstantiateModel("Assets/_Project/Art/Models/Vegetation/shola/shola_tree.glb", envRoot.transform, new Vector3(12f, 0f, 18f), Quaternion.identity, Vector3.one * 1.8f);
            InstantiateModel("Assets/_Project/Art/Models/Vegetation/tea/tea_rows.glb", envRoot.transform, new Vector3(8f, 0f, 6f), Quaternion.identity, Vector3.one);
            InstantiateModel("Assets/_Project/Art/Models/Vegetation/bushes/tea_hedge.glb", envRoot.transform, new Vector3(8f, 0f, 10f), Quaternion.identity, Vector3.one);

            // Real Wildlife: Nilgiri Tahr
            var tahr = InstantiateModel("Assets/_Project/Art/Models/Wildlife/nilgiri_tahr.glb", envRoot.transform, new Vector3(6f, 0f, 14f), Quaternion.Euler(0f, -45f, 0f), Vector3.one);
            if (tahr != null)
            {
                tahr.AddComponent<WildlifeEntity>();
            }

            // Forest Guide Raman NPC
            var npcRaman = InstantiateModel("Assets/_Project/Art/Models/Characters/NPCs/forest-guide.glb", envRoot.transform, new Vector3(-4f, 0f, 5f), Quaternion.Euler(0f, 160f, 0f), Vector3.one);
            if (npcRaman != null)
            {
                SetupNPC(npcRaman, "Raman (Forest Guide)", "à®°à®¾à®®à®©à¯ (à®µà®© à®µà®´à®¿à®•à®¾à®Ÿà¯à®Ÿà®¿)", "Nilgiris",
                    "à®¨à¯€à®²à®•à®¿à®°à®¿ à®šà¯‹à®²à¯ˆà®•à¯à®•à®¾à®Ÿà¯ à®®à®±à¯à®±à¯à®®à¯ à®¤à¯‹à®Ÿà®°à¯ à®ªà®£à¯à®ªà®¾à®Ÿà¯à®Ÿà¯ à®µà®´à®¿à®•à®¾à®Ÿà¯à®Ÿà®¿ à®°à®¾à®®à®©à¯.",
                    "The forest speaks if you listen. The tahr herds move higher when the monsoon comes.",
                    "à®•à®¾à®Ÿà¯à®Ÿà¯ à®ªà¯‡à®šà¯à®®à¯, à®•à¯‡à®Ÿà¯à®•à®¿à®±à¯€à®°à®¾à®•à¯à®²à®¾. à®®à®´à¯ˆ à®µà®°à®±à®¤à®±à¯à®•à¯ à®®à¯à®©à¯à®¤à¯ à®¤à®µà¯à®±à®¾ à®®à¯‡à®²à¯‡ à®ªà¯‹à®•à¯à®®à¯.",
                    NPCOccupation.Resident, "Forest Guide", "à®µà®© à®µà®´à®¿à®•à®¾à®Ÿà¯à®Ÿà®¿");
            }

            SetupWildlifeHabitat(envRoot.transform, "nilgiris", HabitatType.SholaGrassland);

            // ---- Clue interactables for Nilgiris ----
            GameplayContentRegistry.EnsureAllInitialized();
            PlaceClueInteractable(
                "Clue_SurveyMarkers",
                envRoot.transform,
                new Vector3(-12f, 0.6f, 8f),
                NilgirisSanctuaryContent.ObjectSurveyPost,
                NilgirisSanctuaryContent.ClueSurveyMarkers,
                "Examine the survey markers near the forest station",
                "à®µà®©à®¤à¯ à®¤à¯à®±à¯ˆ à®¨à®¿à®²à¯ˆà®¯à®¤à¯à®¤à®°à¯à®•à¯‡ à®‰à®³à¯à®³ à®…à®³à®µà¯€à®Ÿà¯à®Ÿà¯ à®•à¯à®±à®¿à®•à®³à¯ˆ à®†à®°à®¾à®¯à¯à®™à¯à®•à®³à¯");
            PlaceClueInteractable(
                "Clue_FadedMap",
                envRoot.transform,
                new Vector3(2f, 0.6f, 13f),
                NilgirisSanctuaryContent.ObjectWatchtowerMap,
                NilgirisSanctuaryContent.ClueFadedMap,
                "Inspect the faded map at the watchtower",
                "à®•à®¾à®Ÿà¯à®šà®¿ à®•à¯‹à®ªà¯à®°à®¤à¯à®¤à®¿à®²à¯ à®‰à®³à¯à®³ à®®à®™à¯à®•à®¿à®¯ à®µà®°à¯ˆà®ªà®Ÿà®¤à¯à®¤à¯ˆ à®†à®°à®¾à®¯à¯à®™à¯à®•à®³à¯");
            PlaceClueInteractable(
                "Clue_OriginalBlueprint",
                envRoot.transform,
                new Vector3(0f, 0.6f, 30f),
                NilgirisSanctuaryContent.ObjectBlueprintPedestal,
                NilgirisSanctuaryContent.ClueOriginalBlueprint,
                "Examine the original blueprint at the botanical portal",
                "à®¤à®¾à®µà®°à®µà®¿à®¯à®²à¯ à®µà®¾à®¯à®¿à®²à®¿à®²à¯ à®‰à®³à¯à®³ à®…à®šà®²à¯ à®µà®°à¯ˆà®ªà®Ÿà®¤à¯à®¤à¯ˆ à®†à®°à®¾à®¯à¯à®™à¯à®•à®³à¯");

            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[AssembleAllRegions] Saved: {path}");
        }

        /// <summary>
        /// Creates a world-space clue interactable: a small box with GameplayEventInteractable
        /// that reveals a registered clue when the player interacts with it.
        ///
        /// The box is placed on the ground surface so the player can approach it from walkable
        /// terrain. The interactable is configured with the stable target id, the clue id to
        /// reveal, and a bilingual prompt so the HUD can display the interaction label.
        /// </summary>
        internal static void PlaceClueInteractable(
            string name,
            Transform parent,
            Vector3 localPos,
            string targetId,
            string revealClueId,
            string promptEn,
            string promptTa)
        {
            // Small box representing the evidence object
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);

            // Give it a distinct color so it's visible as an interactable
            Shader shader = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader) { name = name + "_Mat" };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.85f, 0.75f, 0.45f));
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.85f, 0.75f, 0.45f));
            obj.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var interactable = obj.AddComponent<Gameplay.GameplayEventInteractable>();

            var so = new SerializedObject(interactable);
            so.FindProperty("targetId").stringValue = targetId;
            so.FindProperty("reportType").enumValueIndex = (int)Data.QuestObjectiveType.InvestigateObject;
            so.FindProperty("promptEn").stringValue = promptEn;
            so.FindProperty("promptTa").stringValue = promptTa;
            so.FindProperty("revealClueId").stringValue = revealClueId;
            so.FindProperty("acknowledgeAsImportant").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log($"[AssembleAllRegions] Placed clue interactable: {name} (targetId={targetId}, clue={revealClueId}) at {localPos}");
        }

        private static void BuildBenchmarkScene(string sceneName, string regionId)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string path = $"{SceneFolderPath}/{sceneName}.unity";

            SetupSun(new Color(1f, 0.95f, 0.88f), 1.25f, Quaternion.Euler(45f, -30f, 0f));
            var managers = SetupCommonManagers(regionId, $"Benchmark ({regionId})", "à®šà¯†à®¯à®²à¯à®¤à®¿à®±à®©à¯ à®šà¯‹à®¤à®©à¯ˆ");

            // DO NOT set autoStartOnLoad=true on PerformanceBenchmarkManager.
            // Instead, add BenchmarkSceneBootstrapper which only activates when BenchmarkSessionFlag.IsActive.
            // This prevents accidental benchmark runs during normal gameplay if these scenes load naturally.
            var bootstrapperGO = new GameObject("--- BENCHMARK BOOTSTRAPPER ---");
            bootstrapperGO.AddComponent<BenchmarkSceneBootstrapper>();

            SetupPlayerAndCamera(new Vector3(0f, 0.5f, 0f));
            SetupHUD($"Performance Benchmark ({sceneName})", "à®¤à®¾à®©à®¿à®¯à®™à¯à®•à®¿ à®µà®©à¯à®ªà¯Šà®°à¯à®³à¯ à®šà¯‹à®¤à®©à¯ˆ");

            // Ground floor
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Benchmark_Stress_Floor";
            floor.transform.position = new Vector3(0f, -0.1f, 0f);
            floor.transform.localScale = new Vector3(100f, 0.2f, 100f);

            // Scatter representative models for stress testing
            if (regionId == "chennai")
            {
                InstantiateModel("Assets/_Project/Art/Models/Architecture/chennai/tea_kadai_stall.glb", floor.transform, new Vector3(-6f, 0f, 6f), Quaternion.identity, Vector3.one);
                InstantiateModel("Assets/_Project/Art/Models/Vehicles/auto_rickshaw/chennai_auto.glb", floor.transform, new Vector3(5f, 0f, 8f), Quaternion.identity, Vector3.one);
            }
            else if (regionId == "nilgiris")
            {
                InstantiateModel("Assets/_Project/Art/Models/Architecture/nilgiris/toda_mund_hut.glb", floor.transform, new Vector3(0f, 0f, 12f), Quaternion.identity, Vector3.one);
                InstantiateModel("Assets/_Project/Art/Models/Wildlife/nilgiri_tahr.glb", floor.transform, new Vector3(5f, 0f, 10f), Quaternion.identity, Vector3.one);
            }
            else if (regionId == "pichavaram")
            {
                InstantiateModel("Assets/_Project/Art/Models/Vegetation/trees/rhizophora_mangrove.glb", floor.transform, new Vector3(-8f, 0f, 10f), Quaternion.identity, Vector3.one);
                InstantiateModel("Assets/_Project/Art/Models/Vehicles/mangrove_boat.glb", floor.transform, new Vector3(4f, 0f, 6f), Quaternion.identity, Vector3.one);
            }
            else // delta
            {
                InstantiateModel("Assets/_Project/Art/Models/Architecture/thanjavur_gopuram.glb", floor.transform, new Vector3(0f, 0f, 30f), Quaternion.identity, Vector3.one);
                InstantiateModel("Assets/_Project/Art/Models/Vehicles/bullock_cart/bullock_cart.glb", floor.transform, new Vector3(6f, 0f, 10f), Quaternion.identity, Vector3.one);
            }

            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[AssembleAllRegions] Saved benchmark scene: {path}");
        }

        internal static void SetupWildlifeHabitat(Transform parent, string regionId, HabitatType type)
        {
            var habitatObj = new GameObject($"WildlifeHabitat_{regionId}");
            habitatObj.transform.SetParent(parent, false);
            habitatObj.transform.position = Vector3.zero;

            var zone = habitatObj.AddComponent<WildlifeHabitatZone>();
            var serializedZone = new SerializedObject(zone);
            serializedZone.FindProperty("regionId").stringValue = regionId;
            serializedZone.FindProperty("zoneId").stringValue = $"{regionId}_habitat_zone_01";
            serializedZone.FindProperty("habitatType").enumValueIndex = (int)type;
            serializedZone.ApplyModifiedProperties();
            zone.EnforceRegionalWhitelistDefaults();

            habitatObj.AddComponent<WildlifeSpawner>();
        }

        /// <summary>
        /// Sets up a complete NPC with all required components: NPCCharacter, NPCNavigationController,
        /// interaction collider, and bilingual dialogue. This ensures every NPC placed by
        /// AssembleAllRegions is fully functional â€” visible, navigable, and interactable.
        /// </summary>
        internal static void SetupNPC(GameObject npcObject, string nameEn, string nameTa, string location,
            string profileDescription, string greetingEn, string greetingTa,
            NPCOccupation occupation, string professionEn, string professionTa)
        {
            // Strip any existing runtime components that would conflict
            StripRuntimeComponents(npcObject);

            // Add interaction collider so PlayerInteractor can detect this NPC
            var collider = npcObject.GetComponent<CapsuleCollider>();
            if (collider == null) collider = npcObject.AddComponent<CapsuleCollider>();
            collider.height = 1.8f;
            collider.radius = 0.4f;
            collider.center = new Vector3(0f, 0.9f, 0f);
            collider.isTrigger = false;

            // Add NPCCharacter (RequireComponent will auto-add NPCNavigationController)
            var npc = npcObject.GetComponent<NPCCharacter>();
            if (npc == null) npc = npcObject.AddComponent<NPCCharacter>();

            var so = new SerializedObject(npc);
            so.FindProperty("npcId").stringValue = nameEn.ToLowerInvariant().Replace(" ", "_").Replace("(", "").Replace(")", "");
            so.FindProperty("displayNameEn").stringValue = nameEn;
            so.FindProperty("displayNameTa").stringValue = nameTa;
            so.FindProperty("occupation").enumValueIndex = (int)occupation;
            so.FindProperty("profession").stringValue = professionEn;
            so.FindProperty("profileDescription").stringValue = profileDescription;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Add basic dialogue node
            var nodes = so.FindProperty("dialogueNodes");
            nodes.ClearArray();
            nodes.arraySize = 1;
            var node = nodes.GetArrayElementAtIndex(0);
            node.FindPropertyRelative("nodeIndex").intValue = 0;
            node.FindPropertyRelative("speakerTextEn").stringValue = greetingEn;
            node.FindPropertyRelative("speakerTextTa").stringValue = greetingTa;
            var choices = node.FindPropertyRelative("choices");
            choices.ClearArray();
            choices.arraySize = 1;
            var choice = choices.GetArrayElementAtIndex(0);
            choice.FindPropertyRelative("choiceTextEn").stringValue = "Thank you.";
            choice.FindPropertyRelative("choiceTextTa").stringValue = "à®¨à®©à¯à®±à®¿.";
            choice.FindPropertyRelative("nextNodeIndex").intValue = -1;
            choice.FindPropertyRelative("requiredClueId").stringValue = string.Empty;
            choice.FindPropertyRelative("revealClueId").stringValue = string.Empty;
            choice.FindPropertyRelative("questTriggerId").stringValue = string.Empty;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(npc);
            Debug.Log($"[AssembleAllRegions] SetupNPC: {nameEn} ({nameTa}) at {location} with dialogue and navigation");
        }

        /// <summary>
        /// Removes NavMeshAgent and other runtime components that would conflict with the
        /// NPC system. NPCNavigationController creates its own agent at runtime.
        /// </summary>
        private static void StripRuntimeComponents(GameObject root)
        {
            var agents = root.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true);
            for (int i = 0; i < agents.Length; i++)
            {
                if (agents[i] != null) UnityEngine.Object.DestroyImmediate(agents[i]);
            }

            var behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = behaviours.Length - 1; i >= 0; i--)
            {
                var mb = behaviours[i];
                if (mb == null) continue;
                if (mb is NPCCharacter) continue;

                string typeName = mb.GetType().Name;
                if (typeName.Contains("Spawner") || typeName.Contains("Manager") ||
                    typeName.Contains("Runtime") || typeName.Contains("Benchmark") ||
                    typeName.Contains("SmokeTest") || typeName.Contains("Diagnostics") ||
                    typeName.Contains("Controller") || typeName.Contains("Zone"))
                {
                    UnityEngine.Object.DestroyImmediate(mb);
                }
            }
        }

        internal static GameObject InstantiateModel(string assetPath, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            // Legacy character GLBs are audited placeholders; route people to the authored
            // STEP 29 prefabs. Prefab roots sit at the ground (feet at y=0), so the legacy spawn
            // position keeps feet on the surface the old posture was tuned against.
            string characterPrefabPath = CharacterPrefabCatalog.ResolveCharacter(assetPath);
            if (characterPrefabPath != null)
            {
                var characterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(characterPrefabPath);
                if (characterPrefab == null)
                {
                    Debug.LogWarning($"[AssembleAllRegions] Character prefab missing at: {characterPrefabPath} (resolved from {assetPath})");
                    return null;
                }
                var character = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab, parent);
                character.transform.localPosition = localPos;
                character.transform.localRotation = localRot;
                character.transform.localScale = localScale;
                return character;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[AssembleAllRegions] Model asset missing at: {assetPath}");
                return null;
            }

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            inst.transform.localScale = localScale;
            return inst;
        }

        internal static Light SetupSun(Color color, float intensity, Quaternion rotation)
        {
            var sunObj = new GameObject("Directional Light");
            var sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = color;
            sun.intensity = intensity;
            sun.shadows = LightShadows.Soft;
            sunObj.transform.rotation = rotation;
            return sun;
        }

        private static void BuildMaduraiScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string path = $"{SceneFolderPath}/09_Madurai_Meenakshi.unity";

            SetupSun(new Color(1.0f, 0.95f, 0.88f), 1.2f, Quaternion.Euler(50f, -30f, 0f));
            SetupCommonManagers("madurai_meenakshi", "Madurai Cultural Sanctuary", "à®®à®¤à¯à®°à¯ˆ à®ªà®£à¯à®ªà®¾à®Ÿà¯à®Ÿà¯ à®šà®°à®£à®¾à®²à®¯à®®à¯");
            SetupPlayerAndCamera(new Vector3(0f, 0.5f, 0f));
            SetupHUD("Madurai Meenakshi", "à®®à®¤à¯à®°à¯ˆ à®ªà®£à¯à®ªà®¾à®Ÿà¯à®Ÿà¯ à®šà®°à®£à®¾à®²à®¯à®®à¯");

            var envRoot = new GameObject("--- MADURAI_ENVIRONMENT ---");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Temple_Courtyard_Stone";
            ground.transform.SetParent(envRoot.transform, false);
            ground.transform.position = new Vector3(0f, -0.1f, 0f);
            ground.transform.localScale = new Vector3(80f, 0.2f, 80f);

            EditorSceneManager.SaveScene(scene, path);
        }

        private static void BuildKanyakumariScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string path = $"{SceneFolderPath}/10_Kanyakumari_Cape.unity";

            SetupSun(new Color(1.0f, 0.92f, 0.82f), 1.25f, Quaternion.Euler(35f, 45f, 0f));
            SetupCommonManagers("kanyakumari_cape", "Kanyakumari Oceans Confluence", "à®•à®©à¯à®©à®¿à®¯à®¾à®•à¯à®®à®°à®¿ à®®à¯à®•à¯à®•à®Ÿà®²à¯ à®šà®™à¯à®•à®®à®®à¯");
            SetupPlayerAndCamera(new Vector3(0f, 0.5f, 0f));
            SetupHUD("Kanyakumari Cape", "à®•à®©à¯à®©à®¿à®¯à®¾à®•à¯à®®à®°à®¿ à®®à¯à®•à¯à®•à®Ÿà®²à¯ à®šà®™à¯à®•à®®à®®à¯");

            var envRoot = new GameObject("--- KANYAKUMARI_ENVIRONMENT ---");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Coastal_Confluence_Rock";
            ground.transform.SetParent(envRoot.transform, false);
            ground.transform.position = new Vector3(0f, -0.1f, 0f);
            ground.transform.localScale = new Vector3(80f, 0.2f, 80f);

            EditorSceneManager.SaveScene(scene, path);
        }

        private static void BuildAgasthyamalaiScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string path = $"{SceneFolderPath}/11_Agasthyamalai_Wilds.unity";

            SetupSun(new Color(0.88f, 0.94f, 1.0f), 1.1f, Quaternion.Euler(40f, -15f, 0f));
            SetupCommonManagers("agasthyamalai_wilds", "Agasthyamalai Sacred Biosphere", "à®…à®•à®¤à¯à®¤à®¿à®¯à®®à®²à¯ˆ à®ªà¯à®©à®¿à®¤ à®‰à®¯à®¿à®°à¯à®•à¯à®•à¯‹à®³à®®à¯");
            SetupPlayerAndCamera(new Vector3(0f, 0.5f, 0f));
            SetupHUD("Agasthyamalai Wilds", "à®…à®•à®¤à¯à®¤à®¿à®¯à®®à®²à¯ˆ à®ªà¯à®©à®¿à®¤ à®‰à®¯à®¿à®°à¯à®•à¯à®•à¯‹à®³à®®à¯");

            var envRoot = new GameObject("--- AGASTHYAMALAI_ENVIRONMENT ---");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Medicinal_Montane_Ridge";
            ground.transform.SetParent(envRoot.transform, false);
            ground.transform.position = new Vector3(0f, -0.1f, 0f);
            ground.transform.localScale = new Vector3(80f, 0.2f, 80f);

            EditorSceneManager.SaveScene(scene, path);
        }
    }
}