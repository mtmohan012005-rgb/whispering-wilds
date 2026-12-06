using System;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Inventory;
using WhisperingWilds.Persistence;
using WhisperingWilds.Player;
using WhisperingWilds.UI;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Interactive regional resource gathering node for Phase 1F occupations:
    /// - Mamallapuram granite quarry veins (with chisel sharpness &amp; whetstone care)
    /// - Chettinad lime/river-sand pit &amp; seasoned Burmese teak timber stacks
    /// - Madurai dawn jasmine malli crates &amp; saffron marigold baskets
    /// Regenerates naturally over game days via <see cref="Vegetation.VegetationManager"/>; zero per-frame Update loops.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArtisanResourceNodeInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string nodeId = "";
        [SerializeField] private string regionId = "";
        [SerializeField] private int remainingStock = 4;
        [SerializeField] private float replenishProgress = 0f;

        public string NodeId => nodeId;
        public string RegionId => regionId;
        public int RemainingStock => remainingStock;
        public float ReplenishProgress => replenishProgress;

        public event Action<ArtisanResourceNodeInteractable> OnNodeChanged;

        public void ConfigureForBootstrap(string id, string region)
        {
            nodeId = id;
            regionId = ArtisanCatalog.NormalizeRegionId(region);
            var def = ArtisanCatalog.GetNode(nodeId);
            if (def != null)
            {
                remainingStock = def.maxStock;
                replenishProgress = 0f;
            }
        }

        public string InteractionPrompt
        {
            get
            {
                ArtisanContent.EnsureInitialized();
                var def = ArtisanCatalog.GetNode(nodeId);
                string label = def != null ? ArtisanState.LocalizeName(def.displayNameEn, def.displayNameTa) : gameObject.name;
                int max = def != null ? def.maxStock : 4;

                if (remainingStock <= 0)
                {
                    return ArtisanState.L("artisan.node.depleted", "{0} (Restocking {1}%)", label, Mathf.RoundToInt(replenishProgress * 100f));
                }

                string verb = def != null && def.occupation == ArtisanOccupationKind.StoneCarver
                    ? ArtisanState.L("artisan.node.quarry", "Quarry {0} ({1}/{2})", label, remainingStock, max)
                    : ArtisanState.L("artisan.node.gather", "Gather {0} ({1}/{2})", label, remainingStock, max);

                string careVerb = def != null ? GetQuickCareHint(def.occupation) : string.Empty;
                return string.IsNullOrEmpty(careVerb) ? verb : $"{verb} | [F] {careVerb}";
            }
        }

        public InteractionType Type => InteractionType.Collect;

        public bool CanInteract(PlayerInteractor interactor) => !string.IsNullOrEmpty(nodeId);

        public void OnFocusEnter()
        {
            ArtisanStatusHUD.Instance?.SetFocusedNode(this);
        }

        public void OnFocusExit()
        {
            ArtisanStatusHUD.Instance?.ClearFocusedNode(this);
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            TryGather(out string msg);
            Notify(msg);
        }

        public bool TryGather(out string message)
        {
            ArtisanContent.EnsureInitialized();
            var def = ArtisanCatalog.GetNode(nodeId);
            var inv = InventoryManager.Instance;
            if (def == null || inv == null)
            {
                message = string.Empty;
                return false;
            }

            if (remainingStock <= 0)
            {
                message = ArtisanState.L("artisan.node.empty_wait",
                    "{0} is temporarily depleted ({1}% replenished). Advance a shift or visit another vein.",
                    ArtisanState.LocalizeName(def.displayNameEn, def.displayNameTa),
                    Mathf.RoundToInt(replenishProgress * 100f));
                return false;
            }

            if (!string.IsNullOrEmpty(def.requiredToolId))
            {
                ItemData reqTool = GameDataCatalog.GetItem(def.requiredToolId);
                if (reqTool != null && !inv.HasItem(reqTool, 1))
                {
                    message = ArtisanState.L("artisan.node.need_tool",
                        "You need {0} to work {1}.",
                        ArtisanState.LocalizeItemName(reqTool, def.requiredToolId),
                        ArtisanState.LocalizeName(def.displayNameEn, def.displayNameTa));
                    return false;
                }
            }

            ItemData yieldItem = GameDataCatalog.GetItem(def.yieldItemId);
            if (yieldItem == null)
            {
                message = string.Empty;
                return false;
            }

            int amount = def.yieldPerAction;
            float condition = ArtisanState.GetToolCondition(def.occupation);

            // Dawn bloom bonus for Madurai flowers if misted and picked in morning hours
            if (def.occupation == ArtisanOccupationKind.MaduraiGarland)
            {
                float hour = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.HourOfDay : 8f;
                if (ArtisanState.IsDawnMorningBloomWindow(hour) && condition >= 0.6f)
                {
                    amount += 1;
                }
            }
            else if (def.occupation == ArtisanOccupationKind.StoneCarver && condition < 0.25f)
            {
                message = ArtisanState.L("artisan.care.chisel_dull",
                    "Your chisel edge is dull ({0}%). Press [F] to hone on a whetstone first.",
                    Mathf.RoundToInt(condition * 100f));
                return false;
            }

            if (!inv.TryAddItem(yieldItem, amount, InventoryManager.ItemGrantSource.Collected, out int added) || added <= 0)
            {
                message = ArtisanState.L("artisan.inventory_full", "Your carry satchel is full. Store or sell crafted goods first.");
                return false;
            }

            remainingStock = Mathf.Max(0, remainingStock - 1);
            ArtisanState.ConsumeToolWear(def.occupation, def.occupation == ArtisanOccupationKind.StoneCarver ? 0.12f : 0.08f);

            string sfxKey = def.occupation switch
            {
                ArtisanOccupationKind.StoneCarver => "sfx_stone_carve",
                ArtisanOccupationKind.ChettinadTile => "sfx_tile_craft",
                ArtisanOccupationKind.MaduraiGarland => "sfx_flower_gather",
                _ => "sfx_stone_carve"
            };
            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX(sfxKey, transform.position, 0.16f, 0.9f);

            WorldPersistenceManager.Instance?.MarkDirty();
            OnNodeChanged?.Invoke(this);

            message = ArtisanState.L("artisan.node.gathered",
                "Collected {0} x{1} from {2}.",
                ArtisanState.LocalizeItemName(yieldItem, def.yieldItemId),
                added,
                ArtisanState.LocalizeName(def.displayNameEn, def.displayNameTa));
            return true;
        }

        public bool TryQuickCare(out string message)
        {
            var def = ArtisanCatalog.GetNode(nodeId);
            if (def == null)
            {
                message = string.Empty;
                return false;
            }

            bool ok = ArtisanState.TryMaintainTool(def.occupation, out message);
            OnNodeChanged?.Invoke(this);
            return ok;
        }

        public void AdvanceDailySimulation(float daysElapsed, TamilNaduSeason season, WeatherType weather)
        {
            if (daysElapsed <= 0f) return;
            var def = ArtisanCatalog.GetNode(nodeId);
            if (def == null || remainingStock >= def.maxStock) return;

            float rate = def.replenishPerDay;
            if (def.occupation == ArtisanOccupationKind.MaduraiGarland &&
                (season == TamilNaduSeason.NortheastMonsoon || weather == WeatherType.LightRain))
            {
                rate *= 1.25f; // Monsoon blooms flush faster
            }

            replenishProgress += rate * daysElapsed;
            int recovered = Mathf.FloorToInt(replenishProgress);
            if (recovered > 0)
            {
                remainingStock = Mathf.Min(def.maxStock, remainingStock + recovered);
                replenishProgress -= recovered;
                if (remainingStock >= def.maxStock) replenishProgress = 0f;
                OnNodeChanged?.Invoke(this);
            }
        }

        public SavedArtisanNodeState ExportSaveState()
        {
            return new SavedArtisanNodeState
            {
                nodeId = nodeId,
                regionId = regionId,
                remainingStock = remainingStock,
                replenishProgress = replenishProgress
            };
        }

        public void RestoreState(SavedArtisanNodeState state)
        {
            if (state == null) return;
            var def = ArtisanCatalog.GetNode(nodeId);
            int max = def != null ? def.maxStock : 6;
            remainingStock = Mathf.Clamp(state.remainingStock, 0, max);
            replenishProgress = Mathf.Max(0f, state.replenishProgress);
            OnNodeChanged?.Invoke(this);
        }

        private static string GetQuickCareHint(ArtisanOccupationKind kind)
        {
            return kind switch
            {
                ArtisanOccupationKind.StoneCarver => ArtisanState.L("artisan.care.hint_hone", "Hone chisel"),
                ArtisanOccupationKind.ChettinadTile => ArtisanState.L("artisan.care.hint_rinse", "Rinse mould"),
                ArtisanOccupationKind.MaduraiGarland => ArtisanState.L("artisan.care.hint_mist", "Mist blooms"),
                _ => string.Empty
            };
        }

        private static void Notify(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            var hud = HUDManager.Instance;
            if (hud != null) hud.ShowNotification(message);
            else Debug.Log("[ArtisanNode] " + message);
        }
    }
}
