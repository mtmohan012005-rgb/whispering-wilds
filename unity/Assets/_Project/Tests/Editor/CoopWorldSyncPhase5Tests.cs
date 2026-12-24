using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using WhisperingWilds.Online;
using WhisperingWilds.World;

namespace WhisperingWilds.Tests.Editor
{
    /// <summary>
    /// Phase 5 regression coverage for co-op living-world synchronization:
    /// parsing the server-authoritative snapshot, mapping weather ids both
    /// ways, and applying the shared clock/weather to the local world without
    /// a live socket.
    /// </summary>
    public class CoopWorldSyncPhase5Tests
    {
        private GameObject testRoot;
        private WorldTimeSystem worldTime;
        private WeatherSystem weather;
        private CoopWorldSync worldSync;

        private bool savedFog;
        private float savedFogDensity;
        private Color savedFogColor;

        [SetUp]
        public void SetUp()
        {
            savedFog = RenderSettings.fog;
            savedFogDensity = RenderSettings.fogDensity;
            savedFogColor = RenderSettings.fogColor;

            testRoot = new GameObject("Phase5WorldSyncHarness");
            worldTime = testRoot.AddComponent<WorldTimeSystem>();
            weather = testRoot.AddComponent<WeatherSystem>();
            worldSync = testRoot.AddComponent<CoopWorldSync>();

            ForceSingleton(worldTime);
            ForceSingleton(weather);
        }

        [TearDown]
        public void TearDown()
        {
            if (weather != null) weather.SuppressAutomaticShifts = false;

            ForceSingleton<WorldTimeSystem>(null);
            ForceSingleton<WeatherSystem>(null);

            RenderSettings.fog = savedFog;
            RenderSettings.fogDensity = savedFogDensity;
            RenderSettings.fogColor = savedFogColor;

            if (testRoot != null) Object.DestroyImmediate(testRoot);
        }

        private static void ForceSingleton<T>(T instance) where T : Component
        {
            PropertyInfo prop = typeof(T).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
            MethodInfo setter = prop?.GetSetMethod(true);
            setter?.Invoke(null, new object[] { instance });
        }

        private static RoomWorldStateSnapshot Parse(string json)
        {
            return RoomWorldStateSnapshot.FromDictionary(MiniJson.AsObject(MiniJson.Deserialize(json)));
        }

        [Test]
        public void ParsesAuthoritativeSnapshot()
        {
            var snapshot = Parse(@"{
                ""seed"": 12345,
                ""revision"": 42,
                ""worldDay"": 3,
                ""timeOfDayMinutes"": 1080,
                ""minutesPerRealSecond"": 1,
                ""weather"": ""light_rain"",
                ""unlockedRegions"": [""chennai"", ""madurai""],
                ""mechanisms"": {
                    ""waterwheel"": { ""dialA"": 3, ""dialB"": 2, ""dialC"": 4, ""solved"": true }
                }
            }");

            Assert.AreEqual(1080f, snapshot.TimeOfDayMinutes, 0.001f);
            Assert.AreEqual(18f, snapshot.HourOfDay, 0.001f);
            Assert.AreEqual(3, snapshot.WorldDay);
            Assert.AreEqual(42L, snapshot.Revision);
            Assert.AreEqual(12345, snapshot.Seed);
            Assert.AreEqual("light_rain", snapshot.Weather);
            CollectionAssert.AreEqual(new[] { "chennai", "madurai" }, snapshot.UnlockedRegions);

            Dictionary<string, object> waterwheel = snapshot.GetMechanismState("waterwheel");
            Assert.IsNotNull(waterwheel);
            Assert.AreEqual(3d, MiniJson.GetNumber(waterwheel, "dialA", -1), 0.001);
            Assert.IsTrue(MiniJson.GetBool(waterwheel, "solved", false));
            Assert.IsNull(snapshot.GetMechanismState("does_not_exist"));
        }

        [Test]
        public void NormalisesOutOfRangeClockAndFallsBackToDefaults()
        {
            var wrapped = Parse(@"{ ""worldDay"": 0, ""timeOfDayMinutes"": 2000, ""weather"": """" }");
            Assert.AreEqual(560f, wrapped.TimeOfDayMinutes, 0.001f, "2000 minutes should wrap to 09:20");
            Assert.AreEqual(1, wrapped.WorldDay, "world day should clamp to at least 1");
            Assert.AreEqual("clear", wrapped.Weather, "blank weather should fall back to clear");

            var defaults = RoomWorldStateSnapshot.FromDictionary(null);
            Assert.AreEqual(360f, defaults.TimeOfDayMinutes, 0.001f);
            Assert.AreEqual(1, defaults.WorldDay);
            Assert.AreEqual("clear", defaults.Weather);
        }

        [Test]
        public void MapsEveryWeatherIdBothWays()
        {
            foreach (WeatherType value in System.Enum.GetValues(typeof(WeatherType)))
            {
                string id = RoomWorldStateSnapshot.ToServerWeatherId(value);
                Assert.IsFalse(string.IsNullOrEmpty(id), $"Missing server id for {value}");

                var snapshot = Parse($@"{{ ""weather"": ""{id}"" }}");
                Assert.IsTrue(snapshot.TryGetWeather(out WeatherType parsed), $"Could not parse weather id '{id}'");
                Assert.AreEqual(value, parsed, $"Round-trip failed for {value}");
            }

            Assert.IsFalse(Parse(@"{ ""weather"": ""snowstorm"" }").TryGetWeather(out _),
                "Unknown weather ids must not parse");
        }

        [Test]
        public void AppliesSharedClockAndWeatherLocally()
        {
            Assert.AreEqual(9f, worldTime.HourOfDay, 0.001f, "WorldTimeSystem should default to 09:00");
            Assert.AreEqual(WeatherType.Clear, weather.CurrentWeather);

            var snapshot = Parse(@"{ ""timeOfDayMinutes"": 1080, ""weather"": ""heavy_rain"" }");
            worldSync.ApplySnapshot(snapshot);

            Assert.AreSame(snapshot, worldSync.LastSnapshot);
            Assert.AreEqual(18f, worldTime.HourOfDay, 0.001f, "Shared clock should move to 18:00");
            Assert.AreEqual(WeatherType.HeavyRain, weather.CurrentWeather, "Shared weather should apply");
            Assert.IsFalse(weather.IsTransitioning, "Co-op weather is applied instantly, not transitioned locally");
            Assert.IsTrue(weather.SuppressAutomaticShifts,
                "Co-op mode must stop local weather rolls from fighting the shared forecast");
        }

        [Test]
        public void RepeatedSnapshotWithSameWeatherIsIdempotent()
        {
            var snapshot = Parse(@"{ ""timeOfDayMinutes"": 420, ""weather"": ""mist"" }");
            worldSync.ApplySnapshot(snapshot);
            int changedEvents = 0;
            weather.OnWeatherChanged += _ => changedEvents++;

            worldSync.ApplySnapshot(Parse(@"{ ""timeOfDayMinutes"": 430, ""weather"": ""mist"" }"));

            Assert.AreEqual(WeatherType.Mist, weather.CurrentWeather);
            Assert.AreEqual(0, changedEvents, "Unchanged shared weather must not re-fire weather changes");
            Assert.AreEqual(430f / 60f, worldTime.HourOfDay, 0.001f, "Clock still re-aligns between broadcasts");
        }
    }
}
