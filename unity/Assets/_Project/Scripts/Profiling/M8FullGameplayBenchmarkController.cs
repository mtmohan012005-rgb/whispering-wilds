using System;
using System.Collections;
using UnityEngine;
using WhisperingWilds.Campaign;
using WhisperingWilds.Core;
using WhisperingWilds.Player;
using WhisperingWilds.World;

namespace WhisperingWilds.Profiling
{
    /// <summary>
    /// M8.4 measurement-only driver for real production scenes. It does not replace
    /// gameplay with benchmark scenes, alter quality, modify saves, or disable systems.
    /// Synthetic input and authoritative weather/time changes make the automated
    /// session reproducible; this is not human-player acceptance.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class M8FullGameplayBenchmarkController : MonoBehaviour
    {
        private const string CommandLineFlag = "-m8FullGameplayBenchmark";
        private static bool s_requested;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            foreach (string arg in Environment.GetCommandLineArgs())
            {
                if (string.Equals(arg, CommandLineFlag, StringComparison.OrdinalIgnoreCase)) s_requested = true;
            }
            if (!s_requested) return;

            var host = new GameObject("~M8FullGameplayBenchmark");
            DontDestroyOnLoad(host);
            host.hideFlags = HideFlags.DontSave;
            host.AddComponent<M8FullGameplayBenchmarkController>();
        }

        private IEnumerator Start()
        {
            // A standalone scene name is not a Unity `-scene` argument. Enter the
            // existing real Chennai campaign through CampaignFlow instead of waiting
            // forever for Gameplay while 00_Boot remains at MainMenu.
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Gameplay)
            {
                while (GameManager.Instance == null || CampaignFlow.Instance == null) yield return null;
                yield return null;
                CampaignFlow.Instance.StartNewGame();
            }

            while (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Gameplay)
            {
                yield return null;
            }

            PerformanceBenchmarkManager benchmark = PerformanceBenchmarkManager.Instance;
            if (benchmark == null)
            {
                Debug.LogError("[M8FullGameplayBenchmark] PerformanceBenchmarkManager is unavailable.");
                yield break;
            }

            // Do not overlap StandaloneSmokeTest; it intentionally applies every quality tier.
            yield return new WaitForSecondsRealtime(1.0f);
            benchmark.StartBenchmark();
            yield return DriveSyntheticSession(benchmark);
        }

        private IEnumerator DriveSyntheticSession(PerformanceBenchmarkManager benchmark)
        {
            float elapsed = 0f;
            bool rainTransitioned = false;
            bool mistTransitioned = false;
            bool regionTraveled = false;
            float movementClock = 0f;

            while (benchmark.IsBenchmarking)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                movementClock += dt;
                int movementPhase = Mathf.FloorToInt(movementClock * 2f) % 8;

                PlayerInputHandler input = null;
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null) input = player.GetComponent<PlayerInputHandler>();
                if (input != null)
                {
                    // A deterministic cycle includes forward, reverse, strafe, sprint, crouch, and jump.
                    switch (movementPhase)
                    {
                        case 0: input.SetSimulatedMovement(Vector2.up); break;
                        case 1: input.SetSimulatedMovement(Vector2.up, sprint: true); break;
                        case 2: input.SetSimulatedMovement(Vector2.right); break;
                        case 3: input.SetSimulatedMovement(Vector2.down); break;
                        case 4: input.SetSimulatedMovement(Vector2.left, crouch: true); break;
                        case 5:
                            input.SetSimulatedMovement(Vector2.zero);
                            input.TriggerSimulatedJump();
                            break;
                        default: input.SetSimulatedMovement(Vector2.zero); break;
                    }
                }

                if (movementPhase == 7 && input != null) input.SetSimulatedMovement(Vector2.zero);

                if (!rainTransitioned && elapsed >= 5f)
                {
                    WeatherSystem.Instance?.ChangeWeather(WeatherType.HeavyRain, 1.0f);
                    WorldTimeSystem.Instance?.AdvanceWorldSimulation(1.0);
                    rainTransitioned = true;
                }
                if (!mistTransitioned && elapsed >= 10f)
                {
                    WeatherSystem.Instance?.ChangeWeather(WeatherType.Mist, 1.0f);
                    WorldTimeSystem.Instance?.AdvanceWorldSimulation(1.0);
                    mistTransitioned = true;
                }
                if (!regionTraveled && elapsed >= 15f)
                {
                    // Real scene travel in an isolated QA profile; no production save is used.
                    RegionalSceneManager.Instance?.TravelToRegion("pichavaram");
                    regionTraveled = true;
                }

                yield return null;
            }

            PlayerInputHandler finalInput = GameObject.FindWithTag("Player")?.GetComponent<PlayerInputHandler>();
            finalInput?.SetSimulatedMovement(Vector2.zero);
        }
    }
}
