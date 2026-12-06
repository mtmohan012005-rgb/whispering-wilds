using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WhisperingWilds.Core;
using WhisperingWilds.Localization;
using WhisperingWilds.Online;
using WhisperingWilds.Player;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace WhisperingWilds.UI
{
    /// <summary>
    /// Bottom-left collapsible Co-op Explorer Chat HUD ([T]):
    /// Supports Nearby (25m same-region), Expedition Group, Co-op Room, and direct Whisper channels,
    /// quick Tamil/English callout buttons, and auto-fading incoming message toasts while closed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MultiplayerChatHUD : MonoBehaviour
    {
        public static MultiplayerChatHUD Instance { get; private set; }

        private GameObject panelRoot;
        private GameObject toastRoot;
        private Text toastText;
        private Text headerText;
        private Text historyText;
        private Text statusHintText;
        private InputField chatInput;
        private Button btnNearby;
        private Button btnGroup;
        private Button btnRoom;
        private Button btnWhisper;
        private PlayerInputHandler input;
        private Coroutine toastRoutine;
        private bool isOpen;
        private CursorLockMode prevLockMode = CursorLockMode.Locked;
        private bool prevCursorVisible;

        public bool IsOpen => isOpen;
        public bool IsTypingFocused => isOpen && chatInput != null && chatInput.isFocused;

        public static MultiplayerChatHUD EnsureAttachedToHUDCanvas()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<MultiplayerChatHUD>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            Transform parent = null;
            if (HUDManager.Instance != null)
            {
                var canvas = HUDManager.Instance.GetComponentInParent<Canvas>();
                parent = canvas != null ? canvas.transform : HUDManager.Instance.transform;
            }

            if (parent == null)
            {
                var hudCanvas = GameObject.Find("HUD_Canvas");
                if (hudCanvas != null) parent = hudCanvas.transform;
            }

            GameObject go;
            if (parent != null)
            {
                go = new GameObject("MultiplayerChatHUD", typeof(RectTransform));
                go.transform.SetParent(parent, false);
            }
            else
            {
                go = new GameObject("MultiplayerChatHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                if (Application.isPlaying) DontDestroyOnLoad(go);
                var c = go.GetComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                c.sortingOrder = 320;
                var scaler = go.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            var hud = go.AddComponent<MultiplayerChatHUD>();
            Instance = hud;
            return hud;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            BuildUI();
            if (panelRoot != null) panelRoot.SetActive(false);
            if (toastRoot != null) toastRoot.SetActive(false);
        }

        private void OnEnable()
        {
            MultiplayerSocialManager.OnChatEntryReceived += HandleChatEntry;
            MultiplayerSocialManager.OnSocialUpdated += Refresh;
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged += OnLanguageChanged;
            }
        }

        private void OnDisable()
        {
            MultiplayerSocialManager.OnChatEntryReceived -= HandleChatEntry;
            MultiplayerSocialManager.OnSocialUpdated -= Refresh;
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged -= OnLanguageChanged;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            if (input == null) input = FindAnyObjectByType<PlayerInputHandler>();
            bool typing = IsTypingFocused;

            if (input != null)
            {
                if (!typing && input.ChatTriggered)
                {
                    if (isOpen)
                    {
                        input.ConsumeChat();
                        Close();
                        return;
                    }
                    if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Gameplay)
                    {
                        input.ConsumeChat();
                        Open();
                        return;
                    }
                }
                else if (isOpen && input.CancelTriggered)
                {
                    input.ConsumeCancel();
                    Close();
                    return;
                }
            }

            if (!isOpen) return;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    Close();
                    return;
                }
                if (typing && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                {
                    SubmitInputText();
                }
            }
#else
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return;
            }
            if (typing && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            {
                SubmitInputText();
            }
#endif
        }

        public void Toggle()
        {
            if (isOpen) Close();
            else Open();
        }

        public void Open()
        {
            isOpen = true;
            if (toastRoot != null) toastRoot.SetActive(false);
            if (panelRoot != null) panelRoot.SetActive(true);
            prevLockMode = Cursor.lockState;
            prevCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            MultiplayerSocialManager.EnsureInstance().MarkChatRead();
            Refresh();
            if (chatInput != null)
            {
                chatInput.ActivateInputField();
            }
        }

        public void Close()
        {
            isOpen = false;
            if (panelRoot != null) panelRoot.SetActive(false);
            if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Gameplay)
            {
                Cursor.lockState = prevLockMode;
                Cursor.visible = prevCursorVisible;
            }
        }

        private void OnLanguageChanged(Language _) => Refresh();

        private void HandleChatEntry(ChatHistoryEntry entry)
        {
            Refresh();
            if (isOpen || entry == null || toastRoot == null || toastText == null) return;

            string tag = FormatChannelTag(entry.channel);
            toastText.text = $"{tag} {entry.senderName}: {entry.text}";
            LocalizedFontProvider.Apply(toastText);
            toastRoot.SetActive(true);
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(HideToastAfterDelay());
        }

        private IEnumerator HideToastAfterDelay()
        {
            yield return new WaitForSecondsRealtime(5.5f);
            if (toastRoot != null) toastRoot.SetActive(false);
        }

        public void SubmitInputText()
        {
            if (chatInput == null) return;
            string text = chatInput.text;
            if (string.IsNullOrWhiteSpace(text)) return;

            var social = MultiplayerSocialManager.EnsureInstance();
            if (social.SendChatMessage(text, social.PreferredChannel, social.WhisperTargetId))
            {
                chatInput.text = string.Empty;
            }
            Refresh();
            chatInput.ActivateInputField();
        }

        public void SendQuickCallout(string locKey, string fallback)
        {
            string msg = L(locKey, fallback);
            var social = MultiplayerSocialManager.EnsureInstance();
            social.SendChatMessage(msg, social.PreferredChannel, social.WhisperTargetId);
            Refresh();
        }

        public void Refresh()
        {
            if (panelRoot == null) return;
            var social = MultiplayerSocialManager.EnsureInstance();
            var rt = RealtimeManager.Instance;
            string room = rt != null && !string.IsNullOrEmpty(rt.CurrentRoom) ? rt.CurrentRoom : "Offline";
            string region = rt != null ? rt.LocalRegionId : RealtimeManager.ResolveCurrentSceneRegionId();
            if (headerText != null)
            {
                headerText.text = $"{L("chat.title", "Co-op Explorer Chat [T]")}  •  {region} ({room})";
                LocalizedFontProvider.Apply(headerText);
            }

            SetTabLabel(btnNearby, L("chat.nearby", "Nearby (25m)"), social.PreferredChannel == ChatChannel.Nearby);
            SetTabLabel(btnGroup, L("chat.group", "Group"), social.PreferredChannel == ChatChannel.Group);
            SetTabLabel(btnRoom, L("chat.room", "Room"), social.PreferredChannel == ChatChannel.Room);
            SetTabLabel(btnWhisper, L("chat.whisper", "Whisper"), social.PreferredChannel == ChatChannel.Whisper);

            if (historyText != null)
            {
                var entries = social.ChatHistory;
                var sb = new StringBuilder();
                int start = Mathf.Max(0, entries.Count - 14);
                for (int i = start; i < entries.Count; i++)
                {
                    var e = entries[i];
                    if (sb.Length > 0) sb.Append('\n');
                    sb.Append(FormatChannelTag(e.channel)).Append(' ').Append(e.senderName).Append(": ").Append(e.text);
                }
                if (sb.Length == 0)
                {
                    sb.Append("Vanakkam! Nearby (25m) reaches nearby Tamil Nadu explorers in your region; Group reaches your expedition party anywhere.");
                }
                historyText.text = sb.ToString();
                LocalizedFontProvider.Apply(historyText);
            }

            if (statusHintText != null)
            {
                string notice = !string.IsNullOrEmpty(social.LastSocialNotice) ? social.LastSocialNotice : string.Empty;
                if (social.PreferredChannel == ChatChannel.Whisper && string.IsNullOrEmpty(social.WhisperTargetId))
                {
                    notice = L("chat.need_whisper_target", "Select a nearby or room explorer to whisper.");
                }
                statusHintText.text = notice;
                LocalizedFontProvider.Apply(statusHintText);
            }
        }

        private static string FormatChannelTag(ChatChannel ch)
        {
            switch (ch)
            {
                case ChatChannel.Nearby: return "[Nearby 25m]";
                case ChatChannel.Group: return "[Group]";
                case ChatChannel.Whisper: return "[Whisper]";
                default: return "[Room]";
            }
        }

        private static void SetTabLabel(Button btn, string label, bool selected)
        {
            if (btn == null) return;
            var img = btn.GetComponent<Image>();
            if (img != null) img.color = selected ? new Color(0.20f, 0.52f, 0.44f, 1f) : new Color(0.14f, 0.20f, 0.22f, 0.95f);
            var txt = btn.GetComponentInChildren<Text>();
            if (txt != null)
            {
                txt.text = label;
                LocalizedFontProvider.Apply(txt);
            }
        }

        private static string L(string key, string fallback)
        {
            var loc = LocalizationManager.Instance;
            if (loc == null) return fallback;
            string v = loc.GetForDisplay(key, fallback);
            return string.IsNullOrEmpty(v) ? fallback : v;
        }

        private void BuildUI()
        {
            EnsureEventSystem();

            var rt = GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(22f, 118f);
            rt.sizeDelta = new Vector2(470f, 340f);

            // Toast notification banner when collapsed
            toastRoot = new GameObject("ChatToast", typeof(RectTransform), typeof(Image));
            toastRoot.transform.SetParent(transform, false);
            var tRt = toastRoot.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0f);
            tRt.anchorMax = new Vector2(1f, 0f);
            tRt.pivot = new Vector2(0f, 0f);
            tRt.anchoredPosition = Vector2.zero;
            tRt.sizeDelta = new Vector2(0f, 36f);
            toastRoot.GetComponent<Image>().color = new Color(0.05f, 0.10f, 0.12f, 0.88f);
            toastText = CreateText(toastRoot.transform, "ToastLabel", 13, FontStyle.Normal, new Color(0.88f, 0.96f, 0.92f));
            Stretch(toastText.rectTransform, 10f, 4f);

            // Expanded chat box
            panelRoot = new GameObject("ChatPanel", typeof(RectTransform), typeof(Image));
            panelRoot.transform.SetParent(transform, false);
            var pRt = panelRoot.GetComponent<RectTransform>();
            pRt.anchorMin = Vector2.zero;
            pRt.anchorMax = Vector2.one;
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;
            panelRoot.GetComponent<Image>().color = new Color(0.055f, 0.095f, 0.11f, 0.94f);

            headerText = CreateText(panelRoot.transform, "Header", 14, FontStyle.Bold, new Color(1f, 0.85f, 0.42f));
            Place(headerText.rectTransform, 12f, -8f, 390f, 24f);

            var closeBtn = CreateButton(panelRoot.transform, "CloseBtn", "X", new Color(0.40f, 0.18f, 0.18f), 12);
            Place(closeBtn.GetComponent<RectTransform>(), 426f, -6f, 32f, 24f);
            closeBtn.onClick.AddListener(Close);

            // Channel tabs row
            btnNearby = CreateButton(panelRoot.transform, "TabNearby", "Nearby (25m)", new Color(0.20f, 0.52f, 0.44f), 12);
            Place(btnNearby.GetComponent<RectTransform>(), 12f, -36f, 114f, 26f);
            btnNearby.onClick.AddListener(() => { MultiplayerSocialManager.EnsureInstance().SetPreferredChannel(ChatChannel.Nearby); Refresh(); });

            btnGroup = CreateButton(panelRoot.transform, "TabGroup", "Group", new Color(0.14f, 0.20f, 0.22f), 12);
            Place(btnGroup.GetComponent<RectTransform>(), 130f, -36f, 94f, 26f);
            btnGroup.onClick.AddListener(() => { MultiplayerSocialManager.EnsureInstance().SetPreferredChannel(ChatChannel.Group); Refresh(); });

            btnRoom = CreateButton(panelRoot.transform, "TabRoom", "Room", new Color(0.14f, 0.20f, 0.22f), 12);
            Place(btnRoom.GetComponent<RectTransform>(), 228f, -36f, 94f, 26f);
            btnRoom.onClick.AddListener(() => { MultiplayerSocialManager.EnsureInstance().SetPreferredChannel(ChatChannel.Room); Refresh(); });

            btnWhisper = CreateButton(panelRoot.transform, "TabWhisper", "Whisper", new Color(0.14f, 0.20f, 0.22f), 12);
            Place(btnWhisper.GetComponent<RectTransform>(), 326f, -36f, 102f, 26f);
            btnWhisper.onClick.AddListener(() => { MultiplayerSocialManager.EnsureInstance().SetPreferredChannel(ChatChannel.Whisper); Refresh(); });

            // History log box
            var logBox = new GameObject("HistoryBg", typeof(RectTransform), typeof(Image));
            logBox.transform.SetParent(panelRoot.transform, false);
            Place(logBox.GetComponent<RectTransform>(), 12f, -68f, 446f, 174f);
            logBox.GetComponent<Image>().color = new Color(0.03f, 0.055f, 0.07f, 0.90f);

            historyText = CreateText(logBox.transform, "History", 13, FontStyle.Normal, new Color(0.92f, 0.95f, 0.94f), TextAnchor.LowerLeft);
            Stretch(historyText.rectTransform, 8f, 6f);

            // Quick bilingual callout strip
            var q1 = CreateButton(panelRoot.transform, "QuickVanakkam", L("chat.callout_vanakkam", "Vanakkam!"), new Color(0.18f, 0.34f, 0.30f), 11);
            Place(q1.GetComponent<RectTransform>(), 12f, -248f, 118f, 22f);
            q1.onClick.AddListener(() => SendQuickCallout("chat.callout_vanakkam", "Vanakkam!"));

            var q2 = CreateButton(panelRoot.transform, "QuickTrade", L("chat.callout_trade", "Let's trade!"), new Color(0.24f, 0.34f, 0.42f), 11);
            Place(q2.GetComponent<RectTransform>(), 134f, -248f, 118f, 22f);
            q2.onClick.AddListener(() => SendQuickCallout("chat.callout_trade", "Let's trade!"));

            var q3 = CreateButton(panelRoot.transform, "QuickHelp", L("chat.callout_help", "Over here!"), new Color(0.36f, 0.32f, 0.18f), 11);
            Place(q3.GetComponent<RectTransform>(), 256f, -248f, 118f, 22f);
            q3.onClick.AddListener(() => SendQuickCallout("chat.callout_help", "Over here!"));

            var partyBtn = CreateButton(panelRoot.transform, "OpenHubBtn", "[G] Party", new Color(0.28f, 0.36f, 0.48f), 11);
            Place(partyBtn.GetComponent<RectTransform>(), 378f, -248f, 80f, 22f);
            partyBtn.onClick.AddListener(() => MultiplayerSocialUI.EnsureInstance().Open());

            statusHintText = CreateText(panelRoot.transform, "StatusHint", 11, FontStyle.Italic, new Color(0.98f, 0.84f, 0.50f));
            Place(statusHintText.rectTransform, 12f, -274f, 446f, 18f);

            // Input + Send row
            chatInput = CreateInput(panelRoot.transform, "ChatInput", L("chat.placeholder", "Type message to explorers..."), 240);
            Place(chatInput.GetComponent<RectTransform>(), 12f, -296f, 362f, 32f);

            var sendBtn = CreateButton(panelRoot.transform, "SendBtn", L("chat.send", "Send"), new Color(0.18f, 0.50f, 0.36f), 13);
            Place(sendBtn.GetComponent<RectTransform>(), 380f, -296f, 78f, 32f);
            sendBtn.onClick.AddListener(SubmitInputText);
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
#if ENABLE_INPUT_SYSTEM
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
#else
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif
            if (Application.isPlaying) DontDestroyOnLoad(es);
        }

        private static Text CreateText(Transform parent, string name, int size, FontStyle style, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = LocalizedFontProvider.Font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            LocalizedFontProvider.Apply(t);
            return t;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color color, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var t = CreateText(go.transform, "Label", fontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            t.text = label;
            Stretch(t.rectTransform, 4f, 2f);
            return btn;
        }

        private static InputField CreateInput(Transform parent, string name, string placeholder, int limit)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = new Color(0.10f, 0.16f, 0.18f, 1f);

            var text = CreateText(go.transform, "Text", 13, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
            Stretch(text.rectTransform, 8f, 2f);
            text.raycastTarget = true;

            var hint = CreateText(go.transform, "Placeholder", 13, FontStyle.Italic, new Color(0.62f, 0.68f, 0.68f, 0.85f), TextAnchor.MiddleLeft);
            hint.text = placeholder;
            Stretch(hint.rectTransform, 8f, 2f);

            var field = go.GetComponent<InputField>();
            field.targetGraphic = img;
            field.textComponent = text;
            field.placeholder = hint;
            field.characterLimit = limit;
            field.lineType = InputField.LineType.SingleLine;
            return field;
        }

        private static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void Stretch(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }
    }
}
