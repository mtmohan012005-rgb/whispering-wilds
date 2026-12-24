#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WhisperingWilds.Audio;
using WhisperingWilds.Editor;
using WhisperingWilds.Localization;
using WhisperingWilds.NPC;
using WhisperingWilds.UI;
using WhisperingWilds.World;

namespace WhisperingWilds.Tests.Editor
{
    [TestFixture]
    public class Phase7AudioAndIntroTests
    {
        private GameObject _host;

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
            {
                UnityEngine.Object.DestroyImmediate(_host);
                _host = null;
            }
        }

        [Test]
        public void AudioMixer_AndResourceRef_LoadCleanly_WithAllSevenBusesAndFiveSnapshots()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(CreateWWAudioMixer.MixerAssetPath);
            Assert.IsNotNull(mixer, $"Expected genuine Unity AudioMixer at '{CreateWWAudioMixer.MixerAssetPath}'.");

            var refAsset = Resources.Load<WWAudioMixerRef>("Audio/WW_AudioMixerRef");
            Assert.IsNotNull(refAsset, "Expected WWAudioMixerRef at Resources/Audio/WW_AudioMixerRef.");
            Assert.AreSame(mixer, refAsset.mixer, "WWAudioMixerRef must reference WW_AudioMixer.mixer.");

            Assert.GreaterOrEqual(mixer.FindMatchingGroups("Master").Length, 1);
            foreach (var groupName in CreateWWAudioMixer.RequiredChildGroups)
            {
                var groups = mixer.FindMatchingGroups(groupName);
                Assert.IsNotNull(groups);
                int exactCount = 0;
                foreach (var g in groups)
                {
                    if (g != null && g.name == groupName) exactCount++;
                }
                Assert.AreEqual(1, exactCount, $"Mixer group '{groupName}' must exist exactly once.");
            }

            foreach (var (_, paramName) in CreateWWAudioMixer.RequiredVolumeParameters)
            {
                Assert.IsTrue(mixer.GetFloat(paramName, out _), $"Exposed parameter '{paramName}' missing.");
            }

            foreach (var snapName in CreateWWAudioMixer.RequiredSnapshots)
            {
                Assert.IsNotNull(mixer.FindSnapshot(snapName), $"Snapshot '{snapName}' missing.");
            }
        }

        [Test]
        public void AudioManager_SnapshotAndVolumeControls_SyncAllSevenBusesSafely()
        {
            _host = new GameObject("Phase7_AudioManagerTest");
            var mgr = _host.AddComponent<AudioManager>();
            var mixer = mgr.EnsureMixerLoaded();
            Assert.IsNotNull(mixer, "AudioManager.EnsureMixerLoaded should resolve WW_AudioMixer.");

            foreach (var g in new[] { "Master", "Music", "Environment", "SFX", "Dialogue", "Cinematic", "UI" })
            {
                Assert.IsNotNull(mgr.GetMixerGroup(g), $"GetMixerGroup('{g}') returned null.");
            }

            foreach (var snap in CreateWWAudioMixer.RequiredSnapshots)
            {
                Assert.IsTrue(mgr.TransitionToSnapshot(snap, 0f), $"TransitionToSnapshot('{snap}') failed.");
            }

            Assert.DoesNotThrow(() =>
            {
                mgr.SetMasterVolume(0.75f);
                mgr.SetMusicVolume(0.55f);
                mgr.SetAmbientVolume(0.65f);
                mgr.SetSFXVolume(0.85f);
                mgr.SetVoiceVolume(0.9f);
                mgr.SetCinematicVolume(0.7f);
                mgr.SetUiVolume(0.5f);
            });

            Assert.IsTrue(mgr.TryGetMixerFloat(AudioManager.ParamCinematicVolume, out _), "WW_CinematicVolume parameter must be exposed.");
            Assert.Less(AudioManager.LinearToDecibels(0.7f), 0f, "LinearToDecibels(0.7f) should produce negative dB attenuation.");
            Assert.AreEqual(-80f, AudioManager.LinearToDecibels(0f), 0.01f, "LinearToDecibels(0f) should mute to -80 dB.");
        }

        [Test]
        public void SettingsAudioControls_SuppressLegacyUIBeeps_AndSupportCinematicBus()
        {
            string animatorSource = File.ReadAllText("Assets/_Project/Scripts/UI/MenuButtonAnimator.cs");
            Assert.IsFalse(animatorSource.Contains("UIAudioSource"), "MenuButtonAnimator must not create rogue UIAudioSource components.");
            Assert.IsTrue(animatorSource.Contains("IsAudioSettingsControl"), "MenuButtonAnimator must suppress click audio inside Page_Audio.");

            _host = new GameObject("Phase7_SettingsAudioHost");
            var ctrl = _host.AddComponent<SettingsMenuController>();
            ctrl.SetAudioVolumes(0.9f, 0.7f, 0.8f, 0.85f, 0.95f, 0.75f, 0.6f);
            Assert.AreEqual(0.75f, ctrl.cinematicVolume, 0.001f);
            Assert.AreEqual(0.6f, ctrl.uiVolume, 0.001f);

            bool wasMuted = ctrl.muteCinematic;
            ctrl.ToggleCinematicMute();
            Assert.AreNotEqual(wasMuted, ctrl.muteCinematic);
            ctrl.ToggleCinematicMute();
            Assert.AreEqual(wasMuted, ctrl.muteCinematic);

            // Ensure no rogue UIAudioSource spawned in scene while adjusting volumes
            Assert.IsNull(GameObject.Find("UIAudioSource"), "Volume/mute changes must never create UIAudioSource.");
        }

        [Test]
        public void RegionalSoundscapeManager_CoversAllRequiredRegions_WeatherAndDayPhases()
        {
            _host = new GameObject("Phase7_RegionalSoundscapeHost");
            var rsm = _host.AddComponent<RegionalSoundscapeManager>();
            rsm.EnsureInitialized();

            string[] requiredRegions =
            {
                "chennai", "thanjavur", "pichavaram", "chettinad",
                "mamallapuram", "madurai", "nilgiris", "kanyakumari", "ancient_temple"
            };

            foreach (string region in requiredRegions)
            {
                var profile = rsm.GetProfile(region);
                Assert.IsNotNull(profile, $"Missing soundscape profile for '{region}'.");
                Assert.IsNotNull(profile.primaryAmbienceClip, $"Primary ambience clip failed to load for '{region}'.");
            }

            Assert.IsNotNull(rsm.GetProfile("GeorgeTown"), "Alias 'GeorgeTown' should resolve to 'chennai'.");
            Assert.IsNotNull(rsm.GetProfile("Agasthyamalai"), "Alias 'Agasthyamalai' should resolve to 'nilgiris'.");

            rsm.TransitionToRegion("kanyakumari", 0f);
            Assert.AreEqual("kanyakumari", rsm.CurrentRegionId);

            // Simulate weather & time-of-day updates cleanly without exceptions
            var handleWeather = typeof(RegionalSoundscapeManager).GetMethod("HandleWeatherChanged", BindingFlags.NonPublic | BindingFlags.Instance);
            var handleDay = typeof(RegionalSoundscapeManager).GetMethod("HandleDayPhaseChanged", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(handleWeather);
            Assert.IsNotNull(handleDay);

            Assert.DoesNotThrow(() =>
            {
                handleWeather.Invoke(rsm, new object[] { WeatherType.HeavyRain });
                handleDay.Invoke(rsm, new object[] { DayPhase.Night });
                handleWeather.Invoke(rsm, new object[] { WeatherType.Clear });
                handleDay.Invoke(rsm, new object[] { DayPhase.Morning });
            });
        }

        [Test]
        public void AllTenOccupationSFX_LoadCleanClips_AndRespectCooldown()
        {
            _host = new GameObject("Phase7_OccupationSfxHost");
            var mgr = _host.AddComponent<AudioManager>();
            mgr.EnsureMixerLoaded();

            string[] occupationKeys =
            {
                "sfx_farm_tool",
                "sfx_crop_harvest",
                "sfx_woodcut_chop",
                "sfx_woodcut_fell",
                "sfx_fishing_cast",
                "sfx_fishing_reel",
                "sfx_livestock_care",
                "sfx_stone_carve",
                "sfx_tile_craft",
                "sfx_flower_gather",
                "sfx_cooking_firewood",
                "sfx_cooking_simmer",
                "sfx_market_coin"
            };

            foreach (string key in occupationKeys)
            {
                var clip = Resources.Load<AudioClip>("Audio/SFX/Occupations/" + key);
                Assert.IsNotNull(clip, $"Missing occupation AudioClip at Resources/Audio/SFX/Occupations/{key}");
                Assert.Greater(clip.samples, 0, $"Occupation clip '{key}' is empty.");

                bool first = mgr.PlayOccupationSFX(key, Vector3.zero, 5.0f, 0.9f);
                bool immediateRepeat = mgr.PlayOccupationSFX(key, Vector3.zero, 5.0f, 0.9f);
                Assert.IsTrue(first, $"First PlayOccupationSFX('{key}') should trigger cleanly.");
                Assert.IsFalse(immediateRepeat, $"Immediate repeat of '{key}' must be cooldown-suppressed.");
            }
        }

        [Test]
        public void LocalizedNpcVoiceCues_ExistInEnglishAndTamil_AndPlayOnDialogueBus()
        {
            _host = new GameObject("Phase7_NpcVoiceHost");
            var mgr = _host.AddComponent<AudioManager>();
            mgr.EnsureMixerLoaded();

            string[] cues = { "greet_warm", "dialogue_elder", "dialogue_artisan", "chatter_murmur" };
            foreach (string cue in cues)
            {
                AudioClip en = NPCVoiceBarkPlayer.LoadLocalizedCueClip(cue, false);
                AudioClip ta = NPCVoiceBarkPlayer.LoadLocalizedCueClip(cue, true);
                Assert.IsNotNull(en, $"Missing EN voice cue '{cue}'.");
                Assert.IsNotNull(ta, $"Missing TA voice cue '{cue}'.");
            }

            var npcGo = new GameObject("Phase7_NpcBarkTester");
            npcGo.transform.SetParent(_host.transform);
            var bark = npcGo.AddComponent<NPCVoiceBarkPlayer>();
            Assert.DoesNotThrow(() =>
            {
                bark.PlayGreetingBark(NPCOccupation.Farmer, false);
                bark.PlayDialogueCue(NPCOccupation.Elder, true);
                bark.PlayAmbientChatter(NPCOccupation.CraftWorker, true);
            });

            var src = npcGo.GetComponent<AudioSource>();
            Assert.IsNotNull(src);
            Assert.AreEqual("Dialogue", src.outputAudioMixerGroup != null ? src.outputAudioMixerGroup.name : string.Empty);
        }

        [Test]
        public void IntroLocalizationAndBootSceneWiring_AreComplete()
        {
            var loc = _host != null ? _host.GetComponent<LocalizationManager>() : null;
            if (loc == null)
            {
                _host = new GameObject("Phase7_LocAndBootHost");
                loc = _host.AddComponent<LocalizationManager>();
            }

            string[] keys =
            {
                "intro.scene.dawn",
                "intro.scene.delta",
                "intro.scene.coast",
                "intro.scene.villages",
                "settings.audio.cinematic"
            };

            loc.SetLanguage(Language.English);
            foreach (string k in keys)
            {
                Assert.AreNotEqual(k, loc.Get(k), $"English localization missing key '{k}'.");
            }

            loc.SetLanguage(Language.Tamil);
            foreach (string k in keys)
            {
                Assert.AreNotEqual(k, loc.Get(k), $"Tamil localization missing key '{k}'.");
            }

            string bootScenePath = "Assets/_Project/Scenes/00_Boot.unity";
            Assert.IsTrue(File.Exists(bootScenePath), "00_Boot.unity must exist.");

            Scene bootScene = EditorSceneManager.OpenScene(bootScenePath, OpenSceneMode.Additive);
            try
            {
                Assert.IsTrue(bootScene.IsValid() && bootScene.isLoaded, "00_Boot.unity failed to load.");
                GameObject[] roots = bootScene.GetRootGameObjects();

                int listenerCount = 0;
                AudioManager bootAudio = null;
                CinematicIntroController bootIntro = null;
                Transform rowCinematic = null;
                Transform rowUi = null;

                foreach (var root in roots)
                {
                    listenerCount += root.GetComponentsInChildren<AudioListener>(true).Length;
                    if (bootAudio == null) bootAudio = root.GetComponentInChildren<AudioManager>(true);
                    if (bootIntro == null) bootIntro = root.GetComponentInChildren<CinematicIntroController>(true);

                    if (rowCinematic == null || rowUi == null)
                    {
                        foreach (var t in root.GetComponentsInChildren<Transform>(true))
                        {
                            if (t.name == "Row_CinematicVol") rowCinematic = t;
                            else if (t.name == "Row_UiVol") rowUi = t;
                        }
                    }
                }

                Assert.AreEqual(1, listenerCount, "00_Boot.unity must contain exactly 1 AudioListener.");
                Assert.IsNotNull(bootAudio, "00_Boot.unity must contain AudioManager.");
                Assert.IsNotNull(bootAudio.MainMixer, "00_Boot.unity AudioManager.MainMixer must be resolved to WW_AudioMixer.");
                Assert.IsNotNull(bootIntro, "00_Boot.unity must contain CinematicIntroController.");
                Assert.IsNotNull(rowCinematic, "00_Boot.unity Settings must contain Page_Audio/Row_CinematicVol.");
                Assert.IsNotNull(rowUi, "00_Boot.unity Settings must contain Page_Audio/Row_UiVol.");
            }
            finally
            {
                if (bootScene.IsValid() && bootScene.isLoaded)
                {
                    EditorSceneManager.CloseScene(bootScene, true);
                }
            }
        }
    }
}
#endif
