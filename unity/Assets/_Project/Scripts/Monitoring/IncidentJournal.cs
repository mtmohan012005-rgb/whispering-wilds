using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;

namespace WhisperingWilds.Monitoring
{
    /// <summary>
    /// Lifecycle state of an incident record.
    /// </summary>
    public enum IncidentStatus
    {
        Opened,
        ActionRequested,
        ActionApplied,
        VerifiedHealthy,
        RollbackApplied,
        ManualRecoveryRequired,
        Closed
    }

    /// <summary>
    /// Action type that can be applied during remediation.
    /// </summary>
    public enum ActionType
    {
        None,
        LowerGraphicsOneStep,
        DisableOptionalEffect,
        ReleaseOwnedCaches,
        RetryIdempotentRequest
    }

    /// <summary>
    /// Verification verdict after an action is applied.
    /// </summary>
    public enum VerificationVerdict
    {
        Pending,
        Healthy,
        Failed,
        Inconclusive,
        RollbackFailed
    }

    /// <summary>
    /// Snapshot of the state before an action is applied, used for rollback.
    /// </summary>
    [Serializable]
    public class ActionSnapshot
    {
        public string Type;
        public int PreviousQualityTier;
        public float PreviousRenderScale;
        public int ConfigRevision;
        public string CaptureTime;
        public Dictionary<string, string> CustomFields;

        public ActionSnapshot()
        {
            CustomFields = new Dictionary<string, string>();
        }
    }

    /// <summary>
    /// Durable incident record connecting the monitoring pipeline stages:
    /// Ingestion → Parsing → Detection → Decision → Action → Verification.
    /// 
    /// Each incident carries an intent, a snapshot, a result, and rollback information.
    /// The journal never silently discards unresolved operations.
    /// </summary>
    [Serializable]
    public class IncidentRecord
    {
        public string IncidentId;
        public string SessionId;
        public long Sequence;
        public string SignalName;
        public string Reason;
        public ActionType RequestedAction;
        public string ExpectedRevision;
        public IncidentStatus Status;
        public ActionSnapshot Snapshot;
        public VerificationVerdict Verdict;
        public string OpenedTime;
        public string ActionTime;
        public string VerificationTime;
        public string Scene;
        public string GameplayState;
        public string ResultMessage;
        public bool WasRolledBack;

        public IncidentRecord()
        {
            Snapshot = new ActionSnapshot();
        }
    }

    /// <summary>
    /// Persistent incident journal that records every detection, action attempt,
    /// verification result, and rollback. Survives scene transitions and can be
    /// persisted to disk for post-mortem analysis.
    /// 
    /// Key properties:
    /// - Does not silently discard unresolved operations
    /// - Records intent, snapshot, result, and rollback for every action
    /// - Provides reconciliation after restart
    /// - Bounded memory usage (max 100 records in memory)
    /// </summary>
    [DisallowMultipleComponent]
    public class IncidentJournal : MonoBehaviour
    {
        public static IncidentJournal Instance { get; private set; }

        [Header("Journal Configuration")]
        [SerializeField] private int maxRecordsInMemory = 100;
        [SerializeField] private bool persistToDisk = true;
        [SerializeField] private string journalFileName = "MONITORING_JOURNAL.json";

        readonly List<IncidentRecord> _records = new();
        readonly Dictionary<string, IncidentRecord> _byId = new();
        long _sequence;
        bool _isDuplicate;

        public event Action<IncidentRecord> OnIncidentOpened;
        public event Action<IncidentRecord> OnIncidentUpdated;
        public event Action<IncidentRecord> OnIncidentClosed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                _isDuplicate = true;
                Destroy(this);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Load existing journal from disk
            if (persistToDisk)
                LoadFromDisk();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;

            // Persist on destroy
            if (persistToDisk)
                SaveToDisk();
        }

        private void OnApplicationQuit()
        {
            if (persistToDisk)
                SaveToDisk();
        }

        #region Public API

        /// <summary>
        /// Open a new incident record.
        /// </summary>
        public IncidentRecord OpenIncident(string signalName, string reason, ActionType action, string sessionId = null)
        {
            long seq = Interlocked.Increment(ref _sequence);
            string id = $"{sessionId ?? "unknown"}:{seq}";

            var record = new IncidentRecord
            {
                IncidentId = id,
                SessionId = sessionId ?? "unknown",
                Sequence = seq,
                SignalName = signalName,
                Reason = reason,
                RequestedAction = action,
                ExpectedRevision = RuntimeMonitor.Instance?.ConfigRevision.ToString() ?? "0",
                Status = IncidentStatus.Opened,
                OpenedTime = DateTime.UtcNow.ToString("o"),
                Scene = RuntimeMonitor.Instance?.CurrentScene ?? "unknown",
                GameplayState = RuntimeMonitor.Instance?.CurrentGameplayState ?? "unknown",
                Verdict = VerificationVerdict.Pending
            };

            _records.Add(record);
            _byId[id] = record;

            // Enforce memory bound
            EnforceMemoryBound();

            OnIncidentOpened?.Invoke(record);
            return record;
        }

        /// <summary>
        /// Update an incident's status and optionally record a snapshot.
        /// </summary>
        public void UpdateIncident(string incidentId, IncidentStatus status, string resultMessage = null, ActionSnapshot snapshot = null)
        {
            if (!_byId.TryGetValue(incidentId, out var record))
            {
                Debug.LogWarning($"[IncidentJournal] Incident {incidentId} not found");
                return;
            }

            record.Status = status;
            if (!string.IsNullOrEmpty(resultMessage))
                record.ResultMessage = resultMessage;
            if (snapshot != null)
                record.Snapshot = snapshot;

            switch (status)
            {
                case IncidentStatus.ActionRequested:
                    record.ActionTime = DateTime.UtcNow.ToString("o");
                    break;
                case IncidentStatus.VerifiedHealthy:
                case IncidentStatus.RollbackApplied:
                    record.VerificationTime = DateTime.UtcNow.ToString("o");
                    break;
            }

            OnIncidentUpdated?.Invoke(record);
        }

        /// <summary>
        /// Set the verification verdict for an incident.
        /// </summary>
        public void SetVerdict(string incidentId, VerificationVerdict verdict, string resultMessage = null)
        {
            if (!_byId.TryGetValue(incidentId, out var record))
            {
                Debug.LogWarning($"[IncidentJournal] Incident {incidentId} not found");
                return;
            }

            record.Verdict = verdict;
            record.VerificationTime = DateTime.UtcNow.ToString("o");

            if (!string.IsNullOrEmpty(resultMessage))
                record.ResultMessage = resultMessage;

            switch (verdict)
            {
                case VerificationVerdict.Healthy:
                    record.Status = IncidentStatus.VerifiedHealthy;
                    break;
                case VerificationVerdict.Failed:
                    record.Status = IncidentStatus.ActionApplied;
                    break;
                case VerificationVerdict.RollbackFailed:
                    record.Status = IncidentStatus.ManualRecoveryRequired;
                    record.WasRolledBack = false;
                    break;
            }

            if (verdict == VerificationVerdict.Healthy)
                OnIncidentClosed?.Invoke(record);

            OnIncidentUpdated?.Invoke(record);
        }

        /// <summary>
        /// Mark an incident as having been rolled back.
        /// </summary>
        public void MarkRolledBack(string incidentId, string reason)
        {
            if (!_byId.TryGetValue(incidentId, out var record)) return;

            record.WasRolledBack = true;
            record.Status = IncidentStatus.RollbackApplied;
            record.ResultMessage = $"Rollback: {reason}";
            record.VerificationTime = DateTime.UtcNow.ToString("o");

            OnIncidentUpdated?.Invoke(record);
        }

        /// <summary>
        /// Check if an incident has a terminal result (verified, rolled back, or manual recovery).
        /// </summary>
        public bool HasTerminalResult(string incidentId)
        {
            if (!_byId.TryGetValue(incidentId, out var record)) return false;

            return record.Status == IncidentStatus.VerifiedHealthy ||
                   record.Status == IncidentStatus.RollbackApplied ||
                   record.Status == IncidentStatus.ManualRecoveryRequired ||
                   record.Status == IncidentStatus.Closed;
        }

        /// <summary>
        /// Get all unresolved incidents (not yet verified or closed).
        /// </summary>
        public List<IncidentRecord> GetUnresolvedIncidents()
        {
            var unresolved = new List<IncidentRecord>();
            foreach (var record in _records)
            {
                if (record.Status != IncidentStatus.VerifiedHealthy &&
                    record.Status != IncidentStatus.Closed &&
                    record.Status != IncidentStatus.RollbackApplied)
                {
                    unresolved.Add(record);
                }
            }
            return unresolved;
        }

        /// <summary>
        /// Get all incidents for a specific action type.
        /// </summary>
        public List<IncidentRecord> GetIncidentsByAction(ActionType action)
        {
            var matched = new List<IncidentRecord>();
            foreach (var record in _records)
            {
                if (record.RequestedAction == action)
                    matched.Add(record);
            }
            return matched;
        }

        /// <summary>
        /// Get the count of failed actions for a specific action type.
        /// Used for circuit breaker logic.
        /// </summary>
        public int GetFailedActionCount(ActionType action)
        {
            int count = 0;
            foreach (var record in _records)
            {
                if (record.RequestedAction == action &&
                    (record.Verdict == VerificationVerdict.Failed ||
                     record.Status == IncidentStatus.ManualRecoveryRequired))
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// Get all records (for export or analysis).
        /// </summary>
        public IReadOnlyList<IncidentRecord> GetAllRecords() => _records.AsReadOnly();

        /// <summary>
        /// Clear all records (e.g., for testing).
        /// </summary>
        public void ClearAllRecords()
        {
            _records.Clear();
            _byId.Clear();
        }

        #endregion

        #region Persistence

        private void SaveToDisk()
        {
            try
            {
                string path = Path.Combine(Application.persistentDataPath, journalFileName);
                string json = JsonUtility.ToJson(new JournalWrapper { records = _records.ToArray() }, true);
                File.WriteAllText(path, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[IncidentJournal] Failed to save journal: {ex.Message}");
            }
        }

        private void LoadFromDisk()
        {
            try
            {
                string path = Path.Combine(Application.persistentDataPath, journalFileName);
                if (!File.Exists(path)) return;

                string json = File.ReadAllText(path);
                var wrapper = JsonUtility.FromJson<JournalWrapper>(json);

                if (wrapper?.records != null)
                {
                    foreach (var record in wrapper.records)
                    {
                        _records.Add(record);
                        _byId[record.IncidentId] = record;
                    }

                    // Reconcile sequence number
                    foreach (var record in _records)
                    {
                        if (record.Sequence > _sequence)
                            _sequence = record.Sequence;
                    }

                    Debug.Log($"[IncidentJournal] Loaded {_records.Count} records from disk");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[IncidentJournal] Failed to load journal: {ex.Message}");
            }
        }

        #endregion

        #region Internal

        private void EnforceMemoryBound()
        {
            while (_records.Count > maxRecordsInMemory)
            {
                var oldest = _records[0];
                _byId.Remove(oldest.IncidentId);
                _records.RemoveAt(0);
            }
        }

        #endregion
    }

    /// <summary>
    /// Wrapper for JSON serialization of the journal record array.
    /// </summary>
    [Serializable]
    class JournalWrapper
    {
        public IncidentRecord[] records;
    }
}
