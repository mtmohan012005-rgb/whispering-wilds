using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using WhisperingWilds.Profiling;
using WhisperingWilds.World;

namespace WhisperingWilds.Tests.PlayMode
{
    public sealed class M8SceneLoadTelemetryPlayModeTests
    {
        private readonly List<string> startedRegions = new List<string>();
        private readonly List<string> completedRegions = new List<string>();
        private readonly List<string> failedRegions = new List<string>();
        private int innerSceneLoadedCallbacks;
        private RegionalSceneManager regional;

        [SetUp]
        public void SetUp()
        {
            startedRegions.Clear();
            completedRegions.Clear();
            failedRegions.Clear();
            innerSceneLoadedCallbacks = 0;
        }

        [TearDown]
        public void TearDown()
        {
            if (regional != null)
            {
                regional.OnRegionLoadStarted -= OnStarted;
                regional.OnRegionLoadCompleted -= OnCompleted;
                regional.OnRegionLoadFailed -= OnFailed;
            }
            SceneManager.sceneLoaded -= OnInnerSceneLoaded;
        }

        [UnityTest]
        public IEnumerator RealConsecutiveRegionalTransitions_HaveIndependentValidTiming()
        {
            yield return LoadBootAndSubscribe();
            PerformanceBenchmarkManager telemetry = PerformanceBenchmarkManager.Instance;
            Assert.IsNotNull(telemetry, "Real persistent PerformanceBenchmarkManager required.");

            // Real cold-start workflow, not manual telemetry invocation.
            regional.EnterCampaignRegion("chennai");
            yield return WaitForCompletedCount(1);
            Assert.AreEqual("chennai", completedRegions[0]);
            Assert.IsTrue(telemetry.SceneLoadTimeMeasured);
            Assert.AreEqual("measured", telemetry.SceneLoadTimeStatus);
            Assert.GreaterOrEqual(telemetry.SceneLoadTimeSeconds, 0f);
            float chennaiStartEndDuration = telemetry.SceneLoadTimeSeconds;
            string chennaiScene = SceneManager.GetActiveScene().name;
            Assert.AreEqual("02_Chennai_GeorgeTown", chennaiScene);

            // Real Chennai -> Pichavaram additive transition.
            int startedBefore = startedRegions.Count;
            int completedBefore = completedRegions.Count;
            int innerBefore = innerSceneLoadedCallbacks;
            regional.TravelToRegion("pichavaram");
            yield return WaitForCompletedCount(completedBefore + 1);

            Assert.Greater(startedRegions.Count, startedBefore, "Fresh OnRegionLoadStarted required.");
            Assert.AreEqual("pichavaram", startedRegions[startedRegions.Count - 1]);
            Assert.AreEqual("pichavaram", completedRegions[completedRegions.Count - 1]);
            Assert.IsTrue(telemetry.SceneLoadTimeMeasured);
            Assert.AreEqual("measured", telemetry.SceneLoadTimeStatus);
            Assert.GreaterOrEqual(telemetry.SceneLoadTimeSeconds, 0f);
            float pichavaramDuration = telemetry.SceneLoadTimeSeconds;
            Assert.Greater(innerSceneLoadedCallbacks, innerBefore, "Inner Unity sceneLoaded callback must occur.");
            Assert.IsTrue(telemetry.SceneLoadTimeMeasured, "Inner callback cannot leave transition unsupported after completion.");
            Assert.AreEqual("03_Pichavaram_Wetlands", SceneManager.GetActiveScene().name);

            // Real Pichavaram -> Thanjavur, independently timed; no previous timestamp reuse.
            startedBefore = startedRegions.Count;
            completedBefore = completedRegions.Count;
            innerBefore = innerSceneLoadedCallbacks;
            regional.TravelToRegion("thanjavur");
            yield return WaitForCompletedCount(completedBefore + 1);

            Assert.Greater(startedRegions.Count, startedBefore, "Second consecutive fresh OnRegionLoadStarted required.");
            Assert.AreEqual("thanjavur", startedRegions[startedRegions.Count - 1]);
            Assert.AreEqual("thanjavur", completedRegions[completedRegions.Count - 1]);
            Assert.IsTrue(telemetry.SceneLoadTimeMeasured);
            Assert.AreEqual("measured", telemetry.SceneLoadTimeStatus);
            Assert.GreaterOrEqual(telemetry.SceneLoadTimeSeconds, 0f);
            float thanjavurDuration = telemetry.SceneLoadTimeSeconds;
            Assert.Greater(innerSceneLoadedCallbacks, innerBefore, "Second inner Unity sceneLoaded callback must occur.");
            Assert.AreEqual("04_Thanjavur_Delta", SceneManager.GetActiveScene().name);
            Assert.AreNotEqual(21.994009017944336f, thanjavurDuration, "Original 00_Boot timestamp cannot leak.");

            // A real invalid regional request produces OnRegionLoadFailed and no measured pair.
            int failedBefore = failedRegions.Count;
            // RegionalSceneManager + WorldStreamingManager emit real LogError on this intentional invalid request.
            LogAssert.Expect(LogType.Error, new Regex("Cannot travel to unknown or invalid region"));
            LogAssert.Expect(LogType.Error, new Regex("Region transition to '__m8_not_a_region__' failed"));
            regional.TravelToRegion("__m8_not_a_region__");
            Assert.AreEqual(failedBefore + 1, failedRegions.Count);
            Assert.IsFalse(telemetry.SceneLoadTimeMeasured);
            Assert.AreEqual(0f, telemetry.SceneLoadTimeSeconds);
            Assert.AreEqual("unsupported", telemetry.SceneLoadTimeStatus);

            Debug.Log("M8_STEP2_DURATIONS " +
                "chennai=" + chennaiStartEndDuration.ToString("R") +
                " pichavaram=" + pichavaramDuration.ToString("R") +
                " thanjavur=" + thanjavurDuration.ToString("R") +
                " started=" + startedRegions.Count +
                " completed=" + completedRegions.Count +
                " failed=" + failedRegions.Count +
                " innerSceneLoaded=" + innerSceneLoadedCallbacks);
        }

        private IEnumerator LoadBootAndSubscribe()
        {
            SceneManager.LoadSceneAsync("00_Boot", LoadSceneMode.Single);
            while (SceneManager.GetActiveScene().name != "00_Boot" || RegionalSceneManager.Instance == null || PerformanceBenchmarkManager.Instance == null)
            {
                yield return null;
            }
            yield return null;
            regional = RegionalSceneManager.Instance;
            regional.OnRegionLoadStarted += OnStarted;
            regional.OnRegionLoadCompleted += OnCompleted;
            regional.OnRegionLoadFailed += OnFailed;
            SceneManager.sceneLoaded += OnInnerSceneLoaded;
            RegionUnlocks.ResetForNewGame();
        }

        private IEnumerator WaitForCompletedCount(int count)
        {
            float deadline = Time.realtimeSinceStartup + 60f;
            while (completedRegions.Count < count && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.GreaterOrEqual(completedRegions.Count, count, "Real regional transition did not complete.");
        }

        private void OnStarted(string regionId) => startedRegions.Add(regionId);
        private void OnCompleted(string regionId) => completedRegions.Add(regionId);
        private void OnFailed(string regionId, string error) => failedRegions.Add(regionId);
        private void OnInnerSceneLoaded(Scene scene, LoadSceneMode mode) => innerSceneLoadedCallbacks++;
    }
}
