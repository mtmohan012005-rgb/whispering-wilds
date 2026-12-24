using UnityEngine;
using WhisperingWilds.Online;

namespace WhisperingWilds.World
{
    /// <summary>
    /// Applies the room-authoritative co-op clock and weather to the local world
    /// presentation. In solo play this component stays idle; as soon as a player
    /// joins an expedition the server snapshot becomes the source of truth.
    ///
    /// The local WorldTimeSystem keeps advancing between broadcasts so the sun
    /// moves smoothly, and each snapshot gently re-aligns it. Weather only
    /// changes when the server actually publishes a new value, which prevents
    /// local climate rolls from fighting the shared expedition weather.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CoopWorldSync : MonoBehaviour
    {
        public static CoopWorldSync Instance { get; private set; }

        [Tooltip("Seconds without a server snapshot before a fresh state request is sent.")]
        [SerializeField] private float staleSnapshotSeconds = 6f;

        // A deliberate host-side time skip (sleep, camp rest, fast travel) is at
        // least an hour. Normal clock drift is ~0.017 in-game hours per second,
        // so this threshold only catches intentional jumps.
        private const float HostClockJumpHours = 0.5f;

        private RealtimeManager realtime;
        private float lastSnapshotRealtime = -999f;
        private float lastObservedHour = -1f;
        private float clockPublishCooldownUntil;

        public RoomWorldStateSnapshot LastSnapshot { get; private set; }
        public bool IsCoopActive => realtime != null &&
                                    realtime.IsConnected &&
                                    !string.IsNullOrEmpty(realtime.CurrentRoom);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!Application.isPlaying) return;
            EnsureInstance();
        }

        public static CoopWorldSync EnsureInstance()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<CoopWorldSync>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var go = new GameObject("CoopWorldSync");
            if (Application.isPlaying) DontDestroyOnLoad(go);
            return go.AddComponent<CoopWorldSync>();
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

        private void Start()
        {
            BindRealtime();
        }

        private void OnDestroy()
        {
            UnbindRealtime();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (realtime == null)
            {
                BindRealtime();
                if (realtime == null) return;
            }

            if (!IsCoopActive) return;

            // Host-authoritative time skips: sleeping, camp rests and fast travel
            // move the local clock in one jump. Publish that jump so every client
            // follows instead of silently drifting apart.
            TrackHostClockJumps();

            // The server broadcasts on a cadence, so this is only a safety net for
            // a dropped packet or a temporary network stall.
            if (Time.realtimeSinceStartup - lastSnapshotRealtime > staleSnapshotSeconds)
            {
                lastSnapshotRealtime = Time.realtimeSinceStartup;
                realtime.RequestWorldState();
            }
        }

        private void TrackHostClockJumps()
        {
            WorldTimeSystem clock = WorldTimeSystem.Instance;
            if (clock == null) return;

            float hour = clock.HourOfDay;
            if (lastObservedHour >= 0f)
            {
                float delta = Mathf.Abs(hour - lastObservedHour);
                delta = Mathf.Min(delta, 24f - delta);

                if (realtime.IsHost &&
                    Time.realtimeSinceStartup >= clockPublishCooldownUntil &&
                    delta >= HostClockJumpHours)
                {
                    clockPublishCooldownUntil = Time.realtimeSinceStartup + 1f;
                    realtime.SendWorldTime(hour);
                }
            }

            lastObservedHour = hour;
        }

        private void BindRealtime()
        {
            if (realtime != null) return;
            realtime = RealtimeManager.Instance;
            if (realtime == null) return;

            realtime.OnRoomJoined += HandleRoomJoined;
            realtime.OnLeftRoom += HandleLeftRoom;
            realtime.OnWorldStateUpdated += ApplySnapshot;

            if (realtime.CurrentWorldState != null) ApplySnapshot(realtime.CurrentWorldState);
        }

        private void UnbindRealtime()
        {
            if (realtime == null) return;
            realtime.OnRoomJoined -= HandleRoomJoined;
            realtime.OnLeftRoom -= HandleLeftRoom;
            realtime.OnWorldStateUpdated -= ApplySnapshot;
            realtime = null;
        }

        private void HandleRoomJoined(string roomCode, bool isHost)
        {
            lastSnapshotRealtime = Time.realtimeSinceStartup;
            if (WeatherSystem.Instance != null) WeatherSystem.Instance.SuppressAutomaticShifts = true;
            if (realtime != null)
            {
                if (realtime.CurrentWorldState != null) ApplySnapshot(realtime.CurrentWorldState);
                realtime.RequestWorldState();
            }
        }

        private void HandleLeftRoom()
        {
            LastSnapshot = null;
            lastSnapshotRealtime = -999f;
            lastObservedHour = -1f;
            clockPublishCooldownUntil = 0f;
            if (WeatherSystem.Instance != null) WeatherSystem.Instance.SuppressAutomaticShifts = false;
        }

        /// <summary>
        /// Apply one authoritative server snapshot to the local world. Safe to
        /// call without a live socket (used by EditMode regression tests).
        /// </summary>
        public void ApplySnapshot(RoomWorldStateSnapshot snapshot)
        {
            if (snapshot == null) return;

            LastSnapshot = snapshot;
            lastSnapshotRealtime = Time.realtimeSinceStartup;

            if (WeatherSystem.Instance != null) WeatherSystem.Instance.SuppressAutomaticShifts = true;

            ApplyClock(snapshot.HourOfDay);
            lastObservedHour = snapshot.HourOfDay;
            clockPublishCooldownUntil = Time.realtimeSinceStartup + 1f;
            ApplyWeather(snapshot);
        }

        private static void ApplyClock(float hour)
        {
            WorldTimeSystem clock = WorldTimeSystem.Instance;
            if (clock != null)
            {
                clock.SetTime(hour);
                return;
            }

            TimeOfDayManager timeOfDay = TimeOfDayManager.Instance;
            if (timeOfDay != null) timeOfDay.SetTimeOfDay(hour);
        }

        private void ApplyWeather(RoomWorldStateSnapshot snapshot)
        {
            if (!snapshot.TryGetWeather(out WeatherType serverWeather)) return;

            WeatherSystem weather = WeatherSystem.Instance;
            if (weather == null) return;

            // Weather only changes when the server actually publishes a new
            // value, so local climate rolls cannot fight the shared forecast.
            if (weather.CurrentWeather == serverWeather) return;
            weather.ApplyPersistedWeather(serverWeather);
        }
    }
}
