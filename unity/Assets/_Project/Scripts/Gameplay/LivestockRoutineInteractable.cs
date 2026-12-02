using UnityEngine;
using WhisperingWilds.Localization;
using WhisperingWilds.Persistence;
using WhisperingWilds.Player;
using WhisperingWilds.UI;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Interactive cattle-shed routine anchors around Thanjavur's thatched shed:
    /// - WaterTrough: draws cool Cauvery channel water to refill the shared stone trough &amp; hydrate/wash animals.
    /// - ShedRoutineLantern: drives Morning turnout (12:30) -> Afternoon watering/shade (17:30) -> Evening lockup &amp; Next Dawn (06:00).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LivestockRoutineInteractable : MonoBehaviour, IInteractable
    {
        public enum LivestockRoutineAction
        {
            WaterTrough = 0,
            ShedRoutineLantern = 1
        }

        [SerializeField] private LivestockRoutineAction action = LivestockRoutineAction.WaterTrough;

        public LivestockRoutineAction Action => action;

        public void Configure(LivestockRoutineAction newAction)
        {
            action = newAction;
        }

        public string InteractionPrompt
        {
            get
            {
                if (action == LivestockRoutineAction.WaterTrough)
                {
                    int pct = Mathf.RoundToInt(LivestockState.TroughWaterLevel * 100f);
                    return LivestockState.L("livestock.trough.prompt", "Refill Stone Water Trough ({0}% full)", pct);
                }

                var time = WorldTimeSystem.Instance;
                if (time == null)
                {
                    return LivestockState.L("livestock.routine.morning", "Complete morning cattle turnout — advance to Afternoon Shade");
                }

                return time.CurrentDayPhase switch
                {
                    DayPhase.Dawn or DayPhase.Morning => LivestockState.L("livestock.routine.morning", "Complete morning milking & turnout — advance to Afternoon Shade"),
                    DayPhase.Noon or DayPhase.Afternoon => LivestockState.L("livestock.routine.afternoon", "Complete afternoon watering & churn — advance to Evening Milking"),
                    _ => LivestockState.L("livestock.routine.evening", "Lock poultry coop & shelter cattle for night — wake at Dawn Milking")
                };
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
            Notify(message);
        }

        public bool ExecuteRoutineAction(out string message)
        {
            if (action == LivestockRoutineAction.WaterTrough)
            {
                LivestockState.RefillTrough();
                var pens = Object.FindObjectsByType<LivestockPenInteractable>();
                int watered = 0;
                for (int i = 0; i < pens.Length; i++)
                {
                    if (pens[i] != null && pens[i].Hydration < 0.75f && pens[i].TryWaterAnimal(out _))
                    {
                        watered++;
                    }
                }
                LivestockState.RefillTrough();
                LivestockStatusHUD.Instance?.RefreshHUD();
                message = LivestockState.L("livestock.trough.refilled", "Filled the stone cattle trough with cool water ({0} pens hydrated).", watered);
                return true;
            }

            var time = WorldTimeSystem.Instance;
            if (time == null)
            {
                message = string.Empty;
                return false;
            }

            double deltaHours = time.CurrentDayPhase switch
            {
                DayPhase.Dawn or DayPhase.Morning => 5.5,
                DayPhase.Noon or DayPhase.Afternoon => 5.0,
                _ => Mathf.Max(6.0f, (24.0f - time.HourOfDay) + 6.0f)
            };

            string key = time.CurrentDayPhase switch
            {
                DayPhase.Dawn or DayPhase.Morning => "livestock.shed.afternoon",
                DayPhase.Noon or DayPhase.Afternoon => "livestock.shed.evening",
                _ => "livestock.shed.morning"
            };

            time.AdvanceWorldSimulation(deltaHours);
            WorldPersistenceManager.Instance?.MarkDirty();
            LivestockStatusHUD.Instance?.RefreshHUD();

            message = key switch
            {
                "livestock.shed.afternoon" => LivestockState.L(key, "Midday heat arrived — check shade and refill the stone water trough."),
                "livestock.shed.evening" => LivestockState.L(key, "Evening milking hour — gather warm milk, lock up hens, and churn butter or ghee."),
                _ => LivestockState.L(key, "Dawn milking bell — feed the shed herd and gather fresh morning yield.")
            };
            return true;
        }

        private static void Notify(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            var hud = HUDManager.Instance;
            if (hud != null) hud.ShowNotification(message);
            else Debug.Log("[LivestockRoutine] " + message);
        }
    }
}
