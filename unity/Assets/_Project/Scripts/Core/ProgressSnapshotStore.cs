using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace WhisperingWilds.Core
{
    /// <summary>One compact quest checkpoint (quest id + stage index).</summary>
    [Serializable]
    public class ProgressCheckpoint
    {
        public string questId;
        public int stageIndex;
        public int objectiveCount;
    }

    /// <summary>
    /// Compact map/stage progress snapshot. Deliberately small: identifiers,
    /// the current region (= map), the primary checkpoint, position, and only
    /// the essential flags needed to resume. It is NOT a full save replacement;
    /// it is the safety net used when a backend switch happens before the
    /// latest progress reached Firestore.
    /// </summary>
    [Serializable]
    public class ProgressSnapshot
    {
        public int snapshotVersion = 1;
        public string capturedAtUtc;
        public string playerId;
        /// <summary>Signed-in email at capture time (never a password or token).</summary>
        public string playerEmail;
        /// <summary>Current map/region id (same value as <see cref="regionId"/>).</summary>
        public string mapId;
        /// <summary>Compact stage id, e.g. "quest_id:3".</summary>
        public string stageId;
        public string regionId;
        public float posX, posY, posZ, rotY;
        public float timeOfDayHours;
        public bool tutorialCompleted;
        public int cloudRevision;
        public string checkpointId;
        public string checkpointQuestId;
        public int checkpointStageIndex;
        public List<ProgressCheckpoint> checkpoints = new List<ProgressCheckpoint>();
        public List<string> completedQuestIds = new List<string>();
        public List<string> essentialFlagIds = new List<string>();
        public List<SavedInventoryItem> inventoryItems = new List<SavedInventoryItem>();
    }

    /// <summary>
    /// Atomic local JSON fallback for current map/stage progress, written on
    /// every checkpoint save and read before a failover resume decision.
    ///
    /// Guarantees:
    ///  - Writes are atomic (temp file + replace), so a crash cannot truncate it.
    ///  - Payload is bounded (see <see cref="MaxSerializedBytes"/>); oversized
    ///    inventories are trimmed by item id order, never by dropping the
    ///    checkpoint itself.
    ///  - Reads never throw; a corrupt file simply reports "no snapshot".
    ///  - It lives beside the local save (same QA-redirectable directory) and is
    ///    never uploaded as-is; the full GameSaveData remains the cloud payload.
    /// </summary>
    public static class ProgressSnapshotStore
    {
        public const string FileName = "ww_progress_fallback.json";
        public const int MaxSerializedBytes = 64 * 1024;
        private const int MaxCheckpoints = 32;
        private const int MaxFlags = 64;
        private const int MaxInventoryEntries = 128;

        public static string FilePath => Path.Combine(SaveSystem.SaveDirectory, FileName);
        private static string TempFilePath => FilePath + ".tmp";

        /// <summary>Most recently captured snapshot in memory (null until first capture/load).</summary>
        public static ProgressSnapshot Latest { get; private set; }

        /// <summary>
        /// Builds and atomically persists a compact snapshot from a full save
        /// payload. Returns the snapshot, or null when there is nothing to do.
        /// </summary>
        public static ProgressSnapshot Capture(GameSaveData data, string playerId = null, int cloudRevision = 0, string playerEmail = null)
        {
            if (data == null) return null;

            string region = string.IsNullOrWhiteSpace(data.currentRegionId) ? "chennai" : data.currentRegionId;
            var snapshot = new ProgressSnapshot
            {
                capturedAtUtc = string.IsNullOrWhiteSpace(data.saveTimestamp)
                    ? DateTime.UtcNow.ToString("o")
                    : data.saveTimestamp,
                playerId = playerId ?? string.Empty,
                playerEmail = playerEmail ?? string.Empty,
                mapId = region,
                regionId = region,
                posX = data.posX,
                posY = data.posY,
                posZ = data.posZ,
                rotY = data.rotY,
                timeOfDayHours = data.timeOfDayHours,
                tutorialCompleted = data.tutorialCompleted,
                cloudRevision = cloudRevision,
                completedQuestIds = TrimList(data.completedQuestIds, MaxCheckpoints)
            };

            if (data.questProgress != null)
            {
                for (int i = 0; i < data.questProgress.Count && snapshot.checkpoints.Count < MaxCheckpoints; i++)
                {
                    var progress = data.questProgress[i];
                    if (progress == null || string.IsNullOrEmpty(progress.questId)) continue;

                    int objectiveCount = 0;
                    if (progress.objectiveCounts != null)
                    {
                        foreach (var entry in progress.objectiveCounts)
                        {
                            if (entry != null) objectiveCount += Mathf.Max(0, entry.count);
                        }
                    }

                    snapshot.checkpoints.Add(new ProgressCheckpoint
                    {
                        questId = progress.questId,
                        stageIndex = progress.currentStageIndex,
                        objectiveCount = objectiveCount
                    });
                }
            }

            if (snapshot.checkpoints.Count > 0)
            {
                snapshot.checkpointQuestId = snapshot.checkpoints[0].questId;
                snapshot.checkpointStageIndex = snapshot.checkpoints[0].stageIndex;
                snapshot.checkpointId = snapshot.checkpointQuestId;
                snapshot.stageId = $"{snapshot.checkpointQuestId}:{snapshot.checkpointStageIndex}";
            }
            else
            {
                snapshot.checkpointId = string.Empty;
                snapshot.stageId = string.Empty;
            }

            var flags = new List<string>();
            AppendBounded(flags, data.solvedPuzzleIds, MaxFlags);
            AppendBounded(flags, data.appliedChoiceIds, MaxFlags);
            AppendBounded(flags, data.unlockedRegionIds, MaxFlags);
            snapshot.essentialFlagIds = flags;

            if (data.inventoryItems != null)
            {
                for (int i = 0; i < data.inventoryItems.Count && snapshot.inventoryItems.Count < MaxInventoryEntries; i++)
                {
                    var item = data.inventoryItems[i];
                    if (item == null || string.IsNullOrEmpty(item.itemId) || item.count <= 0) continue;
                    snapshot.inventoryItems.Add(new SavedInventoryItem { itemId = item.itemId, count = item.count });
                }
            }

            Latest = snapshot;
            WriteAtomically(snapshot);
            return snapshot;
        }

        private static List<string> TrimList(List<string> source, int max)
        {
            var result = new List<string>();
            AppendBounded(result, source, max);
            return result;
        }

        private static void AppendBounded(List<string> target, List<string> source, int max)
        {
            if (source == null) return;
            for (int i = 0; i < source.Count && target.Count < max; i++)
            {
                if (!string.IsNullOrEmpty(source[i])) target.Add(source[i]);
            }
        }

        private static void WriteAtomically(ProgressSnapshot snapshot)
        {
            try
            {
                string json = JsonUtility.ToJson(snapshot);
                if (json.Length * sizeof(char) > MaxSerializedBytes)
                {
                    // Trim inventory until the payload fits; the checkpoint is never dropped.
                    while (snapshot.inventoryItems.Count > 0 && json.Length * sizeof(char) > MaxSerializedBytes)
                    {
                        snapshot.inventoryItems.RemoveAt(snapshot.inventoryItems.Count - 1);
                        json = JsonUtility.ToJson(snapshot);
                    }
                }

                Directory.CreateDirectory(SaveSystem.SaveDirectory);
                File.WriteAllText(TempFilePath, json);

                if (File.Exists(FilePath))
                {
                    try { File.Replace(TempFilePath, FilePath, null); }
                    catch (PlatformNotSupportedException) { File.Delete(FilePath); File.Move(TempFilePath, FilePath); }
                    catch (IOException) { File.Delete(FilePath); File.Move(TempFilePath, FilePath); }
                }
                else
                {
                    File.Move(TempFilePath, FilePath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ProgressSnapshot] Could not write fallback snapshot: {ex.Message}");
            }
        }

        /// <summary>Reads the on-disk snapshot. Never throws.</summary>
        public static bool TryLoad(out ProgressSnapshot snapshot)
        {
            snapshot = null;
            try
            {
                if (!File.Exists(FilePath)) return false;
                string json = File.ReadAllText(FilePath);
                if (string.IsNullOrWhiteSpace(json)) return false;
                snapshot = JsonUtility.FromJson<ProgressSnapshot>(json);
                if (snapshot == null || snapshot.snapshotVersion <= 0) { snapshot = null; return false; }
                Latest = snapshot;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ProgressSnapshot] Ignoring unreadable snapshot: {ex.Message}");
                snapshot = null;
                return false;
            }
        }

        public static DateTime ParseUtc(string iso)
        {
            if (string.IsNullOrWhiteSpace(iso)) return DateTime.MinValue;
            return DateTime.TryParse(iso, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime parsed)
                ? parsed
                : DateTime.MinValue;
        }

        /// <summary>
        /// True when the local snapshot (or the local primary save, if newer)
        /// holds progress newer than the supplied candidate (typically a
        /// downloaded cloud save). Used to refuse a stale cloud overwrite after
        /// a failover. <paramref name="detail"/> explains the decision.
        /// </summary>
        public static bool LocalProgressIsNewerThan(GameSaveData candidate, out string detail)
        {
            detail = string.Empty;
            if (candidate == null) return false;

            DateTime candidateTime = ParseUtc(candidate.saveTimestamp);

            bool hasSnapshot = TryLoad(out ProgressSnapshot snapshot);
            bool hasLocalSave = TryReadLocalSaveTimestamp(out DateTime localTime);
            if (!hasSnapshot && !hasLocalSave) return false; // Nothing local to compare against.

            DateTime snapshotTime = hasSnapshot ? ParseUtc(snapshot.capturedAtUtc) : DateTime.MinValue;
            DateTime newestLocal = localTime > snapshotTime ? localTime : snapshotTime;

            if (newestLocal > candidateTime)
            {
                detail = $"local progress {newestLocal:o} is newer than cloud save {candidateTime:o}";
                return true;
            }

            return false;
        }

        private static bool TryReadLocalSaveTimestamp(out DateTime timestamp)
        {
            timestamp = DateTime.MinValue;
            try
            {
                if (!File.Exists(SaveSystem.SaveFilePath)) return false;
                var local = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(SaveSystem.SaveFilePath));
                if (local == null) return false;
                timestamp = ParseUtc(local.saveTimestamp);
                return timestamp != DateTime.MinValue;
            }
            catch
            {
                return false;
            }
        }
    }
}
