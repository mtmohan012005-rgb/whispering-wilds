using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using WhisperingWilds.Audio;
using WhisperingWilds.Localization;
using WhisperingWilds.NPC;
using WhisperingWilds.UI;
using WhisperingWilds.World;

namespace WhisperingWilds.Tests.PlayMode
{
    public class Phase7AudioIntroPlayModeTests
    {
        private GameObject _host;

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
            {
                Object.Destroy(_host);
                _host = null;
            }
        }

        [UnityTest]
        public IEnumerator PlayMode_AudioMixerParameters_AndSnapshots_RespondInRealtime()
        {
            var mgr = AudioManager.Instance;
            if (mgr == null)
            {
                _host = new GameObject("PlayMode_AudioHost");
                mgr = _host.AddComponent<AudioManager>();
            }
            yield return null;

            Assert.IsNotNull(mgr.MainMixer, "AudioManager.MainMixer must resolve WW_AudioMixer in PlayMode.");
            Assert.IsTrue(mgr.TransitionToSnapshot("Introduction", 0f));

            mgr.SetCinematicVolume(0.7f);
            yield return null;

            Assert.IsTrue(mgr.TryGetMixerFloat(AudioManager.ParamCinematicVolume, out float cinDb));
            Assert.Less(cinDb, 0f, "In PlayMode, setting Cinematic volume to 0.7 must attenuate WW_CinematicVolume.");

            Assert.IsTrue(mgr.TransitionToSnapshot("MainMenu", 0f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayMode_RegionalSoundscape_TransitionsRegionsWeatherAndNight()
        {
            var audioMgr = AudioManager.Instance;
            var rsm = RegionalSoundscapeManager.Instance;
            if (audioMgr == null || rsm == null)
            {
                _host = new GameObject("PlayMode_SoundscapeHost");
                if (audioMgr == null) audioMgr = _host.AddComponent<AudioManager>();
                if (rsm == null) rsm = _host.AddComponent<RegionalSoundscapeManager>();
            }
            yield return null;

            rsm.EnsureInitialized();
            Assert.IsNotNull(audioMgr.MainMixer);
            rsm.TransitionToRegion("madurai", 0.05f);
            rsm.SetEnvironmentalState(WeatherType.HeavyRain, DayPhase.Night);
            yield return new WaitForSecondsRealtime(0.15f);

            Assert.AreEqual("madurai", rsm.CurrentRegionId);
            Assert.AreEqual(WeatherType.HeavyRain, rsm.CurrentWeatherState);
            Assert.AreEqual(DayPhase.Night, rsm.CurrentDayPhaseState);

            rsm.TransitionToRegion("kanyakumari", 0.05f);
            rsm.SetEnvironmentalState(WeatherType.Clear, DayPhase.Morning);
            yield return new WaitForSecondsRealtime(0.15f);

            Assert.AreEqual("kanyakumari", rsm.CurrentRegionId);
        }

        [UnityTest]
        public IEnumerator PlayMode_BootScene_IntroAndLocalizedDialoguePlayCleanly()
        {
            var asyncLoad = SceneManager.LoadSceneAsync("00_Boot", LoadSceneMode.Single);
            while (asyncLoad != null && !asyncLoad.isDone)
            {
                yield return null;
            }

            yield return null;

            var listeners = Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
            Assert.AreEqual(1, listeners.Length, "00_Boot PlayMode must have exactly 1 active AudioListener.");

            var audioMgr = Object.FindAnyObjectByType<AudioManager>();
            Assert.IsNotNull(audioMgr);
            Assert.IsNotNull(audioMgr.MainMixer);

            var intro = Object.FindAnyObjectByType<CinematicIntroController>();
            Assert.IsNotNull(intro, "CinematicIntroController must be active in 00_Boot.");

            // Test fast-forward to title screen & menu handoff safely
            intro.SkipIntro();
            yield return null;
            intro.OnStartButtonClicked();
            yield return new WaitForSecondsRealtime(0.2f);

            // Verify localized EN & TA NPC dialogue cues work safely in runtime scene
            var npcObj = new GameObject("PlayMode_NpcVoiceCheck");
            var bark = npcObj.AddComponent<NPCVoiceBarkPlayer>();
            bark.PlayGreetingBark(NPCOccupation.Farmer, false);
            bark.PlayDialogueCue(NPCOccupation.Elder, true);
            yield return null;
            Object.Destroy(npcObj);
        }

        [UnityTest]
        public IEnumerator PlayMode_ReplayIntro_RestartsAndReturnsToCompleteMenuEveryTime()
        {
            var asyncLoad = SceneManager.LoadSceneAsync("00_Boot", LoadSceneMode.Single);
            while (asyncLoad != null && !asyncLoad.isDone)
            {
                yield return null;
            }

            yield return null;

            var intro = Object.FindAnyObjectByType<CinematicIntroController>();
            Assert.IsNotNull(intro, "CinematicIntroController must be active in 00_Boot.");

            intro.SkipIntro();
            intro.OnStartButtonClicked();
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(CinematicIntroController.IntroPhase.Completed, intro.CurrentPhase);

            intro.ReplayIntro();
            yield return null;
            Assert.AreEqual(CinematicIntroController.IntroPhase.PlayingIntro, intro.CurrentPhase);
            Assert.IsTrue(intro.IsPlaying);

            intro.SkipIntro();
            intro.OnStartButtonClicked();
            yield return new WaitForSecondsRealtime(0.6f);

            Assert.AreEqual(CinematicIntroController.IntroPhase.Completed, intro.CurrentPhase);
            GameObject menuRoot = GameObject.Find("MenuRoot");
            Assert.IsNotNull(menuRoot, "Main menu root should exist.");
            Assert.IsTrue(menuRoot.activeSelf, "Replay must return to the complete main menu every time.");
        }
    }
}
