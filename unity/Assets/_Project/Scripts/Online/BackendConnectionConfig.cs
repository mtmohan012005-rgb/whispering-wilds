using System;
using System.IO;
using UnityEngine;

namespace WhisperingWilds.Online
{
    /// <summary>
    /// Configurable backend endpoints and timeouts for primary/laptop-backup
    /// failover. No credential is ever stored here: only base URLs and timing.
    ///
    /// Resolution order (highest wins), so the shipped .exe can be re-pointed
    /// at a new laptop tunnel URL WITHOUT rebuilding:
    ///   1. Command line: -wwPrimaryUrl &lt;url&gt;  -wwBackupUrl &lt;url&gt;
    ///   2. Environment:  WW_PRIMARY_SERVER_URL, WW_LAPTOP_BACKUP_SERVER_URL
    ///   3. External JSON: WW_BACKEND_CONFIG path, else
    ///      &lt;persistentDataPath&gt;/backend_config.json, else
    ///      &lt;exe folder&gt;/backend_config.json
    ///   4. ScriptableObject asset defaults (this component's serialized fields)
    ///
    /// The JSON file is optional and contains only non-secret values:
    /// { "primaryServerUrl": "...", "laptopBackupServerUrl": "...",
    ///   "requestTimeoutSeconds": 5, "healthCheckIntervalSeconds": 30,
    ///   "failureThreshold": 3 }
    /// </summary>
    [CreateAssetMenu(fileName = "BackendConnectionConfig", menuName = "Whispering Wilds/Backend Connection Config")]
    public class BackendConnectionConfig : ScriptableObject
    {
        public const string PrimaryUrlEnv = "WW_PRIMARY_SERVER_URL";
        public const string BackupUrlEnv = "WW_LAPTOP_BACKUP_SERVER_URL";
        public const string ConfigPathEnv = "WW_BACKEND_CONFIG";
        public const string ConfigFileName = "backend_config.json";

        [Header("Endpoints (no credentials)")]
        [Tooltip("Primary hosted backend base URL, e.g. https://api.example.com")]
        [SerializeField] private string primaryServerUrl = "";

        [Tooltip("Laptop backup server base URL. In player builds it must be HTTPS (tunnel), never plaintext LAN HTTP.")]
        [SerializeField] private string laptopBackupServerUrl = "";

        [Header("Timing")]
        [Tooltip("Per-request HTTP timeout in seconds.")]
        [SerializeField] private int requestTimeoutSeconds = 5;

        [Tooltip("How often the failover manager probes /api/v1/health, in seconds.")]
        [SerializeField] private int healthCheckIntervalSeconds = 30;

        [Tooltip("Consecutive failed health checks before switching to the backup endpoint.")]
        [SerializeField] private int failureThreshold = 3;

        public string PrimaryServerUrl => primaryServerUrl;
        public string LaptopBackupServerUrl => laptopBackupServerUrl;
        public int RequestTimeoutSeconds => Mathf.Max(1, requestTimeoutSeconds);
        public int HealthCheckIntervalSeconds => Mathf.Max(5, healthCheckIntervalSeconds);
        public int FailureThreshold => Mathf.Max(1, failureThreshold);

        /// <summary>Applies resolved overrides on top of the serialized defaults.</summary>
        public void ApplyOverrides(string primaryOverride, string backupOverride,
            int? timeoutOverride = null, int? healthIntervalOverride = null, int? thresholdOverride = null)
        {
            if (!string.IsNullOrWhiteSpace(primaryOverride)) primaryServerUrl = primaryOverride.Trim();
            if (!string.IsNullOrWhiteSpace(backupOverride)) laptopBackupServerUrl = backupOverride.Trim();
            if (timeoutOverride.HasValue) requestTimeoutSeconds = Mathf.Max(1, timeoutOverride.Value);
            if (healthIntervalOverride.HasValue) healthCheckIntervalSeconds = Mathf.Max(5, healthIntervalOverride.Value);
            if (thresholdOverride.HasValue) failureThreshold = Mathf.Max(1, thresholdOverride.Value);
        }

        /// <summary>
        /// Builds an effective in-memory config, applying CLI/env/external JSON
        /// over the serialized defaults. Never writes to disk.
        /// </summary>
        public BackendConnectionConfig ResolveEffective()
        {
            var resolved = Instantiate(this);
            resolved.name = name + " (Resolved)";

            string primary = ReadCommandLineArg("-wwPrimaryUrl") ?? Environment.GetEnvironmentVariable(PrimaryUrlEnv);
            string backup = ReadCommandLineArg("-wwBackupUrl") ?? Environment.GetEnvironmentVariable(BackupUrlEnv);
            int? timeout = null, interval = null, threshold = null;

            BackendConfigJson fileConfig = TryReadExternalConfig();
            if (fileConfig != null)
            {
                primary = string.IsNullOrWhiteSpace(primary) ? fileConfig.primaryServerUrl : primary;
                backup = string.IsNullOrWhiteSpace(backup) ? fileConfig.laptopBackupServerUrl : backup;
                if (fileConfig.requestTimeoutSeconds > 0) timeout = fileConfig.requestTimeoutSeconds;
                if (fileConfig.healthCheckIntervalSeconds > 0) interval = fileConfig.healthCheckIntervalSeconds;
                if (fileConfig.failureThreshold > 0) threshold = fileConfig.failureThreshold;
            }

            resolved.ApplyOverrides(primary, backup, timeout, interval, threshold);
            return resolved;
        }

        private static BackendConfigJson TryReadExternalConfig()
        {
            foreach (string candidate in EnumerateConfigPaths())
            {
                if (string.IsNullOrWhiteSpace(candidate) || !File.Exists(candidate)) continue;
                try
                {
                    var parsed = JsonUtility.FromJson<BackendConfigJson>(File.ReadAllText(candidate));
                    if (parsed != null)
                    {
                        Debug.Log($"[BackendConnectionConfig] Loaded external backend config: {candidate}");
                        return parsed;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[BackendConnectionConfig] Ignoring unreadable config '{candidate}': {ex.Message}");
                }
            }
            return null;
        }

        private static System.Collections.Generic.IEnumerable<string> EnumerateConfigPaths()
        {
            string explicitPath = Environment.GetEnvironmentVariable(ConfigPathEnv);
            if (!string.IsNullOrWhiteSpace(explicitPath)) yield return explicitPath;

            yield return Path.Combine(Application.persistentDataPath, ConfigFileName);

            // Beside the executable so a shipped build can be re-pointed by
            // editing one JSON file, without a rebuild.
            string exeDir = null;
            try
            {
                exeDir = Path.GetDirectoryName(Application.dataPath);
                if (Application.isEditor) exeDir = Path.Combine(Directory.GetCurrentDirectory(), ConfigFileName);
                else if (!string.IsNullOrEmpty(exeDir)) exeDir = Path.Combine(exeDir, ConfigFileName);
            }
            catch (Exception) { exeDir = null; }
            if (!string.IsNullOrWhiteSpace(exeDir)) yield return exeDir;
        }

        internal static string ReadCommandLineArg(string flag)
        {
            string[] args;
            try
            {
                args = Environment.GetCommandLineArgs();
            }
            catch (Exception)
            {
                return null;
            }

            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }
            return null;
        }

        [Serializable]
        private class BackendConfigJson
        {
            public string primaryServerUrl;
            public string laptopBackupServerUrl;
            public int requestTimeoutSeconds;
            public int healthCheckIntervalSeconds;
            public int failureThreshold;
        }
    }
}
