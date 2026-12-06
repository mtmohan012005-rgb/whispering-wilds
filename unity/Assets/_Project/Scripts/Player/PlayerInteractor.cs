using System;
using UnityEngine;

namespace WhisperingWilds.Player
{
    /// <summary>
    /// Detects interactable objects within player range and manages interaction execution.
    /// Emits events for UI prompt updates (e.g., "[E] Talk to Murugan").
    /// </summary>
    [RequireComponent(typeof(PlayerInputHandler))]
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Detection Settings")]
        [SerializeField] private float interactionRadius = 2.5f;
        [SerializeField] private LayerMask interactableLayers = ~0;
        [SerializeField] private Transform rayOrigin;

        private PlayerInputHandler input;
        private IInteractable currentTarget;

        public IInteractable CurrentTarget => currentTarget;

        public event Action<IInteractable> OnFocusChanged;
        public event Action<IInteractable> OnInteracted;

        private void Awake()
        {
            input = GetComponent<PlayerInputHandler>();
            if (rayOrigin == null) rayOrigin = transform;
        }

        private void Update()
        {
            // Interaction is only live during gameplay. A menu, dialogue, or the investigation
            // board must not be able to trigger a world interaction through a held prompt.
            if (!IsInteractionAllowed())
            {
                if (currentTarget != null)
                {
                    currentTarget.OnFocusExit();
                    currentTarget = null;
                    OnFocusChanged?.Invoke(null);
                }
                return;
            }

            ScanForInteractables();
            HandleInteractionInput();
        }

        private static bool IsInteractionAllowed()
        {
            var gm = WhisperingWilds.Core.GameManager.Instance;
            return gm == null || gm.CurrentState == WhisperingWilds.Core.GameState.Gameplay;
        }

        private void ScanForInteractables()
        {
            Vector3 origin = rayOrigin.position + Vector3.up * 0.8f;
            Vector3 direction = transform.forward;

            Collider[] hits = Physics.OverlapSphere(origin, interactionRadius, interactableLayers, QueryTriggerInteraction.Collide);
            IInteractable bestTarget = null;
            float bestDistance = float.MaxValue;

            foreach (var hit in hits)
            {
                if (hit.gameObject == gameObject) continue;

                var interactable = hit.GetComponent<IInteractable>() ?? hit.GetComponentInParent<IInteractable>();
                if (interactable != null && interactable.CanInteract(this))
                {
                    float dist = Vector3.Distance(origin, hit.transform.position);
                    if (dist < bestDistance)
                    {
                        bestDistance = dist;
                        bestTarget = interactable;
                    }
                }
            }

            if (bestTarget != currentTarget)
            {
                currentTarget?.OnFocusExit();
                currentTarget = bestTarget;
                currentTarget?.OnFocusEnter();
                OnFocusChanged?.Invoke(currentTarget);
            }
        }

        private void HandleInteractionInput()
        {
            if (input.CommunityTriggered)
            {
                WhisperingWilds.UI.NPCSocialUI.EnsureInstance().Toggle();
                input.ConsumeCommunity();
            }

            if (input.ConsumeFoodTriggered)
            {
                WhisperingWilds.Gameplay.PlayerVitalsManager.EnsureInstance().TryConsumeBestAvailableFood(out string eatMsg);
                ShowFarmToast(eatMsg);
                input.ConsumeConsumeFood();
            }

            if (input.InteractTriggered && currentTarget != null)
            {
                if (currentTarget.CanInteract(this))
                {
                    currentTarget.Interact(this);
                    OnInteracted?.Invoke(currentTarget);
                    input.ConsumeInteract();
                }
            }

            if (currentTarget != null)
            {
                var plot = ResolveFocusedPlot(currentTarget);
                if (plot != null)
                {
                    if (input.SwapToolTriggered)
                    {
                        plot.CycleSelectedSeed(out string msg, requireOwnedSeed: false);
                        ShowFarmToast(msg);
                        input.ConsumeSwapTool();
                    }

                    if (input.QuickItemTriggered)
                    {
                        plot.TryQuickCare(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeQuickItem();
                    }
                }
                else if (currentTarget is WhisperingWilds.Vegetation.TimberTreeInstance tree)
                {
                    if (input.SwapToolTriggered)
                    {
                        WhisperingWilds.Gameplay.WoodcutterState.CycleEquippedTool(out string msg, requireOwnedTool: false);
                        ShowFarmToast(msg);
                        input.ConsumeSwapTool();
                    }

                    if (input.QuickItemTriggered)
                    {
                        tree.TryQuickCare(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeQuickItem();
                    }
                }
                else if (currentTarget is WhisperingWilds.Gameplay.WoodcutterStationInteractable station)
                {
                    if (input.SwapToolTriggered)
                    {
                        station.CycleRecipe(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeSwapTool();
                    }

                    if (input.QuickItemTriggered)
                    {
                        WhisperingWilds.Gameplay.WoodcutterState.TryQuickCare(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeQuickItem();
                    }
                }
                else if (currentTarget is WhisperingWilds.Gameplay.FishingSpotInteractable fishingSpot)
                {
                    if (input.SwapToolTriggered)
                    {
                        WhisperingWilds.Gameplay.FishermanState.CycleEquippedGear(out string msg, requireOwnedGear: false);
                        ShowFarmToast(msg);
                        input.ConsumeSwapTool();
                    }

                    if (input.QuickItemTriggered)
                    {
                        fishingSpot.TryQuickCare(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeQuickItem();
                    }
                }
                else if (currentTarget is WhisperingWilds.Gameplay.CrabTrapInteractable)
                {
                    if (input.QuickItemTriggered)
                    {
                        WhisperingWilds.Gameplay.FishermanState.TryQuickCareOrBait(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeQuickItem();
                    }
                }
                else if (currentTarget is WhisperingWilds.Gameplay.FishermanDryingRackInteractable dryingRack)
                {
                    if (input.SwapToolTriggered)
                    {
                        dryingRack.CycleRecipe(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeSwapTool();
                    }

                    if (input.QuickItemTriggered)
                    {
                        WhisperingWilds.Gameplay.FishermanState.TryQuickCareOrBait(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeQuickItem();
                    }
                }
                else if (currentTarget is WhisperingWilds.Gameplay.LivestockPenInteractable pen)
                {
                    if (input.SwapToolTriggered)
                    {
                        pen.ToggleShelter(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeSwapTool();
                    }

                    if (input.QuickItemTriggered)
                    {
                        pen.TryQuickCare(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeQuickItem();
                    }
                }
                else if (currentTarget is WhisperingWilds.Gameplay.DairyChurnInteractable churn)
                {
                    if (input.SwapToolTriggered)
                    {
                        churn.CycleRecipe(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeSwapTool();
                    }
                }
                else if (currentTarget is WhisperingWilds.Gameplay.ArtisanResourceNodeInteractable artisanNode)
                {
                    if (input.QuickItemTriggered)
                    {
                        artisanNode.TryQuickCare(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeQuickItem();
                    }
                }
                else if (currentTarget is WhisperingWilds.Gameplay.ArtisanStationInteractable artisanStation)
                {
                    if (input.SwapToolTriggered)
                    {
                        artisanStation.CycleRecipe(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeSwapTool();
                    }

                    if (input.QuickItemTriggered)
                    {
                        WhisperingWilds.Gameplay.ArtisanState.TryMaintainTool(artisanStation.Occupation, out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeQuickItem();
                    }
                }
                else if (currentTarget is WhisperingWilds.Gameplay.CookingPrepStationInteractable cookPrep)
                {
                    if (input.SwapToolTriggered)
                    {
                        cookPrep.CyclePrepRecipe(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeSwapTool();
                    }

                    if (input.QuickItemTriggered)
                    {
                        cookPrep.RinseStation(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeQuickItem();
                    }
                }
                else if (currentTarget is WhisperingWilds.Gameplay.CookingHearthInteractable cookHearth)
                {
                    if (input.SwapToolTriggered)
                    {
                        cookHearth.CycleRecipe(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeSwapTool();
                    }

                    if (input.QuickItemTriggered)
                    {
                        cookHearth.TryAddFirewoodFuel(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeQuickItem();
                    }
                }
                else if (currentTarget is WhisperingWilds.Gameplay.CookingStorageInteractable cookStorage)
                {
                    if (input.SwapToolTriggered)
                    {
                        cookStorage.TryWithdrawNext(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeSwapTool();
                    }

                    if (input.QuickItemTriggered)
                    {
                        cookStorage.TryCompostSpoiled(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeQuickItem();
                    }
                }
                else if (currentTarget is WhisperingWilds.Gameplay.PlayerShopStallInteractable marketStall)
                {
                    if (input.SwapToolTriggered)
                    {
                        marketStall.TryCycleFirstSlotPricing(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeSwapTool();
                    }

                    if (input.QuickItemTriggered)
                    {
                        marketStall.TryQuickStockOrCollect(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeQuickItem();
                    }
                }
                else if (currentTarget is WhisperingWilds.Gameplay.WholesaleOrderBoardInteractable orderBoard)
                {
                    if (input.SwapToolTriggered)
                    {
                        orderBoard.CycleOrder(out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeSwapTool();
                    }

                    if (input.QuickItemTriggered)
                    {
                        orderBoard.OpenLedgerUI();
                        input.ConsumeQuickItem();
                    }
                }
                else if (currentTarget is WhisperingWilds.NPC.NPCCharacter npc)
                {
                    if (input.SwapToolTriggered)
                    {
                        WhisperingWilds.NPC.NPCSocialManager.EnsureInstance().TryGreetNpc(npc, out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeSwapTool();
                    }

                    if (input.QuickItemTriggered)
                    {
                        WhisperingWilds.NPC.NPCSocialManager.EnsureInstance().TryGiveBestGiftToNpc(npc, out string msg);
                        ShowFarmToast(msg);
                        input.ConsumeQuickItem();
                    }
                }
            }
        }

        private static WhisperingWilds.Vegetation.FarmPlot ResolveFocusedPlot(IInteractable target)
        {
            if (target is WhisperingWilds.Vegetation.FarmPlot plot) return plot;
            if (target is WhisperingWilds.Vegetation.CropInstance crop) return crop.Plot;
            return null;
        }

        private static void ShowFarmToast(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            var hud = WhisperingWilds.UI.HUDManager.Instance;
            if (hud != null) hud.ShowNotification(message);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Vector3 origin = (rayOrigin != null ? rayOrigin.position : transform.position) + Vector3.up * 0.8f;
            Gizmos.DrawWireSphere(origin, interactionRadius);
        }
    }
}
