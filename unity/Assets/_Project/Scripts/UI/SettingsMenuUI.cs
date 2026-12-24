using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WhisperingWilds.Audio;
using WhisperingWilds.Display;
using WhisperingWilds.Localization;
using WhisperingWilds.Player;
using WhisperingWilds.Quality;

namespace WhisperingWilds.UI
{
    /// <summary>
    /// Comprehensive PC Settings UI covering Language, Display, Quality, Audio (6 channels),
    /// Controls (rebinding & sensitivity), and Accessibility (subtitles, shake, colorblind).
    /// </summary>
    [DisallowMultipleComponent]
    public class SettingsMenuUI : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private GameObject panelRoot;

        [Header("Tabs")]
        [SerializeField] private Button languageTabButton;
        [SerializeField] private Button displayTabButton;
        [SerializeField] private Button qualityTabButton;
        [SerializeField] private Button audioTabButton;
        [SerializeField] private Button controlsTabButton;
        [SerializeField] private Button accessibilityTabButton;
        [SerializeField] private Button closeButton;

        [Header("Language Page")]
        [SerializeField] private GameObject languagePage;
        [SerializeField] private Text languageTitleText;
        [SerializeField] private Text englishOptionText;
        [SerializeField] private Text tamilOptionText;
        [SerializeField] private Image englishOptionBackground;
        [SerializeField] private Image tamilOptionBackground;
        [SerializeField] private Button englishOptionButton;
        [SerializeField] private Button tamilOptionButton;

        [Header("Cinematic Intro")]
        [Tooltip("Replays CinematicIntroController.ReplayIntro after closing Settings. Preserves WW_PlayIntroOnStartup.")]
        [SerializeField] private Button replayIntroButton;

        [Header("Display Page")]
        [SerializeField] private GameObject displayPage;
        [SerializeField] private Text displayTitleText;
        [SerializeField] private Text uiScaleLabelText;
        [SerializeField] private Text uiScaleValueText;
        [SerializeField] private Button uiScaleLeftButton;
        [SerializeField] private Button uiScaleRightButton;
        [SerializeField] private Text fullscreenLabelText;
        [SerializeField] private Text fullscreenValueText;
        [SerializeField] private Button fullscreenToggleButton;
        [SerializeField] private Text resolutionLabelText;
        [SerializeField] private Text resolutionValueText;
        [SerializeField] private Button resolutionLeftButton;
        [SerializeField] private Button resolutionRightButton;
        [SerializeField] private Text vsyncLabelText;
        [SerializeField] private Text vsyncValueText;
        [SerializeField] private Button vsyncToggleButton;
        [SerializeField] private Text frameLimitLabelText;
        [SerializeField] private Text frameLimitValueText;
        [SerializeField] private Button frameLimitLeftButton;
        [SerializeField] private Button frameLimitRightButton;
        [SerializeField] private Text unavailableText;

        [Header("Quality Page")]
        [SerializeField] private GameObject qualityPage;
        [SerializeField] private Text qualityTitleText;
        [SerializeField] private Text qualityValueText;
        [SerializeField] private Button qualityLeftButton;
        [SerializeField] private Button qualityRightButton;
        [SerializeField] private Text qualityHintText;

        [Header("Audio Page")]
        [SerializeField] private GameObject audioPage;
        [SerializeField] private Text audioTitleText;
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private Slider ambienceVolumeSlider;
        [SerializeField] private Slider dialogueVolumeSlider;
        [SerializeField] private Slider cinematicVolumeSlider;
        [SerializeField] private Slider uiVolumeSlider;
        [SerializeField] private Text masterVolValueText;
        [SerializeField] private Text musicVolValueText;
        [SerializeField] private Text sfxVolValueText;
        [SerializeField] private Text ambienceVolValueText;
        [SerializeField] private Text dialogueVolValueText;
        [SerializeField] private Text cinematicVolValueText;
        [SerializeField] private Text uiVolValueText;
        [SerializeField] private Button masterMuteButton;
        [SerializeField] private Button musicMuteButton;
        [SerializeField] private Button sfxMuteButton;
        [SerializeField] private Button ambienceMuteButton;
        [SerializeField] private Button dialogueMuteButton;
        [SerializeField] private Button cinematicMuteButton;
        [SerializeField] private Button uiMuteButton;

        [Header("Controls Page")]
        [SerializeField] private GameObject controlsPage;
        [SerializeField] private Text controlsTitleText;
        [SerializeField] private Text mouseSensValueText;
        [SerializeField] private Text invertYValueText;
        [SerializeField] private Text invertXValueText;
        [SerializeField] private Text cameraSmoothingValueText;
        [SerializeField] private Text sprintModeValueText;
        [SerializeField] private Text crouchModeValueText;

        [Header("Accessibility Page")]
        [SerializeField] private GameObject accessibilityPage;
        [SerializeField] private Text accessibilityTitleText;
        [SerializeField] private Text subtitlesValueText;
        [SerializeField] private Text subtitleBgValueText;
        [SerializeField] private Text subtitleSizeValueText;
        [SerializeField] private Text screenShakeValueText;
        [SerializeField] private Text motionBlurValueText;
        [SerializeField] private Text colorblindValueText;

        public enum Page { Language, Display, Quality, Audio, Controls, Accessibility }

        private Page _page = Page.Language;
        private Color _englishColor = new Color(0.16f, 0.55f, 0.42f, 1f);
        private Color _tamilColor = new Color(0.16f, 0.55f, 0.42f, 1f);
        private Color _inactiveColor = new Color(0.14f, 0.16f, 0.20f, 1f);

        private bool _visible;
        public bool IsVisible => _visible;
        public Page CurrentPage => _page;

        public void SetVisible(bool visible)
        {
            _visible = visible;
            var root = panelRoot != null ? panelRoot : gameObject;
            root.SetActive(visible);

            var cg = root.GetComponent<CanvasGroup>();
            if (cg == null) cg = GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.alpha = visible ? 1f : 0f;
                cg.interactable = visible;
                cg.blocksRaycasts = visible;
            }

            if (visible)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                ShowPage(_page);
                FocusFirstControl();
            }
            else
            {
                RestoreCursor();
                if (TitleMenuController.Instance != null)
                    TitleMenuController.Instance.OnSubmenuClosed();
            }
        }

        public void Toggle() => SetVisible(!_visible);

        // Cached delegates for proper unsubscription
        private UnityEngine.Events.UnityAction _onLanguageTab;
        private UnityEngine.Events.UnityAction _onDisplayTab;
        private UnityEngine.Events.UnityAction _onQualityTab;
        private UnityEngine.Events.UnityAction _onAudioTab;
        private UnityEngine.Events.UnityAction _onControlsTab;
        private UnityEngine.Events.UnityAction _onAccessibilityTab;
        private UnityEngine.Events.UnityAction _onClose;
        private UnityEngine.Events.UnityAction _onUiScaleLeft;
        private UnityEngine.Events.UnityAction _onUiScaleRight;
        private UnityEngine.Events.UnityAction _onFullscreenToggle;
        private UnityEngine.Events.UnityAction _onResolutionLeft;
        private UnityEngine.Events.UnityAction _onResolutionRight;
        private UnityEngine.Events.UnityAction _onVSyncToggle;
        private UnityEngine.Events.UnityAction _onFrameLimitLeft;
        private UnityEngine.Events.UnityAction _onFrameLimitRight;
        private UnityEngine.Events.UnityAction _onQualityLeft;
        private UnityEngine.Events.UnityAction _onQualityRight;
        private UnityEngine.Events.UnityAction _onMasterMute;
        private UnityEngine.Events.UnityAction _onMusicMute;
        private UnityEngine.Events.UnityAction _onSfxMute;
        private UnityEngine.Events.UnityAction _onAmbienceMute;
        private UnityEngine.Events.UnityAction _onDialogueMute;
        private UnityEngine.Events.UnityAction _onCinematicMute;
        private UnityEngine.Events.UnityAction _onUiMute;
        private UnityEngine.Events.UnityAction<float> _onMasterSlider;
        private UnityEngine.Events.UnityAction<float> _onMusicSlider;
        private UnityEngine.Events.UnityAction<float> _onSfxSlider;
        private UnityEngine.Events.UnityAction<float> _onAmbienceSlider;
        private UnityEngine.Events.UnityAction<float> _onDialogueSlider;
        private UnityEngine.Events.UnityAction<float> _onCinematicSlider;
        private UnityEngine.Events.UnityAction<float> _onUiSlider;
        private UnityEngine.Events.UnityAction _onSelectEnglish;
        private UnityEngine.Events.UnityAction _onSelectTamil;
        private UnityEngine.Events.UnityAction _onReplayIntro;

        private bool _buttonsHooked;

        private void OnEnable()
        {
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged += OnLanguageChanged;
            }
            if (DisplaySettingsManager.Instance != null)
            {
                DisplaySettingsManager.Instance.OnDisplaySettingsChanged += RefreshAll;
            }

            EnsureReplayIntroButton();
            if (!_buttonsHooked)
            {
                HookButtons();
                _buttonsHooked = true;
            }
            ApplyFontsToAllLabels();
            RefreshAll();
        }

        private void OnDisable()
        {
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged -= OnLanguageChanged;
            }
            if (DisplaySettingsManager.Instance != null)
            {
                DisplaySettingsManager.Instance.OnDisplaySettingsChanged -= RefreshAll;
            }
        }

        private void OnDestroy()
        {
            UnhookButtons();
        }

        private void OnLanguageChanged(Language language)
        {
            ApplyFontsToAllLabels();
            RefreshAll();
        }

        private void HookButtons()
        {
            _onLanguageTab = () => ShowPage(Page.Language);
            _onDisplayTab = () => ShowPage(Page.Display);
            _onQualityTab = () => ShowPage(Page.Quality);
            _onAudioTab = () => ShowPage(Page.Audio);
            _onControlsTab = () => ShowPage(Page.Controls);
            _onAccessibilityTab = () => ShowPage(Page.Accessibility);
            _onClose = () => SetVisible(false);

            _onUiScaleLeft = () => CycleUiScale(-1);
            _onUiScaleRight = () => CycleUiScale(1);
            _onFullscreenToggle = ToggleFullscreen;
            _onResolutionLeft = () => CycleResolution(-1);
            _onResolutionRight = () => CycleResolution(1);
            _onVSyncToggle = ToggleVSync;
            _onFrameLimitLeft = () => CycleFrameLimit(-1);
            _onFrameLimitRight = () => CycleFrameLimit(1);
            _onQualityLeft = () => CycleQuality(-1);
            _onQualityRight = () => CycleQuality(1);
            _onMasterMute = ToggleMasterMute;
            _onMusicMute = ToggleMusicMute;
            _onSfxMute = ToggleSfxMute;
            _onAmbienceMute = ToggleAmbienceMute;
            _onDialogueMute = ToggleDialogueMute;
            _onCinematicMute = ToggleCinematicMute;
            _onUiMute = ToggleUiMute;
            _onMasterSlider = SetMasterVolumeFromSlider;
            _onMusicSlider = SetMusicVolumeFromSlider;
            _onSfxSlider = SetSfxVolumeFromSlider;
            _onAmbienceSlider = SetAmbienceVolumeFromSlider;
            _onDialogueSlider = SetDialogueVolumeFromSlider;
            _onCinematicSlider = SetCinematicVolumeFromSlider;
            _onUiSlider = SetUiVolumeFromSlider;
            _onSelectEnglish = SelectEnglish;
            _onSelectTamil = SelectTamil;
            _onReplayIntro = OnReplayIntroClicked;

            if (languageTabButton != null) languageTabButton.onClick.AddListener(_onLanguageTab);
            if (displayTabButton != null) displayTabButton.onClick.AddListener(_onDisplayTab);
            if (qualityTabButton != null) qualityTabButton.onClick.AddListener(_onQualityTab);
            if (audioTabButton != null) audioTabButton.onClick.AddListener(_onAudioTab);
            if (controlsTabButton != null) controlsTabButton.onClick.AddListener(_onControlsTab);
            if (accessibilityTabButton != null) accessibilityTabButton.onClick.AddListener(_onAccessibilityTab);
            if (closeButton != null) closeButton.onClick.AddListener(_onClose);

            if (uiScaleLeftButton != null) uiScaleLeftButton.onClick.AddListener(_onUiScaleLeft);
            if (uiScaleRightButton != null) uiScaleRightButton.onClick.AddListener(_onUiScaleRight);
            if (fullscreenToggleButton != null) fullscreenToggleButton.onClick.AddListener(_onFullscreenToggle);
            if (resolutionLeftButton != null) resolutionLeftButton.onClick.AddListener(_onResolutionLeft);
            if (resolutionRightButton != null) resolutionRightButton.onClick.AddListener(_onResolutionRight);
            if (vsyncToggleButton != null) vsyncToggleButton.onClick.AddListener(_onVSyncToggle);
            if (frameLimitLeftButton != null) frameLimitLeftButton.onClick.AddListener(_onFrameLimitLeft);
            if (frameLimitRightButton != null) frameLimitRightButton.onClick.AddListener(_onFrameLimitRight);
            if (qualityLeftButton != null) qualityLeftButton.onClick.AddListener(_onQualityLeft);
            if (qualityRightButton != null) qualityRightButton.onClick.AddListener(_onQualityRight);

            if (masterMuteButton != null) masterMuteButton.onClick.AddListener(_onMasterMute);
            if (musicMuteButton != null) musicMuteButton.onClick.AddListener(_onMusicMute);
            if (sfxMuteButton != null) sfxMuteButton.onClick.AddListener(_onSfxMute);
            if (ambienceMuteButton != null) ambienceMuteButton.onClick.AddListener(_onAmbienceMute);
            if (dialogueMuteButton != null) dialogueMuteButton.onClick.AddListener(_onDialogueMute);
            if (cinematicMuteButton != null) cinematicMuteButton.onClick.AddListener(_onCinematicMute);
            if (uiMuteButton != null) uiMuteButton.onClick.AddListener(_onUiMute);

            HookSlider(masterVolumeSlider, _onMasterSlider);
            HookSlider(musicVolumeSlider, _onMusicSlider);
            HookSlider(sfxVolumeSlider, _onSfxSlider);
            HookSlider(ambienceVolumeSlider, _onAmbienceSlider);
            HookSlider(dialogueVolumeSlider, _onDialogueSlider);
            HookSlider(cinematicVolumeSlider, _onCinematicSlider);
            HookSlider(uiVolumeSlider, _onUiSlider);

            // Language options may be plain Images/Texts in scene; wire Buttons if present, else try to add/find.
            WireLanguageOptionButton(ref englishOptionButton, englishOptionBackground, englishOptionText, _onSelectEnglish);
            WireLanguageOptionButton(ref tamilOptionButton, tamilOptionBackground, tamilOptionText, _onSelectTamil);
            if (englishOptionButton != null)
            {
                englishOptionButton.onClick.RemoveListener(_onSelectEnglish);
                englishOptionButton.onClick.AddListener(_onSelectEnglish);
            }
            if (tamilOptionButton != null)
            {
                tamilOptionButton.onClick.RemoveListener(_onSelectTamil);
                tamilOptionButton.onClick.AddListener(_onSelectTamil);
            }

            EnsureReplayIntroButton();
            if (replayIntroButton != null)
            {
                replayIntroButton.onClick.RemoveListener(_onReplayIntro);
                replayIntroButton.onClick.AddListener(_onReplayIntro);
            }
        }

        private void UnhookButtons()
        {
            if (!_buttonsHooked) return;

            if (languageTabButton != null && _onLanguageTab != null) languageTabButton.onClick.RemoveListener(_onLanguageTab);
            if (displayTabButton != null && _onDisplayTab != null) displayTabButton.onClick.RemoveListener(_onDisplayTab);
            if (qualityTabButton != null && _onQualityTab != null) qualityTabButton.onClick.RemoveListener(_onQualityTab);
            if (audioTabButton != null && _onAudioTab != null) audioTabButton.onClick.RemoveListener(_onAudioTab);
            if (controlsTabButton != null && _onControlsTab != null) controlsTabButton.onClick.RemoveListener(_onControlsTab);
            if (accessibilityTabButton != null && _onAccessibilityTab != null) accessibilityTabButton.onClick.RemoveListener(_onAccessibilityTab);
            if (closeButton != null && _onClose != null) closeButton.onClick.RemoveListener(_onClose);

            if (uiScaleLeftButton != null && _onUiScaleLeft != null) uiScaleLeftButton.onClick.RemoveListener(_onUiScaleLeft);
            if (uiScaleRightButton != null && _onUiScaleRight != null) uiScaleRightButton.onClick.RemoveListener(_onUiScaleRight);
            if (fullscreenToggleButton != null && _onFullscreenToggle != null) fullscreenToggleButton.onClick.RemoveListener(_onFullscreenToggle);
            if (resolutionLeftButton != null && _onResolutionLeft != null) resolutionLeftButton.onClick.RemoveListener(_onResolutionLeft);
            if (resolutionRightButton != null && _onResolutionRight != null) resolutionRightButton.onClick.RemoveListener(_onResolutionRight);
            if (vsyncToggleButton != null && _onVSyncToggle != null) vsyncToggleButton.onClick.RemoveListener(_onVSyncToggle);
            if (frameLimitLeftButton != null && _onFrameLimitLeft != null) frameLimitLeftButton.onClick.RemoveListener(_onFrameLimitLeft);
            if (frameLimitRightButton != null && _onFrameLimitRight != null) frameLimitRightButton.onClick.RemoveListener(_onFrameLimitRight);
            if (qualityLeftButton != null && _onQualityLeft != null) qualityLeftButton.onClick.RemoveListener(_onQualityLeft);
            if (qualityRightButton != null && _onQualityRight != null) qualityRightButton.onClick.RemoveListener(_onQualityRight);

            if (masterMuteButton != null && _onMasterMute != null) masterMuteButton.onClick.RemoveListener(_onMasterMute);
            if (musicMuteButton != null && _onMusicMute != null) musicMuteButton.onClick.RemoveListener(_onMusicMute);
            if (sfxMuteButton != null && _onSfxMute != null) sfxMuteButton.onClick.RemoveListener(_onSfxMute);
            if (ambienceMuteButton != null && _onAmbienceMute != null) ambienceMuteButton.onClick.RemoveListener(_onAmbienceMute);
            if (dialogueMuteButton != null && _onDialogueMute != null) dialogueMuteButton.onClick.RemoveListener(_onDialogueMute);
            if (cinematicMuteButton != null && _onCinematicMute != null) cinematicMuteButton.onClick.RemoveListener(_onCinematicMute);
            if (uiMuteButton != null && _onUiMute != null) uiMuteButton.onClick.RemoveListener(_onUiMute);

            UnhookSlider(masterVolumeSlider, _onMasterSlider);
            UnhookSlider(musicVolumeSlider, _onMusicSlider);
            UnhookSlider(sfxVolumeSlider, _onSfxSlider);
            UnhookSlider(ambienceVolumeSlider, _onAmbienceSlider);
            UnhookSlider(dialogueVolumeSlider, _onDialogueSlider);
            UnhookSlider(cinematicVolumeSlider, _onCinematicSlider);
            UnhookSlider(uiVolumeSlider, _onUiSlider);

            if (englishOptionButton != null && _onSelectEnglish != null) englishOptionButton.onClick.RemoveListener(_onSelectEnglish);
            if (tamilOptionButton != null && _onSelectTamil != null) tamilOptionButton.onClick.RemoveListener(_onSelectTamil);
            if (replayIntroButton != null && _onReplayIntro != null) replayIntroButton.onClick.RemoveListener(_onReplayIntro);

            _buttonsHooked = false;
        }

        private void EnsureReplayIntroButton()
        {
            Button existing = null;
            foreach (Button button in GetComponentsInChildren<Button>(true))
            {
                if (button != null && button.name == "Btn_ReplayIntro")
                {
                    existing = button;
                    break;
                }
            }

            if (existing != null)
            {
                replayIntroButton = existing;
            }
            else if (replayIntroButton == null)
            {
                Transform parent = languagePage != null
                    ? languagePage.transform
                    : (panelRoot != null ? panelRoot.transform : transform);

                var go = new GameObject("Btn_ReplayIntro", typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(parent, false);
                go.transform.SetAsLastSibling();

                var rect = go.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(220f, 36f);

                var image = go.GetComponent<Image>();
                image.color = new Color(0.08f, 0.09f, 0.10f, 0.72f);

                var button = go.GetComponent<Button>();
                button.targetGraphic = image;
                button.transition = Selectable.Transition.ColorTint;
                replayIntroButton = button;

                var layout = go.AddComponent<LayoutElement>();
                layout.minHeight = 32f;
                layout.preferredHeight = 36f;

                var textGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                textGo.transform.SetParent(go.transform, false);
                var textRect = textGo.GetComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = Vector2.zero;
                textRect.offsetMax = Vector2.zero;

                var text = textGo.GetComponent<Text>();
                text.alignment = TextAnchor.MiddleCenter;
                text.color = new Color(0.949f, 0.910f, 0.835f, 0.96f);
                text.fontSize = 18;
                text.font = languageTitleText != null && languageTitleText.font != null
                    ? languageTitleText.font
                    : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.raycastTarget = false;
            }

            replayIntroButton.interactable = true;
            Navigation nav = replayIntroButton.navigation;
            nav.mode = Navigation.Mode.Automatic;
            replayIntroButton.navigation = nav;
            replayIntroButton.gameObject.SetActive(true);

            // Keep Replay Intro clearly below the English/Tamil options
            // (which sit at ~0.56/0.46) instead of overlapping them.
            var replayRect = replayIntroButton.GetComponent<RectTransform>();
            if (replayRect != null)
            {
                replayRect.anchorMin = new Vector2(0.5f, 0.14f);
                replayRect.anchorMax = new Vector2(0.5f, 0.14f);
                replayRect.pivot = new Vector2(0.5f, 0.5f);
                replayRect.anchoredPosition = Vector2.zero;
                replayRect.sizeDelta = new Vector2(220f, 36f);
            }
        }

        public void OnReplayIntroClicked()
        {
            var intro = FindAnyObjectByType<CinematicIntroController>();
            if (intro == null) return;

            // Close settings and every other modal first; ReplayIntro then hides menuRoot for the intro.
            SetVisible(false);
            intro.ReplayIntro();
        }

        private static void WireLanguageOptionButton(ref Button buttonRef, Image background, Text label, UnityEngine.Events.UnityAction fallbackAction)
        {
            if (buttonRef != null) return;
            if (background != null)
            {
                buttonRef = background.GetComponent<Button>();
                if (buttonRef == null) buttonRef = background.gameObject.AddComponent<Button>();
                buttonRef.targetGraphic = background;
                return;
            }
            if (label != null)
            {
                buttonRef = label.GetComponent<Button>();
                if (buttonRef == null) buttonRef = label.gameObject.AddComponent<Button>();
                var graphic = label.GetComponent<Graphic>();
                if (graphic != null) buttonRef.targetGraphic = graphic;
            }
        }

        public void ShowPage(Page page)
        {
            _page = page;
            if (languagePage != null) languagePage.SetActive(page == Page.Language);
            if (displayPage != null) displayPage.SetActive(page == Page.Display);
            if (qualityPage != null) qualityPage.SetActive(page == Page.Quality);
            if (audioPage != null) audioPage.SetActive(page == Page.Audio);
            if (controlsPage != null) controlsPage.SetActive(page == Page.Controls);
            if (accessibilityPage != null) accessibilityPage.SetActive(page == Page.Accessibility);
            ApplyAudioUiPolicy();
            RefreshAll();
        }

        private void ApplyAudioUiPolicy()
        {
            // Production UI policy: remove Master Volume control from settings (independent channel controls remain).
            if (masterVolumeSlider != null) masterVolumeSlider.gameObject.SetActive(false);
            if (masterMuteButton != null) masterMuteButton.gameObject.SetActive(false);
            // Keep master value text hidden if it is part of a dedicated master row; safe no-op otherwise.
            if (masterVolValueText != null) masterVolValueText.gameObject.SetActive(false);
        }

        private void FocusFirstControl()
        {
            if (EventSystem.current == null) return;
            Button first = languageTabButton != null ? languageTabButton
                        : displayTabButton != null ? displayTabButton
                        : qualityTabButton != null ? qualityTabButton
                        : closeButton;
            if (first != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        private void RestoreCursor()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.StartsWith("00_")) return;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // ---------- Language ----------

        public void SelectEnglish() => SetLanguage(Language.English);
        public void SelectTamil() => SetLanguage(Language.Tamil);

        private void SetLanguage(Language language)
        {
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.SetLanguage(language);
            }
            RefreshAll();
        }

        // ---------- Display ----------

        private void CycleUiScale(int direction)
        {
            DisplaySettingsManager mgr = DisplaySettingsManager.Instance;
            if (mgr == null) return;
            int next = Mathf.Clamp((int)mgr.UiScale + direction, 0, 2);
            mgr.SetUiScale((UiScaleLevel)next);
            RefreshAll();
        }

        private void ToggleFullscreen()
        {
            DisplaySettingsManager mgr = DisplaySettingsManager.Instance;
            if (mgr == null) return;
            WindowMode next = mgr.CurrentWindowMode switch
            {
                WindowMode.Windowed => WindowMode.BorderlessFullscreen,
                WindowMode.BorderlessFullscreen => WindowMode.FullscreenExclusive,
                _ => WindowMode.Windowed
            };
            mgr.SetWindowMode(next);
            RefreshAll();
        }

        private void ToggleVSync()
        {
            DisplaySettingsManager mgr = DisplaySettingsManager.Instance;
            if (mgr == null) return;
            mgr.SetVSync(!mgr.VSyncEnabled);
            RefreshAll();
        }

        private void CycleResolution(int direction)
        {
            DisplaySettingsManager mgr = DisplaySettingsManager.Instance;
            if (mgr == null) return;
            int index = mgr.SupportedModes.FindIndex(m =>
                m.width == mgr.CurrentMode.width && m.height == mgr.CurrentMode.height);
            if (index < 0) index = 0;
            else index = Mathf.Clamp(index + direction, 0, mgr.SupportedModes.Count - 1);
            mgr.ApplyMode(mgr.SupportedModes[index]);
            RefreshAll();
        }

        private static readonly int[] FrameLimitSteps = { 30, 60, 120, 144, 240, -1 };

        private void CycleFrameLimit(int direction)
        {
            DisplaySettingsManager mgr = DisplaySettingsManager.Instance;
            if (mgr == null) return;
            int index = Array.IndexOf(FrameLimitSteps, mgr.FrameLimit);
            if (index < 0) index = 1;
            else index = (index + direction + FrameLimitSteps.Length) % FrameLimitSteps.Length;
            mgr.SetFrameLimit(FrameLimitSteps[index]);
            RefreshAll();
        }

        // ---------- Quality ----------

        private static readonly QualityTier[] SelectableTiers =
        {
            QualityTier.VeryLow,
            QualityTier.Low,
            QualityTier.Medium,
            QualityTier.High,
            QualityTier.Ultra
        };

        private void CycleQuality(int direction)
        {
            GraphicsPerformanceManager mgr = GraphicsPerformanceManager.Instance;
            if (mgr == null) return;
            int current = Array.IndexOf(SelectableTiers, mgr.CurrentTier);
            if (current < 0) current = 3; // High
            int next = (current + direction + SelectableTiers.Length) % SelectableTiers.Length;
            mgr.ApplyProfile(SelectableTiers[next]);
            RefreshAll();
        }

        // ---------- Audio Operations ----------

        public void AdjustMasterVolume(float delta)
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.masterVolume = Mathf.Clamp01(s.masterVolume + delta);
            s.SaveSettings();
            RefreshAll();
        }

        public void AdjustMusicVolume(float delta)
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.musicVolume = Mathf.Clamp01(s.musicVolume + delta);
            s.SaveSettings();
            RefreshAll();
        }

        public void AdjustSfxVolume(float delta)
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.sfxVolume = Mathf.Clamp01(s.sfxVolume + delta);
            s.SaveSettings();
            RefreshAll();
        }

        public void AdjustAmbienceVolume(float delta)
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.ambienceVolume = Mathf.Clamp01(s.ambienceVolume + delta);
            s.SaveSettings();
            RefreshAll();
        }

        public void AdjustDialogueVolume(float delta)
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.dialogueVolume = Mathf.Clamp01(s.dialogueVolume + delta);
            s.SaveSettings();
            RefreshAll();
        }

        public void AdjustCinematicVolume(float delta)
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.cinematicVolume = Mathf.Clamp01(s.cinematicVolume + delta);
            s.SaveSettings();
            RefreshAll();
        }

        public void AdjustUiVolume(float delta)
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.uiVolume = Mathf.Clamp01(s.uiVolume + delta);
            s.SaveSettings();
            RefreshAll();
        }

        public void ToggleMasterMute()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.ToggleMasterMute();
            RefreshAll();
        }

        public void ToggleMusicMute()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.ToggleMusicMute();
            RefreshAll();
        }

        public void ToggleAmbienceMute()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.ToggleAmbienceMute();
            RefreshAll();
        }

        public void ToggleSfxMute()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.ToggleSfxMute();
            RefreshAll();
        }

        public void ToggleDialogueMute()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.ToggleDialogueMute();
            RefreshAll();
        }

        public void ToggleCinematicMute()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.ToggleCinematicMute();
            RefreshAll();
        }

        public void ToggleUiMute()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.ToggleUiMute();
            RefreshAll();
        }

        private static void HookSlider(Slider slider, UnityEngine.Events.UnityAction<float> handler)
        {
            if (slider == null || handler == null) return;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.onValueChanged.AddListener(handler);
        }

        private static void UnhookSlider(Slider slider, UnityEngine.Events.UnityAction<float> handler)
        {
            if (slider == null || handler == null) return;
            slider.onValueChanged.RemoveListener(handler);
        }

        private void SetMasterVolumeFromSlider(float v)
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.masterVolume = Mathf.Clamp01(v);
            s.SaveSettings();
            RefreshAll();
        }

        private void SetMusicVolumeFromSlider(float v)
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.musicVolume = Mathf.Clamp01(v);
            s.SaveSettings();
            RefreshAll();
        }

        private void SetSfxVolumeFromSlider(float v)
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.sfxVolume = Mathf.Clamp01(v);
            s.SaveSettings();
            RefreshAll();
        }

        private void SetAmbienceVolumeFromSlider(float v)
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.ambienceVolume = Mathf.Clamp01(v);
            s.SaveSettings();
            RefreshAll();
        }

        private void SetDialogueVolumeFromSlider(float v)
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.dialogueVolume = Mathf.Clamp01(v);
            s.SaveSettings();
            RefreshAll();
        }

        private void SetCinematicVolumeFromSlider(float v)
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.cinematicVolume = Mathf.Clamp01(v);
            s.SaveSettings();
            RefreshAll();
        }

        private void SetUiVolumeFromSlider(float v)
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.uiVolume = Mathf.Clamp01(v);
            s.SaveSettings();
            RefreshAll();
        }

        // ---------- Controls Operations ----------

        public void AdjustMouseSensitivity(float delta)
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.mouseSensitivity = Mathf.Clamp(s.mouseSensitivity + delta, 0.2f, 5.0f);
            s.SaveSettings();
            RefreshAll();
        }

        public void ToggleInvertY()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.invertY = !s.invertY;
            s.SaveSettings();
            RefreshAll();
        }

        public void ToggleInvertX()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.invertX = !s.invertX;
            s.SaveSettings();
            RefreshAll();
        }

        public void ToggleSprintMode()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.sprintToggle = !s.sprintToggle;
            s.SaveSettings();
            RefreshAll();
        }

        public void ToggleCrouchMode()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.crouchToggle = !s.crouchToggle;
            s.SaveSettings();
            RefreshAll();
        }

        public void ResetControlsToDefault()
        {
            if (InputBindingManager.Instance != null)
            {
                InputBindingManager.Instance.ResetToDefaults();
            }
            var s = SettingsMenuController.Instance;
            if (s != null)
            {
                s.mouseSensitivity = 1.0f;
                s.mouseSensitivityY = 1.0f;
                s.invertY = false;
                s.invertX = false;
                s.sprintToggle = false;
                s.crouchToggle = false;
                s.SaveSettings();
            }
            RefreshAll();
        }

        // ---------- Accessibility Operations ----------

        public void ToggleSubtitles()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.subtitlesEnabled = !s.subtitlesEnabled;
            s.SaveSettings();
            RefreshAll();
        }

        public void ToggleSubtitleBg()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.subtitleBackground = !s.subtitleBackground;
            s.SaveSettings();
            RefreshAll();
        }

        public void CycleSubtitleSize()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.subtitleSize = s.subtitleSize switch
            {
                18 => 24,
                24 => 32,
                _ => 18
            };
            s.SaveSettings();
            RefreshAll();
        }

        public void ToggleScreenShake()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.screenShakeEnabled = !s.screenShakeEnabled;
            s.SaveSettings();
            RefreshAll();
        }

        public void ToggleMotionBlur()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            s.motionBlurEnabled = !s.motionBlurEnabled;
            s.SaveSettings();
            RefreshAll();
        }

        public void CycleColorblindMode()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;
            int next = ((int)s.colorblindMode + 1) % 4;
            s.colorblindMode = (ColorblindMode)next;
            s.SaveSettings();
            RefreshAll();
        }

        // ---------- Refresh ----------

        public void RefreshAll()
        {
            SetText(languageTitleText, "settings.language");
            SetText(englishOptionText, "settings.language.english");
            SetText(tamilOptionText, "settings.language.tamil");
            SetText(replayIntroButton != null ? replayIntroButton.GetComponentInChildren<Text>(true) : null, "intro.replay");
            SetText(displayTitleText, "settings.display");
            SetText(uiScaleLabelText, "settings.ui_scale");
            SetText(fullscreenLabelText, "settings.fullscreen");
            SetText(resolutionLabelText, "settings.resolution");
            SetText(vsyncLabelText, "settings.vsync");
            SetText(frameLimitLabelText, "settings.frame_limit");
            SetText(unavailableText, "settings.unavailable");
            SetText(qualityTitleText, "settings.quality");
            SetText(qualityHintText, "settings.quality.high_hint");
            SetText(audioTitleText, "settings.audio");
            SetText(controlsTitleText, "settings.controls");
            SetText(accessibilityTitleText, "settings.accessibility");

            RefreshLanguageSelection();
            RefreshDisplayValues();
            RefreshQualityValue();
            RefreshAudioValues();
            RefreshControlsValues();
            RefreshAccessibilityValues();
        }

        private void RefreshLanguageSelection()
        {
            Language current = LocalizationManager.Instance != null
                ? LocalizationManager.Instance.CurrentLanguage
                : Language.English;

            if (englishOptionBackground != null)
                englishOptionBackground.color = current == Language.English ? _englishColor : _inactiveColor;
            if (tamilOptionBackground != null)
                tamilOptionBackground.color = current == Language.Tamil ? _tamilColor : _inactiveColor;
        }

        private void RefreshDisplayValues()
        {
            DisplaySettingsManager mgr = DisplaySettingsManager.Instance;
            if (mgr == null) return;

            SetText(uiScaleValueText, UiScaleKey(mgr.UiScale));
            if (fullscreenValueText != null)
            {
                var loc = LocalizationManager.Instance;
                string Get(string key, string fallback) => loc != null ? loc.GetForDisplay(key) : fallback;
                fullscreenValueText.text = mgr.CurrentWindowMode switch
                {
                    WindowMode.Windowed => Get("settings.windowed", "Windowed"),
                    WindowMode.BorderlessFullscreen => Get("settings.borderless", "Borderless"),
                    WindowMode.FullscreenExclusive => Get("settings.fullscreen_exclusive", "Fullscreen"),
                    _ => mgr.IsFullscreen ? Get("settings.on", "On") : Get("settings.off", "Off")
                };
            }
            SetText(vsyncValueText, mgr.VSyncEnabled ? "settings.on" : "settings.off");
            // Dynamic numeric values are displayed directly, not looked up as localization keys
            if (frameLimitValueText != null)
            {
                var loc = LocalizationManager.Instance;
                frameLimitValueText.text = mgr.FrameLimit < 0
                    ? (loc != null ? loc.GetForDisplay("settings.unlimited") : "Unlimited")
                    : mgr.FrameLimit.ToString();
            }
            if (resolutionValueText != null) resolutionValueText.text = $"{mgr.CurrentMode.width} x {mgr.CurrentMode.height}";

            bool modesAvailable = mgr.SupportedModes.Count > 0;
            if (resolutionLeftButton != null) resolutionLeftButton.interactable = modesAvailable;
            if (resolutionRightButton != null) resolutionRightButton.interactable = modesAvailable;

            // The notice is only shown when resolution switching is genuinely
            // unavailable on this device; windowed/fullscreen toggling still works.
            if (unavailableText != null)
            {
                unavailableText.gameObject.SetActive(!modesAvailable);
            }
        }

        private void RefreshQualityValue()
        {
            GraphicsPerformanceManager mgr = GraphicsPerformanceManager.Instance;
            QualityTier tier = mgr != null ? mgr.CurrentTier : QualityTier.High;
            SetText(qualityValueText, QualityKey(tier));
        }

        private void RefreshAudioValues()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;

            SetAudioValueText(masterVolValueText, s.masterVolume, s.muteMaster);
            SetAudioValueText(musicVolValueText, s.musicVolume, s.muteMusic);
            SetAudioValueText(sfxVolValueText, s.sfxVolume, s.muteSfx);
            SetAudioValueText(ambienceVolValueText, s.ambienceVolume, s.muteAmbience);
            SetAudioValueText(dialogueVolValueText, s.dialogueVolume, s.muteDialogue);
            SetAudioValueText(cinematicVolValueText, s.cinematicVolume, s.muteCinematic);
            SetAudioValueText(uiVolValueText, s.uiVolume, s.muteUi);

            SyncSlider(masterVolumeSlider, s.masterVolume);
            SyncSlider(musicVolumeSlider, s.musicVolume);
            SyncSlider(sfxVolumeSlider, s.sfxVolume);
            SyncSlider(ambienceVolumeSlider, s.ambienceVolume);
            SyncSlider(dialogueVolumeSlider, s.dialogueVolume);
            SyncSlider(cinematicVolumeSlider, s.cinematicVolume);
            SyncSlider(uiVolumeSlider, s.uiVolume);

            UpdateMuteButtonLabel(masterMuteButton, s.muteMaster);
            UpdateMuteButtonLabel(musicMuteButton, s.muteMusic);
            UpdateMuteButtonLabel(sfxMuteButton, s.muteSfx);
            UpdateMuteButtonLabel(ambienceMuteButton, s.muteAmbience);
            UpdateMuteButtonLabel(dialogueMuteButton, s.muteDialogue);
            UpdateMuteButtonLabel(cinematicMuteButton, s.muteCinematic);
            UpdateMuteButtonLabel(uiMuteButton, s.muteUi);
        }

        private static void SyncSlider(Slider slider, float value)
        {
            if (slider == null) return;
            float clamped = Mathf.Clamp01(value);
            if (!Mathf.Approximately(slider.value, clamped))
            {
                slider.SetValueWithoutNotify(clamped);
            }
        }

        private static void SetAudioValueText(Text label, float value, bool muted)
        {
            if (label == null) return;
            int pct = Mathf.RoundToInt(Mathf.Clamp01(value) * 100f);
            var mgr = LocalizationManager.Instance;
            string mutedText = mgr != null ? mgr.GetForDisplay("settings.audio.muted") : "Muted";
            label.text = muted ? $"{mutedText} ({pct}%)" : $"{pct}%";
        }

        private static void UpdateMuteButtonLabel(Button button, bool muted)
        {
            if (button == null) return;
            var txt = button.GetComponentInChildren<Text>(true);
            if (txt == null) return;
            var mgr = LocalizationManager.Instance;
            txt.text = muted
                ? (mgr != null ? mgr.GetForDisplay("settings.audio.unmute") : "Unmute")
                : (mgr != null ? mgr.GetForDisplay("settings.audio.mute") : "Mute");
        }

        private void RefreshControlsValues()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;

            if (mouseSensValueText != null) mouseSensValueText.text = $"{s.mouseSensitivity:0.0}x";
            SetText(invertYValueText, s.invertY ? "settings.on" : "settings.off");
            SetText(invertXValueText, s.invertX ? "settings.on" : "settings.off");
            if (cameraSmoothingValueText != null) cameraSmoothingValueText.text = $"{s.cameraSmoothing:0}";
            SetText(sprintModeValueText, s.sprintToggle ? "settings.controls.toggle" : "settings.controls.hold");
            SetText(crouchModeValueText, s.crouchToggle ? "settings.controls.toggle" : "settings.controls.hold");
        }

        private void RefreshAccessibilityValues()
        {
            var s = SettingsMenuController.Instance;
            if (s == null) return;

            SetText(subtitlesValueText, s.subtitlesEnabled ? "settings.on" : "settings.off");
            SetText(subtitleBgValueText, s.subtitleBackground ? "settings.on" : "settings.off");
            if (subtitleSizeValueText != null) subtitleSizeValueText.text = s.subtitleSize.ToString();
            SetText(screenShakeValueText, s.screenShakeEnabled ? "settings.on" : "settings.off");
            SetText(motionBlurValueText, s.motionBlurEnabled ? "settings.on" : "settings.off");
            SetText(colorblindValueText, s.colorblindMode switch
            {
                ColorblindMode.Protanopia => "settings.accessibility.colorblind.protanopia",
                ColorblindMode.Deuteranopia => "settings.accessibility.colorblind.deuteranopia",
                ColorblindMode.Tritanopia => "settings.accessibility.colorblind.tritanopia",
                _ => "settings.accessibility.colorblind.none"
            });
        }

        private static string UiScaleKey(UiScaleLevel level) => level switch
        {
            UiScaleLevel.Small => "settings.ui_scale.small",
            UiScaleLevel.Large => "settings.ui_scale.large",
            _ => "settings.ui_scale.medium"
        };

        private static string QualityKey(QualityTier tier) => tier switch
        {
            QualityTier.VeryLow => "settings.quality.very_low",
            QualityTier.Low => "settings.quality.low",
            QualityTier.Medium => "settings.quality.medium",
            QualityTier.Ultra => "settings.quality.ultra",
            _ => "settings.quality.high"
        };

        private static void SetText(Text label, string key)
        {
            if (label == null) return;
            LocalizationManager mgr = LocalizationManager.Instance;
            bool tamil = mgr != null && mgr.CurrentLanguage == Language.Tamil;
            LocalizedFontProvider.Apply(label, tamil);
            label.text = mgr != null ? mgr.GetForDisplay(key) : string.Empty;
        }

        private void ApplyFontsToAllLabels()
        {
            bool tamil = LocalizationManager.Instance != null &&
                         LocalizationManager.Instance.CurrentLanguage == Language.Tamil;
            foreach (Text label in GetComponentsInChildren<Text>(true))
            {
                LocalizedFontProvider.Apply(label, tamil);
            }
        }
    }
}