using System;
using System.Collections.Generic;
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
    /// Full Co-op Social Hub ([G]):
    /// Tab 1 — Nearby &amp; Room Peers with real-time regional distance, Whisper, Add Friend, Group Invite &amp; Trade.
    /// Tab 2 — Friends Roster with Add Explorer, Incoming Friend Requests, Room Invites &amp; Invite-to-Room.
    /// Tab 3 — Expedition Group (up to 5 explorers) with Ready toggle, Region/Objective sync, &amp; Leave.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MultiplayerSocialUI : MonoBehaviour
    {
        public static MultiplayerSocialUI Instance { get; private set; }

        public enum HubTab
        {
            Peers = 0,
            Friends = 1,
            Group = 2
        }

        private static readonly string[] TamilNaduRegions =
        {
            "chennai", "thanjavur", "pichavaram", "chettinad", "mamallapuram", "nilgiris", "madurai", "agasthyamalai", "kanyakumari"
        };

        private GameObject panelRoot;
        private Text titleText;
        private Text summaryText;
        private Text feedbackText;
        private Transform listContainer;
        private Button tabPeersBtn;
        private Button tabFriendsBtn;
        private Button tabGroupBtn;
        private HubTab activeTab = HubTab.Peers;
        private GameState stateBeforeOpen = GameState.Gameplay;
        private PlayerInputHandler input;
        private int selectedRegionIdx;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        public static MultiplayerSocialUI EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindAnyObjectByType<MultiplayerSocialUI>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var go = new GameObject("MultiplayerSocialUI");
            if (Application.isPlaying) DontDestroyOnLoad(go);
            Instance = go.AddComponent<MultiplayerSocialUI>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
            BuildUI();
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            MultiplayerSocialManager.OnSocialUpdated += RefreshIfOpen;
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged += OnLanguageChanged;
            }
        }

        private void OnDisable()
        {
            MultiplayerSocialManager.OnSocialUpdated -= RefreshIfOpen;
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
            bool typing = MultiplayerChatHUD.Instance != null && MultiplayerChatHUD.Instance.IsTypingFocused;
            if (!typing && IsFocusedInOwnInput()) typing = true;

            if (input != null)
            {
                if (!typing && input.PartyHubTriggered)
                {
                    if (IsOpen)
                    {
                        input.ConsumePartyHub();
                        Close();
                        return;
                    }
                    if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Gameplay)
                    {
                        input.ConsumePartyHub();
                        Open(activeTab);
                        return;
                    }
                }
                else if (IsOpen && input.CancelTriggered)
                {
                    input.ConsumeCancel();
                    Close();
                    return;
                }
            }

            if (!IsOpen) return;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
#else
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
            }
#endif
        }

        private bool IsFocusedInOwnInput()
        {
            if (!IsOpen || EventSystem.current == null || EventSystem.current.currentSelectedGameObject == null) return false;
            var f = EventSystem.current.currentSelectedGameObject.GetComponent<InputField>();
            return f != null && f.isFocused && f.transform.IsChildOf(transform);
        }

        private void OnLanguageChanged(Language _) => RefreshIfOpen();

        private void RefreshIfOpen()
        {
            if (IsOpen) Refresh();
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open(activeTab);
        }

        public void Open(HubTab tab = HubTab.Peers)
        {
            activeTab = tab;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Paused)
            {
                stateBeforeOpen = GameManager.Instance.CurrentState;
                GameManager.Instance.SetGameState(GameState.Paused);
            }
            if (panelRoot != null) panelRoot.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Refresh();
        }

        public void Close()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused)
            {
                GameManager.Instance.SetGameState(stateBeforeOpen == GameState.Paused ? GameState.Gameplay : stateBeforeOpen);
            }
        }

        public void Refresh()
        {
            if (panelRoot == null || listContainer == null) return;

            var social = MultiplayerSocialManager.EnsureInstance();
            var rt = RealtimeManager.Instance;

            if (titleText != null)
            {
                titleText.text = L("social.hub_title", "Co-op Friends, Nearby Peers & Expedition Party [G]");
                LocalizedFontProvider.Apply(titleText);
            }

            string room = rt != null && !string.IsNullOrEmpty(rt.CurrentRoom) ? $"Room {rt.CurrentRoom} ({rt.PlayerCount}/{rt.MaxPlayers})" : "Offline Single-Player";
            string region = rt != null ? rt.LocalRegionId : RealtimeManager.ResolveCurrentSceneRegionId();
            if (summaryText != null)
            {
                summaryText.text = $"{room}  •  Region: {region}  •  Friends: {social.Friends.Count}  •  Pending Invites: {social.PendingIncomingFriends.Count + social.PendingRoomInvites.Count + social.PendingGroupInvites.Count}";
                LocalizedFontProvider.Apply(summaryText);
            }

            if (feedbackText != null)
            {
                feedbackText.text = social.LastSocialNotice ?? string.Empty;
                LocalizedFontProvider.Apply(feedbackText);
            }

            StyleTabButton(tabPeersBtn, L("social.peers_tab", "Nearby & Room Peers"), activeTab == HubTab.Peers);
            StyleTabButton(tabFriendsBtn, L("social.friends_tab", "Friends"), activeTab == HubTab.Friends);
            StyleTabButton(tabGroupBtn, L("social.group_tab", "Expedition Group"), activeTab == HubTab.Group);

            for (int i = listContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(listContainer.GetChild(i).gameObject);
            }

            switch (activeTab)
            {
                case HubTab.Peers:
                    BuildPeersTab(social, rt);
                    break;
                case HubTab.Friends:
                    BuildFriendsTab(social, rt);
                    break;
                case HubTab.Group:
                    BuildGroupTab(social, rt);
                    break;
            }
        }

        private void BuildPeersTab(MultiplayerSocialManager social, RealtimeManager rt)
        {
            if (rt == null || string.IsNullOrEmpty(rt.CurrentRoom))
            {
                AddNoticeLine("Offline single-player mode. Press [F8] to Host or Join a Co-op Expedition Room with up to 5 explorers.");
                var lobbyRow = CreateRow(36f);
                AddButton(lobbyRow, "Open Co-op Lobby [F8]", new Color(0.18f, 0.48f, 0.42f), 220f, () =>
                {
                    Close();
                    CoopLobbyUI.Show();
                });
                return;
            }

            var peers = rt.GetPeerSnapshots();
            if (peers.Count == 0)
            {
                AddNoticeLine($"Room {rt.CurrentRoom}: No other explorers connected yet. Invite friends from the Friends tab!");
                return;
            }

            for (int i = 0; i < peers.Count; i++)
            {
                var p = peers[i];
                string captureId = p.id;
                string captureName = p.name;
                string dist = p.isSameRegion ? $"{p.regionId} • {p.distanceMeters:F0}m" : $"{p.regionId} • distant";

                var row = CreateRow(38f);
                AddLabel(row, $"{p.name}  [{dist}]", 14, Color.white, 430f);

                AddButton(row, L("social.whisper_btn", "Whisper"), new Color(0.22f, 0.42f, 0.56f), 100f, () =>
                {
                    social.SetWhisperTarget(captureId);
                    MultiplayerChatHUD.EnsureAttachedToHUDCanvas()?.Open();
                });

                AddButton(row, L("social.friend_btn", "Add Friend"), new Color(0.20f, 0.48f, 0.34f), 110f, () =>
                {
                    social.SendFriendRequest(captureName, out _);
                    Refresh();
                });

                AddButton(row, L("social.party_btn", "Invite Group"), new Color(0.42f, 0.36f, 0.20f), 115f, () =>
                {
                    social.InviteToGroup(captureId, out _);
                    Refresh();
                });

                AddButton(row, L("social.trade_btn", "Trade"), new Color(0.50f, 0.32f, 0.22f), 90f, () =>
                {
                    Close();
                    social.TryInvitePeerToTrade(captureId, out _);
                });
            }
        }

        private void BuildFriendsTab(MultiplayerSocialManager social, RealtimeManager rt)
        {
            // Add Friend input bar
            var addRow = CreateRow(38f);
            var nameField = CreateRowInput(addRow, "Explorer name...", 360f);
            AddButton(addRow, L("friends.add", "Add Explorer"), new Color(0.18f, 0.50f, 0.36f), 160f, () =>
            {
                social.SendFriendRequest(nameField.text, out _);
                Refresh();
            });

            // Pending Room Invites
            for (int i = 0; i < social.PendingRoomInvites.Count; i++)
            {
                var inv = social.PendingRoomInvites[i];
                var row = CreateRow(36f);
                AddLabel(row, L("friends.room_invite_toast", "{0} invited you to Co-op Room {1}!", inv.fromName, inv.roomCode), 13, new Color(1f, 0.90f, 0.48f), 620f);
                AddButton(row, "Join", new Color(0.18f, 0.54f, 0.34f), 100f, () =>
                {
                    social.AcceptRoomInvite(inv);
                    Close();
                });
                AddButton(row, "Dismiss", new Color(0.42f, 0.20f, 0.20f), 100f, () =>
                {
                    social.DismissRoomInvite(inv);
                    Refresh();
                });
            }

            // Incoming Friend Requests
            for (int i = 0; i < social.PendingIncomingFriends.Count; i++)
            {
                var req = social.PendingIncomingFriends[i];
                string captureFrom = req.fromHandle;
                var row = CreateRow(36f);
                AddLabel(row, $"Friend Request from {req.fromName}", 14, new Color(0.75f, 0.96f, 0.85f), 620f);
                AddButton(row, "Accept", new Color(0.18f, 0.54f, 0.34f), 100f, () =>
                {
                    social.RespondToFriendRequest(captureFrom, true, out _);
                    Refresh();
                });
                AddButton(row, "Decline", new Color(0.42f, 0.20f, 0.20f), 100f, () =>
                {
                    social.RespondToFriendRequest(captureFrom, false, out _);
                    Refresh();
                });
            }

            // Friends list
            if (social.Friends.Count == 0)
            {
                AddNoticeLine(L("friends.empty", "No saved friends yet. Add an explorer by name or meet nearby peers!"));
                return;
            }

            bool inRoom = rt != null && rt.IsConnected && !string.IsNullOrEmpty(rt.CurrentRoom);
            for (int i = 0; i < social.Friends.Count; i++)
            {
                var f = social.Friends[i];
                string captureHandle = f.handle;
                string statusStr = f.online
                    ? $"ONLINE • {f.regionId}" + (!string.IsNullOrEmpty(f.roomCode) ? $" • Room {f.roomCode}" : "")
                    : $"Offline • Last: {f.regionId}";

                var row = CreateRow(36f);
                AddLabel(row, $"{f.displayName}  ({statusStr})", 14, f.online ? new Color(0.75f, 0.98f, 0.82f) : new Color(0.78f, 0.82f, 0.85f), 580f);

                if (inRoom && f.online)
                {
                    AddButton(row, L("friends.invite_room", "Invite to Room"), new Color(0.20f, 0.44f, 0.58f), 145f, () =>
                    {
                        social.InviteFriendToCurrentRoom(captureHandle, out _);
                        Refresh();
                    });
                }

                AddButton(row, "Remove", new Color(0.46f, 0.20f, 0.20f), 110f, () =>
                {
                    social.RemoveFriend(captureHandle, out _);
                    Refresh();
                });
            }
        }

        private void BuildGroupTab(MultiplayerSocialManager social, RealtimeManager rt)
        {
            // Pending Group Invites
            for (int i = 0; i < social.PendingGroupInvites.Count; i++)
            {
                var inv = social.PendingGroupInvites[i];
                var row = CreateRow(36f);
                AddLabel(row, L("group.invite_toast", "{0} invited you to group '{1}'!", inv.fromName, inv.groupName), 13, new Color(1f, 0.90f, 0.48f), 620f);
                AddButton(row, "Join Party", new Color(0.18f, 0.54f, 0.34f), 110f, () =>
                {
                    social.RespondToGroupInvite(inv, true);
                    Refresh();
                });
                AddButton(row, "Decline", new Color(0.42f, 0.20f, 0.20f), 100f, () =>
                {
                    social.RespondToGroupInvite(inv, false);
                    Refresh();
                });
            }

            var group = social.ActiveGroup;
            if (group == null)
            {
                AddNoticeLine(L("group.empty", "Not in an expedition group yet. Create one to coordinate across regions!"));
                var createRow = CreateRow(38f);
                var nameField = CreateRowInput(createRow, "Tamil Nadu Expedition", 290f);
                var objField = CreateRowInput(createRow, "Objective (e.g. Thanjavur Harvest)", 320f);
                AddButton(createRow, L("group.create", "Create Group"), new Color(0.18f, 0.52f, 0.36f), 170f, () =>
                {
                    social.CreateGroup(nameField.text, TamilNaduRegions[selectedRegionIdx], objField.text);
                    Refresh();
                });
                return;
            }

            AddNoticeLine($"{group.name}  ({group.members.Count}/{group.maxPlayers})  •  Target Region: {group.targetRegionId}  •  Objective: {group.objective}");

            var ctrlRow = CreateRow(38f);
            AddButton(ctrlRow, "Toggle Ready", new Color(0.20f, 0.48f, 0.54f), 150f, () =>
            {
                social.ToggleReady();
                Refresh();
            });

            if (social.IsLocalGroupLeader())
            {
                AddButton(ctrlRow, $"Region: {TamilNaduRegions[selectedRegionIdx]}", new Color(0.32f, 0.42f, 0.24f), 200f, () =>
                {
                    selectedRegionIdx = (selectedRegionIdx + 1) % TamilNaduRegions.Length;
                    social.UpdateGroupObjective(TamilNaduRegions[selectedRegionIdx], group.objective);
                    Refresh();
                });
            }

            AddButton(ctrlRow, "Open Group Chat [T]", new Color(0.22f, 0.36f, 0.52f), 175f, () =>
            {
                social.SetPreferredChannel(ChatChannel.Group);
                Close();
                MultiplayerChatHUD.EnsureAttachedToHUDCanvas()?.Open();
            });

            AddButton(ctrlRow, L("group.leave", "Leave Group"), new Color(0.48f, 0.20f, 0.20f), 150f, () =>
            {
                social.LeaveGroup();
                Refresh();
            });

            for (int i = 0; i < group.members.Count; i++)
            {
                var m = group.members[i];
                bool isLeader = string.Equals(m.id, group.leaderId, StringComparison.Ordinal);
                string roleTag = isLeader ? $"[{L("group.leader", "Leader")}] " : "";
                string readyTag = m.ready ? L("group.ready", "Ready") : L("group.not_ready", "Preparing");
                Color c = m.ready ? new Color(0.65f, 0.98f, 0.72f) : new Color(0.95f, 0.88f, 0.65f);

                var mRow = CreateRow(32f);
                AddLabel(mRow, $"{roleTag}{m.name}  •  {m.regionId}  •  {readyTag}", 14, c, 820f);
            }
        }

        private void AddNoticeLine(string text)
        {
            var row = CreateRow(30f);
            AddLabel(row, text, 14, new Color(0.84f, 0.90f, 0.92f), 880f);
        }

        private Transform CreateRow(float height)
        {
            var row = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(listContainer, false);
            var rt = row.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(880f, height);
            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            return row.transform;
        }

        private void AddLabel(Transform row, string text, int size, Color color, float width)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(row, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 32f);
            var t = go.GetComponent<Text>();
            t.font = LocalizedFontProvider.Font;
            t.fontSize = size;
            t.color = color;
            t.text = text;
            t.alignment = TextAnchor.MiddleLeft;
            t.raycastTarget = false;
            LocalizedFontProvider.Apply(t);
        }

        private void AddButton(Transform row, string label, Color color, float width, Action onClick)
        {
            var btn = CreateButton(row, "Btn", label, color, 13);
            btn.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 32f);
            btn.onClick.AddListener(() => onClick?.Invoke());
        }

        private InputField CreateRowInput(Transform row, string placeholder, float width)
        {
            var go = new GameObject("RowInput", typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(row, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 32f);
            var img = go.GetComponent<Image>();
            img.color = new Color(0.10f, 0.16f, 0.18f, 1f);

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(go.transform, false);
            Stretch(txtGo.GetComponent<RectTransform>(), 8f, 2f);
            var txt = txtGo.GetComponent<Text>();
            txt.font = LocalizedFontProvider.Font;
            txt.fontSize = 14;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleLeft;
            LocalizedFontProvider.Apply(txt);

            var hintGo = new GameObject("Placeholder", typeof(RectTransform), typeof(Text));
            hintGo.transform.SetParent(go.transform, false);
            Stretch(hintGo.GetComponent<RectTransform>(), 8f, 2f);
            var hint = hintGo.GetComponent<Text>();
            hint.font = LocalizedFontProvider.Font;
            hint.fontSize = 14;
            hint.fontStyle = FontStyle.Italic;
            hint.color = new Color(0.60f, 0.66f, 0.68f, 0.8f);
            hint.text = placeholder;
            hint.alignment = TextAnchor.MiddleLeft;

            var f = go.GetComponent<InputField>();
            f.targetGraphic = img;
            f.textComponent = txt;
            f.placeholder = hint;
            f.characterLimit = 48;
            return f;
        }

        private static void StyleTabButton(Button btn, string label, bool selected)
        {
            if (btn == null) return;
            var img = btn.GetComponent<Image>();
            if (img != null) img.color = selected ? new Color(0.18f, 0.52f, 0.44f, 1f) : new Color(0.12f, 0.18f, 0.22f, 0.95f);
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

        private static string L(string key, string fallback, params object[] args)
        {
            var loc = LocalizationManager.Instance;
            string template = loc != null ? loc.GetForDisplay(key, fallback) : fallback;
            if (string.IsNullOrEmpty(template)) template = fallback;
            try { return string.Format(template, args); }
            catch (FormatException) { return template; }
        }

        private void BuildUI()
        {
            EnsureEventSystem();

            var canvasGo = new GameObject("MultiplayerSocialCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 350;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            panelRoot = new GameObject("SocialHubPanel", typeof(RectTransform), typeof(Image));
            panelRoot.transform.SetParent(canvasGo.transform, false);
            var pRt = panelRoot.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.5f, 0.5f);
            pRt.anchorMax = new Vector2(0.5f, 0.5f);
            pRt.pivot = new Vector2(0.5f, 0.5f);
            pRt.sizeDelta = new Vector2(960f, 640f);
            panelRoot.GetComponent<Image>().color = new Color(0.055f, 0.095f, 0.12f, 0.96f);

            titleText = CreatePlainText(panelRoot.transform, "Title", 22, FontStyle.Bold, new Color(1f, 0.87f, 0.42f));
            Place(titleText.rectTransform, 24f, -16f, 820f, 32f);

            var closeBtn = CreateButton(panelRoot.transform, "CloseBtn", "Close [Esc]", new Color(0.45f, 0.20f, 0.20f), 13);
            Place(closeBtn.GetComponent<RectTransform>(), 820f, -16f, 116f, 32f);
            closeBtn.onClick.AddListener(Close);

            summaryText = CreatePlainText(panelRoot.transform, "Summary", 14, FontStyle.Normal, new Color(0.75f, 0.94f, 0.88f));
            Place(summaryText.rectTransform, 24f, -54f, 912f, 24f);

            tabPeersBtn = CreateButton(panelRoot.transform, "TabPeers", "Nearby & Room Peers", new Color(0.18f, 0.52f, 0.44f), 14);
            Place(tabPeersBtn.GetComponent<RectTransform>(), 24f, -86f, 290f, 34f);
            tabPeersBtn.onClick.AddListener(() => { activeTab = HubTab.Peers; Refresh(); });

            tabFriendsBtn = CreateButton(panelRoot.transform, "TabFriends", "Friends", new Color(0.12f, 0.18f, 0.22f), 14);
            Place(tabFriendsBtn.GetComponent<RectTransform>(), 326f, -86f, 290f, 34f);
            tabFriendsBtn.onClick.AddListener(() => { activeTab = HubTab.Friends; Refresh(); });

            tabGroupBtn = CreateButton(panelRoot.transform, "TabGroup", "Expedition Group", new Color(0.12f, 0.18f, 0.22f), 14);
            Place(tabGroupBtn.GetComponent<RectTransform>(), 628f, -86f, 308f, 34f);
            tabGroupBtn.onClick.AddListener(() => { activeTab = HubTab.Group; Refresh(); });

            var listBox = new GameObject("ListBox", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            listBox.transform.SetParent(panelRoot.transform, false);
            Place(listBox.GetComponent<RectTransform>(), 24f, -132f, 912f, 452f);
            listBox.GetComponent<Image>().color = new Color(0.035f, 0.06f, 0.08f, 0.92f);
            var vlg = listBox.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 14, 14);
            vlg.spacing = 8f;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;
            listContainer = listBox.transform;

            feedbackText = CreatePlainText(panelRoot.transform, "Feedback", 13, FontStyle.Italic, new Color(1f, 0.88f, 0.54f));
            Place(feedbackText.rectTransform, 24f, -598f, 912f, 26f);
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

        private static Text CreatePlainText(Transform parent, string name, int size, FontStyle style, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = LocalizedFontProvider.Font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAnchor.MiddleLeft;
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
            var t = CreatePlainText(go.transform, "Label", fontSize, FontStyle.Bold, Color.white);
            t.alignment = TextAnchor.MiddleCenter;
            t.text = label;
            Stretch(t.rectTransform, 6f, 2f);
            return btn;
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
