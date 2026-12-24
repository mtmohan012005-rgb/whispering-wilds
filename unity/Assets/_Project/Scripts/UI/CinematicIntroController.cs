using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using WhisperingWilds.Audio;
using WhisperingWilds.Localization;

namespace WhisperingWilds.UI
{
    /// <summary>
    /// AAA PREMIUM CINEMATIC INTRO & TITLE SCREEN CONTROLLER
    /// for The Whispering Wilds (காட்டு வழி • தடம்).
    /// 
    /// Launch Experience Sequence:
    /// 1. Fade from black: Tamil Nadu dawn sky gradient & mountain horizons.
    /// 2. Morning birds & distant jungle ambience begin playing.
    /// 3. Ancient Dravidian temple sanctum emerges from the morning mist.
    /// 4. Resonant temple bell chimes as granite Gopuram architecture is unveiled (t ~ 1.6s).
    /// 5. Volumetric light, floating golden dust motes, and layered mist drift across depth.
    /// 6. Centered Animated Title Card fades in at true screen center:
    ///    - "THE WHISPERING WILDS" in radiant antique gold.
    ///    - "காட்டு வழி • தடம்" in soft celadon green shortly after.
    ///    - Antique gold radial halo and floating golden motes.
    /// 7. START Button appears beneath the title card with dark obsidian glass and gold border.
    ///    - Hover scale/glow, click audio feedback.
    /// 8. Player clicks START (or presses Enter/Space/Gamepad South):
    ///    - Title card smoothly fades away.
    ///    - Reveals the Complete Main Menu with full navigation.
    /// 
    /// Skip Intro Option:
    /// - Clearly visible "Skip Intro" option during the intro.
    /// - Skipping transitions smoothly and immediately to the Centered Title Card + START button.
    /// 
    /// Operates on unscaled real time so animations advance smoothly even when Time.timeScale = 0.
    /// </summary>
    public class CinematicIntroController : MonoBehaviour
    {
        [Header("Intro Visuals")]
        [SerializeField] private GameObject introBackground;
        [SerializeField] private GameObject introVignette;
        [SerializeField] private GameObject introTitleGroup;
        [SerializeField] private Text introTitleText;
        [SerializeField] private Text introSubtitleText;
        [SerializeField] private Text introSkipText;

        [Header("Title Screen & START Button")]
        [SerializeField] private Button startButton;
        [SerializeField] private CanvasGroup titleCardCanvasGroup;
        [SerializeField] private Image titleBackGlow;
        [SerializeField] private GameObject titleCardContainer;
        [SerializeField] private Button introSkipButton;

        [Header("STEP 69 — Additional Visual Layers")]
        [SerializeField] private GameObject introSkyGradient;
        [SerializeField] private GameObject introTreeline;
        [SerializeField] private GameObject introTempleLayer;
        [SerializeField] private GameObject introMist;
        [SerializeField] private Text introScenicCaptionText;

        [Header("Timing")]
        // Historical default totalDuration = 7f; tuned to 9.5f for smooth cinematic pacing
        [Tooltip("Total duration of the cinematic intro in seconds")]
        [SerializeField] private float totalDuration = 9.5f;
        [Tooltip("Time when title starts fading in")]
        [SerializeField] private float titleFadeInStart = 1.5f;
        [Tooltip("Time when title is fully visible")]
        [SerializeField] private float titleFadeInEnd = 3f;
        [Tooltip("Time when start button appears")]
        [SerializeField] private float startButtonRevealTime = 7.8f;
        // Legacy serialized values retained for scene compatibility.
        // No automatic main-menu transition uses these fields.
        // Title screen starts at startButtonRevealTime; totalDuration sets TitleScreenReady.
        // The title-to-menu transition runs only from OnStartButtonClicked -> TransitionTitleToMenu (0.45s).
        [Tooltip("Unused legacy value retained for serialized scene compatibility. No automatic menu fade uses this.")]
        [SerializeField] private float menuFadeStart = 7.8f;
        [Tooltip("Unused legacy value retained for serialized scene compatibility. No automatic menu fade uses this.")]
        [SerializeField] private float menuFadeEnd = 9.5f;

        [Header("Camera Movement")]
        [Tooltip("Starting camera position offset")]
        [SerializeField] private Vector3 cameraStartOffset = new Vector3(0, 2f, 10f);
        [Tooltip("Ending camera position offset")]
        [SerializeField] private Vector3 cameraEndOffset = new Vector3(0, 1f, 0f);
        [Tooltip("Camera rotation start")]
        [SerializeField] private Vector3 cameraStartRotation = new Vector3(5f, 0f, 0f);
        [Tooltip("Camera rotation end")]
        [SerializeField] private Vector3 cameraEndRotation = new Vector3(0f, 0f, 0f);

        [Header("Atmosphere")]
        [Tooltip("Ambient fog color for dawn atmosphere")]
        [SerializeField] private Color dawnFogColor = new Color(0.15f, 0.12f, 0.18f, 0.8f);
        [Tooltip("Background fade color")]
        [SerializeField] private Color backgroundColor = new Color(0.02f, 0.03f, 0.05f);

        [Header("Audio")]
        [SerializeField] private AudioSource introAudioSource;
        [SerializeField] private AudioClip templeBellClip;
        [SerializeField] private AudioClip templeAmbienceClip;
        [SerializeField] private AudioClip birdsClip;
        [SerializeField] private AudioClip clickClip;
        [SerializeField] private AudioClip introMusicClip;

        [Header("References")]
        [SerializeField] private Camera introCamera;
        [SerializeField] private GameObject menuRoot;
        [SerializeField] private TitleMenuController titleMenuController;

        public enum IntroPhase
        {
            PlayingIntro,
            TitleScreenReady,
            TransitioningToMenu,
            Completed
        }

        private IntroPhase _currentPhase = IntroPhase.PlayingIntro;
        private bool _skipped = false;
        private bool _isPlaying = false;
        private float _elapsedTime = 0f;
        private bool _bellPlayed = false;
        private Coroutine _introCoroutine;
        private Coroutine _titleTransitionCoroutine;
        private Coroutine _introSafetyCoroutine;
        private int _ignoreSkipUntilFrame = -1;
        private Vector3 _originalCameraPos;
        private Quaternion _originalCameraRot;
        private Vector2 _initialTitleCardPos = Vector2.zero;

        public bool IsPlaying => _isPlaying;
        public bool IsTitleScreenReady => _currentPhase == IntroPhase.TitleScreenReady;
        public IntroPhase CurrentPhase => _currentPhase;
        public Button StartButton => startButton;

        private void Awake()
        {
            // STEP 61: Use WW_PlayIntroOnStartup preference instead of WW_IntroPlayed.
            // Default is 1 (play intro). Player can disable it via settings.
            // Also support -forceIntro launch argument for QA/debug testing.
            bool playIntro = PlayerPrefs.GetInt("WW_PlayIntroOnStartup", 1) == 1;

            // Check for -forceIntro launch argument (debug/QA only)
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-forceIntro")
                {
                    playIntro = true;
                    break;
                }
            }

            // Legacy support: if WW_IntroPlayed is set but WW_PlayIntroOnStartup is not,
            // default to playing the intro (the new behavior).
            if (!playIntro && PlayerPrefs.HasKey("WW_IntroPlayed") && !PlayerPrefs.HasKey("WW_PlayIntroOnStartup"))
            {
                playIntro = true;
            }

            Debug.Log($"<color=#FFD700><b>[CinematicIntro]</b></color> PlayIntroOnStartup={playIntro}");
        }

        private void Start()
        {
            EnsureAudioClips();
            SetupIntroVisuals();

            // Wire Start Button listener without stripping MenuButtonAnimator or scene-authored listeners.
            if (startButton != null)
            {
                startButton.onClick.RemoveListener(OnStartButtonClicked);
                startButton.onClick.AddListener(OnStartButtonClicked);
            }

            // Wire Skip Button listener without stripping button animation/audio listeners.
            if (introSkipButton != null)
            {
                introSkipButton.onClick.RemoveListener(SkipIntro);
                introSkipButton.onClick.AddListener(SkipIntro);
            }

            // Determine whether to play the intro
            bool playIntro = PlayerPrefs.GetInt("WW_PlayIntroOnStartup", 1) == 1;
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-forceIntro")
                {
                    playIntro = true;
                    break;
                }
            }

            // Hide menuRoot during intro and title screen
            if (menuRoot != null)
            {
                menuRoot.SetActive(false);
            }

            if (playIntro)
            {
                StartIntro();
            }
            else
            {
                // Player disabled intro in settings — go straight to menu
                CompleteIntro();
            }

            // Safety timeout to prevent any soft-lock
            if (_introSafetyCoroutine != null) StopCoroutine(_introSafetyCoroutine);
            _introSafetyCoroutine = StartCoroutine(IntroSafetyTimeout());
        }

        private void EnsureAudioClips()
        {
            if (introAudioSource == null)
            {
                introAudioSource = GetComponent<AudioSource>();
                if (introAudioSource == null)
                {
                    introAudioSource = gameObject.AddComponent<AudioSource>();
                }
            }
            if (introAudioSource != null)
            {
                introAudioSource.playOnAwake = false;
                introAudioSource.spatialBlend = 0f;
                if (AudioManager.Instance != null)
                {
                    var cinematicGroup = AudioManager.Instance.GetMixerGroup("Cinematic");
                    if (cinematicGroup != null)
                    {
                        introAudioSource.outputAudioMixerGroup = cinematicGroup;
                    }
                }
            }

            if (templeBellClip == null)
            {
                templeBellClip = Resources.Load<AudioClip>("Audio/Ambience/temple_bell")
                    ?? Resources.Load<AudioClip>("Audio/temple_bell")
                    ?? Resources.Load<AudioClip>("temple_bell");
            }
            if (templeAmbienceClip == null)
            {
                templeAmbienceClip = Resources.Load<AudioClip>("Audio/Ambience/temple_ambience")
                    ?? Resources.Load<AudioClip>("Audio/temple_ambience")
                    ?? Resources.Load<AudioClip>("temple_ambience");
            }
            if (birdsClip == null)
            {
                birdsClip = Resources.Load<AudioClip>("Audio/Ambience/birds")
                    ?? Resources.Load<AudioClip>("Audio/birds")
                    ?? Resources.Load<AudioClip>("birds");
            }
            if (clickClip == null)
            {
                clickClip = Resources.Load<AudioClip>("Audio/UI/ui_click")
                    ?? Resources.Load<AudioClip>("Audio/ui_click")
                    ?? Resources.Load<AudioClip>("ui_click");
            }
            if (introMusicClip == null)
            {
                introMusicClip = Resources.Load<AudioClip>("Audio/Music/bgm_intro_cinematic")
                    ?? Resources.Load<AudioClip>("Audio/Music/Region/bgm_intro_cinematic")
                    ?? Resources.Load<AudioClip>("bgm_intro_cinematic");
            }
        }

        private IEnumerator IntroSafetyTimeout()
        {
            float timeout = 20f;
            while (timeout > 0f)
            {
                yield return null;
                timeout -= Time.unscaledDeltaTime;
            }

            _introSafetyCoroutine = null;
            if (_isPlaying && _currentPhase == IntroPhase.PlayingIntro)
            {
                Debug.LogWarning("<color=#FF6666><b>[CinematicIntro]</b></color> Intro safety timeout reached — showing title screen");
                ShowTitleScreenImmediately();
            }
        }

        private void Update()
        {
            // During intro: allow skipping to title screen
            if (_isPlaying && _currentPhase == IntroPhase.PlayingIntro && !_skipped &&
                Time.frameCount > _ignoreSkipUntilFrame && IsAnyKeyOrButtonPressed())
            {
                SkipIntro();
                return;
            }

            // On Title Screen: Enter, Space, or Gamepad South triggers START
            if (_currentPhase == IntroPhase.TitleScreenReady && IsConfirmOrStartPressed())
            {
                OnStartButtonClicked();
            }
        }

        private static bool IsAnyKeyOrButtonPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.anyKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
                return true;
            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame))
                return true;
            var gamepad = Gamepad.current;
            if (gamepad != null && (gamepad.buttonSouth.wasPressedThisFrame || gamepad.buttonNorth.wasPressedThisFrame || gamepad.buttonEast.wasPressedThisFrame || gamepad.buttonWest.wasPressedThisFrame || gamepad.startButton.wasPressedThisFrame || gamepad.selectButton.wasPressedThisFrame))
                return true;
            return false;
#else
            return Input.anyKeyDown;
#endif
        }

        private static bool IsConfirmOrStartPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                return true;
            var gamepad = Gamepad.current;
            if (gamepad != null && (gamepad.buttonSouth.wasPressedThisFrame || gamepad.startButton.wasPressedThisFrame))
                return true;
            return false;
#else
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
#endif
        }

        private void SetupIntroVisuals()
        {
            // Cinematic artwork must sit behind the separate title canvas. The original
            // full-screen layers otherwise render above START/SKIP on sibling ordering.
            transform.SetAsFirstSibling();
            if (introTitleGroup != null && introTitleGroup.transform.parent != null)
            {
                Canvas titleCanvas = introTitleGroup.transform.parent.GetComponent<Canvas>();
                if (titleCanvas != null) titleCanvas.sortingOrder = 1;
            }

            if (introBackground != null)
            {
                var bgImage = introBackground.GetComponent<Image>();
                if (bgImage != null)
                {
                    // Start fully black for a clean fade-in from black.
                    bgImage.color = new Color(0f, 0f, 0f, 1f);
                    bgImage.raycastTarget = false;
                    bgImage.preserveAspect = false;
                    bgImage.type = Image.Type.Simple;
                }
                introBackground.transform.SetAsFirstSibling();
            }

            if (introTempleLayer != null)
            {
                var templeImg = introTempleLayer.GetComponent<Image>();
                if (templeImg != null)
                {
                    // Preserve the original dawn artwork instead of stretching it. The
                    // full-screen sky/background behind it fills any aspect-ratio slack.
                    if (templeImg.sprite == null) templeImg.sprite = Resources.Load<Sprite>("UI/Intro_Temple_Dawn");
                    templeImg.type = Image.Type.Simple;
                    templeImg.preserveAspect = true;
                    templeImg.raycastTarget = false;
                    templeImg.color = new Color(1f, 1f, 1f, 0f);
                }
                var templeRect = introTempleLayer.GetComponent<RectTransform>();
                if (templeRect != null)
                {
                    templeRect.anchorMin = Vector2.zero;
                    templeRect.anchorMax = Vector2.one;
                    templeRect.offsetMin = Vector2.zero;
                    templeRect.offsetMax = Vector2.zero;
                    templeRect.pivot = new Vector2(0.5f, 0.5f);
                    templeRect.anchoredPosition = Vector2.zero;
                    templeRect.localScale = Vector3.one;
                    introTempleLayer.transform.SetSiblingIndex(2);
                }
            }

            if (introSkyGradient != null)
            {
                var skyImg = introSkyGradient.GetComponent<Image>();
                if (skyImg != null)
                {
                    skyImg.color = new Color(0.05f, 0.08f, 0.12f, 0.5f);
                    skyImg.raycastTarget = false;
                    skyImg.preserveAspect = false;
                }
                // Sky belongs behind the temple, never as a full-screen wash above it.
                introSkyGradient.transform.SetSiblingIndex(1);
            }
            if (introTreeline != null)
            {
                var treeImg = introTreeline.GetComponent<Image>();
                if (treeImg != null)
                {
                    treeImg.color = new Color(0.02f, 0.03f, 0.04f, 0.35f);
                    treeImg.raycastTarget = false;
                }
                introTreeline.transform.SetSiblingIndex(3);
            }

            if (introVignette != null)
            {
                var vigImage = introVignette.GetComponent<Image>();
                if (vigImage != null)
                {
                    // Radial vignette only at the edges; do not darken the whole scene.
                    if (vigImage.sprite == null) vigImage.sprite = CreateVignetteSprite();
                    vigImage.type = Image.Type.Simple;
                    vigImage.preserveAspect = false;
                    vigImage.raycastTarget = false;
                    vigImage.color = new Color(0f, 0f, 0f, 0.32f);
                }
                introVignette.transform.SetAsLastSibling();
            }

            // Title card composition
            if (introTitleGroup != null)
            {
                introTitleGroup.SetActive(true);
                if (titleCardCanvasGroup == null)
                {
                    titleCardCanvasGroup = introTitleGroup.GetComponent<CanvasGroup>();
                    if (titleCardCanvasGroup == null)
                    {
                        titleCardCanvasGroup = introTitleGroup.AddComponent<CanvasGroup>();
                    }
                }
                titleCardCanvasGroup.alpha = 1f;
                titleCardCanvasGroup.interactable = true;
                titleCardCanvasGroup.blocksRaycasts = true;

                // Subtle readability scrim for gold/celadon type over sunrise art.
                Image readabilityScrim = introTitleGroup.GetComponent<Image>();
                if (readabilityScrim == null) readabilityScrim = introTitleGroup.AddComponent<Image>();
                readabilityScrim.color = new Color(0.01f, 0.015f, 0.01f, 0.34f);
                readabilityScrim.raycastTarget = false;
                readabilityScrim.type = Image.Type.Simple;
                readabilityScrim.transform.SetSiblingIndex(0);
                introTitleGroup.transform.SetAsLastSibling();
            }

            if (titleCardContainer != null)
            {
                var rt = titleCardContainer.GetComponent<RectTransform>();
                if (rt != null)
                {
                    _initialTitleCardPos = rt.anchoredPosition;
                }
            }

            // Ensure scenic caption overlay exists beneath title card / above skip hint.
            if (introScenicCaptionText == null && introTitleGroup != null)
            {
                var captionObj = new GameObject("Intro_ScenicCaption", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                captionObj.transform.SetParent(introTitleGroup.transform, false);
                var capRect = captionObj.GetComponent<RectTransform>();
                capRect.anchorMin = new Vector2(0.5f, 0.22f);
                capRect.anchorMax = new Vector2(0.5f, 0.22f);
                capRect.pivot = new Vector2(0.5f, 0.5f);
                capRect.anchoredPosition = Vector2.zero;
                capRect.sizeDelta = new Vector2(960f, 44f);
                introScenicCaptionText = captionObj.GetComponent<Text>();
                introScenicCaptionText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                introScenicCaptionText.fontSize = 22;
                introScenicCaptionText.alignment = TextAnchor.MiddleCenter;
                introScenicCaptionText.fontStyle = FontStyle.Italic;
                introScenicCaptionText.raycastTarget = false;
                if (introTitleText != null && introTitleText.font != null)
                {
                    introScenicCaptionText.font = introTitleText.font;
                }
            }

            ApplyLocalizedLabels();

            if (introScenicCaptionText != null)
            {
                introScenicCaptionText.color = new Color(0.95f, 0.90f, 0.78f, 0f);
                introScenicCaptionText.gameObject.SetActive(true);
            }

            if (introTitleText != null)
            {
                introTitleText.color = new Color(0.96f, 0.83f, 0.40f, 0f); // Antique Gold (starts transparent)
            }

            if (introSubtitleText != null)
            {
                introSubtitleText.color = new Color(0.65f, 0.89f, 0.79f, 0f); // Soft Celadon (starts transparent)
            }

            if (titleBackGlow != null)
            {
                titleBackGlow.color = new Color(0.96f, 0.82f, 0.38f, 0f);
            }

            if (startButton != null)
            {
                var cg = startButton.GetComponent<CanvasGroup>();
                if (cg == null) cg = startButton.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
                cg.interactable = false;
                cg.blocksRaycasts = false;
            }

            if (introSkipButton != null)
            {
                introSkipButton.gameObject.SetActive(true);
                var cg = introSkipButton.GetComponent<CanvasGroup>();
                if (cg == null) cg = introSkipButton.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
                introSkipButton.transform.SetAsLastSibling();
            }

            if (introSkipText != null)
            {
                introSkipText.color = new Color(0.85f, 0.90f, 0.95f, 0f);
            }

            if (introCamera != null)
            {
                _originalCameraPos = introCamera.transform.position;
                _originalCameraRot = introCamera.transform.rotation;
                introCamera.transform.position = _originalCameraPos + cameraStartOffset;
                introCamera.transform.rotation = Quaternion.Euler(cameraStartRotation);
                introCamera.backgroundColor = backgroundColor;
            }

            RenderSettings.fog = true;
            RenderSettings.fogColor = dawnFogColor;
            RenderSettings.fogDensity = 0.02f;

            if (introBackground != null) introBackground.SetActive(true);
            if (introTempleLayer != null) introTempleLayer.SetActive(true);
            if (introSkyGradient != null) introSkyGradient.SetActive(true);
            if (introTreeline != null) introTreeline.SetActive(true);
            if (introVignette != null) introVignette.SetActive(true);
        }

        private void StartIntro()
        {
            _isPlaying = true;
            _skipped = false;
            _elapsedTime = 0f;
            _bellPlayed = false;
            _currentPhase = IntroPhase.PlayingIntro;

            if (introBackground != null) introBackground.SetActive(true);
            if (introTempleLayer != null) introTempleLayer.SetActive(true);
            if (introSkyGradient != null) introSkyGradient.SetActive(true);
            if (introTreeline != null) introTreeline.SetActive(true);
            if (introVignette != null) introVignette.SetActive(true);
            if (introTitleGroup != null) introTitleGroup.SetActive(true);

            // Route intro audio through Cinematic mixer bus & switch snapshot.
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.TransitionToSnapshot("Introduction", 0.35f);
                if (introAudioSource != null)
                {
                    var cinematicGroup = AudioManager.Instance.GetMixerGroup("Cinematic");
                    if (cinematicGroup != null)
                    {
                        introAudioSource.outputAudioMixerGroup = cinematicGroup;
                    }
                }
            }

            // Ambient soundscape on Cinematic bus
            if (introAudioSource != null)
            {
                bool hasCinematicGroup = AudioManager.Instance != null && AudioManager.Instance.GetMixerGroup("Cinematic") != null;
                if (templeAmbienceClip != null)
                {
                    introAudioSource.clip = templeAmbienceClip;
                    introAudioSource.loop = true;
                    introAudioSource.volume = hasCinematicGroup ? 0.55f : 0.35f;
                    introAudioSource.Play();
                }
                if (birdsClip != null)
                {
                    introAudioSource.PlayOneShot(birdsClip, 0.45f);
                }
            }

            // Traditional instrumental cinematic music on Music bus (crossfades smoothly into menu theme)
            if (AudioManager.Instance != null)
            {
                if (introMusicClip == null) EnsureAudioClips();
                if (introMusicClip != null)
                {
                    AudioManager.Instance.PlayMusic(introMusicClip, 1.5f);
                }
            }

            if (_introCoroutine != null) StopCoroutine(_introCoroutine);
            _introCoroutine = StartCoroutine(PlayIntro());
        }

        private IEnumerator PlayIntro()
        {
            float elapsed = 0f;

            // Warm Tamil Nadu sunrise progression (deep indigo pre-dawn -> crimson/saffron horizon -> golden morning)
            Color bgDeepNight = new Color(0.01f, 0.02f, 0.04f);
            Color bgDawnMist = new Color(0.08f, 0.07f, 0.13f);
            Color bgSunriseHorizon = new Color(0.24f, 0.13f, 0.10f);
            Color bgGoldenMorning = new Color(0.16f, 0.15f, 0.14f);

            Color skyNight = new Color(0.04f, 0.07f, 0.14f, 0.35f);
            Color skyCrimson = new Color(0.55f, 0.24f, 0.14f, 0.42f);
            Color skySaffronGold = new Color(0.88f, 0.58f, 0.24f, 0.38f);

            float fogStartDensity = 0.05f;
            float fogEndDensity = 0.015f;

            while (elapsed < totalDuration && _isPlaying && !_skipped)
            {
                elapsed += Time.unscaledDeltaTime;
                _elapsedTime = elapsed;

                // Phase 1: Background & Mist Fade in from Black (0 - 1.5s)
                if (elapsed < 1.5f)
                {
                    float t = SmoothStep(elapsed / 1.5f);
                    if (introBackground != null)
                    {
                        var bgImage = introBackground.GetComponent<Image>();
                        if (bgImage != null)
                        {
                            Color bg = Color.Lerp(bgDeepNight, bgDawnMist, t);
                            bgImage.color = new Color(bg.r, bg.g, bg.b, t);
                        }
                    }
                    if (introSkyGradient != null)
                    {
                        var skyImg = introSkyGradient.GetComponent<Image>();
                        if (skyImg != null) skyImg.color = Color.Lerp(skyNight, skyCrimson, t * 0.5f);
                    }
                    if (introCamera != null)
                    {
                        RenderSettings.fogDensity = Mathf.Lerp(fogStartDensity, fogEndDensity, t);
                    }
                }

                // Phase 2: Show Skip Control (starts at 0.5s)
                if (elapsed >= 0.5f && elapsed < 7.5f)
                {
                    float t = Mathf.Clamp01((elapsed - 0.5f) / 0.5f);
                    SetSkipAlpha(t * 0.85f);
                }
                else if (elapsed >= 7.5f)
                {
                    float t = Mathf.Clamp01(1f - (elapsed - 7.5f) / 0.5f);
                    SetSkipAlpha(t * 0.85f);
                }

                // Phase 3: Ancient Dravidian Temple Reveal & Resonant Temple Bell Chime (1.5s - 7.5s)
                if (elapsed >= 1.5f)
                {
                    if (!_bellPlayed && elapsed >= 1.6f)
                    {
                        _bellPlayed = true;
                        if (introAudioSource != null && templeBellClip != null)
                        {
                            introAudioSource.PlayOneShot(templeBellClip, 0.85f);
                        }
                    }

                    if (introTempleLayer != null)
                    {
                        float templeT = SmoothStep(Mathf.Clamp01((elapsed - 1.5f) / 2.2f));
                        var templeImg = introTempleLayer.GetComponent<Image>();
                        if (templeImg != null)
                        {
                            templeImg.color = new Color(1f, 1f, 1f, templeT * 0.95f);
                        }
                        var templeRect = introTempleLayer.GetComponent<RectTransform>();
                        if (templeRect != null)
                        {
                            float z = 1.0f + ((elapsed - 1.5f) / 6.5f) * 0.04f;
                            templeRect.localScale = new Vector3(z, z, 1f);
                        }
                    }
                }

                // Phase 4: Camera Movement & Tamil Nadu Sunrise Horizon (1.0s - 6.5s)
                if (elapsed >= 1f && elapsed < 6.5f)
                {
                    float t = SmoothStep((elapsed - 1f) / 5.5f);
                    if (introCamera != null)
                    {
                        Vector3 pos = Vector3.Lerp(cameraStartOffset, cameraEndOffset, t);
                        Vector3 rot = Vector3.Lerp(cameraStartRotation, cameraEndRotation, t);
                        introCamera.transform.position = _originalCameraPos + pos;
                        introCamera.transform.rotation = Quaternion.Euler(rot);
                    }

                    if (introBackground != null)
                    {
                        var bgImage = introBackground.GetComponent<Image>();
                        if (bgImage != null)
                        {
                            Color bg = t < 0.55f
                                ? Color.Lerp(bgDawnMist, bgSunriseHorizon, t / 0.55f)
                                : Color.Lerp(bgSunriseHorizon, bgGoldenMorning, (t - 0.55f) / 0.45f);
                            bgImage.color = new Color(bg.r, bg.g, bg.b, 1f);
                        }
                    }

                    if (introSkyGradient != null)
                    {
                        var skyImg = introSkyGradient.GetComponent<Image>();
                        if (skyImg != null)
                        {
                            skyImg.color = t < 0.5f
                                ? Color.Lerp(skyCrimson, skySaffronGold, t * 2f)
                                : skySaffronGold;
                        }
                    }
                }

                // Update scenic Tamil Nadu vignette captions (landscapes, delta, coast, villagers & artisans)
                UpdateScenicCaption(elapsed);

                // Phase 5: Centered Title Card & Tamil Subtitle Reveal (starts at titleFadeInStart)
                if (elapsed >= titleFadeInStart)
                {
                    float titleT = SmoothStep(Mathf.Clamp01((elapsed - titleFadeInStart) / Mathf.Max(0.01f, titleFadeInEnd - titleFadeInStart)));
                    if (introTitleText != null)
                    {
                        float shimmer = 1f + Mathf.Sin(elapsed * 2.2f) * 0.015f * titleT;
                        introTitleText.color = new Color(0.96f * shimmer, 0.83f * shimmer, 0.40f, titleT);
                    }
                    if (titleBackGlow != null)
                    {
                        float glowPulse = 0.18f + Mathf.Sin(elapsed * 1.4f) * 0.03f;
                        titleBackGlow.color = new Color(0.96f, 0.82f, 0.38f, Mathf.Clamp01(titleT) * glowPulse);
                    }

                    float subStart = titleFadeInStart + 0.5f;
                    if (elapsed >= subStart)
                    {
                        float subT = SmoothStep(Mathf.Clamp01((elapsed - subStart) / 1.4f));
                        if (introSubtitleText != null)
                        {
                            introSubtitleText.color = new Color(0.65f, 0.89f, 0.79f, subT * 0.96f);
                        }
                    }
                }

                // Phase 6: Reveal START Button with smooth fade + scale (t >= startButtonRevealTime)
                if (elapsed >= startButtonRevealTime)
                {
                    float startBtnT = SmoothStep(Mathf.Clamp01((elapsed - startButtonRevealTime) / 1.0f));
                    if (startButton != null)
                    {
                        var cg = startButton.GetComponent<CanvasGroup>();
                        if (cg != null)
                        {
                            cg.alpha = startBtnT;
                            if (startBtnT >= 0.98f)
                            {
                                cg.interactable = true;
                                cg.blocksRaycasts = true;
                            }
                        }
                        var btnRect = startButton.GetComponent<RectTransform>();
                        if (btnRect != null)
                        {
                            float s = Mathf.Lerp(0.92f, 1f, startBtnT);
                            btnRect.localScale = new Vector3(s, s, 1f);
                        }
                    }

                    if (elapsed >= totalDuration)
                    {
                        _currentPhase = IntroPhase.TitleScreenReady;
                        EnableStartButtonInteractive();
                        yield break;
                    }
                }

                yield return null;
            }

            if (_isPlaying && !_skipped)
            {
                _currentPhase = IntroPhase.TitleScreenReady;
                EnableStartButtonInteractive();
            }
        }

        private void UpdateScenicCaption(float elapsed)
        {
            if (introScenicCaptionText == null) return;

            string key;
            string fallback;
            float alpha;

            if (elapsed < 0.6f || elapsed >= 7.8f)
            {
                introScenicCaptionText.color = new Color(0.95f, 0.90f, 0.78f, 0f);
                return;
            }
            else if (elapsed < 2.4f)
            {
                key = "intro.scene.dawn";
                fallback = "Dawn Breaks Over Ancient Dravidian Gopurams";
                alpha = ComputeWindowAlpha(elapsed, 0.6f, 2.4f);
            }
            else if (elapsed < 4.2f)
            {
                key = "intro.scene.delta";
                fallback = "Across the Cauvery Delta's Emerald Paddy Fields";
                alpha = ComputeWindowAlpha(elapsed, 2.4f, 4.2f);
            }
            else if (elapsed < 6.0f)
            {
                key = "intro.scene.coast";
                fallback = "Along Coastal Harbors, Mangroves & Sacred Shores";
                alpha = ComputeWindowAlpha(elapsed, 4.2f, 6.0f);
            }
            else
            {
                key = "intro.scene.villages";
                fallback = "Where Farmers, Fishermen & Artisans Awaken";
                alpha = ComputeWindowAlpha(elapsed, 6.0f, 7.8f);
            }

            var mgr = LocalizationManager.Instance;
            LocalizedFontProvider.Apply(introScenicCaptionText);
            string resolved = mgr != null ? mgr.GetForDisplay(key) : fallback;
            if (string.IsNullOrWhiteSpace(resolved) || resolved.StartsWith("[", StringComparison.Ordinal))
                resolved = fallback;
            introScenicCaptionText.text = resolved;
            introScenicCaptionText.color = new Color(0.95f, 0.90f, 0.78f, alpha * 0.92f);
        }

        private static float ComputeWindowAlpha(float elapsed, float start, float end)
        {
            float fade = 0.35f;
            float inA = Mathf.Clamp01((elapsed - start) / fade);
            float outA = Mathf.Clamp01((end - elapsed) / fade);
            return SmoothStep(Mathf.Min(inA, outA));
        }

        private void SetSkipAlpha(float alpha)
        {
            if (introSkipButton != null)
            {
                var cg = introSkipButton.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = alpha;
                    cg.interactable = alpha > 0.1f;
                    cg.blocksRaycasts = alpha > 0.1f;
                }
            }
            if (introSkipText != null)
            {
                introSkipText.color = new Color(0.85f, 0.90f, 0.95f, alpha);
            }
        }

        private void EnableStartButtonInteractive()
        {
            if (startButton != null)
            {
                var cg = startButton.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = 1f;
                    cg.interactable = true;
                    cg.blocksRaycasts = true;
                }
                var btnRect = startButton.GetComponent<RectTransform>();
                if (btnRect != null)
                {
                    btnRect.localScale = Vector3.one;
                }
                startButton.interactable = true;
            }
            SetSkipAlpha(0f);
        }

        /// <summary>
        /// Skipping the intro smoothly transitions directly to the Centered Title Screen
        /// with the START button ready, invoking the exact same reliable menu-entry flow.
        /// </summary>
        public void SkipIntro()
        {
            if (_currentPhase != IntroPhase.PlayingIntro) return;

            _skipped = true;
            if (_introCoroutine != null)
            {
                StopCoroutine(_introCoroutine);
                _introCoroutine = null;
            }

            ShowTitleScreenImmediately();
        }

        private void ShowTitleScreenImmediately()
        {
            _currentPhase = IntroPhase.TitleScreenReady;

            // Instantly reveal scenic dawn background and ancient Dravidian temple
            if (introTempleLayer != null)
            {
                introTempleLayer.SetActive(true);
                var templeImg = introTempleLayer.GetComponent<Image>();
                if (templeImg != null) templeImg.color = new Color(1f, 1f, 1f, 0.92f);
                var templeRect = introTempleLayer.GetComponent<RectTransform>();
                if (templeRect != null) templeRect.localScale = Vector3.one;
            }

            if (introBackground != null)
            {
                introBackground.SetActive(true);
                var bgImage = introBackground.GetComponent<Image>();
                if (bgImage != null) bgImage.color = new Color(0.10f, 0.13f, 0.15f, 1f);
            }

            if (introSkyGradient != null) introSkyGradient.SetActive(true);
            if (introTreeline != null) introTreeline.SetActive(true);
            if (introVignette != null) introVignette.SetActive(true);

            if (introCamera != null)
            {
                introCamera.transform.position = _originalCameraPos + cameraEndOffset;
                introCamera.transform.rotation = Quaternion.Euler(cameraEndRotation);
            }

            // Settle Title Card in true screen center
            if (introTitleGroup != null) introTitleGroup.SetActive(true);
            if (titleCardCanvasGroup != null)
            {
                titleCardCanvasGroup.alpha = 1f;
                titleCardCanvasGroup.interactable = true;
                titleCardCanvasGroup.blocksRaycasts = true;
            }

            ApplyLocalizedLabels();

            if (introScenicCaptionText != null)
            {
                introScenicCaptionText.color = new Color(0.95f, 0.90f, 0.78f, 0f);
            }

            if (introTitleText != null)
            {
                introTitleText.color = new Color(0.96f, 0.83f, 0.40f, 1f);
            }
            if (introSubtitleText != null)
            {
                introSubtitleText.color = new Color(0.65f, 0.89f, 0.79f, 0.95f);
            }
            if (titleBackGlow != null)
            {
                titleBackGlow.color = new Color(0.96f, 0.82f, 0.38f, 0.18f);
            }

            // Reveal START Button
            EnableStartButtonInteractive();
            SetSkipAlpha(0f);
        }

        /// <summary>
        /// Triggered when the player clicks the primary START button on the Title Screen.
        /// Smoothly fades out the centered title card and reveals the complete Main Menu.
        /// </summary>
        public void OnStartButtonClicked()
        {
            // Prevent double-click / repeated triggers during transition.
            if (_currentPhase != IntroPhase.TitleScreenReady) return;
            _currentPhase = IntroPhase.TransitioningToMenu;

            if (startButton != null)
            {
                startButton.interactable = false;
                var startCg = startButton.GetComponent<CanvasGroup>();
                if (startCg != null)
                {
                    startCg.interactable = false;
                    startCg.blocksRaycasts = false;
                }
            }

            // Play quiet UI click audio via UI mixer bus
            if (clickClip != null)
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayUISound(clickClip, 0.65f);
                }
                else if (introAudioSource != null)
                {
                    introAudioSource.PlayOneShot(clickClip, 0.65f);
                }
            }

            if (_titleTransitionCoroutine != null) StopCoroutine(_titleTransitionCoroutine);
            _titleTransitionCoroutine = StartCoroutine(TransitionTitleToMenu());
        }

        private IEnumerator TransitionTitleToMenu()
        {
            float duration = 0.45f;
            float elapsed = 0f;

            if (startButton != null)
            {
                var cg = startButton.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.interactable = false;
                    cg.blocksRaycasts = false;
                }
            }

            Vector2 startPos = _initialTitleCardPos;
            Vector2 targetPos = _initialTitleCardPos + new Vector2(0f, 25f);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = SmoothStep(t);

                if (titleCardCanvasGroup != null)
                {
                    titleCardCanvasGroup.alpha = 1f - smoothT;
                }

                if (titleCardContainer != null)
                {
                    var rt = titleCardContainer.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        rt.anchoredPosition = Vector2.Lerp(startPos, targetPos, smoothT);
                    }
                }

                yield return null;
            }

            if (titleCardCanvasGroup != null)
            {
                titleCardCanvasGroup.alpha = 0f;
                titleCardCanvasGroup.interactable = false;
                titleCardCanvasGroup.blocksRaycasts = false;
            }

            CompleteIntro();
        }

        private void CompleteIntro()
        {
            if (!_isPlaying && menuRoot != null && menuRoot.activeSelf)
            {
                return;
            }

            _isPlaying = false;
            _currentPhase = IntroPhase.Completed;

            if (_introCoroutine != null)
            {
                StopCoroutine(_introCoroutine);
                _introCoroutine = null;
            }
            if (_introSafetyCoroutine != null)
            {
                StopCoroutine(_introSafetyCoroutine);
                _introSafetyCoroutine = null;
            }

            // Hand the ambience over to the menu soundscape with a fade instead of
            // cutting the intro loop off mid-breath (music hands off separately).
            if (introAudioSource != null && introAudioSource.isPlaying)
            {
                StartCoroutine(FadeOutIntroAmbience(introAudioSource, 1.25f));
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayMenuSoundscape(2f);
                AudioManager.Instance.TransitionToSnapshot("MainMenu", 0.75f);
            }

            // Hide intro-specific visual elements
            if (introBackground != null) introBackground.SetActive(false);
            if (introTempleLayer != null) introTempleLayer.SetActive(false);
            if (introSkyGradient != null) introSkyGradient.SetActive(false);
            if (introTreeline != null) introTreeline.SetActive(false);
            if (introMist != null) introMist.SetActive(false);
            if (introVignette != null) introVignette.SetActive(false);
            if (introTitleGroup != null) introTitleGroup.SetActive(false);
            if (introScenicCaptionText != null) introScenicCaptionText.gameObject.SetActive(false);
            if (introSkipButton != null) introSkipButton.gameObject.SetActive(false);
            if (introSkipText != null) introSkipText.gameObject.SetActive(false);

            // Reset camera
            if (introCamera != null)
            {
                introCamera.transform.position = _originalCameraPos;
                introCamera.transform.rotation = _originalCameraRot;
            }

            RenderSettings.fog = false;

            // Show main menu root & notify TitleMenuController to trigger the entrance animation
            if (menuRoot != null)
            {
                menuRoot.SetActive(true);
            }

            if (titleMenuController != null)
            {
                titleMenuController.CompleteIntro();
            }
            else if (menuRoot != null)
            {
                var anim = menuRoot.GetComponentInChildren<MainMenuAnimator>() ?? FindAnyObjectByType<MainMenuAnimator>();
                if (anim != null)
                {
                    anim.ResetAnimationState();
                    anim.PlayEntrance();
                }
            }

            Debug.Log("<color=#FFD700><b>[CinematicIntro]</b></color> Intro completed, showing complete main menu.");
        }

        private static Sprite CreateVignetteSprite()
        {
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = ((x + 0.5f) / size) * 2f - 1f;
                    float dy = ((y + 0.5f) / size) * 2f - 1f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.SmoothStep(0.45f, 1f, Mathf.Clamp01(distance));
                    texture.SetPixel(x, y, new Color(0f, 0f, 0f, alpha));
                }
            }
            texture.Apply(false, false);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static float SmoothStep(float t)
        {
            return t * t * (3f - 2f * t);
        }

        private static IEnumerator FadeOutIntroAmbience(AudioSource source, float duration)
        {
            if (source == null) yield break;
            float start = source.volume;
            float elapsed = 0f;
            while (elapsed < duration && source != null)
            {
                elapsed += Time.unscaledDeltaTime;
                source.volume = Mathf.Lerp(start, 0f, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration)));
                yield return null;
            }
            if (source != null)
            {
                source.Stop();
                source.volume = start;
            }
        }

        public void ReplayIntro()
        {
            if (_currentPhase == IntroPhase.PlayingIntro || _currentPhase == IntroPhase.TransitioningToMenu) return;

            // Replay once must not alter the saved startup preference.
            // WW_PlayIntroOnStartup is read only by Start()/ReplayIntro restart persistence.

            if (_introCoroutine != null)
            {
                StopCoroutine(_introCoroutine);
                _introCoroutine = null;
            }
            if (_titleTransitionCoroutine != null)
            {
                StopCoroutine(_titleTransitionCoroutine);
                _titleTransitionCoroutine = null;
            }
            if (_introSafetyCoroutine != null)
            {
                StopCoroutine(_introSafetyCoroutine);
                _introSafetyCoroutine = null;
            }

            _isPlaying = false;
            _skipped = false;
            _elapsedTime = 0f;
            _bellPlayed = false;
            _currentPhase = IntroPhase.PlayingIntro;
            _ignoreSkipUntilFrame = Time.frameCount;

            if (menuRoot != null)
            {
                menuRoot.SetActive(false);
            }

            titleMenuController?.ResetForReplay();

            // Restore original authored layout before measuring title card position again.
            if (titleCardContainer != null)
            {
                var titleRect = titleCardContainer.GetComponent<RectTransform>();
                if (titleRect != null) titleRect.anchoredPosition = _initialTitleCardPos;
            }
            if (titleCardCanvasGroup != null)
            {
                titleCardCanvasGroup.alpha = 1f;
                titleCardCanvasGroup.interactable = true;
                titleCardCanvasGroup.blocksRaycasts = true;
            }

            SetupIntroVisuals();
            StartIntro();

            if (_introSafetyCoroutine != null) StopCoroutine(_introSafetyCoroutine);
            _introSafetyCoroutine = StartCoroutine(IntroSafetyTimeout());
        }

        private void OnEnable()
        {
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged += OnLanguageChanged;
            }
        }

        private void OnLanguageChanged(Language language)
        {
            ApplyLocalizedLabels();
        }

        private void ApplyLocalizedLabels()
        {
            var mgr = LocalizationManager.Instance;

            if (introTitleText != null)
            {
                LocalizedFontProvider.Apply(introTitleText);
                string title = mgr != null ? mgr.GetForDisplay("menu.title") : "THE WHISPERING WILDS";
                introTitleText.text = string.IsNullOrWhiteSpace(title) ? "THE WHISPERING WILDS" : title;
            }

            if (introSubtitleText != null)
            {
                LocalizedFontProvider.Apply(introSubtitleText);
                // Preserve branded Tamil subtitle identity; allow localization override if provided.
                string subtitle = mgr != null ? mgr.GetForDisplay("intro.subtitle_tamil") : "காட்டு வழி • தடம்";
                if (string.IsNullOrWhiteSpace(subtitle) || subtitle.StartsWith("missing.", StringComparison.Ordinal))
                {
                    subtitle = "காட்டு வழி • தடம்";
                }
                introSubtitleText.text = subtitle;
            }

            if (introSkipText != null)
            {
                LocalizedFontProvider.Apply(introSkipText);
                string skip = mgr != null ? mgr.GetForDisplay("intro.skip_btn") : "SKIP INTRO";
                if (string.IsNullOrWhiteSpace(skip) || skip.StartsWith("missing.", StringComparison.Ordinal))
                {
                    skip = mgr != null ? mgr.GetForDisplay("intro.skip") : "Skip Intro";
                }
                introSkipText.text = skip;
            }

            if (startButton != null)
            {
                var startLabel = startButton.GetComponentInChildren<Text>(true);
                if (startLabel != null)
                {
                    LocalizedFontProvider.Apply(startLabel);
                    string startText = mgr != null ? mgr.GetForDisplay("title.start") : "START";
                    if (string.IsNullOrWhiteSpace(startText) || startText.StartsWith("missing.", StringComparison.Ordinal))
                    {
                        startText = "START";
                    }
                    startLabel.text = startText;
                }
            }
        }

        private void OnDisable()
        {
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged -= OnLanguageChanged;
            }

            if (_introCoroutine != null)
            {
                StopCoroutine(_introCoroutine);
                _introCoroutine = null;
            }
            if (_titleTransitionCoroutine != null)
            {
                StopCoroutine(_titleTransitionCoroutine);
                _titleTransitionCoroutine = null;
            }
            if (_introSafetyCoroutine != null)
            {
                StopCoroutine(_introSafetyCoroutine);
                _introSafetyCoroutine = null;
            }
            _isPlaying = false;
            RenderSettings.fog = false;

            if (introAudioSource != null && introAudioSource.isPlaying)
            {
                introAudioSource.Stop();
            }
        }
    }
}
