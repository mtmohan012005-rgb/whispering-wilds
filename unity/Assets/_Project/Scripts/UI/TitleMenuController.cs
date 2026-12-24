using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using WhisperingWilds.Core;
using WhisperingWilds.Campaign;
using WhisperingWilds.Localization;
using WhisperingWilds.Online;
using WhisperingWilds.Audio;

namespace WhisperingWilds.UI
{
    /// <summary>
    /// Title menu controller for The Whispering Wilds (காட்டு வழி • தடம்).
    ///
    /// Professional Cinematic PC Game Interface:
    /// 1. BEGIN GAME — opens Game Mode Selection (Solo vs Multiplayer)
    /// 2. PREVIOUS JOURNEY — inspect and continue/load existing campaign
    /// 3. BACKUPS & SAVES — local and cloud save management
    /// 4. SETTINGS — audio, display, quality, controls, accessibility
    /// 5. DEVELOPER CREDITS — solo developer Mohanraj
    /// 6. QUIT GAME — confirmation dialog before exit
    ///
    /// Top-Right: ACCOUNT / SIGN IN badge showing signed-in status or Guest.
    /// Does not force account login for solo offline gameplay.
    /// </summary>
    [DisallowMultipleComponent]
    public class TitleMenuController : MonoBehaviour
    {
        public static TitleMenuController Instance { get; private set; }

        [Header("Menu Buttons (Section 1 Structure)")]
        [SerializeField] private Button beginGameButton;
        [SerializeField] private Button previousJourneyButton;
        [SerializeField] private Button backupsSavesButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button quitButton;

        [Header("Legacy Button Aliases (Backward Compatibility)")]
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button coopButton;
        [SerializeField] private Button savedGamesButton;
        [SerializeField] private Button loginButton;

        [Header("Top-Right Account Control")]
        [SerializeField] private Button accountButton;
        [SerializeField] private Text accountStatusText;

        [Header("Panels")]
        [SerializeField] private GameModeSelectionUI gameModeSelectionUI;
        [SerializeField] private SavedGamesUI savedGamesUI;
        [SerializeField] private SaveManagementUI saveManagementUI;
        [SerializeField] private SettingsMenuUI settingsMenu;
        [SerializeField] private CreditsUI creditsUI;
        [SerializeField] private LoginUI loginUI;
        [SerializeField] private ConfirmationDialog confirmationDialog;

        [Header("Title Labels")]
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Text ruleNoticeText;

        [Header("Audio")]
        [SerializeField] private AudioClip menuAmbienceClip;
        [SerializeField] private AudioClip menuMusicClip;

        [Header("Cinematic Intro")]
        [SerializeField] private CinematicIntroController cinematicIntro;

        [Header("Animation")]
        [SerializeField] private MainMenuAnimator mainMenuAnimator;

        [Header("Menu Navigation Container")]
        [SerializeField] private GameObject menuRoot;
        [SerializeField] private GameObject menuContainer;

        [Header("Audio SFX")]
        [SerializeField] private AudioClip clickClip;

        private CampaignFlow campaignFlow;
        private bool _hasPlayedEntrance = false;
        private bool _isTransitioning = false;

        private void Awake()
        {
            Instance = this;
        }

        private void OnEnable()
        {
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged += OnLanguageChanged;
            }
        }

        private void OnDisable()
        {
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged -= OnLanguageChanged;
            }
        }

        private void Start()
        {
            campaignFlow = CampaignFlow.Instance;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetGameState(GameState.MainMenu);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            EnsurePanels();
            BindButtonListeners();

            // Hide modal panels on start
            if (gameModeSelectionUI != null) gameModeSelectionUI.SetVisible(false);
            if (savedGamesUI != null) savedGamesUI.SetVisible(false);
            if (saveManagementUI != null) saveManagementUI.SetVisible(false);
            if (settingsMenu != null) settingsMenu.SetVisible(false);
            if (creditsUI != null) creditsUI.SetVisible(false);
            if (loginUI != null) loginUI.SetVisible(false);

            ApplyLocalizedLabels();
            UpdateAccountBadge();

            bool anyModalOpen = IsSubmenuOpen();
            SetMainMenuVisible(!anyModalOpen, instant: true);
            // Check if continue/previous journey should be enabled
            UpdateJourneyButtonsInteractable();

            if (loginUI != null)
            {
                loginUI.OnBackToMenu += OnLoginClosed;
            }

            // Only trigger delayed entrance if there is NO CinematicIntroController present
            if (cinematicIntro == null)
            {
                StartCoroutine(StartMenuAnimationDelayed());
            }

            // Ensure audio systems are present and start menu ambience/music from boot.
            EnsureAudioSystemsInitialized();

            if (AudioManager.Instance != null)
            {
                // Ensure an AudioListener exists so audio is audible.
                if (FindAnyObjectByType<AudioListener>() == null && Camera.main != null)
                {
                    Camera.main.gameObject.AddComponent<AudioListener>();
                }
                else if (FindAnyObjectByType<AudioListener>() == null)
                {
                    var listenerGo = new GameObject("MainAudioListener");
                    listenerGo.AddComponent<AudioListener>();
                }

                // Layered Tamil Nadu menu soundscape (breeze + temple/village bed +
                // gentle bird life). It crossfades in; nothing starts abruptly.
                AudioManager.Instance.PlayMenuSoundscape(3f);

                // Menu music (music bus) - if intro is not playing, start/crossfade to menu theme.
                if (menuMusicClip == null)
                {
                    menuMusicClip = Resources.Load<AudioClip>("Audio/Music/bgm_main_menu")
                        ?? Resources.Load<AudioClip>("Audio/Music/Region/bgm_main_menu")
                        ?? Resources.Load<AudioClip>("bgm_main_menu");
                }
                bool introPlaying = cinematicIntro != null && cinematicIntro.IsPlaying;
                if (!introPlaying && menuMusicClip != null)
                {
                    AudioManager.Instance.PlayMusic(menuMusicClip, 1.5f);
                }
            }

            // Environmental soundscape (ambience layers). Avoid routing BGM through ambience for menu.
            if (RegionalSoundscapeManager.Instance != null)
            {
                // Keep regional ambience system initialized; menu uses AudioManager for ambience/music separation.
                RegionalSoundscapeManager.Instance.EnsureInitialized();
            }
        }

        private void Update()
        {
            // Update account badge when sign-in state changes
            UpdateAccountBadge();

            // ESC closes any open panel safely
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                HandleEscapeKey();
            }
#else
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                HandleEscapeKey();
            }
#endif
        }

        private void BindButtonListeners()
        {
            // 1. Begin Game
            Button btnBegin = beginGameButton != null ? beginGameButton : newGameButton;
            if (btnBegin != null)
            {
                btnBegin.onClick.RemoveListener(OnBeginGameClicked);
                btnBegin.onClick.AddListener(OnBeginGameClicked);
            }

            // 2. Previous Journey
            Button btnPrev = previousJourneyButton != null ? previousJourneyButton : continueButton;
            if (btnPrev != null)
            {
                btnPrev.onClick.RemoveListener(OnPreviousJourneyClicked);
                btnPrev.onClick.AddListener(OnPreviousJourneyClicked);
            }

            // 3. Backups & Saves
            Button btnBackups = backupsSavesButton != null ? backupsSavesButton : savedGamesButton;
            if (btnBackups != null)
            {
                btnBackups.onClick.RemoveListener(OnBackupsSavesClicked);
                btnBackups.onClick.AddListener(OnBackupsSavesClicked);
            }

            // 4. Settings
            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveListener(OnSettingsClicked);
                settingsButton.onClick.AddListener(OnSettingsClicked);
            }

            // 5. Credits
            if (creditsButton != null)
            {
                creditsButton.onClick.RemoveListener(OnCreditsClicked);
                creditsButton.onClick.AddListener(OnCreditsClicked);
            }

            // 6. Quit Game
            if (quitButton != null)
            {
                quitButton.onClick.RemoveListener(OnQuitClicked);
                quitButton.onClick.AddListener(OnQuitClicked);
            }

            // Account / Sign In control
            Button btnAcc = accountButton != null ? accountButton : loginButton;
            if (btnAcc != null)
            {
                btnAcc.onClick.RemoveListener(OnAccountClicked);
                btnAcc.onClick.AddListener(OnAccountClicked);
            }
        }

        private void UpdateJourneyButtonsInteractable()
        {
            bool hasValidSave = CampaignFlow.CanContinue() || SaveSystem.HasValidSave();

            Button btnPrev = previousJourneyButton != null ? previousJourneyButton : continueButton;
            if (btnPrev != null)
            {
                btnPrev.interactable = hasValidSave;
            }

            if (continueButton != null && continueButton != btnPrev)
            {
                continueButton.interactable = hasValidSave;
            }
        }

        public void UpdateAccountBadge()
        {
            if (accountStatusText == null) return;

            LocalizedFontProvider.Apply(accountStatusText, IsTamilActive());
            AuthService auth = AuthService.Instance;

            string identity;
            if (auth != null && auth.IsSignedIn && auth.CurrentUser != null)
            {
                identity = !string.IsNullOrEmpty(auth.CurrentUser.email)
                    ? auth.CurrentUser.email
                    : (!string.IsNullOrEmpty(auth.CurrentUser.displayName) ? auth.CurrentUser.displayName : "Account");
                identity = $"👤 {identity}";
                if (accountButton != null) accountButton.gameObject.SetActive(true);
            }
            else
            {
                // No guest label: the status box still reports the backend state.
                identity = string.Empty;
            }

            string backend;
            BackendFailoverManager failover = BackendFailoverManager.Instance;
            if (failover == null || failover.ActiveEndpoint == BackendEndpoint.None)
            {
                backend = "☁ Offline";
            }
            else if (failover.ActiveEndpoint == BackendEndpoint.LaptopBackup)
            {
                backend = "☁ Laptop Backup";
            }
            else
            {
                backend = "☁ Primary";
            }

            accountStatusText.text = string.IsNullOrEmpty(identity) ? backend : $"{identity}  •  {backend}";
            accountStatusText.resizeTextForBestFit = true;
            accountStatusText.resizeTextMinSize = 10;
            accountStatusText.resizeTextMaxSize = 16;
            accountStatusText.horizontalOverflow = HorizontalWrapMode.Overflow;
            accountStatusText.gameObject.SetActive(true);
        }

        private static bool IsTamilActive()
        {
            return LocalizationManager.Instance != null &&
                   LocalizationManager.Instance.CurrentLanguage == Language.Tamil;
        }

        private void OnDestroy()
        {
            if (loginUI != null)
            {
                loginUI.OnBackToMenu -= OnLoginClosed;
            }
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged -= OnLanguageChanged;
            }
            if (Instance == this) Instance = null;
        }

        private System.Collections.IEnumerator StartMenuAnimationDelayed()
        {
            yield return null;
            yield return null;

            OnIntroCompleted();
        }

        /// <summary>
        /// Called when the cinematic intro finishes or is skipped.
        /// Activates the menu root and plays the visible entrance animation.
        /// </summary>
        public void CompleteIntro()
        {
            OnIntroCompleted();
        }

        public void OnIntroCompleted()
        {
            if (_hasPlayedEntrance) return;
            _hasPlayedEntrance = true;

            EnsurePanels();

            if (menuRoot != null)
            {
                menuRoot.SetActive(true);
            }
            // Only show main menu buttons if no submenu is currently open.
            if (!IsSubmenuOpen())
            {
                SetMainMenuVisible(true, instant: true);
            }

            // Smooth crossfade from intro music to main menu music on the music bus.
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.TransitionToSnapshot("MainMenu", 0.75f);
                if (menuMusicClip == null)
                {
                    menuMusicClip = Resources.Load<AudioClip>("Audio/Music/bgm_main_menu")
                        ?? Resources.Load<AudioClip>("Audio/Music/Region/bgm_main_menu")
                        ?? Resources.Load<AudioClip>("bgm_main_menu");
                }
                if (menuMusicClip != null)
                {
                    AudioManager.Instance.PlayMusic(menuMusicClip, 2.0f);
                }
            }

            MainMenuAnimator animator = mainMenuAnimator != null ? mainMenuAnimator : FindAnyObjectByType<MainMenuAnimator>();
            if (animator != null)
            {
                animator.ResetAnimationState();
                animator.PlayEntrance();
            }
        }

        public void ResetForReplay()
        {
            _hasPlayedEntrance = false;
            CloseAllModals(restoreMainMenu: false);
            SetMainMenuVisible(false, instant: true);
        }

        private void OnLanguageChanged(Language language)
        {
            ApplyLocalizedLabels();
            gameModeSelectionUI?.ApplyLocalizedLabels();
            savedGamesUI?.ApplyLocalizedLabels();
            saveManagementUI?.ApplyLocalizedLabels();
            creditsUI?.ApplyLocalizedLabels();
            loginUI?.ApplyLocalizedLabels();
        }

        private void PlayClickSound()
        {
            if (clickClip == null)
            {
                clickClip = Resources.Load<AudioClip>("Audio/UI/ui_click")
                    ?? Resources.Load<AudioClip>("Audio/ui_click")
                    ?? Resources.Load<AudioClip>("ui_click");
            }
            if (clickClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayUISound(clickClip, 0.65f);
            }
        }

        // ====================================================================
        // BUTTON HANDLERS
        // ====================================================================

        /// <summary>
        /// 1. BEGIN GAME: Opens cinematic Game Mode Selection (Solo vs Multiplayer).
        /// </summary>
        private bool IsSubmenuOpen()
        {
            return (gameModeSelectionUI != null && gameModeSelectionUI.IsVisible())
                || (savedGamesUI != null && savedGamesUI.IsVisible())
                || (saveManagementUI != null && saveManagementUI.IsVisible())
                || (settingsMenu != null && settingsMenu.IsVisible)
                || (creditsUI != null && creditsUI.IsVisible())
                || (loginUI != null && loginUI.gameObject.activeSelf)
                || CoopLobbyUI.IsOpen
                || (confirmationDialog != null && confirmationDialog.IsVisible);
        }

        private void SetMainMenuVisible(bool visible, bool instant = false)
        {
            if (menuContainer == null)
            {
                // Fallback: keep menuRoot active but prevent interaction when hidden if needed.
                if (menuRoot != null)
                {
                    var rootCg = menuRoot.GetComponent<CanvasGroup>();
                    if (rootCg != null)
                    {
                        rootCg.interactable = visible;
                        rootCg.blocksRaycasts = visible;
                    }
                }
                return;
            }

            var cg = menuContainer.GetComponent<CanvasGroup>();
            if (cg == null) cg = menuContainer.AddComponent<CanvasGroup>();

            if (instant)
            {
                menuContainer.SetActive(visible);
                cg.alpha = visible ? 1f : 0f;
                cg.interactable = visible;
                cg.blocksRaycasts = visible;
                return;
            }

            if (visible)
            {
                menuContainer.SetActive(true);
                cg.alpha = 1f;
                cg.interactable = true;
                cg.blocksRaycasts = true;
            }
            else
            {
                cg.alpha = 0f;
                cg.interactable = false;
                cg.blocksRaycasts = false;
                menuContainer.SetActive(false);
            }
        }

        private void OpenSubmenu(Action openAction)
        {
            CloseAllModals(restoreMainMenu: false);
            SetMainMenuVisible(false, instant: true);
            openAction?.Invoke();

            // Safety: if nothing ended up visible, restore menu.
            if (!IsSubmenuOpen())
            {
                SetMainMenuVisible(true, instant: true);
            }
        }

        /// <summary>
        /// Called by submenu panels when they close so the main menu can be restored.
        /// </summary>
        public void OnSubmenuClosed()
        {
            // Defer one frame to allow panel SetActive(false) to apply.
            if (isActiveAndEnabled) StartCoroutine(RestoreMenuIfNoSubmenuOpen());
            else if (!IsSubmenuOpen())
            {
                SetMainMenuVisible(true, instant: true);
                ApplyLocalizedLabels();
            }
        }

        private System.Collections.IEnumerator RestoreMenuIfNoSubmenuOpen()
        {
            yield return null;
            if (!IsSubmenuOpen())
            {
                SetMainMenuVisible(true, instant: true);
                UpdateJourneyButtonsInteractable();
                ApplyLocalizedLabels();
                RestoreFocus();
            }
        }

        public void OnBeginGameClicked()
        {
            OpenSubmenu(() =>
            {
                if (gameModeSelectionUI != null)
                {
                    gameModeSelectionUI.SetVisible(true);
                }
                else
                {
                    // Fallback: check confirmation before starting new game
                    OnNewGameClicked();
                }
            });
        }

        /// <summary>
        /// 2. PREVIOUS JOURNEY: Opens SavedGamesUI to inspect and continue save.
        /// </summary>
        public void OnPreviousJourneyClicked()
        {
            OpenSubmenu(() =>
            {
                if (savedGamesUI != null)
                {
                    savedGamesUI.SetVisible(true);
                }
                else
                {
                    OnContinueClicked();
                }
            });
        }

        /// <summary>
        /// 3. BACKUPS & SAVES: Opens local and cloud save management screen.
        /// </summary>
        public void OnBackupsSavesClicked()
        {
            OpenSubmenu(() =>
            {
                if (saveManagementUI != null)
                {
                    saveManagementUI.SetVisible(true);
                }
                else if (savedGamesUI != null)
                {
                    savedGamesUI.SetVisible(true);
                }
            });
        }

        /// <summary>
        /// 4. SETTINGS: Opens settings screen.
        /// </summary>
        public void OnSettingsClicked()
        {
            OpenSubmenu(() =>
            {
                if (settingsMenu != null)
                {
                    settingsMenu.SetVisible(true);
                }
            });
        }

        /// <summary>
        /// 5. DEVELOPER CREDITS: Opens credits screen.
        /// </summary>
        public void OnCreditsClicked()
        {
            OpenSubmenu(() =>
            {
                if (creditsUI != null)
                {
                    creditsUI.SetVisible(true);
                }
            });
        }

        /// <summary>
        /// 6. QUIT GAME: Shows quit confirmation dialog.
        /// </summary>
        public void OnQuitClicked()
        {
            ConfirmationDialog dialog = confirmationDialog != null ? confirmationDialog : ConfirmationDialog.Instance;
            if (dialog != null)
            {
                dialog.Show("dialog.quit_confirm", ExecuteQuit, null);
            }
            else
            {
                ExecuteQuit();
            }
        }

        private void ExecuteQuit()
        {
            Debug.Log("<color=#FFAA00><b>[TitleMenuController]</b></color> Quitting game...");
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        /// <summary>
        /// TOP-RIGHT ACCOUNT: Opens login / account screen with smooth slide and fade transitions.
        /// </summary>
        public void OnAccountClicked()
        {
            if (_isTransitioning) return;
            if (loginUI != null && loginUI.gameObject.activeSelf) return;

            _isTransitioning = true;
            PlayClickSound();

            // Close other submenus but keep menu hidden for login transition flow.
            CloseAllModals(restoreMainMenu: false);

            if (menuContainer != null)
            {
                StartCoroutine(TransitionMenuContainer(false, () =>
                {
                    if (loginUI != null)
                    {
                        loginUI.TransitionIn(() =>
                        {
                            _isTransitioning = false;
                        });
                    }
                    else
                    {
                        _isTransitioning = false;
                        SetMainMenuVisible(true, instant: true);
                    }
                }));
            }
            else
            {
                if (loginUI != null)
                {
                    loginUI.TransitionIn(() =>
                    {
                        _isTransitioning = false;
                    });
                }
                else
                {
                    _isTransitioning = false;
                    SetMainMenuVisible(true, instant: true);
                }
            }
        }

        public void OnLoginClosed()
        {
            if (_isTransitioning) return;
            _isTransitioning = true;

            if (loginUI != null && loginUI.gameObject.activeSelf)
            {
                loginUI.TransitionOut(() =>
                {
                    if (menuContainer != null)
                    {
                        menuContainer.SetActive(true);
                        StartCoroutine(TransitionMenuContainer(true, () =>
                        {
                            _isTransitioning = false;
                            UpdateAccountBadge();
                            OnSubmenuClosed();
                        }));
                    }
                    else
                    {
                        _isTransitioning = false;
                        UpdateAccountBadge();
                        OnSubmenuClosed();
                    }
                });
            }
            else
            {
                if (menuContainer != null)
                {
                    menuContainer.SetActive(true);
                    StartCoroutine(TransitionMenuContainer(true, () =>
                    {
                        _isTransitioning = false;
                        UpdateAccountBadge();
                        OnSubmenuClosed();
                    }));
                }
                else
                {
                    _isTransitioning = false;
                    UpdateAccountBadge();
                    OnSubmenuClosed();
                }
            }
        }

        private void RestoreFocus()
        {
            var btn = beginGameButton != null ? beginGameButton : newGameButton;
            if (btn != null && UnityEngine.EventSystems.EventSystem.current != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(btn.gameObject);
            }
        }

        private System.Collections.IEnumerator TransitionMenuContainer(bool show, Action onComplete)
        {
            if (menuContainer == null)
            {
                onComplete?.Invoke();
                yield break;
            }

            var cg = menuContainer.GetComponent<CanvasGroup>();
            if (cg == null) cg = menuContainer.AddComponent<CanvasGroup>();

            var rt = menuContainer.GetComponent<RectTransform>();
            // Preserve the menu's designed anchored position (set by layout/scene) instead of forcing
            // a hard-coded offset that can push the menu off-screen at different resolutions.
            Vector2 basePos = rt.anchoredPosition;
            if (show && Mathf.Abs(basePos.x) < 0.01f && Mathf.Abs(basePos.y) < 0.01f)
            {
                // Fallback only when the container has no meaningful position yet.
                basePos = new Vector2(0f, -40f);
            }

            float duration = 0.25f;
            float elapsed = 0f;
            float startAlpha = cg.alpha;
            float endAlpha = show ? 1f : 0f;
            Vector2 startPos = show ? basePos + new Vector2(-30f, 0f) : rt.anchoredPosition;
            Vector2 endPos = show ? basePos : basePos + new Vector2(-30f, 0f);

            cg.interactable = false;
            cg.blocksRaycasts = false;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = t * t * (3f - 2f * t);

                cg.alpha = Mathf.Lerp(startAlpha, endAlpha, smoothT);
                rt.anchoredPosition = Vector2.Lerp(startPos, endPos, smoothT);
                yield return null;
            }

            cg.alpha = endAlpha;
            rt.anchoredPosition = endPos;
            cg.interactable = show;
            cg.blocksRaycasts = show;

            if (!show)
            {
                menuContainer.SetActive(false);
            }

            onComplete?.Invoke();
        }

        // Legacy Aliases
        public void OnNewGameClicked()
        {
            if (SaveSystem.HasValidSave())
            {
                ConfirmationDialog dialog = confirmationDialog != null ? confirmationDialog : ConfirmationDialog.Instance;
                if (dialog != null)
                {
                    dialog.Show("menu.new_game_confirm", ExecuteNewGame, null);
                    return;
                }
            }
            ExecuteNewGame();
        }

        private void ExecuteNewGame()
        {
            RealtimeManager.Instance?.EnterSoloMode();
            Debug.Log("<color=#00FF88><b>[TitleMenuController]</b></color> Starting New Game -> Chennai George Town...");

            if (campaignFlow != null)
            {
                campaignFlow.StartNewGame();
                return;
            }

            CampaignFlow.ResetCampaignForNewGame();
            SaveSystem.DeleteSave();
            SaveManager.PendingSaveToRestore = null;
            CampaignFlow.RequestNewGameEnter();
            CampaignFlow.RequestCampaignEntry("chennai");
        }

        public void OnContinueClicked()
        {
            RealtimeManager.Instance?.EnterSoloMode();
            if (campaignFlow != null)
            {
                campaignFlow.ContinueGame();
                return;
            }

            var save = SaveSystem.LoadGame();
            if (save == null || string.IsNullOrEmpty(save.currentRegionId))
            {
                SaveManager.PendingSaveToRestore = null;
                return;
            }

            SaveManager.PendingSaveToRestore = save;
            CampaignFlow.RequestCampaignEntry(save.currentRegionId);
        }

        public void OnCoopClicked()
        {
            // Single-modal rule: close every other container before the co-op
            // lobby opens, and keep the main menu hidden behind it.
            CloseAllModals(restoreMainMenu: false);
            SetMainMenuVisible(false, instant: true);
            CoopLobbyUI.Show();
        }

        public void OnLoginClicked()
        {
            OnAccountClicked();
        }

        public void OnSavedGamesClicked()
        {
            OnPreviousJourneyClicked();
        }

        private void HandleEscapeKey()
        {
            if (gameModeSelectionUI != null && gameModeSelectionUI.IsVisible())
            {
                gameModeSelectionUI.SetVisible(false);
                OnSubmenuClosed();
                return;
            }
            if (saveManagementUI != null && saveManagementUI.IsVisible())
            {
                saveManagementUI.SetVisible(false);
                OnSubmenuClosed();
                return;
            }
            if (savedGamesUI != null && savedGamesUI.IsVisible())
            {
                savedGamesUI.SetVisible(false);
                OnSubmenuClosed();
                return;
            }
            if (settingsMenu != null && settingsMenu.IsVisible)
            {
                settingsMenu.SetVisible(false);
                OnSubmenuClosed();
                return;
            }
            if (creditsUI != null && creditsUI.IsVisible())
            {
                creditsUI.SetVisible(false);
                OnSubmenuClosed();
                return;
            }
            if (loginUI != null && loginUI.gameObject.activeSelf)
            {
                OnLoginClosed();
                return;
            }
            if (confirmationDialog != null && confirmationDialog.IsVisible)
            {
                confirmationDialog.Dismiss();
                if (!IsSubmenuOpen()) SetMainMenuVisible(true, instant: true);
                return;
            }

            // If no modal is open, pressing ESC on main menu prompts quit confirmation
            OnQuitClicked();
        }

        public void CloseAllModals(bool restoreMainMenu = true)
        {
            if (gameModeSelectionUI != null) gameModeSelectionUI.SetVisible(false);
            if (savedGamesUI != null) savedGamesUI.SetVisible(false);
            if (saveManagementUI != null) saveManagementUI.SetVisible(false);
            if (settingsMenu != null) settingsMenu.SetVisible(false);
            if (creditsUI != null) creditsUI.SetVisible(false);
            if (loginUI != null && loginUI.gameObject.activeSelf)
            {
                loginUI.SetVisible(false);
            }
            if (CoopLobbyUI.IsOpen) CoopLobbyUI.Hide();
            if (confirmationDialog != null) confirmationDialog.Dismiss();

            if (restoreMainMenu && !IsSubmenuOpen())
            {
                SetMainMenuVisible(true, instant: true);
            }
        }

        private void EnsurePanels()
        {
            if (gameModeSelectionUI == null) gameModeSelectionUI = FindAnyObjectByType<GameModeSelectionUI>();
            if (savedGamesUI == null) savedGamesUI = FindAnyObjectByType<SavedGamesUI>();
            if (saveManagementUI == null) saveManagementUI = FindAnyObjectByType<SaveManagementUI>();
            if (settingsMenu == null) settingsMenu = FindAnyObjectByType<SettingsMenuUI>();
            if (creditsUI == null) creditsUI = FindAnyObjectByType<CreditsUI>();
            if (loginUI == null) loginUI = FindAnyObjectByType<LoginUI>();
            if (confirmationDialog == null) confirmationDialog = FindAnyObjectByType<ConfirmationDialog>();
            if (mainMenuAnimator == null) mainMenuAnimator = FindAnyObjectByType<MainMenuAnimator>();
            if (menuRoot == null)
            {
                var mr = transform.Find("MenuRoot");
                if (mr != null) menuRoot = mr.gameObject;
            }
            if (menuContainer == null)
            {
                var mc = transform.Find("MenuRoot/MenuContainer");
                if (mc != null) menuContainer = mc.gameObject;
            }
        }

        private static void EnsureAudioSystemsInitialized()
        {
            if (AudioManager.Instance == null)
            {
                var existing = FindAnyObjectByType<AudioManager>();
                if (existing == null)
                {
                    var audioGo = new GameObject("AudioManager");
                    DontDestroyOnLoad(audioGo);
                    audioGo.AddComponent<AudioManager>();
                }
            }

            if (RegionalSoundscapeManager.Instance == null)
            {
                var existing = FindAnyObjectByType<RegionalSoundscapeManager>();
                if (existing == null)
                {
                    var soundscapeGo = new GameObject("RegionalSoundscapeManager");
                    DontDestroyOnLoad(soundscapeGo);
                    var soundscape = soundscapeGo.AddComponent<RegionalSoundscapeManager>();
                    soundscape.EnsureInitialized();
                }
                else
                {
                    existing.EnsureInitialized();
                }
            }
        }

        public void ApplyLocalizedLabels()
        {
            LocalizationManager mgr = LocalizationManager.Instance;
            if (mgr == null) return;

            // Main Title
            if (titleText != null)
            {
                LocalizedFontProvider.Apply(titleText);
                titleText.text = mgr.GetForDisplay("menu.title");
            }
            if (subtitleText != null)
            {
                LocalizedFontProvider.Apply(subtitleText);
                subtitleText.text = mgr.GetForDisplay("menu.subtitle");
            }

            // Buttons
            SetButtonLabel(beginGameButton, mgr.GetForDisplay("menu.begin_game"));
            SetButtonLabel(newGameButton, mgr.GetForDisplay("menu.begin_game"));

            SetButtonLabel(previousJourneyButton, mgr.GetForDisplay("menu.previous_journey"));
            SetButtonLabel(continueButton, mgr.GetForDisplay("menu.previous_journey"));

            SetButtonLabel(backupsSavesButton, mgr.GetForDisplay("menu.backups_saves"));
            SetButtonLabel(savedGamesButton, mgr.GetForDisplay("menu.backups_saves"));

            SetButtonLabel(settingsButton, mgr.GetForDisplay("menu.settings"));
            SetButtonLabel(creditsButton, mgr.GetForDisplay("menu.credits"));
            SetButtonLabel(quitButton, mgr.GetForDisplay("menu.quit"));

            UpdateAccountBadge();
            UpdateJourneyButtonsInteractable();
        }

        private static void SetButtonLabel(Button button, string text)
        {
            if (button == null) return;
            var label = button.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                LocalizedFontProvider.Apply(label);
                label.text = text;
            }
        }
    }
}
