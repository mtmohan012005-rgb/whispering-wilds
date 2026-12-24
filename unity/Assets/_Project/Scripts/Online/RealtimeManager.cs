using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using WhisperingWilds.World;

namespace WhisperingWilds.Online
{
    public enum NetworkRole
    {
        OfflineSinglePlayer,
        Client,
        Host
    }

    [Serializable]
    public struct NetworkPlayerSnapshot
    {
        public string playerId;
        public Vector3 position;
        public float rotationY;
        public float speed;
        public int currentOutfit;
        public double timestamp;
    }

    [Serializable]
    public struct RemotePeerSnapshot
    {
        public string id;
        public string name;
        public string regionId;
        public Vector3 position;
        public float distanceMeters;
        public bool isSameRegion;
    }

    [Serializable]
    public struct MultiplayerChatPacket
    {
        public string senderId;
        public string senderName;
        public string channel;
        public string regionId;
        public string targetId;
        public string text;
        public long timestampMs;
    }

    /// <summary>
    /// Single authoritative Realtime Governor managing multiplayer networking,
    /// interpolation, and server-authoritative validation for cooperative
    /// exploration. Offline solo play never connects to the backend.
    /// </summary>
    [DisallowMultipleComponent]
    public class RealtimeManager : MonoBehaviour
    {
        private static readonly Regex RoomCodePattern =
            new Regex(@"^\d{4,6}$", RegexOptions.Compiled);

        public static RealtimeManager Instance { get; private set; }

        [Header("Network Configuration")]
        [SerializeField] private NetworkRole role = NetworkRole.OfflineSinglePlayer;
        [SerializeField] private string serverUrl = "http://localhost:3000";
        [SerializeField] private float networkTickRateHz = 15f;
        [SerializeField] private bool interpolateRemotePlayers = true;

        [Header("Remote Players")]
        [Tooltip("Optional. Falls back to Resources/RemoteExplorerAvatar.")]
        [SerializeField] private GameObject remotePlayerPrefab;
        [SerializeField] private float remoteInterpolationSharpness = 12f;

        public NetworkRole Role => role;
        public bool IsConnected => role != NetworkRole.OfflineSinglePlayer &&
                                   _socket != null &&
                                   _socket.State == SocketIOClient.ConnectionState.Connected;
        public bool InterpolateRemotePlayers => interpolateRemotePlayers;
        public bool IsHost { get; private set; }
        public string CurrentRoom { get; private set; }
        public string LocalPlayerId { get; private set; }
        public string LocalPlayerName { get; private set; }
        public string LocalRegionId { get; private set; } = "chennai";
        public int MaxPlayers { get; private set; } = 5;
        public int PlayerCount => remoteSnapshots.Count + (string.IsNullOrEmpty(LocalPlayerId) ? 0 : 1);
        public string LastError { get; private set; }
        public RoomWorldStateSnapshot CurrentWorldState { get; private set; }

        public event Action<NetworkRole> OnNetworkRoleChanged;
        public event Action<string, bool> OnRoomJoined;
        public event Action<string> OnJoinFailed;
        public event Action<string> OnRoomCreated;
        public event Action OnLeftRoom;
        public event Action OnRosterChanged;
        public event Action<string> OnPlayerJoined;
        public event Action<string> OnPlayerLeft;
        public event Action<string, Vector3, float> OnPlayerMoved;
        public event Action<string, string> OnPlayerRegionUpdated;
        public event Action<string, string, string> OnChatMessage;
        public event Action<MultiplayerChatPacket> OnTypedChatMessage;
        public event Action<string, Dictionary<string, object>> OnMechanismUpdated;
        public event Action<RoomWorldStateSnapshot> OnWorldStateUpdated;
        public event Action<string> OnWorldStateRejected;
        public event Action<Dictionary<string, object>> OnTradeProposed;
        public event Action<Dictionary<string, object>> OnTradeUpdated;
        public event Action<Dictionary<string, object>> OnTradeCompleted;
        public event Action<Dictionary<string, object>> OnTradeCancelled;
        public event Action<Dictionary<string, object>> OnTradeRejected;
        public event Action<Dictionary<string, object>> OnStallListingsUpdated;
        public event Action<Dictionary<string, object>> OnStallPurchaseCompleted;
        public event Action<Dictionary<string, object>> OnFriendsUpdated;
        public event Action<Dictionary<string, object>> OnFriendRequestReceived;
        public event Action<Dictionary<string, object>> OnRoomInviteReceived;
        public event Action<Dictionary<string, object>> OnGroupUpdated;
        public event Action<Dictionary<string, object>> OnGroupInviteReceived;
        public event Action<Dictionary<string, object>> OnGroupLeft;
        public event Action<string> OnSocialError;
        public event Action<Dictionary<string, object>> OnNpcSocietyUpdated;
        public event Action<Dictionary<string, object>> OnNpcTransactionApplied;
        public event Action<Dictionary<string, object>> OnNpcTransactionRejected;

        private float tickInterval;
        private float tickTimer;
        private Dictionary<string, RemoteAvatar> remoteSnapshots = new Dictionary<string, RemoteAvatar>();
        private Dictionary<string, string> remoteNames = new Dictionary<string, string>();
        private Dictionary<string, string> remoteRegions = new Dictionary<string, string>();
        private SocketIOClient _socket;
        private PendingRoomAction pendingAction = PendingRoomAction.None;
        private string pendingRoomCode;
        private string pendingPlayerName;
        private int pendingMaxPlayers = 5;
        private bool pendingSent;
        private Transform localPlayerTransform;
        private Vector3 lastBroadcastPosition;
        private bool hasBroadcastPosition;
        private bool failoverReconnectAttempted;

        private enum PendingRoomAction
        {
            None,
            Create,
            Join
        }

        private sealed class RemoteAvatar
        {
            public GameObject Root;
            public Animator Animator;
            public Vector3 TargetPosition;
            public float TargetRotationY;
            public string TargetAnim = "idle";
            public string RegionId = "chennai";
            public bool HasSpeedParameter;
            public bool HasMovingParameter;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            tickInterval = 1.0f / Mathf.Max(1f, networkTickRateHz);

            var socketObj = new GameObject("SocketIOClient");
            socketObj.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(socketObj);
            _socket = socketObj.AddComponent<SocketIOClient>();
            SetupSocketHandlers();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            ClearRemotePlayers();
            if (_socket != null) _socket.Disconnect();
        }

        private void SetupSocketHandlers()
        {
            _socket.OnConnected += HandleConnected;
            _socket.OnDisconnected += HandleDisconnected;
            _socket.OnError += HandleSocketError;

            _socket.On("joinedSuccess", args =>
            {
                var payload = FirstObject(args);
                CurrentRoom = MiniJson.GetString(payload, "roomCode", pendingRoomCode);
                LocalPlayerId = MiniJson.GetString(payload, "playerId", LocalPlayerId);
                LocalPlayerName = MiniJson.GetString(payload, "playerName", pendingPlayerName);
                LocalRegionId = NormalizeRegionId(MiniJson.GetString(payload, "regionId", LocalRegionId));
                IsHost = MiniJson.GetBool(payload, "isHost", false);
                MaxPlayers = Mathf.Clamp((int)MiniJson.GetNumber(payload, "maxPlayers", 5), 2, 5);
                LastError = null;
                SetRole(IsHost ? NetworkRole.Host : NetworkRole.Client);

                ClearRemotePlayers();
                var players = GetObjectField(payload, "currentPlayers");
                if (players != null)
                {
                    foreach (var pair in players) SpawnOrUpdateRemote(pair.Key, MiniJson.AsObject(pair.Value));
                }

                var worldState = GetObjectField(payload, "worldState");
                CurrentWorldState = RoomWorldStateSnapshot.FromDictionary(worldState);
                OnWorldStateUpdated?.Invoke(CurrentWorldState);
                if (CurrentWorldState.NpcSociety.Count > 0)
                {
                    OnNpcSocietyUpdated?.Invoke(CurrentWorldState.NpcSociety);
                }

                pendingAction = PendingRoomAction.None;
                pendingSent = false;
                Debug.Log($"[RealtimeManager] Joined room {CurrentRoom} as {(IsHost ? "host" : "explorer")}");
                OnRosterChanged?.Invoke();
                OnRoomJoined?.Invoke(CurrentRoom, IsHost);
            });

            _socket.On("roomCreated", args =>
            {
                var payload = FirstObject(args);
                string code = MiniJson.GetString(payload, "roomCode", CurrentRoom);
                if (!string.IsNullOrEmpty(code)) CurrentRoom = code;
                OnRoomCreated?.Invoke(code);
            });

            _socket.On("roomRoster", args =>
            {
                var payload = FirstObject(args);
                string hostId = MiniJson.GetString(payload, "hostId");
                IsHost = !string.IsNullOrEmpty(hostId) && hostId == LocalPlayerId;
                SetRole(IsHost ? NetworkRole.Host : NetworkRole.Client);

                var players = GetObjectField(payload, "players");
                if (players == null) return;

                var seen = new HashSet<string>();
                foreach (var pair in players)
                {
                    if (pair.Key == LocalPlayerId) continue;
                    seen.Add(pair.Key);
                    SpawnOrUpdateRemote(pair.Key, MiniJson.AsObject(pair.Value));
                }

                var stale = new List<string>();
                foreach (var id in remoteSnapshots.Keys)
                {
                    if (!seen.Contains(id)) stale.Add(id);
                }
                foreach (string id in stale) RemoveRemote(id);
                OnRosterChanged?.Invoke();
            });

            _socket.On("playerJoined", args =>
            {
                var payload = FirstObject(args);
                if (payload == null) return;
                string id = MiniJson.GetString(payload, "id");
                if (string.IsNullOrEmpty(id) || id == LocalPlayerId) return;
                SpawnOrUpdateRemote(id, payload);
                OnRosterChanged?.Invoke();
                OnPlayerJoined?.Invoke(id);
            });

            _socket.On("playerLeft", args =>
            {
                var payload = FirstObject(args);
                string id = MiniJson.GetString(payload, "id");
                if (string.IsNullOrEmpty(id)) return;
                RemoveRemote(id);
                OnRosterChanged?.Invoke();
                OnPlayerLeft?.Invoke(id);
            });

            _socket.On("playerMoved", args =>
            {
                var payload = FirstObject(args);
                if (payload == null) return;
                string id = MiniJson.GetString(payload, "id");
                if (string.IsNullOrEmpty(id)) return;

                Vector3 position = ReadPosition(payload);
                float rotationY = (float)MiniJson.GetNumber(payload, "rotationY", 0);
                string anim = MiniJson.GetString(payload, "currentAnim", "idle");

                if (remoteSnapshots.TryGetValue(id, out RemoteAvatar avatar))
                {
                    avatar.TargetPosition = position;
                    avatar.TargetRotationY = rotationY;
                    avatar.TargetAnim = anim;
                    if (!interpolateRemotePlayers && avatar.Root != null)
                    {
                        avatar.Root.transform.position = position;
                        avatar.Root.transform.rotation = Quaternion.Euler(0f, rotationY, 0f);
                    }
                }
                OnPlayerMoved?.Invoke(id, position, rotationY);
            });

            _socket.On("chatMessage", args =>
            {
                var payload = FirstObject(args);
                if (payload == null) return;
                string senderId = MiniJson.GetString(payload, "senderId", string.Empty);
                string senderName = MiniJson.GetString(payload, "senderName", "Explorer");
                string text = MiniJson.GetString(payload, "text", string.Empty);
                string channel = MiniJson.GetString(payload, "channel", "room");
                string regionId = MiniJson.GetString(payload, "regionId", LocalRegionId);
                string targetId = MiniJson.GetString(payload, "targetId", string.Empty);
                long timestampMs = (long)MiniJson.GetNumber(payload, "timestamp", 0);
                if (text.Length > 0)
                {
                    OnChatMessage?.Invoke(senderId, senderName, text);
                    OnTypedChatMessage?.Invoke(new MultiplayerChatPacket
                    {
                        senderId = senderId,
                        senderName = senderName,
                        channel = channel,
                        regionId = regionId,
                        targetId = targetId,
                        text = text,
                        timestampMs = timestampMs
                    });
                }
            });

            _socket.On("playerRegionUpdated", args =>
            {
                var payload = FirstObject(args);
                if (payload == null) return;
                string id = MiniJson.GetString(payload, "id");
                string region = NormalizeRegionId(MiniJson.GetString(payload, "regionId", "chennai"));
                if (string.IsNullOrEmpty(id)) return;
                if (id == LocalPlayerId)
                {
                    LocalRegionId = region;
                }
                else
                {
                    remoteRegions[id] = region;
                    if (remoteSnapshots.TryGetValue(id, out RemoteAvatar avatar))
                    {
                        avatar.RegionId = region;
                    }
                }
                OnPlayerRegionUpdated?.Invoke(id, region);
                OnRosterChanged?.Invoke();
            });

            _socket.On("newHostAssigned", args =>
            {
                var payload = FirstObject(args);
                string hostId = MiniJson.GetString(payload, "hostId");
                if (string.IsNullOrEmpty(hostId)) return;
                IsHost = hostId == LocalPlayerId;
                SetRole(IsHost ? NetworkRole.Host : NetworkRole.Client);
                OnRosterChanged?.Invoke();
                Debug.Log($"[RealtimeManager] New host: {MiniJson.GetString(payload, "hostName", hostId)}");
            });

            _socket.On("joinRejected", args => FailJoin(FirstObject(args), "Unable to join expedition."));
            _socket.On("roomNotFound", args => FailJoin(FirstObject(args), "No expedition found with that code."));
            _socket.On("roomFull", args => FailJoin(FirstObject(args), "That expedition lobby is full."));
            _socket.On("roomCreationFailed", args =>
            {
                var payload = FirstObject(args);
                FailJoin(payload, MiniJson.GetString(payload, "reason", "Unable to create expedition."));
            });

            _socket.On("mechanismUpdated", args =>
            {
                var payload = FirstObject(args);
                if (payload == null) return;
                string mechanismId = MiniJson.GetString(payload, "mechanismId");
                var state = GetObjectField(payload, "state");
                OnMechanismUpdated?.Invoke(mechanismId, state);
            });

            _socket.On("worldStateUpdated", args =>
            {
                var payload = FirstObject(args);
                if (payload == null) return;
                var worldState = GetObjectField(payload, "worldState");
                if (worldState == null) return;
                CurrentWorldState = RoomWorldStateSnapshot.FromDictionary(worldState);
                OnWorldStateUpdated?.Invoke(CurrentWorldState);
                if (CurrentWorldState.NpcSociety.Count > 0)
                {
                    OnNpcSocietyUpdated?.Invoke(CurrentWorldState.NpcSociety);
                }
            });

            _socket.On("worldStateRejected", args =>
            {
                var payload = FirstObject(args);
                string reason = MiniJson.GetString(payload, "reason", "Shared world update was rejected.");
                OnWorldStateRejected?.Invoke(reason);
            });

            _socket.On("tradeProposed", args => OnTradeProposed?.Invoke(FirstObject(args)));
            _socket.On("tradeUpdated", args => OnTradeUpdated?.Invoke(FirstObject(args)));
            _socket.On("tradeCompleted", args => OnTradeCompleted?.Invoke(FirstObject(args)));
            _socket.On("tradeCancelled", args => OnTradeCancelled?.Invoke(FirstObject(args)));
            _socket.On("tradeRejected", args => OnTradeRejected?.Invoke(FirstObject(args)));
            _socket.On("stallListingsUpdated", args => OnStallListingsUpdated?.Invoke(FirstObject(args)));
            _socket.On("stallPurchaseCompleted", args => OnStallPurchaseCompleted?.Invoke(FirstObject(args)));

            _socket.On("friendsUpdated", args => OnFriendsUpdated?.Invoke(FirstObject(args)));
            _socket.On("friendRequestReceived", args => OnFriendRequestReceived?.Invoke(FirstObject(args)));
            _socket.On("roomInviteReceived", args => OnRoomInviteReceived?.Invoke(FirstObject(args)));
            _socket.On("groupUpdated", args => OnGroupUpdated?.Invoke(FirstObject(args)));
            _socket.On("groupInviteReceived", args => OnGroupInviteReceived?.Invoke(FirstObject(args)));
            _socket.On("groupLeft", args => OnGroupLeft?.Invoke(FirstObject(args)));
            _socket.On("socialError", args =>
            {
                var payload = FirstObject(args);
                string reason = MiniJson.GetString(payload, "reason", "Social action could not be completed.");
                OnSocialError?.Invoke(reason);
            });

            _socket.On("npcSocietyUpdated", args =>
            {
                var payload = FirstObject(args);
                var society = GetObjectField(payload, "npcSociety") ?? payload;
                if (society != null)
                {
                    OnNpcSocietyUpdated?.Invoke(society);
                }
            });

            _socket.On("npcTransactionApplied", args =>
            {
                var payload = FirstObject(args);
                if (payload != null)
                {
                    OnNpcTransactionApplied?.Invoke(payload);
                }
            });

            _socket.On("npcTransactionRejected", args =>
            {
                var payload = FirstObject(args);
                if (payload != null)
                {
                    OnNpcTransactionRejected?.Invoke(payload);
                }
            });

            _socket.On("leftRoom", args =>
            {
                ResetRoomState();
                OnLeftRoom?.Invoke();
            });
        }

        private void Update()
        {
            if (role == NetworkRole.OfflineSinglePlayer) return;

            InterpolateRemotes();

            tickTimer += Time.deltaTime;
            if (tickTimer < tickInterval) return;

            tickTimer = 0f;
            BroadcastLocalPlayerState();
        }

        private void InterpolateRemotes()
        {
            if (!interpolateRemotePlayers) return;

            float t = 1f - Mathf.Exp(-remoteInterpolationSharpness * Time.deltaTime);
            foreach (RemoteAvatar avatar in remoteSnapshots.Values)
            {
                if (avatar.Root == null) continue;
                avatar.Root.transform.position = Vector3.Lerp(avatar.Root.transform.position, avatar.TargetPosition, t);
                Quaternion target = Quaternion.Euler(0f, avatar.TargetRotationY, 0f);
                avatar.Root.transform.rotation = Quaternion.Slerp(avatar.Root.transform.rotation, target, t);

                if (avatar.Animator != null)
                {
                    bool moving = avatar.TargetAnim != "idle";
                    if (avatar.HasSpeedParameter) avatar.Animator.SetFloat("Speed", moving ? 1f : 0f);
                    if (avatar.HasMovingParameter) avatar.Animator.SetBool("IsMoving", moving);
                }
            }
        }

        private void BroadcastLocalPlayerState()
        {
            if (!IsConnected || string.IsNullOrEmpty(CurrentRoom)) return;

            if (localPlayerTransform == null)
            {
                GameObject local = GameObject.FindWithTag("Player");
                if (local == null) return;
                localPlayerTransform = local.transform;
            }

            Vector3 position = localPlayerTransform.position;
            float rotationY = localPlayerTransform.eulerAngles.y;

            string anim = "idle";
            if (hasBroadcastPosition)
            {
                float horizontal = Vector3.Distance(
                    new Vector3(position.x, 0f, position.z),
                    new Vector3(lastBroadcastPosition.x, 0f, lastBroadcastPosition.z));
                anim = horizontal > 0.02f ? "walk" : "idle";
            }

            lastBroadcastPosition = position;
            hasBroadcastPosition = true;

            _socket.Emit("playerMove", new Dictionary<string, object>
            {
                { "position", new Dictionary<string, object>
                    {
                        { "x", position.x },
                        { "y", position.y },
                        { "z", position.z }
                    }
                },
                { "rotationY", rotationY },
                { "currentAnim", anim },
                { "deltaTime", tickInterval }
            });
        }

        public void EnterSoloMode()
        {
            if (_socket != null) _socket.Disconnect();
            pendingAction = PendingRoomAction.None;
            pendingSent = false;
            ResetRoomState();
            SetRole(NetworkRole.OfflineSinglePlayer);
        }

        /// <summary>
        /// Active Socket.IO endpoint: the failover manager's endpoint (primary or
        /// laptop backup) when configured, otherwise the serialized server URL.
        /// </summary>
        private string ResolveServerUrl()
        {
            var failover = BackendFailoverManager.Instance;
            if (failover != null && !string.IsNullOrEmpty(failover.ActiveBaseUrl)) return failover.ActiveBaseUrl;
            return string.IsNullOrWhiteSpace(serverUrl) ? "http://localhost:3000" : serverUrl;
        }

        public void CreateRoom(string playerName, int maxPlayers = 5)
        {
            pendingAction = PendingRoomAction.Create;
            pendingPlayerName = SanitizeName(playerName);
            pendingRoomCode = null;
            pendingMaxPlayers = Mathf.Clamp(maxPlayers, 2, 5);
            pendingSent = false;
            failoverReconnectAttempted = false;
            BeginPendingAction();
        }

        public void JoinRoom(string roomCode, string playerName)
        {
            string normalized = (roomCode ?? string.Empty).Trim().ToUpperInvariant();
            if (!RoomCodePattern.IsMatch(normalized))
            {
                OnJoinFailed?.Invoke("Enter a 4 to 6-digit numeric invite code.");
                return;
            }

            pendingAction = PendingRoomAction.Join;
            pendingRoomCode = normalized;
            pendingPlayerName = SanitizeName(playerName);
            pendingSent = false;
            failoverReconnectAttempted = false;
            BeginPendingAction();
        }

        private void BeginPendingAction()
        {
            if (_socket == null)
            {
                OnJoinFailed?.Invoke("Network client is unavailable.");
                return;
            }

            if (_socket.State == SocketIOClient.ConnectionState.Connected)
            {
                TrySendPending();
                return;
            }

            SetRole(pendingAction == PendingRoomAction.Create ? NetworkRole.Host : NetworkRole.Client);
            _socket.Connect(ResolveServerUrl());
        }

        private void HandleConnected()
        {
            Debug.Log("[RealtimeManager] Socket connected");
            pendingSent = false;
            failoverReconnectAttempted = false;
            TrySendPending();
        }

        private void HandleDisconnected()
        {
            Debug.LogWarning("[RealtimeManager] Socket disconnected");
            pendingSent = false;

            if (pendingAction != PendingRoomAction.None)
            {
                // One transparent reconnect attempt against the laptop backup,
                // keeping the pending room action so the player lands in the
                // same expedition instead of being bounced to the menu.
                var failover = BackendFailoverManager.Instance;
                if (!failoverReconnectAttempted && failover != null)
                {
                    failoverReconnectAttempted = true;
                    failover.ReportRequestFailure();
                    if (failover.IsFailoverActive && !string.IsNullOrEmpty(failover.ActiveBaseUrl))
                    {
                        Debug.LogWarning($"<color=#FFAA00><b>[RealtimeManager]</b></color> Reconnecting to laptop backup {failover.ActiveBaseUrl}...");
                        SetRole(pendingAction == PendingRoomAction.Create ? NetworkRole.Host : NetworkRole.Client);
                        _socket.Connect(failover.ActiveBaseUrl);
                        return;
                    }
                }

                OnJoinFailed?.Invoke("Lost connection to the expedition server.");
                pendingAction = PendingRoomAction.None;
            }

            ResetRoomState();
            SetRole(NetworkRole.OfflineSinglePlayer);
        }

        private void HandleSocketError(string error)
        {
            if (pendingAction == PendingRoomAction.None) return;
            OnJoinFailed?.Invoke("Could not reach the expedition server.");
            pendingAction = PendingRoomAction.None;
        }

        private void TrySendPending()
        {
            if (pendingSent || pendingAction == PendingRoomAction.None) return;
            pendingSent = true;
            LocalRegionId = ResolveCurrentSceneRegionId();

            if (pendingAction == PendingRoomAction.Create)
            {
                _socket.Emit("createRoom", new Dictionary<string, object>
                {
                    { "playerName", pendingPlayerName },
                    { "maxPlayers", pendingMaxPlayers },
                    { "regionId", LocalRegionId }
                });
            }
            else if (pendingAction == PendingRoomAction.Join)
            {
                _socket.Emit("joinRoom", new Dictionary<string, object>
                {
                    { "roomCode", pendingRoomCode },
                    { "playerName", pendingPlayerName },
                    { "regionId", LocalRegionId }
                });
            }
        }

        public void LeaveRoom()
        {
            if (_socket != null)
            {
                if (IsConnected && !string.IsNullOrEmpty(CurrentRoom))
                {
                    _socket.Emit("leaveRoom", null);
                }
                StartCoroutine(DisconnectAfterPacket());
            }

            ResetRoomState();
            SetRole(NetworkRole.OfflineSinglePlayer);
            OnLeftRoom?.Invoke();
            Debug.Log("[RealtimeManager] Left room");
        }

        private IEnumerator DisconnectAfterPacket()
        {
            yield return null;
            if (_socket != null) _socket.Disconnect();
        }

        public void SetLocalRegion(string regionId)
        {
            string normalized = NormalizeRegionId(regionId);
            if (string.Equals(LocalRegionId, normalized, StringComparison.OrdinalIgnoreCase)) return;
            LocalRegionId = normalized;
            if (IsConnected && _socket != null)
            {
                _socket.Emit("setRegion", new Dictionary<string, object>
                {
                    { "regionId", LocalRegionId }
                });
            }
        }

        public void SendChatMessage(string text)
        {
            SendChatMessage(text, "room", string.Empty, 25f);
        }

        public void SendChatMessage(string text, string channel, string targetId = "", float radius = 25f)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            if (_socket == null || _socket.State != SocketIOClient.ConnectionState.Connected) return;

            string safeChannel = string.IsNullOrWhiteSpace(channel) ? "room" : channel.Trim().ToLowerInvariant();
            var payload = new Dictionary<string, object>
            {
                { "text", text.Trim() },
                { "channel", safeChannel },
                { "radius", Mathf.Clamp(radius, 5f, 60f) }
            };
            if (!string.IsNullOrEmpty(targetId))
            {
                payload["targetId"] = targetId;
            }
            _socket.Emit("chatMessage", payload);
        }

        public bool RequestWorldState()
        {
            if (_socket == null || _socket.State != SocketIOClient.ConnectionState.Connected) return false;
            if (string.IsNullOrEmpty(CurrentRoom)) return false;
            _socket.Emit("requestWorldState", new Dictionary<string, object>());
            return true;
        }

        /// <summary>
        /// Host-only. Published to the room-authoritative clock; non-hosts are
        /// rejected by the server rather than silently ignored.
        /// </summary>
        public bool SendWorldTime(float hour)
        {
            if (_socket == null || _socket.State != SocketIOClient.ConnectionState.Connected) return false;
            if (string.IsNullOrEmpty(CurrentRoom)) return false;
            float normalized = Mathf.Repeat(hour, 24f);
            _socket.Emit("setWorldTime", new Dictionary<string, object>
            {
                { "minutes", (double)(normalized * 60f) }
            });
            return true;
        }

        /// <summary>Host-only. Sets the room-wide weather state.</summary>
        public bool SendWorldWeather(WeatherType weather)
        {
            if (_socket == null || _socket.State != SocketIOClient.ConnectionState.Connected) return false;
            if (string.IsNullOrEmpty(CurrentRoom)) return false;
            _socket.Emit("setWorldWeather", new Dictionary<string, object>
            {
                { "weather", RoomWorldStateSnapshot.ToServerWeatherId(weather) }
            });
            return true;
        }

        public void SetNetworkRole(NetworkRole newRole)
        {
            SetRole(newRole);
        }

        private void SetRole(NetworkRole newRole)
        {
            if (role == newRole) return;
            role = newRole;
            OnNetworkRoleChanged?.Invoke(role);
            Debug.Log($"<color=#00D2FF><b>[RealtimeManager]</b></color> Network role: {role}");
        }

        private void ResetRoomState()
        {
            CurrentRoom = null;
            LocalPlayerId = null;
            LocalPlayerName = null;
            IsHost = false;
            CurrentWorldState = null;
            pendingAction = PendingRoomAction.None;
            pendingRoomCode = null;
            pendingPlayerName = null;
            pendingSent = false;
            localPlayerTransform = null;
            hasBroadcastPosition = false;
            ClearRemotePlayers();
        }

        private void SpawnOrUpdateRemote(string id, Dictionary<string, object> player)
        {
            if (string.IsNullOrEmpty(id) || id == LocalPlayerId || player == null) return;

            string displayName = MiniJson.GetString(player, "name", "Explorer");
            string region = NormalizeRegionId(MiniJson.GetString(player, "regionId", LocalRegionId));
            remoteNames[id] = displayName;
            remoteRegions[id] = region;
            Vector3 position = ReadPosition(player);
            float rotationY = (float)MiniJson.GetNumber(player, "rotationY", 0);

            if (remoteSnapshots.TryGetValue(id, out RemoteAvatar existing))
            {
                existing.TargetPosition = position;
                existing.TargetRotationY = rotationY;
                existing.RegionId = region;
                return;
            }

            GameObject prefab = remotePlayerPrefab != null
                ? remotePlayerPrefab
                : Resources.Load<GameObject>("RemoteExplorerAvatar");
            if (prefab == null)
            {
                Debug.LogError("[RealtimeManager] Remote player prefab is not assigned and Resources/RemoteExplorerAvatar is missing.");
                return;
            }

            GameObject root = Instantiate(prefab, position, Quaternion.Euler(0f, rotationY, 0f));
            root.name = $"RemoteExplorer_{id}";
            root.tag = "Untagged";

            ConfigureRemoteAvatar(root);

            var avatar = new RemoteAvatar
            {
                Root = root,
                Animator = root.GetComponentInChildren<Animator>(true),
                TargetPosition = position,
                TargetRotationY = rotationY,
                TargetAnim = "idle",
                RegionId = region
            };

            if (avatar.Animator != null)
            {
                foreach (AnimatorControllerParameter parameter in avatar.Animator.parameters)
                {
                    if (parameter.name == "Speed") avatar.HasSpeedParameter = true;
                    if (parameter.name == "IsMoving") avatar.HasMovingParameter = true;
                }
            }

            AddNameTag(root, displayName);
            remoteSnapshots[id] = avatar;
        }

        private static void ConfigureRemoteAvatar(GameObject root)
        {
            foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                // Animator is a Component, not a MonoBehaviour, so it is never in this list
                // and remains enabled on the remote avatar (CS0184 removed dead check).
                behaviour.enabled = false;
            }

            foreach (CharacterController controller in root.GetComponentsInChildren<CharacterController>(true))
            {
                controller.enabled = false;
            }

            foreach (Camera camera in root.GetComponentsInChildren<Camera>(true))
            {
                camera.enabled = false;
                Destroy(camera);
            }

            foreach (AudioListener listener in root.GetComponentsInChildren<AudioListener>(true))
            {
                listener.enabled = false;
                Destroy(listener);
            }
        }

        private static void AddNameTag(GameObject root, string displayName)
        {
            var labelObj = new GameObject("NameTag");
            labelObj.transform.SetParent(root.transform, false);
            labelObj.transform.localPosition = new Vector3(0f, 2.2f, 0f);

            TextMesh label = labelObj.AddComponent<TextMesh>();
            label.text = displayName;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.characterSize = 0.12f;
            label.fontSize = 48;
            label.color = new Color(1f, 0.95f, 0.8f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                label.font = font;
                labelObj.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }
        }

        private void RemoveRemote(string id)
        {
            if (remoteSnapshots.TryGetValue(id, out RemoteAvatar avatar))
            {
                if (avatar.Root != null) Destroy(avatar.Root);
                remoteSnapshots.Remove(id);
            }
            remoteNames.Remove(id);
            remoteRegions.Remove(id);
        }

        private void ClearRemotePlayers()
        {
            foreach (RemoteAvatar avatar in remoteSnapshots.Values)
            {
                if (avatar.Root != null) Destroy(avatar.Root);
            }
            remoteSnapshots.Clear();
            remoteNames.Clear();
            remoteRegions.Clear();
        }

        /// <summary>
        /// Names currently visible in the room, local player first.
        /// </summary>
        public List<string> GetRosterNames()
        {
            var names = new List<string>();
            if (!string.IsNullOrEmpty(LocalPlayerId)) names.Add(LocalPlayerName ?? "Explorer");
            foreach (string name in remoteNames.Values) names.Add(name);
            return names;
        }

        public IReadOnlyDictionary<string, string> GetRemotePeers() => remoteNames;

        public bool TryGetRemotePosition(string peerId, out Vector3 position)
        {
            if (!string.IsNullOrEmpty(peerId) && remoteSnapshots.TryGetValue(peerId, out var avatar))
            {
                position = avatar.Root != null ? avatar.Root.transform.position : avatar.TargetPosition;
                return true;
            }
            position = Vector3.zero;
            return false;
        }

        public string GetRemotePeerRegion(string peerId)
        {
            if (!string.IsNullOrEmpty(peerId) && remoteRegions.TryGetValue(peerId, out string region))
            {
                return region;
            }
            return "chennai";
        }

        public List<RemotePeerSnapshot> GetPeerSnapshots(float nearbyRadius = 25f, bool onlyWithinRadius = false)
        {
            var results = new List<RemotePeerSnapshot>();
            Vector3 localPos = GetLocalPlayerPosition();
            string myRegion = NormalizeRegionId(LocalRegionId);

            foreach (var kv in remoteNames)
            {
                string id = kv.Key;
                string peerRegion = GetRemotePeerRegion(id);
                bool sameRegion = string.Equals(peerRegion, myRegion, StringComparison.OrdinalIgnoreCase);
                Vector3 pos = TryGetRemotePosition(id, out var p) ? p : localPos;
                float dist = sameRegion ? Vector3.Distance(localPos, pos) : float.PositiveInfinity;
                if (onlyWithinRadius && (!sameRegion || dist > nearbyRadius)) continue;

                results.Add(new RemotePeerSnapshot
                {
                    id = id,
                    name = kv.Value,
                    regionId = peerRegion,
                    position = pos,
                    distanceMeters = dist,
                    isSameRegion = sameRegion
                });
            }

            results.Sort((a, b) => a.distanceMeters.CompareTo(b.distanceMeters));
            return results;
        }

        public List<RemotePeerSnapshot> GetNearbyPeers(float maxDistance = 25f) => GetPeerSnapshots(maxDistance, true);

        public Vector3 GetLocalPlayerPosition()
        {
            if (localPlayerTransform == null)
            {
                GameObject local = GameObject.FindWithTag("Player");
                if (local != null) localPlayerTransform = local.transform;
            }
            return localPlayerTransform != null ? localPlayerTransform.position : Vector3.zero;
        }

        public void PlayOffline()
        {
            EnterSoloMode();
        }

        public void SendMechanismInteraction(string mechanismId, Dictionary<string, object> payload)
        {
            if (!IsConnected || string.IsNullOrEmpty(CurrentRoom) || string.IsNullOrEmpty(mechanismId)) return;

            _socket.Emit("interactMechanism", new Dictionary<string, object>
            {
                { "mechanismId", mechanismId },
                { "payload", payload ?? new Dictionary<string, object>() }
            });
        }

        public void SendProposeTrade(string targetId, List<object> items, int coins)
        {
            if (!IsConnected || string.IsNullOrEmpty(CurrentRoom) || string.IsNullOrEmpty(targetId)) return;
            _socket.Emit("proposeTrade", new Dictionary<string, object>
            {
                { "targetId", targetId },
                { "items", items ?? new List<object>() },
                { "coins", Mathf.Max(0, coins) }
            });
        }

        public void SendRespondTrade(string tradeId, bool accept)
        {
            if (!IsConnected || string.IsNullOrEmpty(CurrentRoom) || string.IsNullOrEmpty(tradeId)) return;
            _socket.Emit("respondTrade", new Dictionary<string, object>
            {
                { "tradeId", tradeId },
                { "accept", accept }
            });
        }

        public void SendUpdateTradeOffer(string tradeId, List<object> items, int coins)
        {
            if (!IsConnected || string.IsNullOrEmpty(CurrentRoom) || string.IsNullOrEmpty(tradeId)) return;
            _socket.Emit("updateTradeOffer", new Dictionary<string, object>
            {
                { "tradeId", tradeId },
                { "items", items ?? new List<object>() },
                { "coins", Mathf.Max(0, coins) }
            });
        }

        public void SendConfirmTrade(string tradeId)
        {
            if (!IsConnected || string.IsNullOrEmpty(CurrentRoom) || string.IsNullOrEmpty(tradeId)) return;
            _socket.Emit("confirmTrade", new Dictionary<string, object>
            {
                { "tradeId", tradeId }
            });
        }

        public void SendCancelTrade(string tradeId)
        {
            if (!IsConnected || string.IsNullOrEmpty(CurrentRoom)) return;
            _socket.Emit("cancelTrade", new Dictionary<string, object>
            {
                { "tradeId", tradeId ?? string.Empty }
            });
        }

        public void SendPublishStallListing(string shopName, int shopTier, List<object> slots)
        {
            if (!IsConnected || string.IsNullOrEmpty(CurrentRoom)) return;
            _socket.Emit("publishStallListing", new Dictionary<string, object>
            {
                { "shopName", shopName ?? "Santhai Stall" },
                { "shopTier", Mathf.Clamp(shopTier, 0, 3) },
                { "slots", slots ?? new List<object>() }
            });
        }

        public void SendBuyFromPlayerStall(string sellerId, string itemId, int quantity, int offeredTotalCoins)
        {
            if (!IsConnected || string.IsNullOrEmpty(CurrentRoom) || string.IsNullOrEmpty(sellerId) || string.IsNullOrEmpty(itemId)) return;
            _socket.Emit("buyFromPlayerStall", new Dictionary<string, object>
            {
                { "sellerId", sellerId },
                { "itemId", itemId },
                { "quantity", Mathf.Clamp(quantity, 1, 99) },
                { "offeredTotalCoins", Mathf.Max(1, offeredTotalCoins) }
            });
        }

        public void SendIdentifyExplorer(string playerName, string regionId = null)
        {
            if (_socket == null || _socket.State != SocketIOClient.ConnectionState.Connected) return;
            string region = NormalizeRegionId(string.IsNullOrEmpty(regionId) ? LocalRegionId : regionId);
            LocalRegionId = region;
            _socket.Emit("identifyExplorer", new Dictionary<string, object>
            {
                { "playerName", SanitizeName(playerName) },
                { "regionId", region }
            });
        }

        public void SendRequestFriendList()
        {
            if (_socket == null || _socket.State != SocketIOClient.ConnectionState.Connected) return;
            _socket.Emit("requestFriendList", new Dictionary<string, object>());
        }

        public void SendFriendRequest(string targetNameOrId)
        {
            if (_socket == null || _socket.State != SocketIOClient.ConnectionState.Connected) return;
            if (string.IsNullOrWhiteSpace(targetNameOrId)) return;
            _socket.Emit("sendFriendRequest", new Dictionary<string, object>
            {
                { "targetName", targetNameOrId.Trim() },
                { "playerName", string.IsNullOrWhiteSpace(LocalPlayerName) ? "Explorer" : LocalPlayerName }
            });
        }

        public void SendRespondFriendRequest(string fromNameOrHandle, bool accept)
        {
            if (_socket == null || _socket.State != SocketIOClient.ConnectionState.Connected) return;
            if (string.IsNullOrWhiteSpace(fromNameOrHandle)) return;
            _socket.Emit("respondFriendRequest", new Dictionary<string, object>
            {
                { "fromName", fromNameOrHandle.Trim() },
                { "accept", accept }
            });
        }

        public void SendRemoveFriend(string targetNameOrHandle)
        {
            if (_socket == null || _socket.State != SocketIOClient.ConnectionState.Connected) return;
            if (string.IsNullOrWhiteSpace(targetNameOrHandle)) return;
            _socket.Emit("removeFriend", new Dictionary<string, object>
            {
                { "targetName", targetNameOrHandle.Trim() }
            });
        }

        public void SendInviteFriendToRoom(string friendNameOrHandle)
        {
            if (!IsConnected || string.IsNullOrEmpty(CurrentRoom) || string.IsNullOrWhiteSpace(friendNameOrHandle)) return;
            _socket.Emit("inviteFriendToRoom", new Dictionary<string, object>
            {
                { "friendName", friendNameOrHandle.Trim() }
            });
        }

        public void SendCreateGroup(string groupName, string regionId, string objective)
        {
            if (_socket == null || _socket.State != SocketIOClient.ConnectionState.Connected) return;
            _socket.Emit("createGroup", new Dictionary<string, object>
            {
                { "playerName", string.IsNullOrWhiteSpace(LocalPlayerName) ? "Explorer" : LocalPlayerName },
                { "groupName", string.IsNullOrWhiteSpace(groupName) ? "Tamil Nadu Expedition" : groupName.Trim() },
                { "regionId", NormalizeRegionId(string.IsNullOrEmpty(regionId) ? LocalRegionId : regionId) },
                { "objective", objective ?? string.Empty }
            });
        }

        public void SendInviteToGroup(string targetIdOrName)
        {
            if (_socket == null || _socket.State != SocketIOClient.ConnectionState.Connected) return;
            if (string.IsNullOrWhiteSpace(targetIdOrName)) return;
            _socket.Emit("inviteToGroup", new Dictionary<string, object>
            {
                { "targetId", targetIdOrName.Trim() },
                { "targetName", targetIdOrName.Trim() }
            });
        }

        public void SendRespondGroupInvite(string groupId, bool accept)
        {
            if (_socket == null || _socket.State != SocketIOClient.ConnectionState.Connected) return;
            if (string.IsNullOrWhiteSpace(groupId)) return;
            _socket.Emit("respondGroupInvite", new Dictionary<string, object>
            {
                { "groupId", groupId.Trim() },
                { "accept", accept },
                { "playerName", string.IsNullOrWhiteSpace(LocalPlayerName) ? "Explorer" : LocalPlayerName }
            });
        }

        public void SendLeaveGroup()
        {
            if (_socket == null || _socket.State != SocketIOClient.ConnectionState.Connected) return;
            _socket.Emit("leaveGroup", new Dictionary<string, object>());
        }

        public void SendSetGroupReady(bool ready)
        {
            if (_socket == null || _socket.State != SocketIOClient.ConnectionState.Connected) return;
            _socket.Emit("setGroupReady", new Dictionary<string, object>
            {
                { "ready", ready }
            });
        }

        public void SendUpdateGroupObjective(string regionId, string objective)
        {
            if (_socket == null || _socket.State != SocketIOClient.ConnectionState.Connected) return;
            _socket.Emit("updateGroupObjective", new Dictionary<string, object>
            {
                { "regionId", NormalizeRegionId(regionId) },
                { "objective", objective ?? string.Empty }
            });
        }

        public bool SendRequestNpcSociety()
        {
            if (!IsConnected || string.IsNullOrEmpty(CurrentRoom) || _socket == null) return false;
            _socket.Emit("requestNpcSociety", new Dictionary<string, object>());
            return true;
        }

        public bool SendNpcTransaction(
            string txId,
            string buyerId,
            string sellerId,
            string itemId,
            int quantity,
            int unitPrice,
            string regionId,
            string reason = "market_purchase",
            int buyerInitialCoins = 220,
            int buyerMaxCoins = 2500,
            int sellerInitialCoins = 420,
            int sellerMaxCoins = 3500,
            Dictionary<string, object> sellerInitialStock = null)
        {
            if (!IsConnected || string.IsNullOrEmpty(CurrentRoom) || _socket == null) return false;
            if (string.IsNullOrEmpty(txId) || string.IsNullOrEmpty(buyerId) || string.IsNullOrEmpty(sellerId) || string.IsNullOrEmpty(itemId))
            {
                return false;
            }

            var payload = new Dictionary<string, object>
            {
                { "txId", txId },
                { "buyerId", buyerId },
                { "sellerId", sellerId },
                { "itemId", itemId },
                { "quantity", Mathf.Clamp(quantity, 1, 50) },
                { "unitPrice", Mathf.Clamp(unitPrice, 1, 5000) },
                { "regionId", NormalizeRegionId(regionId) },
                { "reason", string.IsNullOrEmpty(reason) ? "market_purchase" : reason },
                { "buyerInitialCoins", buyerInitialCoins },
                { "buyerMaxCoins", buyerMaxCoins },
                { "sellerInitialCoins", sellerInitialCoins },
                { "sellerMaxCoins", sellerMaxCoins }
            };
            if (sellerInitialStock != null && sellerInitialStock.Count > 0)
            {
                payload["sellerInitialStock"] = sellerInitialStock;
            }

            _socket.Emit("npcTransaction", payload);
            return true;
        }

        public bool SendSyncNpcSchedule(
            string npcId,
            string regionId,
            string occupation,
            string activity,
            int initialCoins = 220,
            int maxCoins = 2500)
        {
            if (!IsConnected || string.IsNullOrEmpty(CurrentRoom) || _socket == null) return false;
            if (string.IsNullOrEmpty(npcId)) return false;

            _socket.Emit("syncNpcSchedule", new Dictionary<string, object>
            {
                { "npcId", npcId },
                { "regionId", NormalizeRegionId(regionId) },
                { "occupation", string.IsNullOrEmpty(occupation) ? "Resident" : occupation },
                { "activity", string.IsNullOrEmpty(activity) ? "Idle" : activity },
                { "coins", initialCoins },
                { "maxCoins", maxCoins }
            });
            return true;
        }

        public static string ResolveCurrentSceneRegionId()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (!string.IsNullOrEmpty(sceneName))
            {
                if (sceneName.IndexOf("Thanjavur", StringComparison.OrdinalIgnoreCase) >= 0 || sceneName.IndexOf("delta", StringComparison.OrdinalIgnoreCase) >= 0) return "thanjavur";
                if (sceneName.IndexOf("Pichavaram", StringComparison.OrdinalIgnoreCase) >= 0) return "pichavaram";
                if (sceneName.IndexOf("Chettinad", StringComparison.OrdinalIgnoreCase) >= 0) return "chettinad";
                if (sceneName.IndexOf("Mamallapuram", StringComparison.OrdinalIgnoreCase) >= 0) return "mamallapuram";
                if (sceneName.IndexOf("Nilgiris", StringComparison.OrdinalIgnoreCase) >= 0) return "nilgiris";
                if (sceneName.IndexOf("Madurai", StringComparison.OrdinalIgnoreCase) >= 0) return "madurai";
                if (sceneName.IndexOf("Agasthyamalai", StringComparison.OrdinalIgnoreCase) >= 0) return "agasthyamalai";
                if (sceneName.IndexOf("Kanyakumari", StringComparison.OrdinalIgnoreCase) >= 0) return "kanyakumari";
                if (sceneName.IndexOf("Chennai", StringComparison.OrdinalIgnoreCase) >= 0) return "chennai";
            }

            if (RegionalSceneManager.Instance != null && !string.IsNullOrEmpty(RegionalSceneManager.Instance.ActiveRegionId))
            {
                return NormalizeRegionId(RegionalSceneManager.Instance.ActiveRegionId);
            }

            return "chennai";
        }

        public static string NormalizeRegionId(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "chennai";
            string clean = raw.Trim().ToLowerInvariant();
            if (clean == "delta" || clean == "thanjavur_delta") return "thanjavur";
            return clean;
        }

        private void FailJoin(Dictionary<string, object> payload, string fallback)
        {
            string reason = MiniJson.GetString(payload, "reason", fallback);
            string message = MiniJson.GetString(payload, "message", reason);
            pendingAction = PendingRoomAction.None;
            pendingSent = false;
            if (_socket != null) _socket.Disconnect();
            ResetRoomState();
            SetRole(NetworkRole.OfflineSinglePlayer);
            LastError = string.IsNullOrEmpty(message) ? fallback : message;
            OnJoinFailed?.Invoke(LastError);
        }

        private static Dictionary<string, object> FirstObject(object[] args)
        {
            if (args == null || args.Length == 0) return null;
            return MiniJson.AsObject(args[0]);
        }

        private static Dictionary<string, object> GetObjectField(Dictionary<string, object> payload, string key)
        {
            if (payload == null || !payload.TryGetValue(key, out object value)) return null;
            return MiniJson.AsObject(value);
        }

        private static Vector3 ReadPosition(Dictionary<string, object> payload)
        {
            var position = GetObjectField(payload, "position");
            if (position == null) return Vector3.zero;
            return new Vector3(
                (float)MiniJson.GetNumber(position, "x", 0),
                (float)MiniJson.GetNumber(position, "y", 0),
                (float)MiniJson.GetNumber(position, "z", 0));
        }

        private static string SanitizeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Explorer";
            string trimmed = name.Trim();
            return trimmed.Length > 24 ? trimmed.Substring(0, 24) : trimmed;
        }
    }
}
