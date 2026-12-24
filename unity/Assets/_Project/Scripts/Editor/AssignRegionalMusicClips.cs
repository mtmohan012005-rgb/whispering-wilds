// ============================================================================
// THE WHISPERING WILDS — REGIONAL MUSIC ASSIGNER (Unity Editor)
// ============================================================================
// Automatically imports the generated background music WAV files and assigns
// them to the RegionalSoundscapeManager region profiles.
//
// Usage: Unity Editor → Tools → Audio → Assign Regional Music Clips
// ============================================================================

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace WhisperingWilds.Editor
{
    public class AssignRegionalMusicClips
    {
        private static readonly Dictionary<string, string> RegionMapping = new Dictionary<string, string>
        {
            { "chennai", "bgm_chennai.wav" },
            { "pichavaram", "bgm_pichavaram.wav" },
            { "thanjavur", "bgm_thanjavur.wav" },
            { "chettinad", "bgm_chettinad.wav" },
            { "mamallapuram", "bgm_mamallapuram.wav" },
            { "nilgiris", "bgm_nilgiris.wav" },
            { "ancient_temple", "bgm_ancient_temple.wav" }
        };

        [MenuItem("Tools/Audio/Assign Regional Music Clips")]
        public static void AssignClips()
        {
            Debug.Log("═══════════════════════════════════════════════════════════");
            Debug.Log("THE WHISPERING WILDS — Assigning Regional Music Clips");
            Debug.Log("═══════════════════════════════════════════════════════════");

            // Find or create the RegionalSoundscapeManager
            var soundscapeManager = Object.FindObjectOfType<WhisperingWilds.Audio.RegionalSoundscapeManager>();

            if (soundscapeManager == null)
            {
                Debug.LogWarning("[AssignRegionalMusic] No RegionalSoundscapeManager found in scene. Creating one...");
                var managerObj = new GameObject("RegionalSoundscapeManager");
                soundscapeManager = managerObj.AddComponent<WhisperingWilds.Audio.RegionalSoundscapeManager>();
                Object.DontDestroyOnLoad(managerObj);
            }

            // Ensure default profiles exist
            soundscapeManager.EnsureDefaultProfiles();

            int assigned = 0;
            int failed = 0;

            foreach (var kvp in RegionMapping)
            {
                string regionId = kvp.Key;
                string wavFilename = kvp.Value;

                // Search for the WAV file in the project
                string[] guids = AssetDatabase.FindAssets($"t:AudioClip {wavFilename}");
                AudioClip clip = null;

                if (guids.Length > 0)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guids[0]);
                    clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
                }

                if (clip == null)
                {
                    // Try importing the WAV file directly
                    string[] possiblePaths = new[]
                    {
                        $"Assets/_Project/Audio/Music/Region/{wavFilename}",
                        $"Assets/Audio/Music/Region/{wavFilename}",
                    };

                    foreach (var p in possiblePaths)
                    {
                        if (File.Exists(Path.Combine(Application.dataPath, "..", "..", "..", "..", "unity", p.Replace("Assets/", ""))))
                        {
                            AssetDatabase.Refresh();
                            guids = AssetDatabase.FindAssets($"t:AudioClip {wavFilename}");
                            if (guids.Length > 0)
                            {
                                string assetPath = AssetDatabase.GUIDToAssetPath(guids[0]);
                                clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
                            }
                            break;
                        }
                    }
                }

                if (clip != null)
                {
                    // Find the profile for this region
                    var profile = soundscapeManager.regionalProfiles
                        .FirstOrDefault(p => System.String.Equals(p.regionId, regionId, System.StringComparison.OrdinalIgnoreCase));

                    if (profile != null)
                    {
                        profile.primaryAmbienceClip = clip;
                        Debug.Log($"  ✓ {regionId}: Assigned '{clip.name}' ({clip.length:F1}s, {clip.frequency}Hz)");
                        assigned++;
                    }
                    else
                    {
                        Debug.LogWarning($"  ⚠ {regionId}: Profile not found for region '{regionId}'");
                        failed++;
                    }
                }
                else
                {
                    Debug.LogError($"  ✗ {regionId}: Could not find AudioClip for '{wavFilename}'");
                    failed++;
                }
            }

            // Save changes
            if (soundscapeManager != null)
            {
                EditorUtility.SetDirty(soundscapeManager);
            }

            Debug.Log("═══════════════════════════════════════════════════════════");
            Debug.Log($"✓ Assigned: {assigned} regions");
            Debug.Log($"✗ Failed: {failed} regions");
            Debug.Log("═══════════════════════════════════════════════════════════");

            if (assigned > 0)
            {
                EditorUtility.DisplayDialog(
                    "Regional Music Assigned",
                    $"Successfully assigned {assigned} music clips to region profiles.\n\n" +
                    "The music will play when you enter each region during gameplay.\n\n" +
                    "Note: Characters and NPCs appear in gameplay scenes (Chennai, Pichavaram, etc.),\n" +
                    "not in the boot/menu scene.",
                    "OK"
                );
            }
        }

        [MenuItem("Tools/Audio/Import Music WAV Files")]
        public static void ImportMusicWavFiles()
        {
            Debug.Log("Importing music WAV files from assets/...");

            string sourceDir = Path.Combine(
                Application.dataPath, "..", "..", "..", "..",
                "assets", "audio", "music", "region"
            );

            string destDir = Path.Combine(
                Application.dataPath, "_Project", "Audio", "Music", "Region"
            );

            if (!Directory.Exists(sourceDir))
            {
                Debug.LogError($"Source directory not found: {sourceDir}");
                return;
            }

            Directory.CreateDirectory(destDir);

            var wavFiles = Directory.GetFiles(sourceDir, "*.wav");
            int copied = 0;

            foreach (var wavFile in wavFiles)
            {
                string filename = Path.GetFileName(wavFile);
                string destFile = Path.Combine(destDir, filename);
                File.Copy(wavFile, destFile, true);
                copied++;
                Debug.Log($"  Copied: {filename}");
            }

            AssetDatabase.Refresh();
            Debug.Log($"✓ Imported {copied} WAV files. Now run 'Tools/Audio/Assign Regional Music Clips'.");
        }
    }
}
