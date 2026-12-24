using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace WhisperingWilds.Online
{
    public enum BackendEndpoint
    {
        Primary,
        LaptopBackup,
        None
    }

    /// <summary>
    /// Owns connection health checking and automatic failover between the
    /// primary backend and the laptop backup server.
    ///
    /// Rules:
    ///  - Traffic uses <see cref="ActiveBaseUrl"/> (primary by default).
    ///  - After <c>failureThreshold</c> consecutive failed health checks the
    ///    active endpoint switches to the backup and <see cref="OnFailoverActivated"/>
    ///    fires (non-intrusive status log + optional UI hook).
    ///  - While on the backup, the primary is re-probed each interval and the
    ///    client fails back only after one successful primary check AND the
    ///    backup having served at least one check (simple hysteresis).
    ///  - A switch NEVER clears in-memory or local save state: it only changes
    ///    which base URL later requests use. Progress preservation lives in
    ///    SaveSystem/ProgressSnapshotStore and the shared Firestore saves.
    ///
    /// No credentials are stored here; endpoints come from
    /// <see cref="BackendConnectionConfig"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class BackendFailoverManager : MonoBehaviour
    {
        public static BackendFailoverManager Instance { get; private set; }

        [Tooltip("Optional. When empty, endpoints resolve from BackendConnectionConfig defaults (empty = not configured).")]
        [SerializeField] private BackendConnectionConfig connectionConfig;

        public BackendEndpoint ActiveEndpoint { get; private set; } = BackendEndpoint.None;
        public string ActiveBaseUrl { get; private set; } = "";
        public bool IsFailoverActive => ActiveEndpoint == BackendEndpoint.LaptopBackup;

        /// <summary>Fired whenever the active endpoint changes (including initial resolution).</summary>
        public event Action<BackendEndpoint, string> OnEndpointChanged;
        /// <summary>Fired only when switching away from an unhealthy primary.</summary>
        public event Action OnFailoverActivated;
        /// <summary>Fired when the primary is healthy again and traffic returns.</summary>
        public event Action OnFailbackCompleted;

        private int requestTimeoutSeconds = 5;
        private int healthCheckIntervalSeconds = 30;
        private int failureThreshold = 3;
        private string primaryUrl = "";
        private string backupUrl = "";

        private int primaryFailures;
        private int backupFailures;
        private bool backupServedCheck;
        private Coroutine healthLoop;
        private bool warnedUnconfigured;

        /// <summary>
        /// Creates the manager automatically when a scene does not contain one,
        /// so failover needs no manual scene wiring (scenes stay untouched).
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureInstance()
        {
            if (Instance != null) return;
            if (FindFirstObjectByType<BackendFailoverManager>() != null) return;
            var go = new GameObject("BackendFailoverManager");
            go.AddComponent<BackendFailoverManager>();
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
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (healthLoop != null) StopCoroutine(healthLoop);
        }

        private void OnEnable()
        {
            ResolveConfiguration();
            if (healthLoop == null && isActiveAndEnabled) healthLoop = StartCoroutine(HealthLoop());
        }

        private void OnDisable()
        {
            if (healthLoop != null) { StopCoroutine(healthLoop); healthLoop = null; }
        }

        /// <summary>Explicit runtime override (e.g. from AuthService after config load).</summary>
        public void Configure(BackendConnectionConfig config)
        {
            if (config != null) connectionConfig = config;
            ResolveConfiguration();
        }

        private void ResolveConfiguration()
        {
            BackendConnectionConfig effective = connectionConfig != null
                ? connectionConfig.ResolveEffective()
                : ScriptableObject.CreateInstance<BackendConnectionConfig>().ResolveEffective();

            requestTimeoutSeconds = effective.RequestTimeoutSeconds;
            healthCheckIntervalSeconds = effective.HealthCheckIntervalSeconds;
            failureThreshold = effective.FailureThreshold;
            primaryUrl = Normalize(effective.PrimaryServerUrl);
            backupUrl = Normalize(effective.LaptopBackupServerUrl);

            string primary = primaryUrl;
            string backup = backupUrl;

            if (string.IsNullOrEmpty(primary) && string.IsNullOrEmpty(backup))
            {
                if (!warnedUnconfigured)
                {
                    warnedUnconfigured = true;
                    Debug.LogWarning("[BackendFailover] No backend URLs configured (primary/backup). Online features stay disabled; local saves remain authoritative.");
                }
                SetActive(BackendEndpoint.None, "");
                return;
            }

            // Start on primary when available; otherwise use whichever exists.
            SetActive(string.IsNullOrEmpty(primary) ? BackendEndpoint.LaptopBackup : BackendEndpoint.Primary,
                string.IsNullOrEmpty(primary) ? backup : primary);
        }

        private static string Normalize(string url) => string.IsNullOrWhiteSpace(url) ? "" : url.Trim().TrimEnd('/');

        private string PrimaryUrl => primaryUrl;
        private string BackupUrl => backupUrl;

        private void SetActive(BackendEndpoint endpoint, string url)
        {
            if (ActiveEndpoint == endpoint && ActiveBaseUrl == url) return;
            ActiveEndpoint = endpoint;
            ActiveBaseUrl = url;
            OnEndpointChanged?.Invoke(endpoint, url);
            Debug.Log($"<color=#00D2FF><b>[BackendFailover]</b></color> Active endpoint: {endpoint} ({url})");
        }

        /// <summary>
        /// Reports a transport-level failure (timeout/connection) against the
        /// active endpoint so failover can react without waiting for the next
        /// health tick. 4xx/5xx validation errors must NOT be reported here.
        /// </summary>
        public void ReportRequestFailure()
        {
            if (ActiveEndpoint == BackendEndpoint.Primary)
            {
                primaryFailures++;
                if (primaryFailures >= failureThreshold) SwitchToBackup("request failure threshold");
            }
            else if (ActiveEndpoint == BackendEndpoint.LaptopBackup)
            {
                backupFailures++;
            }
        }

        /// <summary>Reports a successful request against the active endpoint.</summary>
        public void ReportRequestSuccess()
        {
            if (ActiveEndpoint == BackendEndpoint.Primary) primaryFailures = 0;
            else if (ActiveEndpoint == BackendEndpoint.LaptopBackup) backupFailures = 0;
        }

        private IEnumerator HealthLoop()
        {
            // Small initial delay so scene boot is not competing with network.
            yield return new WaitForSecondsRealtime(2f);
            while (true)
            {
                yield return CheckEndpointsOnce();
                yield return new WaitForSecondsRealtime(healthCheckIntervalSeconds);
            }
        }

        private IEnumerator CheckEndpointsOnce()
        {
            string primary = PrimaryUrl;
            string backup = BackupUrl;

            if (ActiveEndpoint == BackendEndpoint.Primary)
            {
                if (string.IsNullOrEmpty(primary)) { if (!string.IsNullOrEmpty(backup)) SwitchToBackup("primary not configured"); yield break; }
                yield return Ping(primary, ok =>
                {
                    if (ok) { primaryFailures = 0; }
                    else
                    {
                        primaryFailures++;
                        if (primaryFailures >= failureThreshold) SwitchToBackup($"{primaryFailures} consecutive health failures");
                    }
                });
            }
            else if (ActiveEndpoint == BackendEndpoint.LaptopBackup)
            {
                // Keep the backup monitored, and probe the primary for failback.
                if (!string.IsNullOrEmpty(backup))
                {
                    yield return Ping(backup, ok =>
                    {
                        if (ok) { backupFailures = 0; backupServedCheck = true; }
                        else backupFailures++;
                    });
                }

                if (!string.IsNullOrEmpty(primary))
                {
                    yield return Ping(primary, ok =>
                    {
                        if (ok && backupServedCheck)
                        {
                            primaryFailures = 0;
                            SwitchToPrimary("primary healthy again");
                        }
                        else if (!ok)
                        {
                            primaryFailures++;
                        }
                    });
                }
            }
            else
            {
                // Unconfigured -> try to recover if URLs appear at runtime.
                ResolveConfiguration();
            }
        }

        private IEnumerator Ping(string baseUrl, Action<bool> onResult)
        {
            string url = $"{baseUrl}/api/v1/health";
            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                request.timeout = requestTimeoutSeconds;
                request.SetRequestHeader("Accept", "application/json");
                yield return request.SendWebRequest();
                bool ok = request.result == UnityWebRequest.Result.Success &&
                          request.responseCode >= 200 && request.responseCode < 300;
                if (!ok)
                {
                    Debug.LogWarning($"[BackendFailover] Health check failed for {baseUrl}: {request.error} (HTTP {request.responseCode})");
                }
                onResult?.Invoke(ok);
            }
        }

        private void SwitchToBackup(string reason)
        {
            string backup = BackupUrl;
            if (string.IsNullOrEmpty(backup))
            {
                Debug.LogError($"[BackendFailover] Primary unreachable ({reason}) but no laptop backup URL is configured. Local saves remain authoritative.");
                return;
            }
            backupServedCheck = false;
            SetActive(BackendEndpoint.LaptopBackup, backup);
            OnFailoverActivated?.Invoke();
            Debug.LogWarning($"<color=#FFAA00><b>[BackendFailover]</b></color> Primary unavailable ({reason}). Switched to laptop backup. Progress is preserved from the latest local/Firestore save.");
        }

        private void SwitchToPrimary(string reason)
        {
            string primary = PrimaryUrl;
            if (string.IsNullOrEmpty(primary)) return;
            SetActive(BackendEndpoint.Primary, primary);
            OnFailbackCompleted?.Invoke();
            Debug.Log($"<color=#00FF99><b>[BackendFailover]</b></color> {reason}. Switched back to primary.");
        }
    }
}
