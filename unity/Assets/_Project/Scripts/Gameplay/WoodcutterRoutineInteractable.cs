using UnityEngine;
using WhisperingWilds.Localization;
using WhisperingWilds.Persistence;
using WhisperingWilds.Player;
using WhisperingWilds.UI;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Daily-routine interactables for the Agasthyamalai woodcutter camp:
    /// - Campfire Shelter: advances WorldTimeSystem across Morning felling, Afternoon sawmill work,
    ///   Evening depot delivery, and Next Morning forest regrowth.
    /// - Whetstone Wheel: hones the player's equipped billhook/axe.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WoodcutterRoutineInteractable : MonoBehaviour, IInteractable
    {
        public enum RoutineAction
        {
            CampfireRest = 0,
            WhetstoneWheel = 1
        }

        [SerializeField] private RoutineAction action = RoutineAction.CampfireRest;

        public RoutineAction Action => action;

        public void Configure(RoutineAction routineAction)
        {
            action = routineAction;
        }

        public string InteractionPrompt
        {
            get
            {
                if (action == RoutineAction.WhetstoneWheel)
                {
                    return Localized("wood.wheel.prompt", "Sharpen axe at camp whetstone wheel");
                }

                DayPhase phase = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.CurrentDayPhase : DayPhase.Morning;
                if (phase == DayPhase.Dawn || phase == DayPhase.Morning)
                {
                    return Localized("wood.camp.afternoon", "Rest until afternoon sawmill shift (14:00)");
                }
                if (phase == DayPhase.Noon || phase == DayPhase.Afternoon)
                {
                    return Localized("wood.camp.evening", "Rest until evening depot trade (18:30)");
                }
                return Localized("wood.camp.morning", "Sleep until next morning forest shift (07:00)");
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
                else Debug.Log("[WoodcutterRoutine] " + message);
            }
        }

        public bool ExecuteRoutineAction(out string message)
        {
            if (action == RoutineAction.WhetstoneWheel)
            {
                bool sharpened = WoodcutterState.TrySharpenBlade(out message, allowCampWheel: true);
                ForestryStatusHUD.Instance?.RefreshHUD();
                return sharpened;
            }
            return ExecuteCampRest(out message);
        }

        private static bool ExecuteCampRest(out string message)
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
            ForestryStatusHUD.Instance?.RefreshHUD();

            string phaseKey = wt.CurrentDayPhase switch
            {
                DayPhase.Dawn or DayPhase.Morning => "wood.routine.morning",
                DayPhase.Noon or DayPhase.Afternoon => "wood.routine.afternoon",
                DayPhase.Sunset or DayPhase.Evening => "wood.routine.evening",
                _ => "wood.routine.night"
            };
            string phaseLabel = Localized(phaseKey, wt.CurrentDayPhase.ToString());
            message = Localized("wood.camp.advanced", "Forester camp advanced to {0} (Day {1}).", phaseLabel, wt.Day);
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
