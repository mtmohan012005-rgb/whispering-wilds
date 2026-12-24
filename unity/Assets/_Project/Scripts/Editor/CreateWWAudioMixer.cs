#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using WhisperingWilds.Audio;

namespace WhisperingWilds.Editor
{
    /// <summary>
    /// Phase 3B &amp; Phase 7: WW_AudioMixer authoring, validation, and AudioImporter optimization helper.
    /// Uses Unity Editor's own AudioMixerController API via reflection (avoiding CS0122 internal access)
    /// so Unity serializes a genuine AudioMixer asset without hand-writing YAML.
    /// </summary>
    public static class CreateWWAudioMixer
    {
        public const string MixerFolder = "Assets/_Project/Audio";
        public const string MixerAssetPath = "Assets/_Project/Audio/WW_AudioMixer.mixer";
        public const string MixerName = "WW_AudioMixer";
        public const string MixerRefAssetPath = "Assets/_Project/Resources/Audio/WW_AudioMixerRef.asset";

        public static readonly string[] RequiredChildGroups =
        {
            "Music", "Environment", "SFX", "Dialogue", "Cinematic", "UI"
        };

        public static readonly (string group, string parameter)[] RequiredVolumeParameters =
        {
            ("Master", "WW_MasterVolume"),
            ("Music", "WW_MusicVolume"),
            ("Environment", "WW_EnvironmentVolume"),
            ("SFX", "WW_SFXVolume"),
            ("Dialogue", "WW_DialogueVolume"),
            ("Cinematic", "WW_CinematicVolume"),
            ("UI", "WW_UIVolume"),
        };

        public static readonly string[] RequiredSnapshots =
        {
            "MainMenu", "Introduction", "Exploration", "Gameplay", "Cinematic"
        };

        [MenuItem("Tools/Whispering Wilds/Audio/Create WW AudioMixer")]
        public static void BuildOrRepairMixerMenu()
        {
            var result = BuildOrRepairMixer();
            Debug.Log(result.ToString());
        }

        [MenuItem("Tools/Whispering Wilds/Audio/Validate WW AudioMixer (Phase 3B)")]
        public static void ValidateMixerMenu()
        {
            var result = ValidateExistingMixer();
            Debug.Log(result.ToString());
        }

        [MenuItem("Tools/Whispering Wilds/Audio/Optimize Audio Importers (Phase 7)")]
        public static void OptimizeAudioImportersMenu()
        {
            int updated = OptimizeAudioImporters();
            Debug.Log($"[Phase7][AudioImporter] Optimized {updated} audio clips.");
        }

        /// <summary>
        /// Batch entry point: builds or repairs WW_AudioMixer, wires WW_AudioMixerRef,
        /// optimizes audio importers, and validates against all Phase 3B/7 requirements.
        /// </summary>
        public static void CreateOrValidateMixerCommandLine()
        {
            try
            {
                var buildRes = BuildOrRepairMixer();
                Debug.Log(buildRes.ToString());
                OptimizeAudioImporters();
                var result = ValidateExistingMixer();
                Debug.Log(result.ToString());
                if (!result.Success)
                {
                    Debug.LogError("[Phase3B] Mixer validation/creation failed: " + result.Message);
                    EditorApplication.Exit(2);
                    return;
                }
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError("[Phase3B] Exception: " + ex);
                EditorApplication.Exit(3);
            }
        }

        /// <summary>
        /// Phase 7 single-pass batch entry point: builds/validates WW_AudioMixer + WW_AudioMixerRef,
        /// optimizes AudioImporter compression/load settings, rebuilds 00_Boot.unity with the live
        /// mixer reference wired, and normalizes Settings UI rows.
        /// </summary>
        public static void RebuildAudioAndBootCommandLine()
        {
            try
            {
                var buildRes = BuildOrRepairMixer();
                Debug.Log(buildRes.ToString());
                int optimized = OptimizeAudioImporters();
                Debug.Log($"[Phase7][AudioImporter] Updated {optimized} audio clips.");

                var validation = ValidateExistingMixer();
                Debug.Log(validation.ToString());
                if (!validation.Success)
                {
                    Debug.LogError("[Phase7] Mixer validation failed: " + validation.Message);
                    EditorApplication.Exit(2);
                    return;
                }

                BuildBootScene.CreateBootScene();
                FixSettingsUILayout.FixBootSettingsLayout();
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError("[Phase7] RebuildAudioAndBootCommandLine failed: " + ex);
                EditorApplication.Exit(3);
            }
        }

        public sealed class MixerBuildResult
        {
            public bool Success;
            public bool Created;
            public string Message = "";
            public List<string> Notes = new List<string>();
            public override string ToString()
            {
                return $"[Phase3B][WW_AudioMixer] Success={Success} Created={Created} Message={Message}\n" +
                       string.Join("\n", Notes.Select(n => "- " + n));
            }
        }

        public static MixerBuildResult BuildOrRepairMixer()
        {
            var result = new MixerBuildResult();
            EnsureFolder(MixerFolder);
            EnsureFolder("Assets/_Project/Resources/Audio");

            Type controllerType = FindEditorType("UnityEditor.Audio.AudioMixerController");
            if (controllerType == null)
            {
                result.Success = false;
                result.Message = "Could not locate UnityEditor.Audio.AudioMixerController in loaded assemblies.";
                return result;
            }

            AudioMixer existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerAssetPath);
            if (existing != null)
            {
                var preErrors = ValidateMixerAsset(existing);
                if (preErrors.Any(e => e.Contains("exist exactly once")))
                {
                    AssetDatabase.DeleteAsset(MixerAssetPath);
                    AssetDatabase.Refresh();
                    existing = null;
                    result.Notes.Add("Replaced corrupted mixer containing duplicate groups.");
                }
            }

            UnityEngine.Object controllerObj = existing;
            bool created = false;

            if (controllerObj == null || !controllerType.IsInstanceOfType(controllerObj))
            {
                MethodInfo createMethod = controllerType.GetMethod(
                    "CreateMixerControllerAtPath",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                    null,
                    new[] { typeof(string) },
                    null);

                if (createMethod != null)
                {
                    controllerObj = createMethod.Invoke(null, new object[] { MixerAssetPath }) as UnityEngine.Object;
                }
                else
                {
                    controllerObj = ScriptableObject.CreateInstance(controllerType);
                    controllerObj.name = MixerName;
                    AssetDatabase.CreateAsset(controllerObj, MixerAssetPath);
                }
                created = true;
            }

            if (controllerObj == null)
            {
                result.Success = false;
                result.Message = "Failed to instantiate AudioMixerController at " + MixerAssetPath;
                return result;
            }

            result.Created = created;
            ConfigureMixerController(controllerType, controllerObj, result.Notes);

            EditorUtility.SetDirty(controllerObj);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(MixerAssetPath, ImportAssetOptions.ForceUpdate);

            AudioMixer loadedMixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerAssetPath);
            SyncMixerResourceRef(loadedMixer);

            var errors = ValidateMixerAsset(loadedMixer);
            result.Success = errors.Count == 0;
            result.Message = result.Success
                ? "WW_AudioMixer built and validated cleanly."
                : "WW_AudioMixer created with validation errors: " + string.Join("; ", errors);
            if (errors.Count > 0) result.Notes.AddRange(errors);
            return result;
        }

        private static void ConfigureMixerController(Type controllerType, UnityEngine.Object controllerObj, List<string> notes)
        {
            PropertyInfo masterGroupProp = controllerType.GetProperty("masterGroup", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            object masterGroup = masterGroupProp?.GetValue(controllerObj);
            if (masterGroup == null)
            {
                notes.Add("Warning: masterGroup was null on AudioMixerController.");
                return;
            }

            // Ensure each required child group exists exactly once under Master
            Type groupType = masterGroup.GetType();
            PropertyInfo childrenProp = groupType.GetProperty("children", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            PropertyInfo allGroupsProp = controllerType.GetProperty("allGroups", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

            MethodInfo createNewGroup = controllerType.GetMethod("CreateNewGroup", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(string), typeof(bool) }, null);
            MethodInfo addChildToParent = controllerType.GetMethod("AddChildToParent", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            MethodInfo addGroupToCurrentView = controllerType.GetMethod("AddGroupToCurrentView", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

            Dictionary<string, object> groupMap = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            groupMap["Master"] = masterGroup;

            Array initialAll = allGroupsProp?.GetValue(controllerObj) as Array;
            if (initialAll != null)
            {
                foreach (var g in initialAll)
                {
                    if (g is UnityEngine.Object uo && !groupMap.ContainsKey(uo.name))
                    {
                        groupMap[uo.name] = g;
                    }
                }
            }

            foreach (string childName in RequiredChildGroups)
            {
                if (!groupMap.ContainsKey(childName))
                {
                    object newGroup = null;
                    if (createNewGroup != null)
                    {
                        newGroup = createNewGroup.Invoke(controllerObj, new object[] { childName, false });
                    }
                    else
                    {
                        Type[] nested = controllerType.Assembly.GetTypes();
                        Type grpCtrlType = FindEditorType("UnityEditor.Audio.AudioMixerGroupController");
                        if (grpCtrlType != null)
                        {
                            var soGroup = ScriptableObject.CreateInstance(grpCtrlType);
                            soGroup.name = childName;
                            AssetDatabase.AddObjectToAsset(soGroup, controllerObj);
                            newGroup = soGroup;
                        }
                    }

                    if (newGroup != null)
                    {
                        if (newGroup is UnityEngine.Object uo) uo.name = childName;
                        addChildToParent?.Invoke(controllerObj, new[] { newGroup, masterGroup });
                        if (addGroupToCurrentView != null)
                        {
                            try
                            {
                                addGroupToCurrentView.Invoke(controllerObj, new[] { newGroup });
                            }
                            catch
                            {
                                // Headless/batchmode AudioMixerController may have an empty views array; group hierarchy is already saved via AddChildToParent.
                            }
                        }
                        groupMap[childName] = newGroup;
                        notes.Add("Created group: " + childName);
                    }
                }
            }

            // Ensure target snapshots exist before setting up values/exposed params
            ConfigureSnapshots(controllerType, controllerObj, notes);

            // Expose volume parameter (WW_<Group>Volume) for Master and each child group
            ExposeAllVolumeParameters(controllerType, controllerObj, groupMap, notes);
        }

        private static void ConfigureSnapshots(Type controllerType, UnityEngine.Object controllerObj, List<string> notes)
        {
            PropertyInfo snapshotsProp = controllerType.GetProperty("snapshots", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            PropertyInfo targetSnapshotProp = controllerType.GetProperty("TargetSnapshot", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            MethodInfo cloneSnapshot = controllerType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .FirstOrDefault(m => m.Name == "CloneNewSnapshotFromTarget" && m.GetParameters().Length >= 1);

            Array currentSnaps = snapshotsProp?.GetValue(controllerObj) as Array;
            List<UnityEngine.Object> snapList = new List<UnityEngine.Object>();
            if (currentSnaps != null)
            {
                foreach (var s in currentSnaps)
                {
                    if (s is UnityEngine.Object uo) snapList.Add(uo);
                }
            }

            // Rename default "Snapshot" -> "MainMenu" if MainMenu does not already exist
            bool hasMainMenu = snapList.Any(s => string.Equals(s.name, "MainMenu", StringComparison.Ordinal));
            if (!hasMainMenu && snapList.Count > 0 && string.Equals(snapList[0].name, "Snapshot", StringComparison.OrdinalIgnoreCase))
            {
                snapList[0].name = "MainMenu";
                EditorUtility.SetDirty(snapList[0]);
                notes.Add("Renamed default snapshot to MainMenu");
            }

            if (snapList.Count > 0 && targetSnapshotProp != null && targetSnapshotProp.GetValue(controllerObj) == null)
            {
                targetSnapshotProp.SetValue(controllerObj, snapList[0]);
            }

            foreach (string snapName in RequiredSnapshots)
            {
                currentSnaps = snapshotsProp?.GetValue(controllerObj) as Array;
                bool exists = currentSnaps != null && currentSnaps.Cast<object>().OfType<UnityEngine.Object>().Any(s => s.name == snapName);
                if (exists) continue;

                UnityEngine.Object createdSnap = null;
                if (cloneSnapshot != null)
                {
                    var parms = cloneSnapshot.GetParameters();
                    if (parms.Length == 1)
                        createdSnap = cloneSnapshot.Invoke(controllerObj, new object[] { false }) as UnityEngine.Object;
                    else
                        createdSnap = cloneSnapshot.Invoke(controllerObj, new object[] { false, snapName }) as UnityEngine.Object;
                }
                else
                {
                    MethodInfo createSnap = controllerType.GetMethod("CreateNewSnapshot", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (createSnap != null)
                    {
                        createdSnap = createSnap.Invoke(controllerObj, null) as UnityEngine.Object;
                    }
                }

                // Fallback: refresh list to find newest snapshot if method returned void
                if (createdSnap == null)
                {
                    var after = (snapshotsProp?.GetValue(controllerObj) as Array)?.Cast<object>().OfType<UnityEngine.Object>().ToList();
                    if (after != null)
                    {
                        createdSnap = after.FirstOrDefault(s => !snapList.Contains(s));
                    }
                }

                if (createdSnap != null)
                {
                    createdSnap.name = snapName;
                    EditorUtility.SetDirty(createdSnap);
                    snapList.Add(createdSnap);
                    notes.Add("Created snapshot: " + snapName);
                }
            }

            // Ensure MainMenu is active target snapshot by default
            currentSnaps = snapshotsProp?.GetValue(controllerObj) as Array;
            var mainMenuSnap = currentSnaps?.Cast<object>().OfType<UnityEngine.Object>().FirstOrDefault(s => s.name == "MainMenu");
            if (mainMenuSnap != null && targetSnapshotProp != null)
            {
                targetSnapshotProp.SetValue(controllerObj, mainMenuSnap);
            }
        }

        private static void ExposeAllVolumeParameters(
            Type controllerType,
            UnityEngine.Object controllerObj,
            Dictionary<string, object> groupMap,
            List<string> notes)
        {
            AudioMixer runtimeMixer = controllerObj as AudioMixer;
            PropertyInfo exposedProps = controllerType.GetProperty("exposedParameters", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

            foreach (var (groupName, paramName) in RequiredVolumeParameters)
            {
                if (runtimeMixer != null && runtimeMixer.GetFloat(paramName, out _))
                {
                    continue; // Already exposed
                }

                if (!groupMap.TryGetValue(groupName, out object groupObj) || groupObj == null)
                {
                    notes.Add($"Warning: group '{groupName}' not found for exposing '{paramName}'.");
                    continue;
                }

                // Get GUID for group's attenuation volume parameter via getGUIDForVolume()
                Type grpType = groupObj.GetType();
                MethodInfo getGuidForVol = grpType.GetMethod("GetGUIDForVolume", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                object guidObj = getGuidForVol?.Invoke(groupObj, null);
                if (guidObj == null)
                {
                    notes.Add($"Warning: GetGUIDForVolume failed for '{groupName}'.");
                    continue;
                }

                // Construct ExposedAudioParameter { GUID guid; string name; } and append to controller.exposedParameters
                Type exposedType = FindEditorType("UnityEditor.Audio.ExposedAudioParameter");
                if (exposedType != null && exposedProps != null)
                {
                    Array currentArr = exposedProps.GetValue(controllerObj) as Array;
                    int oldLen = currentArr?.Length ?? 0;
                    Array newArr = Array.CreateInstance(exposedType, oldLen + 1);
                    if (currentArr != null) Array.Copy(currentArr, newArr, oldLen);

                    object entry = Activator.CreateInstance(exposedType);
                    FieldInfo guidField = exposedType.GetField("guid", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    FieldInfo nameField = exposedType.GetField("name", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    guidField?.SetValue(entry, guidObj);
                    nameField?.SetValue(entry, paramName);
                    newArr.SetValue(entry, oldLen);

                    exposedProps.SetValue(controllerObj, newArr);
                    notes.Add($"Exposed parameter '{paramName}' on group '{groupName}'");
                }
            }
        }

        private static void SyncMixerResourceRef(AudioMixer mixer)
        {
            if (mixer == null) return;
            EnsureFolder("Assets/_Project/Resources/Audio");
            var refAsset = AssetDatabase.LoadAssetAtPath<WWAudioMixerRef>(MixerRefAssetPath);
            if (refAsset == null)
            {
                refAsset = ScriptableObject.CreateInstance<WWAudioMixerRef>();
                refAsset.mixer = mixer;
                AssetDatabase.CreateAsset(refAsset, MixerRefAssetPath);
            }
            else if (refAsset.mixer != mixer)
            {
                refAsset.mixer = mixer;
                EditorUtility.SetDirty(refAsset);
            }
            AssetDatabase.SaveAssets();
        }

        public static int OptimizeAudioImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project" });
            int updated = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path)) continue;
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                string lower = path.ToLowerInvariant();
                bool isLongLoop = lower.Contains("/music/") || lower.Contains("ambience") || lower.Contains("/env_") || lower.Contains("weather_");

                AudioImporterSampleSettings desired = importer.defaultSampleSettings;
                bool targetForceToMono = true;
                AudioClipLoadType targetLoadType = isLongLoop ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                AudioCompressionFormat targetFormat = isLongLoop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
                float targetQuality = isLongLoop ? 0.7f : 0.85f;

                bool changed = false;
                if (importer.forceToMono != targetForceToMono)
                {
                    importer.forceToMono = targetForceToMono;
                    changed = true;
                }
                if (desired.loadType != targetLoadType || desired.compressionFormat != targetFormat ||
                    (targetFormat == AudioCompressionFormat.Vorbis && Mathf.Abs(desired.quality - targetQuality) > 0.05f))
                {
                    desired.loadType = targetLoadType;
                    desired.compressionFormat = targetFormat;
                    desired.quality = targetQuality;
                    importer.defaultSampleSettings = desired;
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                    updated++;
                }
            }
            return updated;
        }

        private static Type FindEditorType(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        public static MixerBuildResult ValidateExistingMixer()
        {
            var result = new MixerBuildResult { Created = false };
            EnsureFolder(MixerFolder);

            var mixerAsset = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerAssetPath);
            if (mixerAsset == null)
            {
                result.Success = false;
                result.Message = $"Genuine AudioMixer asset not found at '{MixerAssetPath}'. Run Tools/Whispering Wilds/Audio/Create WW AudioMixer.";
                return result;
            }

            var errors = ValidateMixerAsset(mixerAsset);
            if (errors.Count > 0)
            {
                result.Success = false;
                result.Message = "Mixer asset exists but validation failed.";
                result.Notes.AddRange(errors.Select(e => "VALIDATION: " + e));
                return result;
            }

            result.Success = true;
            result.Message = "WW_AudioMixer asset exists and passes Phase 3B & Phase 7 validation checks.";
            result.Notes.Add($"Asset: {MixerAssetPath}");
            return result;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            var parts = folderPath.Replace("\\", "/").Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        public static List<string> ValidateMixerAsset(AudioMixer mixer)
        {
            var errors = new List<string>();
            if (mixer == null)
            {
                errors.Add($"AudioMixer asset missing or failed to load at {MixerAssetPath}.");
                return errors;
            }

            var master = mixer.FindMatchingGroups("Master");
            if (master == null || master.Length == 0) errors.Add("Missing group: Master");
            foreach (var g in RequiredChildGroups)
            {
                var matches = mixer.FindMatchingGroups(g);
                if (matches == null || matches.Length == 0) errors.Add($"Missing group: {g}");
                else
                {
                    int exact = matches.Count(m => m != null && m.name == g);
                    if (exact != 1) errors.Add($"Group '{g}' must exist exactly once by exact name (found {exact}).");
                }
            }

            foreach (var (_, param) in RequiredVolumeParameters)
            {
                if (!mixer.GetFloat(param, out _))
                {
                    errors.Add($"Missing exposed parameter: {param}");
                }
            }

            foreach (var s in RequiredSnapshots)
            {
                var snap = mixer.FindSnapshot(s);
                if (snap == null) errors.Add($"Missing snapshot: {s}");
            }

            return errors;
        }
    }
}
#endif
