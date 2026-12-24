using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using WhisperingWilds.Gameplay;
using WhisperingWilds.World;

namespace WhisperingWilds.Tests.PlayMode
{
    /// <summary>
    /// Focused diagnostic for the dairy production chain used by cooking.
    /// Logs the actual pen condition day by day; it does not grant items or fake a result.
    /// </summary>
    public class DairyProductionDiagnosticPlayModeTests
    {
        [UnityTest]
        public IEnumerator BuffaloPen_TendedDaily_ReportsProduction()
        {
            var load = SceneManager.LoadSceneAsync("04_Thanjavur_Delta", LoadSceneMode.Single);
            while (load != null && !load.isDone) yield return null;
            yield return null;

            LivestockGameplayBootstrap.EnsureThanjavurLivestock();
            LivestockGameplayBootstrap.GrantStarterKitIfNeeded();
            yield return null;

            var pens = Object.FindObjectsByType<LivestockPenInteractable>();
            var buffalo = pens.FirstOrDefault(p => p != null && p.SpeciesId != null && p.SpeciesId.Contains("buffalo"));
            Assert.IsNotNull(buffalo, "A buffalo dairy pen must exist in Thanjavur.");

            Debug.Log($"[DIAG] START pen={buffalo.PenId} species={buffalo.SpeciesId} satiety={buffalo.Satiety:R} hydration={buffalo.Hydration:R} health={buffalo.Health:R} cleanliness={buffalo.Cleanliness:R} production={buffalo.ProductionProgress:R} ready={buffalo.ReadyYieldCount} trough={LivestockState.TroughWaterLevel:R}");

            var season = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.CurrentSeason : TamilNaduSeason.Summer;
            var weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            var trough = Object.FindObjectsByType<LivestockRoutineInteractable>()
                .FirstOrDefault(t => t != null && t.Action == LivestockRoutineInteractable.LivestockRoutineAction.WaterTrough);
            Assert.IsNotNull(trough, "The cattle-shed water trough must exist in Thanjavur.");

            for (int day = 1; day <= 12 && buffalo.ReadyYieldCount <= 0; day++)
            {
                bool refilled = trough.ExecuteRoutineAction(out string troughMsg);
                bool fed = false; bool watered = false; string feedMsg = ""; string waterMsg = "";
                for (int i = 0; i < 6 && buffalo.Satiety < 0.9f; i++) fed = buffalo.TryFeedAnimal(out feedMsg) || fed;
                for (int i = 0; i < 6 && buffalo.Hydration < 0.9f; i++) watered = buffalo.TryWaterAnimal(out waterMsg) || watered;
                buffalo.AdvanceDailySimulation(1.0f, season, weather);
                Debug.Log($"[DIAG] day={day} refilled={refilled} '{troughMsg}' fed={fed} '{feedMsg}' watered={watered} '{waterMsg}' satiety={buffalo.Satiety:R} hydration={buffalo.Hydration:R} health={buffalo.Health:R} production={buffalo.ProductionProgress:R} ready={buffalo.ReadyYieldCount} trough={LivestockState.TroughWaterLevel:R}");
                yield return null;
            }

            int milkBefore = WhisperingWilds.Inventory.InventoryManager.Instance != null ? WhisperingWilds.Inventory.InventoryManager.Instance.GetItemCountById(LivestockContent.FreshMilk) : -1;
            bool harvested = buffalo.TryHarvestProduce(out string harvestMsg);
            int milkAfter = WhisperingWilds.Inventory.InventoryManager.Instance != null ? WhisperingWilds.Inventory.InventoryManager.Instance.GetItemCountById(LivestockContent.FreshMilk) : -1;
            Debug.Log($"[DIAG] END harvested={harvested} '{harvestMsg}' ready={buffalo.ReadyYieldCount} freshMilk {milkBefore}->{milkAfter}");
        }
    }
}

