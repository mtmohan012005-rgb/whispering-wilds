using UnityEngine;
using WhisperingWilds.Persistence;
using WhisperingWilds.Player;
using WhisperingWilds.UI;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Daily-routine interactables on the Pichavaram wooden dock:
    /// - TideBellShelter: advances WorldTimeSystem across Morning tidal cast, Afternoon curing/netting (14:00),
    ///   Evening harbor sale & crab haul (18:30), and Next Dawn flood tide (06:00).
    /// - NetMendingBench: restores fishing rod & cast net lines to 100% condition.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FishermanRoutineInteractable : MonoBehaviour, IInteractable
    {
        public enum RoutineAction
        {
            TideBellShelter = 0,
            NetMendingBench = 1
        }

        [SerializeField] private RoutineAction action = RoutineAction.TideBellShelter;

        public RoutineAction Action => action;

        public void Configure(RoutineAction routineAction)
        {
            action = routineAction;
        }

        public string InteractionPrompt
        {
            get
            {
                if (action == RoutineAction.NetMendingBench)
                {
                    return FishermanState.L("fish.bench.prompt", "Mend rods & cast net at the dock bench");
                }

                DayPhase phase = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.CurrentDayPhase : DayPhase.Morning;
                if (phase == DayPhase.Dawn || phase == DayPhase.Morning)
                {
                    return FishermanState.L("fish.shelter.afternoon", "Rest at tide bell until afternoon drying shift (14:00)");
                }
                if (phase == DayPhase.Noon || phase == DayPhase.Afternoon)
                {
                    return FishermanState.L("fish.shelter.evening", "Rest until evening harbor auction & trap haul (18:30)");
                }
                return FishermanState.L("fish.shelter.morning", "Sleep in boat shelter until dawn tide (06:00)");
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
                else Debug.Log("[FishermanRoutine] " + message);
            }
        }

        public bool ExecuteRoutineAction(out string message)
        {
            if (action == RoutineAction.NetMendingBench)
            {
                bool repaired = FishermanState.RepairFullAtBench(out message);
                FishermanStatusHUD.Instance?.RefreshHUD();
                return repaired;
            }
            return ExecuteTideRest(out message);
        }

        private static bool ExecuteTideRest(out string message)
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
                deltaHours = (24.0f - hour) + 6.0f;
            }
            else
            {
                deltaHours = 6.0f - hour;
            }

            if (deltaHours < 0.1) deltaHours = 0.25;
            wt.AdvanceWorldSimulation(deltaHours);

            WorldPersistenceManager.Instance?.MarkDirty();
            FishermanStatusHUD.Instance?.RefreshHUD();

            string phaseKey = wt.CurrentDayPhase switch
            {
                DayPhase.Dawn or DayPhase.Morning => "fish.routine.morning",
                DayPhase.Noon or DayPhase.Afternoon => "fish.routine.afternoon",
                DayPhase.Sunset or DayPhase.Evening => "fish.routine.evening",
                _ => "fish.routine.night"
            };
            string phaseLabel = FishermanState.L(phaseKey, wt.CurrentDayPhase.ToString());
            string tideLabel = FishermanState.LocalizeTide(FishermanState.GetCurrentTidePhase());
            message = FishermanState.L("fish.shelter.advanced", "Tide shifted to {0} — {1} (Day {2}).", tideLabel, phaseLabel, wt.Day);
            return true;
        }
    }
}
