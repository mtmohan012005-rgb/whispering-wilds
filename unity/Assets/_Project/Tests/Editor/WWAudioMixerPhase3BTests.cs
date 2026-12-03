#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using WhisperingWilds.Editor;

namespace WhisperingWilds.Tests.Editor
{
    /// <summary>
    /// Phase 3B validation: WW_AudioMixer asset, groups, exposed parameters, and snapshots.
    /// These tests validate configuration if/when the genuine mixer asset exists.
    /// </summary>
    public class WWAudioMixerPhase3BTests
    {
        private const string MixerPath = CreateWWAudioMixer.MixerAssetPath;

        [Test]
        public void MixerAsset_Loads_WhenPresent()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer == null)
            {
                Assert.Inconclusive($"Phase 3B mixer asset not found at '{MixerPath}'. Create via supported Unity Editor workflow (Tools/Whispering Wilds/Audio/Create WW AudioMixer) before treating as PASS.");
                return;
            }
            Assert.IsNotNull(mixer, "AudioMixer asset should load.");
        }

        [Test]
        public void MixerAsset_HasRequiredGroups_WhenPresent()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer == null) { Assert.Inconclusive($"Mixer asset missing at '{MixerPath}'."); return; }

            Assert.IsNotNull(mixer.FindMatchingGroups("Master"), "Master group missing.");
            Assert.GreaterOrEqual(mixer.FindMatchingGroups("Master").Length, 1, "Master group missing.");
            foreach (var g in CreateWWAudioMixer.RequiredChildGroups)
            {
                var matches = mixer.FindMatchingGroups(g);
                Assert.IsNotNull(matches, $"Group '{g}' missing.");
                Assert.GreaterOrEqual(matches.Length, 1, $"Group '{g}' missing.");
            }
        }

        [Test]
        public void MixerAsset_HasExposedVolumeParameters_WhenPresent()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer == null) { Assert.Inconclusive($"Mixer asset missing at '{MixerPath}'."); return; }

            foreach (var (_, param) in CreateWWAudioMixer.RequiredVolumeParameters)
            {
                float v;
                bool ok = mixer.GetFloat(param, out v);
                Assert.IsTrue(ok, $"Exposed parameter missing: {param}");
            }
        }

        [Test]
        public void MixerAsset_HasRequiredSnapshots_WhenPresent()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer == null) { Assert.Inconclusive($"Mixer asset missing at '{MixerPath}'."); return; }

            foreach (var s in CreateWWAudioMixer.RequiredSnapshots)
            {
                var snap = mixer.FindSnapshot(s);
                Assert.IsNotNull(snap, $"Snapshot missing: {s}");
            }
        }

        [Test]
        public void MixerAsset_NoDuplicateRequiredGroupsByExactName_WhenPresent()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer == null) { Assert.Inconclusive($"Mixer asset missing at '{MixerPath}'."); return; }

            foreach (var g in CreateWWAudioMixer.RequiredChildGroups)
            {
                var matches = mixer.FindMatchingGroups(g);
                int exact = 0;
                if (matches != null)
                {
                    foreach (var m in matches) if (m != null && m.name == g) exact++;
                }
                Assert.AreEqual(1, exact, $"Group '{g}' should exist exactly once by exact name (found {exact}).");
            }
        }
    }
}
#endif
