using UnityEngine;
using WhisperingWilds.Localization;
using WhisperingWilds.Persistence;
using WhisperingWilds.Player;
using WhisperingWilds.UI;
using WhisperingWilds.Vegetation;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// World-space daily-routine interactable attached to existing Thanjavur props:
    /// - Farmhouse (<c>village_house</c>): lets the player rest between Morning field inspection,
    ///   Afternoon soil care, Evening harvest, and Next Morning using <see cref="WorldTimeSystem"/>.
    /// - Canal sluice (<c>irrigation_sluice</c>): lets the player irrigate all claimed farmland plots.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FarmRoutineInteractable : MonoBehaviour, IInteractable
    {
        public enum RoutineAction
        {
            FarmhouseRest = 0,
            IrrigationSluice = 1
        }

        [SerializeField] private RoutineAction action = RoutineAction.FarmhouseRest;

        public RoutineAction Action => action;

        public void Configure(RoutineAction routineAction)
        {
            action = routineAction;
        }

        public string InteractionPrompt
        {
            get
            {
                if (action == RoutineAction.IrrigationSluice)
                {
                    return Localized("farm.sluice.prompt", "Open irrigation sluice for claimed plots");
                }

                DayPhase phase = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.CurrentDayPhase : DayPhase.Morning;
                if (phase == DayPhase.Dawn || phase == DayPhase.Morning)
                {
                    return Localized("farm.house.afternoon", "Rest until afternoon tending (14:00)");
                }
                if (phase == DayPhase.Noon || phase == DayPhase.Afternoon)
                {
                    return Localized("farm.house.evening", "Rest until evening harvest (18:30)");
                }
                return Localized("farm.house.morning", "Sleep until tomorrow morning (07:00)");
            }
        }

        public InteractionType Type => InteractionType.Open;

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnFocusEnter()
        {
        }

        public void OnFocusExit()
        {
        }

        public void Interact(PlayerInteractor interactor)
        {
            ExecuteRoutineAction(out string message);
            if (!string.IsNullOrEmpty(message) && Application.isPlaying)
            {
                var hud = HUDManager.Instance;
                if (hud != null) hud.ShowNotification(message);
                else Debug.Log("[FarmRoutine] " + message);
            }
        }

        public bool ExecuteRoutineAction(out string message)
        {
            if (action == RoutineAction.IrrigationSluice)
            {
                return ExecuteSluiceIrrigation(out message);
            }
            return ExecuteFarmhouseRest(out message);
        }

        private static bool ExecuteSluiceIrrigation(out string message)
        {
            var plots = FindObjectsByType<FarmPlot>();
            int watered = 0;
            for (int i = 0; i < plots.Length; i++)
            {
                if (plots[i] == null || !plots[i].IsClaimedByPlayer) continue;
                plots[i].WaterPlot(0.60f);
                watered++;
            }

            if (watered <= 0)
            {
                message = Localized("farm.sluice.no_plots", "Claim a farmland plot first before opening the sluice.");
                return false;
            }

            WorldPersistenceManager.Instance?.MarkDirty();
            AgricultureMoistureHUD.Instance?.RefreshHUD();
            message = Localized("farm.sluice.watered", "Canal irrigation hydrated {0} claimed plot(s).", watered);
            return true;
        }

        private static bool ExecuteFarmhouseRest(out string message)
        {
            var wt = WorldTimeSystem.Instance;
            if (wt == null)
            {
                message = string.Empty;
                return false;
            }

            float hour = wt.HourOfDay;
            double deltaHours;
            if (hour >= 5.0f && hour < 14.0f)
            {
                deltaHours = 14.0f - hour;
            }
            else if (hour >= 14.0f && hour < 18.5f)
            {
                deltaHours = 18.5f - hour;
            }
            else if (hour >= 18.5f)
            {
                deltaHours = (24.0f - hour) + 7.0f;
            }
            else
            {
                deltaHours = 7.0f - hour;
            }

            if (deltaHours < 0.1) deltaHours = 0.25;
            wt.AdvanceWorldSimulation(deltaHours);

            WorldPersistenceManager.Instance?.MarkDirty();
            AgricultureMoistureHUD.Instance?.RefreshHUD();

            string phaseLabel = LocalizedWeatherAndSeason.RoutineName(wt.CurrentDayPhase);
            message = Localized("farm.house.advanced", "Advanced time to {0} (Day {1}).", phaseLabel, wt.Day);
            return true;
        }

        private static string Localized(string key, string fallback, params object[] args)
        {
            var lm = LocalizationManager.Instance;
            if (lm == null || !LocalizationDatabase.Has(key))
            {
                return args != null && args.Length > 0 ? string.Format(fallback, args) : fallback;
            }
            return lm.Get(key, args);
        }
    }
}
