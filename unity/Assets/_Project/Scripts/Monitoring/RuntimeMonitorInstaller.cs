using UnityEngine;
using WhisperingWilds.Audio;

namespace WhisperingWilds.Monitoring
{
    /// <summary>
    /// Bootstrap installer that creates the monitoring system components on a persistent
    /// GameObject after scene load. This ensures the monitoring pipeline is always available
    /// without requiring manual scene setup.
    /// 
    /// Components installed:
    /// - RuntimeMonitor: Telemetry collection (frame timing, errors, memory)
    /// - PerformanceDetector: Detection policies and symptom analysis
    /// - IncidentJournal: Durable incident recording
    /// - RemediationEngine: Action registry, policy gate, executor, verifier
    /// - RegionalSoundscapeManager: Regional ambient audio and music
    /// 
    /// The installer checks for existing instances to avoid duplicates.
    /// </summary>
    public static class RuntimeMonitorInstaller
    {
        const string GameObjectName = "~RuntimeMonitoring";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            // Check if already installed
            if (RuntimeMonitor.Instance != null) return;

            // Find or create the persistent GameObject
            GameObject go = UnityEngine.Object.FindFirstObjectByType<RuntimeMonitor>()?.gameObject;
            
            if (go == null)
            {
                go = new GameObject(GameObjectName);
                UnityEngine.Object.DontDestroyOnLoad(go);
                go.hideFlags = HideFlags.DontSaveInBuild;
            }
            else if (!IsDontDestroyOnLoad(go))
            {
                UnityEngine.Object.DontDestroyOnLoad(go);
            }

            // Install components if missing
            if (go.GetComponent<RuntimeMonitor>() == null)
            {
                go.AddComponent<RuntimeMonitor>();
                Debug.Log("[RuntimeMonitorInstaller] Installed RuntimeMonitor");
            }

            if (go.GetComponent<PerformanceDetector>() == null)
            {
                go.AddComponent<PerformanceDetector>();
                Debug.Log("[RuntimeMonitorInstaller] Installed PerformanceDetector");
            }

            if (go.GetComponent<IncidentJournal>() == null)
            {
                go.AddComponent<IncidentJournal>();
                Debug.Log("[RuntimeMonitorInstaller] Installed IncidentJournal");
            }

            if (go.GetComponent<RemediationEngine>() == null)
            {
                go.AddComponent<RemediationEngine>();
                Debug.Log("[RuntimeMonitorInstaller] Installed RemediationEngine");
            }

            // Install RegionalSoundscapeManager if not already in the scene
            if (RegionalSoundscapeManager.Instance == null)
            {
                var soundscapeGo = new GameObject("RegionalSoundscapeManager");
                UnityEngine.Object.DontDestroyOnLoad(soundscapeGo);
                var soundscape = soundscapeGo.AddComponent<RegionalSoundscapeManager>();
                soundscape.EnsureInitialized();
                Debug.Log("[RuntimeMonitorInstaller] Installed RegionalSoundscapeManager");
            }

            Debug.Log("[RuntimeMonitorInstaller] Monitoring system bootstrapped");
        }

        private static bool IsDontDestroyOnLoad(GameObject go)
        {
            var scene = go.scene;
            return !scene.isLoaded || scene.name == "";
        }

        /// <summary>
        /// Check if the monitoring system is installed and all components are available.
        /// </summary>
        public static bool IsInstalled()
        {
            return RuntimeMonitor.Instance != null &&
                   PerformanceDetector.Instance != null &&
                   IncidentJournal.Instance != null &&
                   RemediationEngine.Instance != null;
        }

        /// <summary>
        /// Get a summary of the monitoring system status.
        /// </summary>
        public static string GetStatusSummary()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== Runtime Monitoring Status ===");

            var monitor = RuntimeMonitor.Instance;
            sb.AppendLine($"RuntimeMonitor: {(monitor != null ? "Active" : "Missing")}");
            if (monitor != null)
            {
                sb.AppendLine($"  Session: {monitor.SessionId}");
                sb.AppendLine($"  Frame Samples: {monitor.TotalFrameSamples}");
                sb.AppendLine($"  Queued Errors: {monitor.QueuedErrorCount}");
            }

            var detector = PerformanceDetector.Instance;
            sb.AppendLine($"PerformanceDetector: {(detector != null ? "Active" : "Missing")}");
            if (detector != null)
            {
                sb.AppendLine($"  Shadow Mode: {detector.IsShadowMode}");
                sb.AppendLine($"  Slow Windows: {detector.ConsecutiveSlowWindows}");
                sb.AppendLine($"  Error Fingerprints: {detector.ActiveErrorFingerprints}");
            }

            var journal = IncidentJournal.Instance;
            sb.AppendLine($"IncidentJournal: {(journal != null ? "Active" : "Missing")}");
            if (journal != null)
            {
                sb.AppendLine($"  Records: {journal.GetAllRecords().Count}");
                sb.AppendLine($"  Unresolved: {journal.GetUnresolvedIncidents().Count}");
            }

            var engine = RemediationEngine.Instance;
            sb.AppendLine($"RemediationEngine: {(engine != null ? "Active" : "Missing")}");
            if (engine != null)
            {
                sb.AppendLine($"  Observation Only: {engine.IsObservationOnly}");
                sb.AppendLine($"  Actions This Session: {engine.ActionsThisSession}");
                sb.AppendLine($"  Executing: {engine.IsExecuting}");
            }

            return sb.ToString();
        }
    }
}
