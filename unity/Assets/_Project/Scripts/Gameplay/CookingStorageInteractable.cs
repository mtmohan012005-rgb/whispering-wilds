using System;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Inventory;
using WhisperingWilds.Player;
using WhisperingWilds.UI;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Earthen Cool-Pot Pantry Safe (<c>Manpaanai Food Storage</c>):
    /// Stores prepared bases and cooked dishes to slow spoilage to 0.35x normal rate.
    /// [E] Store carried dish, [Q] Withdraw stored dish, [F] Compost any spoiled portions.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CookingStorageInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string storageId = "";
        [SerializeField] private string regionId = "";
        [SerializeField] private int withdrawCursor = 0;

        public string StorageId => storageId;
        public string RegionId => regionId;

        public event Action<CookingStorageInteractable> OnStorageChanged;

        public void ConfigureForBootstrap(string id, string region)
        {
            storageId = id;
            regionId = CookingCatalog.NormalizeRegionId(region);
            withdrawCursor = 0;
        }

        public string InteractionPrompt
        {
            get
            {
                int count = CookingState.GetStoredCount(storageId);
                return CookingState.L("cooking.storage.prompt",
                    "[E] Store Dish ({0} cooled) | [Q] Withdraw | [F] Compost Spoiled",
                    count);
            }
        }

        public InteractionType Type => InteractionType.Open;

        public bool CanInteract(PlayerInteractor interactor) =>
            !string.IsNullOrEmpty(storageId) && InventoryManager.Instance != null;

        public void OnFocusEnter()
        {
            CookingStatusHUD.Instance?.SetFocusedStorage(this);
        }

        public void OnFocusExit()
        {
            CookingStatusHUD.Instance?.ClearFocusedStorage(this);
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;

            if (CookingState.TryStoreFoodFromInventory(storageId, string.Empty, out string msg))
            {
                OnStorageChanged?.Invoke(this);
                Notify(msg);
                return;
            }

            // If carrying no cooked dishes right now, withdrawing is convenient fallback or notify hint
            if (CookingState.GetStoredCount(storageId) > 0 && TryWithdrawNext(out string takeMsg))
            {
                Notify(takeMsg);
                return;
            }

            Notify(msg);
        }

        public bool TryWithdrawNext(out string message)
        {
            var indices = CookingState.GetStorageIndices(storageId);
            if (indices.Count == 0)
            {
                message = CookingState.L("cooking.storage.empty", "This earthen cool-pot safe has no stored food.");
                return false;
            }

            withdrawCursor = withdrawCursor % indices.Count;
            bool ok = CookingState.TryWithdrawFoodToInventory(storageId, withdrawCursor, out message);
            if (ok)
            {
                OnStorageChanged?.Invoke(this);
            }
            else
            {
                withdrawCursor = (withdrawCursor + 1) % Math.Max(1, indices.Count);
            }
            return ok;
        }

        public bool TryCompostSpoiled(out string message)
        {
            int count = CookingState.TryCompostSpoiledFood(storageId, out message);
            if (count > 0) OnStorageChanged?.Invoke(this);
            return count > 0;
        }

        private static void Notify(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            HUDManager.Instance?.ShowNotification(message, 3.2f);
        }
    }
}
