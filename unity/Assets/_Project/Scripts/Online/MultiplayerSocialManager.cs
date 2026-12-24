using System;
using System.Collections.Generic;
using UnityEngine;
using WhisperingWilds.Localization;
using WhisperingWilds.Persistence;
using WhisperingWilds.World;

namespace WhisperingWilds.Online
{
    public enum ChatChannel
    {
        Nearby = 0,
        Group = 1,
        Room = 2,
        Whisper = 3
    }

    [Serializable]
    public sealed class ChatHistoryEntry
    {
        public string senderId = string.Empty;
        public string senderName = "Explorer";
        public ChatChannel channel = ChatChannel.Room;
        public string regionId = "chennai";
        public string targetId = string.Empty;
        public string text = string.Empty;
        public long timestampMs;
        public bool isLocalEcho;
    }

    [Serializable]
    public sealed class FriendViewEntry
    {
        public string handle = string.Empty;
        public string displayName = string.Empty;
        public bool online;
        public string socketId = string.Empty;
        public string roomCode = string.Empty;
        public string regionId = "chennai";
        public long addedUtcMs;
    }

    [Serializable]
    public sealed class FriendRequestView
    {
        public string fromHandle = string.Empty;
        public string fromName = string.Empty;
        public string toHandle = string.Empty;
        public string toName = string.Empty;
        public long createdAtMs;
    }

    [Serializable]
    public sealed class RoomInviteView
    {
        public string roomCode = string.Empty;
        public string fromId = string.Empty;
        public string fromName = string.Empty;
        public string regionId = "chennai";
    }

    [Serializable]
    public sealed class GroupMemberView
    {
        public string id = string.Empty;
        public string name = string.Empty;
        public string handle = string.Empty;
        public bool ready;
        public string regionId = "chennai";
    }

    [Serializable]
    public sealed class ExpeditionGroupView
    {
        public string groupId = string.Empty;
        public string name = "Tamil Nadu Expedition";
        public string leaderId = string.Empty;
        public string targetRegionId = "chennai";
        public string objective = "Explore together";
        public int maxPlayers = 5;
        public List<GroupMemberView> members = new List<GroupMemberView>();
    }

    [Serializable]
    public sealed class GroupInviteView
    {
        public string groupId = string.Empty;
        public string groupName = string.Empty;
        public string fromId = string.Empty;
        public string fromName = string.Empty;
        public string targetRegionId = "chennai";
        public string objective = string.Empty;
    }

    /// <summary>
    /// Phase 5 Multiplayer Social Coordinator:
    /// Unifies spatial Nearby Chat (<= 25m & same region), Expedition Group Chat/Party,
    /// Friends & Room Invites (persisted cleanly in Schema v11), and quick P2P Trade handoff.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MultiplayerSocialManager : MonoBehaviour
    {
        public const float DefaultNearbyChatRadiusMeters = 25f;
        public const int MaxChatHistory = 64;

        public static MultiplayerSocialManager Instance { get; private set; }

        private readonly List<ChatHistoryEntry> chatHistory = new List<ChatHistoryEntry>();
        private readonly List<FriendViewEntry> friends = new List<FriendViewEntry>();
        private readonly List<FriendRequestView> pendingIncomingFriends = new List<FriendRequestView>();
        private readonly List<FriendRequestView> pendingOutgoingFriends = new List<FriendRequestView>();
        private readonly List<RoomInviteView> pendingRoomInvites = new List<RoomInviteView>();
        private readonly List<GroupInviteView> pendingGroupInvites = new List<GroupInviteView>();

        private ExpeditionGroupView activeGroup;
        private ChatChannel preferredChannel = ChatChannel.Nearby;
        private string whisperTargetId = string.Empty;
        private int unreadChatCount;
        private string lastSocialNotice = string.Empty;
        private bool subscribedNetwork;
        private bool subscribedRegion;

        public IReadOnlyList<ChatHistoryEntry> ChatHistory => chatHistory;
        public IReadOnlyList<FriendViewEntry> Friends => friends;
        public IReadOnlyList<FriendRequestView> PendingIncomingFriends => pendingIncomingFriends;
        public IReadOnlyList<FriendRequestView> PendingOutgoingFriends => pendingOutgoingFriends;
        public IReadOnlyList<RoomInviteView> PendingRoomInvites => pendingRoomInvites;
        public IReadOnlyList<GroupInviteView> PendingGroupInvites => pendingGroupInvites;
        public ExpeditionGroupView ActiveGroup => activeGroup;
        public ChatChannel PreferredChannel => preferredChannel;
        public string WhisperTargetId => whisperTargetId;
        public int UnreadChatCount => unreadChatCount;
        public string LastSocialNotice => lastSocialNotice;

        public bool HasPendingInvites =>
            pendingIncomingFriends.Count > 0 || pendingRoomInvites.Count > 0 || pendingGroupInvites.Count > 0;

        public static event Action OnSocialUpdated;
        public static event Action<ChatHistoryEntry> OnChatEntryReceived;

        public static MultiplayerSocialManager EnsureInstance()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<MultiplayerSocialManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject host = GameObject.Find("--- MANAGERS ---") ?? new GameObject("MultiplayerSocialManager");
            var mgr = host.AddComponent<MultiplayerSocialManager>();
            Instance = mgr;
            return mgr;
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
        }

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void Start()
        {
            SubscribeEvents();
            SyncActiveRegion();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (Instance == this) Instance = null;
        }

        public void SubscribeEvents()
        {
            if (!subscribedNetwork && RealtimeManager.Instance != null)
            {
                subscribedNetwork = true;
                var rt = RealtimeManager.Instance;
                rt.OnTypedChatMessage += HandleIncomingTypedChat;
                rt.OnRoomJoined += HandleRoomJoined;
                rt.OnLeftRoom += HandleLeftRoom;
                rt.OnRosterChanged += NotifyUpdated;
                rt.OnFriendsUpdated += HandleFriendsUpdated;
                rt.OnFriendRequestReceived += HandleFriendRequestReceived;
                rt.OnRoomInviteReceived += HandleRoomInviteReceived;
                rt.OnGroupUpdated += HandleGroupUpdated;
                rt.OnGroupInviteReceived += HandleGroupInviteReceived;
                rt.OnGroupLeft += HandleGroupLeft;
                rt.OnSocialError += HandleSocialError;
            }

            if (!subscribedRegion && RegionalSceneManager.Instance != null)
            {
                subscribedRegion = true;
                RegionalSceneManager.Instance.OnRegionLoadCompleted += HandleRegionChanged;
            }
        }

        private void UnsubscribeEvents()
        {
            if (subscribedNetwork && RealtimeManager.Instance != null)
            {
                subscribedNetwork = false;
                var rt = RealtimeManager.Instance;
                rt.OnTypedChatMessage -= HandleIncomingTypedChat;
                rt.OnRoomJoined -= HandleRoomJoined;
                rt.OnLeftRoom -= HandleLeftRoom;
                rt.OnRosterChanged -= NotifyUpdated;
                rt.OnFriendsUpdated -= HandleFriendsUpdated;
                rt.OnFriendRequestReceived -= HandleFriendRequestReceived;
                rt.OnRoomInviteReceived -= HandleRoomInviteReceived;
                rt.OnGroupUpdated -= HandleGroupUpdated;
                rt.OnGroupInviteReceived -= HandleGroupInviteReceived;
                rt.OnGroupLeft -= HandleGroupLeft;
                rt.OnSocialError -= HandleSocialError;
            }

            if (subscribedRegion && RegionalSceneManager.Instance != null)
            {
                subscribedRegion = false;
                RegionalSceneManager.Instance.OnRegionLoadCompleted -= HandleRegionChanged;
            }
        }

        public void ResetForTests()
        {
            chatHistory.Clear();
            friends.Clear();
            pendingIncomingFriends.Clear();
            pendingOutgoingFriends.Clear();
            pendingRoomInvites.Clear();
            pendingGroupInvites.Clear();
            activeGroup = null;
            preferredChannel = ChatChannel.Nearby;
            whisperTargetId = string.Empty;
            unreadChatCount = 0;
            lastSocialNotice = string.Empty;
            NotifyUpdated();
        }

        public void SetPreferredChannel(ChatChannel channel)
        {
            preferredChannel = channel;
            WorldPersistenceManager.Instance?.MarkDirty();
            NotifyUpdated();
        }

        public void SetWhisperTarget(string peerId)
        {
            whisperTargetId = peerId ?? string.Empty;
            if (!string.IsNullOrEmpty(whisperTargetId))
            {
                preferredChannel = ChatChannel.Whisper;
            }
            NotifyUpdated();
        }

        public void MarkChatRead()
        {
            if (unreadChatCount == 0) return;
            unreadChatCount = 0;
            NotifyUpdated();
        }

        public void SyncActiveRegion(string explicitRegion = null)
        {
            string region = string.IsNullOrEmpty(explicitRegion)
                ? RealtimeManager.ResolveCurrentSceneRegionId()
                : RealtimeManager.NormalizeRegionId(explicitRegion);
            RealtimeManager.Instance?.SetLocalRegion(region);
        }

        public static string ChannelToServerId(ChatChannel channel)
        {
            switch (channel)
            {
                case ChatChannel.Nearby: return "nearby";
                case ChatChannel.Group: return "group";
                case ChatChannel.Whisper: return "whisper";
                default: return "room";
            }
        }

        public static ChatChannel ParseChannel(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return ChatChannel.Room;
            switch (raw.Trim().ToLowerInvariant())
            {
                case "nearby": return ChatChannel.Nearby;
                case "group": return ChatChannel.Group;
                case "whisper": return ChatChannel.Whisper;
                default: return ChatChannel.Room;
            }
        }

        public static bool IsWithinNearbyChatRange(Vector3 aPos, string aRegion, Vector3 bPos, string bRegion, float radiusMeters = DefaultNearbyChatRadiusMeters)
        {
            if (!string.Equals(RealtimeManager.NormalizeRegionId(aRegion), RealtimeManager.NormalizeRegionId(bRegion), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return Vector3.Distance(aPos, bPos) <= Mathf.Max(1f, radiusMeters);
        }

        public bool SendChatMessage(string rawText, ChatChannel channel, string targetId = "")
        {
            SubscribeEvents();
            string clean = SanitizeChatText(rawText);
            if (string.IsNullOrEmpty(clean)) return false;

            var rt = RealtimeManager.Instance;
            if (rt != null && rt.IsConnected && !string.IsNullOrEmpty(rt.CurrentRoom))
            {
                if (channel == ChatChannel.Group && activeGroup == null)
                {
                    SetNotice(L("chat.need_group", "Join or create a party before using Group chat."));
                    return false;
                }
                if (channel == ChatChannel.Whisper && string.IsNullOrEmpty(targetId))
                {
                    SetNotice(L("chat.need_whisper_target", "Select a nearby or room explorer to whisper."));
                    return false;
                }

                rt.SendChatMessage(clean, ChannelToServerId(channel), targetId, DefaultNearbyChatRadiusMeters);
                return true;
            }

            // Offline / standalone deterministic local echo
            if (channel == ChatChannel.Group && activeGroup == null)
            {
                SetNotice(L("chat.need_group", "Join or create a party before using Group chat."));
                return false;
            }

            string localName = (rt != null && !string.IsNullOrEmpty(rt.LocalPlayerName))
                ? rt.LocalPlayerName
                : PlayerPrefs.GetString("ww.coop.playerName", "Explorer");

            AppendChatEntry(new ChatHistoryEntry
            {
                senderId = rt != null && !string.IsNullOrEmpty(rt.LocalPlayerId) ? rt.LocalPlayerId : "local",
                senderName = string.IsNullOrWhiteSpace(localName) ? "Explorer" : localName,
                channel = channel,
                regionId = rt != null ? rt.LocalRegionId : RealtimeManager.ResolveCurrentSceneRegionId(),
                targetId = targetId ?? string.Empty,
                text = clean,
                timestampMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                isLocalEcho = true
            });
            return true;
        }

        // --------------------------------------------------------------------
        // Friends API (Online Server-Synced + Persistent Schema v11 Ledger)
        // --------------------------------------------------------------------

        public bool SendFriendRequest(string explorerNameOrId, out string status)
        {
            SubscribeEvents();
            string clean = NormalizeDisplayName(explorerNameOrId);
            if (clean.Length < 2)
            {
                status = L("friends.invalid_name", "Enter at least 2 characters for an explorer name.");
                SetNotice(status);
                return false;
            }

            var rt = RealtimeManager.Instance;
            if (rt != null && rt.IsConnected)
            {
                rt.SendFriendRequest(clean);
                status = L("friends.request_sent", "Friend request sent to {0}.", clean);
                SetNotice(status);
                return true;
            }

            // Offline local friend bookmarking so solo / offline players can manage their roster cleanly
            string handle = NormalizeHandle(clean);
            if (FindFriendByHandle(handle) != null)
            {
                status = L("friends.already_added", "{0} is already on your friends list.", clean);
                SetNotice(status);
                return false;
            }

            friends.Add(new FriendViewEntry
            {
                handle = handle,
                displayName = clean,
                online = false,
                roomCode = string.Empty,
                regionId = RealtimeManager.ResolveCurrentSceneRegionId(),
                addedUtcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            });
            WorldPersistenceManager.Instance?.MarkDirty();
            status = L("friends.added_offline", "Saved {0} to your explorer friends roster.", clean);
            SetNotice(status);
            NotifyUpdated();
            return true;
        }

        public bool RespondToFriendRequest(string fromNameOrHandle, bool accept, out string status)
        {
            string handle = NormalizeHandle(fromNameOrHandle);
            if (string.IsNullOrEmpty(handle))
            {
                status = "Invalid requester.";
                return false;
            }

            var rt = RealtimeManager.Instance;
            if (rt != null && rt.IsConnected)
            {
                rt.SendRespondFriendRequest(handle, accept);
                status = accept
                    ? L("friends.accepted", "Accepted friend request from {0}.", fromNameOrHandle)
                    : L("friends.declined", "Declined friend request from {0}.", fromNameOrHandle);
                SetNotice(status);
                return true;
            }

            for (int i = pendingIncomingFriends.Count - 1; i >= 0; i--)
            {
                var req = pendingIncomingFriends[i];
                if (string.Equals(req.fromHandle, handle, StringComparison.OrdinalIgnoreCase))
                {
                    pendingIncomingFriends.RemoveAt(i);
                    if (accept && FindFriendByHandle(handle) == null)
                    {
                        friends.Add(new FriendViewEntry
                        {
                            handle = req.fromHandle,
                            displayName = string.IsNullOrEmpty(req.fromName) ? fromNameOrHandle : req.fromName,
                            online = true,
                            addedUtcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                        });
                        WorldPersistenceManager.Instance?.MarkDirty();
                    }
                    break;
                }
            }

            status = accept ? "Friend added." : "Request declined.";
            SetNotice(status);
            NotifyUpdated();
            return true;
        }

        public bool RemoveFriend(string nameOrHandle, out string status)
        {
            string handle = NormalizeHandle(nameOrHandle);
            var rt = RealtimeManager.Instance;
            if (rt != null && rt.IsConnected)
            {
                rt.SendRemoveFriend(handle);
            }

            bool removed = false;
            for (int i = friends.Count - 1; i >= 0; i--)
            {
                if (string.Equals(friends[i].handle, handle, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(friends[i].displayName, nameOrHandle, StringComparison.OrdinalIgnoreCase))
                {
                    friends.RemoveAt(i);
                    removed = true;
                }
            }

            if (removed) WorldPersistenceManager.Instance?.MarkDirty();
            status = removed
                ? L("friends.removed", "Removed {0} from friends.", nameOrHandle)
                : L("friends.not_found", "Explorer not found in your friends list.");
            SetNotice(status);
            NotifyUpdated();
            return removed;
        }

        public bool InviteFriendToCurrentRoom(string friendNameOrHandle, out string status)
        {
            var rt = RealtimeManager.Instance;
            if (rt == null || !rt.IsConnected || string.IsNullOrEmpty(rt.CurrentRoom))
            {
                status = L("friends.need_room_invite", "Host or join a co-op room before inviting a friend.");
                SetNotice(status);
                return false;
            }

            rt.SendInviteFriendToRoom(friendNameOrHandle);
            status = L("friends.room_invite_sent", "Invited {0} to room {1}.", friendNameOrHandle, rt.CurrentRoom);
            SetNotice(status);
            return true;
        }

        public void AcceptRoomInvite(RoomInviteView invite)
        {
            if (invite == null || string.IsNullOrEmpty(invite.roomCode)) return;
            pendingRoomInvites.Remove(invite);
            string playerName = PlayerPrefs.GetString("ww.coop.playerName", "Explorer");
            RealtimeManager.Instance?.JoinRoom(invite.roomCode, playerName);
            SetNotice(L("friends.joining_room", "Joining {0}'s expedition ({1})...", invite.fromName, invite.roomCode));
            NotifyUpdated();
        }

        public void DismissRoomInvite(RoomInviteView invite)
        {
            if (invite == null) return;
            pendingRoomInvites.Remove(invite);
            NotifyUpdated();
        }

        // --------------------------------------------------------------------
        // Expedition Groups / Parties (Max 5)
        // --------------------------------------------------------------------

        public bool CreateGroup(string groupName, string regionId = null, string objective = "")
        {
            SubscribeEvents();
            string cleanRegion = string.IsNullOrEmpty(regionId)
                ? RealtimeManager.ResolveCurrentSceneRegionId()
                : RealtimeManager.NormalizeRegionId(regionId);
            string cleanObjective = string.IsNullOrWhiteSpace(objective)
                ? L("group.default_objective", "Gather & trade across Tamil Nadu")
                : objective.Trim();

            var rt = RealtimeManager.Instance;
            if (rt != null && rt.IsConnected)
            {
                rt.SendCreateGroup(groupName, cleanRegion, cleanObjective);
                return true;
            }

            if (activeGroup != null)
            {
                SetNotice(L("group.already_in", "Leave your current expedition group first."));
                return false;
            }

            string localName = PlayerPrefs.GetString("ww.coop.playerName", "Explorer");
            string localId = (rt != null && !string.IsNullOrEmpty(rt.LocalPlayerId)) ? rt.LocalPlayerId : "local";
            activeGroup = new ExpeditionGroupView
            {
                groupId = "LOCAL_GRP_1",
                name = string.IsNullOrWhiteSpace(groupName) ? $"{localName}'s Party" : groupName.Trim(),
                leaderId = localId,
                targetRegionId = cleanRegion,
                objective = cleanObjective,
                maxPlayers = 5,
                members = new List<GroupMemberView>
                {
                    new GroupMemberView
                    {
                        id = localId,
                        name = localName,
                        handle = NormalizeHandle(localName),
                        ready = true,
                        regionId = cleanRegion
                    }
                }
            };
            SetNotice(L("group.created", "Created expedition group: {0}", activeGroup.name));
            NotifyUpdated();
            return true;
        }

        public bool InviteToGroup(string targetIdOrName, out string status)
        {
            if (activeGroup == null)
            {
                status = L("group.create_first", "Create an expedition group before inviting explorers.");
                SetNotice(status);
                return false;
            }

            var rt = RealtimeManager.Instance;
            if (rt != null && rt.IsConnected)
            {
                rt.SendInviteToGroup(targetIdOrName);
                status = L("group.invite_sent", "Sent party invite to {0}.", targetIdOrName);
                SetNotice(status);
                return true;
            }

            status = L("group.need_online_invite", "Connect to Co-op to invite online explorers.");
            SetNotice(status);
            return false;
        }

        public void RespondToGroupInvite(GroupInviteView invite, bool accept)
        {
            if (invite == null) return;
            pendingGroupInvites.Remove(invite);
            if (RealtimeManager.Instance != null && RealtimeManager.Instance.IsConnected)
            {
                RealtimeManager.Instance.SendRespondGroupInvite(invite.groupId, accept);
            }
            NotifyUpdated();
        }

        public void ToggleReady()
        {
            if (activeGroup == null) return;
            string localId = ResolveLocalPeerId();
            bool current = false;
            for (int i = 0; i < activeGroup.members.Count; i++)
            {
                if (activeGroup.members[i].id == localId)
                {
                    current = activeGroup.members[i].ready;
                    activeGroup.members[i].ready = !current;
                    break;
                }
            }

            if (RealtimeManager.Instance != null && RealtimeManager.Instance.IsConnected)
            {
                RealtimeManager.Instance.SendSetGroupReady(!current);
            }
            NotifyUpdated();
        }

        public void UpdateGroupObjective(string regionId, string objective)
        {
            if (activeGroup == null) return;
            string cleanRegion = RealtimeManager.NormalizeRegionId(regionId);
            activeGroup.targetRegionId = cleanRegion;
            if (!string.IsNullOrWhiteSpace(objective)) activeGroup.objective = objective.Trim();

            if (RealtimeManager.Instance != null && RealtimeManager.Instance.IsConnected)
            {
                RealtimeManager.Instance.SendUpdateGroupObjective(cleanRegion, activeGroup.objective);
            }
            NotifyUpdated();
        }

        public void LeaveGroup()
        {
            if (activeGroup == null) return;
            if (RealtimeManager.Instance != null && RealtimeManager.Instance.IsConnected)
            {
                RealtimeManager.Instance.SendLeaveGroup();
            }
            activeGroup = null;
            SetNotice(L("group.left", "Left the expedition group."));
            NotifyUpdated();
        }

        public bool IsLocalGroupLeader()
        {
            if (activeGroup == null) return false;
            return string.Equals(activeGroup.leaderId, ResolveLocalPeerId(), StringComparison.Ordinal);
        }

        // --------------------------------------------------------------------
        // Trade Integration
        // --------------------------------------------------------------------

        public bool TryInvitePeerToTrade(string peerId, out string status)
        {
            var rt = RealtimeManager.Instance;
            if (rt == null || !rt.IsConnected || string.IsNullOrEmpty(rt.CurrentRoom))
            {
                status = L("market.trade.need_multiplayer", "Join or host a co-op room in the Multiplayer Lobby to trade.");
                SetNotice(status);
                return false;
            }

            var ui = WhisperingWilds.UI.MarketShopUI.EnsureInstance();
            ui.Open(WhisperingWilds.UI.MarketShopUI.MarketTab.PlayerTrade);
            status = L("social.trade_opened", "Opened Player Trade guild desk—select or adjust your offer.");
            SetNotice(status);
            return true;
        }

        // --------------------------------------------------------------------
        // Persistence (Schema v11)
        // --------------------------------------------------------------------

        public void CaptureToWorldState(WorldStateData data)
        {
            if (data == null) return;
            data.preferredChatChannel = (int)preferredChannel;
            data.savedFriends ??= new List<SavedFriendEntry>();
            data.savedFriends.Clear();

            for (int i = 0; i < friends.Count; i++)
            {
                var f = friends[i];
                if (f == null || string.IsNullOrEmpty(f.handle)) continue;
                data.savedFriends.Add(new SavedFriendEntry
                {
                    handle = f.handle,
                    displayName = f.displayName,
                    lastSeenRegionId = f.regionId,
                    addedUtcMs = f.addedUtcMs
                });
            }
        }

        public void RestoreFromWorldState(WorldStateData data)
        {
            if (data == null) return;
            preferredChannel = Enum.IsDefined(typeof(ChatChannel), data.preferredChatChannel)
                ? (ChatChannel)data.preferredChatChannel
                : ChatChannel.Nearby;

            friends.Clear();
            if (data.savedFriends != null)
            {
                for (int i = 0; i < data.savedFriends.Count; i++)
                {
                    var s = data.savedFriends[i];
                    if (s == null || string.IsNullOrEmpty(s.handle)) continue;
                    if (FindFriendByHandle(s.handle) != null) continue;
                    friends.Add(new FriendViewEntry
                    {
                        handle = s.handle,
                        displayName = string.IsNullOrEmpty(s.displayName) ? s.handle : s.displayName,
                        online = false,
                        regionId = string.IsNullOrEmpty(s.lastSeenRegionId) ? "chennai" : s.lastSeenRegionId,
                        addedUtcMs = s.addedUtcMs
                    });
                }
            }
            NotifyUpdated();
        }

        // --------------------------------------------------------------------
        // Network Event Handlers
        // --------------------------------------------------------------------

        private void HandleIncomingTypedChat(MultiplayerChatPacket packet)
        {
            if (string.IsNullOrWhiteSpace(packet.text)) return;
            var entry = new ChatHistoryEntry
            {
                senderId = packet.senderId ?? string.Empty,
                senderName = string.IsNullOrWhiteSpace(packet.senderName) ? "Explorer" : packet.senderName,
                channel = ParseChannel(packet.channel),
                regionId = packet.regionId ?? "chennai",
                targetId = packet.targetId ?? string.Empty,
                text = packet.text,
                timestampMs = packet.timestampMs > 0 ? packet.timestampMs : DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                isLocalEcho = RealtimeManager.Instance != null && packet.senderId == RealtimeManager.Instance.LocalPlayerId
            };
            AppendChatEntry(entry);
        }

        private void HandleRoomJoined(string roomCode, bool isHost)
        {
            SyncActiveRegion();
            var rt = RealtimeManager.Instance;
            if (rt != null)
            {
                rt.SendIdentifyExplorer(rt.LocalPlayerName, rt.LocalRegionId);
                rt.SendRequestFriendList();
            }
            NotifyUpdated();
        }

        private void HandleLeftRoom()
        {
            for (int i = 0; i < friends.Count; i++)
            {
                friends[i].online = false;
                friends[i].roomCode = string.Empty;
            }
            NotifyUpdated();
        }

        private void HandleRegionChanged(string regionId)
        {
            SyncActiveRegion(regionId);
            NotifyUpdated();
        }

        private void HandleFriendsUpdated(Dictionary<string, object> payload)
        {
            if (payload == null) return;

            var serverByHandle = new Dictionary<string, FriendViewEntry>(StringComparer.OrdinalIgnoreCase);
            if (payload.TryGetValue("friends", out object friendsObj) && friendsObj is List<object> list)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    var obj = MiniJson.AsObject(list[i]);
                    if (obj == null) continue;
                    string handle = MiniJson.GetString(obj, "handle");
                    if (string.IsNullOrEmpty(handle)) continue;
                    serverByHandle[handle] = new FriendViewEntry
                    {
                        handle = handle,
                        displayName = MiniJson.GetString(obj, "displayName", handle),
                        online = MiniJson.GetBool(obj, "online", false),
                        socketId = MiniJson.GetString(obj, "socketId", string.Empty),
                        roomCode = MiniJson.GetString(obj, "roomCode", string.Empty),
                        regionId = MiniJson.GetString(obj, "regionId", "chennai"),
                        addedUtcMs = (long)MiniJson.GetNumber(obj, "since", 0)
                    };
                }
            }

            // Update existing friends or append new server-confirmed friendships cleanly
            foreach (var kv in serverByHandle)
            {
                var existing = FindFriendByHandle(kv.Key);
                if (existing != null)
                {
                    existing.displayName = kv.Value.displayName;
                    existing.online = kv.Value.online;
                    existing.socketId = kv.Value.socketId;
                    existing.roomCode = kv.Value.roomCode;
                    existing.regionId = kv.Value.regionId;
                }
                else
                {
                    friends.Add(kv.Value);
                }
            }

            pendingIncomingFriends.Clear();
            if (payload.TryGetValue("pendingIncoming", out object incObj) && incObj is List<object> incList)
            {
                for (int i = 0; i < incList.Count; i++)
                {
                    var obj = MiniJson.AsObject(incList[i]);
                    if (obj == null) continue;
                    pendingIncomingFriends.Add(new FriendRequestView
                    {
                        fromHandle = MiniJson.GetString(obj, "fromHandle"),
                        fromName = MiniJson.GetString(obj, "fromName", "Explorer"),
                        toHandle = MiniJson.GetString(obj, "toHandle"),
                        toName = MiniJson.GetString(obj, "toName")
                    });
                }
            }

            pendingOutgoingFriends.Clear();
            if (payload.TryGetValue("pendingOutgoing", out object outObj) && outObj is List<object> outList)
            {
                for (int i = 0; i < outList.Count; i++)
                {
                    var obj = MiniJson.AsObject(outList[i]);
                    if (obj == null) continue;
                    pendingOutgoingFriends.Add(new FriendRequestView
                    {
                        fromHandle = MiniJson.GetString(obj, "fromHandle"),
                        fromName = MiniJson.GetString(obj, "fromName"),
                        toHandle = MiniJson.GetString(obj, "toHandle"),
                        toName = MiniJson.GetString(obj, "toName", "Explorer")
                    });
                }
            }

            WorldPersistenceManager.Instance?.MarkDirty();
            NotifyUpdated();
        }

        private void HandleFriendRequestReceived(Dictionary<string, object> payload)
        {
            if (payload == null) return;
            string fromName = MiniJson.GetString(payload, "fromName", "Explorer");
            SetNotice(L("friends.incoming_toast", "New friend request from {0}! Press [G] to respond.", fromName));
            NotifyUpdated();
        }

        private void HandleRoomInviteReceived(Dictionary<string, object> payload)
        {
            if (payload == null) return;
            string code = MiniJson.GetString(payload, "roomCode");
            if (string.IsNullOrEmpty(code)) return;

            var inv = new RoomInviteView
            {
                roomCode = code,
                fromId = MiniJson.GetString(payload, "fromId"),
                fromName = MiniJson.GetString(payload, "fromName", "Friend"),
                regionId = MiniJson.GetString(payload, "regionId", "chennai")
            };
            pendingRoomInvites.Add(inv);
            SetNotice(L("friends.room_invite_toast", "{0} invited you to Expedition {1}. Press [G] to join!", inv.fromName, inv.roomCode));
            NotifyUpdated();
        }

        private void HandleGroupUpdated(Dictionary<string, object> payload)
        {
            if (payload == null) return;
            var group = new ExpeditionGroupView
            {
                groupId = MiniJson.GetString(payload, "groupId"),
                name = MiniJson.GetString(payload, "name", "Expedition Party"),
                leaderId = MiniJson.GetString(payload, "leaderId"),
                targetRegionId = MiniJson.GetString(payload, "targetRegionId", "chennai"),
                objective = MiniJson.GetString(payload, "objective", string.Empty),
                maxPlayers = Mathf.Clamp((int)MiniJson.GetNumber(payload, "maxPlayers", 5), 2, 5)
            };

            if (payload.TryGetValue("members", out object memObj) && memObj is List<object> memList)
            {
                for (int i = 0; i < memList.Count; i++)
                {
                    var m = MiniJson.AsObject(memList[i]);
                    if (m == null) continue;
                    group.members.Add(new GroupMemberView
                    {
                        id = MiniJson.GetString(m, "id"),
                        name = MiniJson.GetString(m, "name", "Explorer"),
                        handle = MiniJson.GetString(m, "handle"),
                        ready = MiniJson.GetBool(m, "ready", false),
                        regionId = MiniJson.GetString(m, "regionId", "chennai")
                    });
                }
            }

            activeGroup = group;
            NotifyUpdated();
        }

        private void HandleGroupInviteReceived(Dictionary<string, object> payload)
        {
            if (payload == null) return;
            string groupId = MiniJson.GetString(payload, "groupId");
            if (string.IsNullOrEmpty(groupId)) return;

            for (int i = 0; i < pendingGroupInvites.Count; i++)
            {
                if (pendingGroupInvites[i].groupId == groupId) return;
            }

            var inv = new GroupInviteView
            {
                groupId = groupId,
                groupName = MiniJson.GetString(payload, "groupName", "Expedition Party"),
                fromId = MiniJson.GetString(payload, "fromId"),
                fromName = MiniJson.GetString(payload, "fromName", "Explorer"),
                targetRegionId = MiniJson.GetString(payload, "targetRegionId", "chennai"),
                objective = MiniJson.GetString(payload, "objective", string.Empty)
            };
            pendingGroupInvites.Add(inv);
            SetNotice(L("group.invite_toast", "{0} invited you to party '{1}'. Press [G]!", inv.fromName, inv.groupName));
            NotifyUpdated();
        }

        private void HandleGroupLeft(Dictionary<string, object> payload)
        {
            activeGroup = null;
            NotifyUpdated();
        }

        private void HandleSocialError(string reason)
        {
            SetNotice(reason);
            NotifyUpdated();
        }

        private void AppendChatEntry(ChatHistoryEntry entry)
        {
            chatHistory.Add(entry);
            while (chatHistory.Count > MaxChatHistory)
            {
                chatHistory.RemoveAt(0);
            }
            if (!entry.isLocalEcho) unreadChatCount++;
            OnChatEntryReceived?.Invoke(entry);
            NotifyUpdated();
        }

        private FriendViewEntry FindFriendByHandle(string handle)
        {
            for (int i = 0; i < friends.Count; i++)
            {
                if (string.Equals(friends[i].handle, handle, StringComparison.OrdinalIgnoreCase))
                {
                    return friends[i];
                }
            }
            return null;
        }

        private void SetNotice(string msg)
        {
            lastSocialNotice = msg ?? string.Empty;
        }

        private void NotifyUpdated()
        {
            OnSocialUpdated?.Invoke();
        }

        private static string ResolveLocalPeerId()
        {
            var rt = RealtimeManager.Instance;
            return (rt != null && !string.IsNullOrEmpty(rt.LocalPlayerId)) ? rt.LocalPlayerId : "local";
        }

        public static string SanitizeChatText(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            string clean = raw.Replace("\r", " ").Replace("\n", " ").Trim();
            return clean.Length > 160 ? clean.Substring(0, 160) : clean;
        }

        private static string NormalizeDisplayName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            string clean = raw.Trim();
            return clean.Length > 24 ? clean.Substring(0, 24) : clean;
        }

        private static string NormalizeHandle(string raw)
        {
            return NormalizeDisplayName(raw).ToLowerInvariant();
        }

        public static string L(string key, string fallback, params object[] args)
        {
            string pattern = fallback;
            var loc = LocalizationManager.Instance;
            if (loc != null && loc.HasKey(key))
            {
                pattern = loc.GetForDisplay(key, fallback);
            }
            if (args == null || args.Length == 0) return pattern;
            try { return string.Format(pattern, args); }
            catch (FormatException) { return pattern; }
        }
    }
}
