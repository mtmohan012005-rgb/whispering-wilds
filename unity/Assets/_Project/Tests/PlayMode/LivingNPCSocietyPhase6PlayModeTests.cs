using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using WhisperingWilds.NPC;
using WhisperingWilds.Persistence;
using WhisperingWilds.UI;
using WhisperingWilds.World;

namespace WhisperingWilds.Tests.PlayMode
{
    public class LivingNPCSocietyPhase6PlayModeTests
    {
        private string tempDir;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "ww_phase6_pm_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            WorldPersistenceManager.WorldSaveFilePathOverride = Path.Combine(tempDir, "world_state_p6_pm.json");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            WorldPersistenceManager.WorldSaveFilePathOverride = null;
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator SevenTamilNaduRegions_RunLivingNPCSocietyCyclesAndTownEconomyUI()
        {
            string[] regionScenes =
            {
                "02_Chennai_GeorgeTown",
                "04_Thanjavur_Delta",
                "03_Pichavaram_Wetlands",
                "05_Chettinad_Mansion",
                "06_Mamallapuram_Shore",
                "09_Madurai_Meenakshi",
                "07_Nilgiris_Sanctuary"
            };

            for (int i = 0; i < regionScenes.Length; i++)
            {
                string sceneName = regionScenes[i];
                var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
                while (!op.isDone) yield return null;
                yield return null;
                yield return null;

                NPCRoutineBootstrap.EnsureActiveRegionCommunity();
                yield return null;

                var society = NPCSocietyManager.EnsureInstance();
                Assert.IsNotNull(society, $"NPCSocietyManager should exist in {sceneName}");
                Assert.Greater(society.Agents.Count, 0, $"Region society roster should register in {sceneName}");

                // Exercise afternoon shopping + evening shift cleanly
                if (WeatherSystem.Instance != null)
                {
                    WeatherSystem.Instance.ApplyPersistedWeather(WeatherType.Clear);
                }
                society.AdvanceSimulationHour(16, NPCRoutineBootstrap.ResolveActiveRegionId());
                society.AdvanceSimulationHour(19, NPCRoutineBootstrap.ResolveActiveRegionId());

                if (i == 0)
                {
                    // Open [N] Community -> Town Economy tab cleanly in PlayMode
                    var ui = NPCSocialUI.EnsureInstance();
                    ui.Open(NPCSocialUI.SocialTab.TownEconomy);
                    Assert.IsTrue(ui.IsOpen, "NPCSocialUI TownEconomy tab should open cleanly in PlayMode.");
                    yield return null;
                    ui.Close();
                    Assert.IsFalse(ui.IsOpen);
                }
            }
        }
    }
}
