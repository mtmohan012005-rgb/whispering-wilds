using System;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Persistence;
using WhisperingWilds.Player;
using WhisperingWilds.UI;
using WhisperingWilds.World;

namespace WhisperingWilds.Vegetation
{
    /// <summary>
    /// Living-world timber tree supporting the Phase 1C Woodcutter occupation in Agasthyamalai.
    /// Attaches cleanly to existing scene tree geometry (<c>Trunk</c> / <c>Canopy</c>), requires
    /// multi-chop effort affected by axe tier, blade sharpness, and weather resin protection,
    /// deposits raw logs into <see cref="InventoryManager"/>, and regrows solely through batched
    /// <see cref="VegetationManager"/> calendar progression (never instant regrowth).
    /// </summary>
    [DisallowMultipleComponent]
    public class TimberTreeInstance : MonoBehaviour, IInteractable
    {
        [Header("Timber Identity")]
        [SerializeField] private string treeId = "agasthya_tree_01";
        [SerializeField] private string regionId = "agasthyamalai";
        [SerializeField] private string speciesId = TimberSpeciesCatalog.SpeciesTeak;

        [Header("Growth & Chop State")]
        [SerializeField] private TimberGrowthStage growthStage = TimberGrowthStage.MatureTimber;
        [SerializeField] private int remainingChops = 4;
        [Range(0f, 1f)] [SerializeField] private float regrowthProgress = 0f;
        [SerializeField] private bool sapTended = false;
        [SerializeField] private int felledWorldDay = 0;

        public static event Action<TimberTreeInstance> OnAnyTimberTreeChanged;

        private Transform trunkTransform;
        private Transform canopyTransform;
        private Vector3 baseTrunkScale = new Vector3(0.8f, 2.5f, 0.8f);
        private Vector3 baseTrunkLocalPos = new Vector3(0f, 2.5f, 0f);
        private Vector3 baseCanopyScale = new Vector3(4.5f, 3.5f, 4.5f);
        private Vector3 baseCanopyLocalPos = new Vector3(0f, 5.5f, 0f);
        private bool geometryCached;

        public string TreeId => treeId;
        public string RegionId => regionId;
        public string SpeciesId => speciesId;
        public TimberGrowthStage GrowthStage => growthStage;
        public int RemainingChops => remainingChops;
        public float RegrowthProgress => regrowthProgress;
        public bool SapTended => sapTended;
        public int FelledWorldDay => felledWorldDay;
        public bool IsMature => growthStage == TimberGrowthStage.MatureTimber;
        public TimberSpeciesDefinition Definition => TimberSpeciesCatalog.GetDefinition(speciesId);

        public string InteractionPrompt
        {
            get
            {
                var def = Definition;
                string speciesName = LocalizeSpeciesName(def);
                if (IsMature)
                {
                    return Localized("wood.tree.prompt_chop", "Chop {0} ({1}/{2} chops)", speciesName, remainingChops, def.chopsRequired);
                }

                string stageName = LocalizeStage(growthStage);
                int pct = Mathf.RoundToInt(ComputeOverallRegrowthRatio() * 100f);
                return Localized("wood.tree.prompt_inspect", "Inspect {0} ({1}, {2}%)", speciesName, stageName, pct);
            }
        }

        public InteractionType Type => InteractionType.Collect;

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnFocusEnter()
        {
            ForestryStatusHUD.Instance?.SetFocusedTree(this);
        }

        public void OnFocusExit()
        {
            ForestryStatusHUD.Instance?.ClearFocusedTree(this);
        }

        private void Awake()
        {
            EnsureConfiguration();
        }

        private void Start()
        {
            RefreshVisuals();
        }

        public void ConfigureForBootstrap(string id, string owningRegion, string timberSpeciesId)
        {
            if (!string.IsNullOrWhiteSpace(id)) treeId = id;
            if (!string.IsNullOrWhiteSpace(owningRegion)) regionId = owningRegion;
            if (!string.IsNullOrWhiteSpace(timberSpeciesId)) speciesId = timberSpeciesId;

            var def = Definition;
            growthStage = TimberGrowthStage.MatureTimber;
            remainingChops = def.chopsRequired;
            regrowthProgress = 0f;
            sapTended = false;
            felledWorldDay = 0;

            EnsureConfiguration();
            RefreshVisuals();
        }

        public void EnsureConfiguration()
        {
            WoodcutterContent.EnsureInitialized();
            if (string.IsNullOrWhiteSpace(treeId)) treeId = gameObject.name;
            if (string.IsNullOrWhiteSpace(regionId)) regionId = "agasthyamalai";
            if (string.IsNullOrWhiteSpace(speciesId)) speciesId = TimberSpeciesCatalog.SpeciesFuelwood;

            var def = Definition;
            if (IsMature && remainingChops <= 0)
            {
                remainingChops = Mathf.Max(1, def.chopsRequired);
            }
            regrowthProgress = Mathf.Clamp01(regrowthProgress);
            CacheVisualGeometry();
        }

        public void Interact(PlayerInteractor interactor)
        {
            TryChopOrInspect(out string message);
            Notify(message);
        }

        public bool TryChopOrInspect(out string message)
        {
            EnsureConfiguration();
            var def = Definition;
            string speciesName = LocalizeSpeciesName(def);

            if (!IsMature)
            {
                string stageName = LocalizeStage(growthStage);
                int pct = Mathf.RoundToInt(ComputeOverallRegrowthRatio() * 100f);
                message = Localized("wood.tree.regrowing_status", "{0} is regenerating ({1}, {2}% recovered). Rest or pass days to let it mature.", speciesName, stageName, pct);
                ForestryStatusHUD.Instance?.RefreshHUD();
                return false;
            }

            string toolId = WoodcutterState.ResolveActiveOwnedToolId();
            if (string.IsNullOrEmpty(toolId))
            {
                message = Localized("wood.axe.missing", "You need a Forest Billhook or Iron Axe. Visit Maruthan's supply rack.");
                return false;
            }

            int power = WoodcutterState.ComputeChopDamage(toolId, def.minSharpnessRequired, out bool slipped);
            if (power <= 0)
            {
                if (slipped)
                {
                    message = Localized("wood.chop.slipped", "Rain-slick handle slipped! Apply Pine Resin Grip [F] or upgrade to an Iron Axe.");
                }
                else
                {
                    message = Localized("wood.chop.too_dull", "Edge is too dull ({0}%) for {1}. Hone with a Whetstone [F]!", Mathf.RoundToInt(WoodcutterState.AxeSharpness * 100f), speciesName);
                }
                OnAnyTimberTreeChanged?.Invoke(this);
                return false;
            }

            bool isHardwood = def.chopsRequired >= 4;
            WoodcutterState.ApplySwingWear(isHardwood);
            remainingChops = Mathf.Max(0, remainingChops - power);

            if (remainingChops > 0)
            {
                message = slipped
                    ? Localized("wood.chop.struck_rain", "Glancing wet strike on {0}: {1}/{2} chops left (Resin [F] helps).", speciesName, remainingChops, def.chopsRequired)
                    : Localized("wood.chop.struck", "Struck {0}: {1}/{2} chops remaining.", speciesName, remainingChops, def.chopsRequired);

                WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_woodcut_chop", transform.position, 0.14f, 0.9f);
                WorldPersistenceManager.Instance?.MarkDirty();
                OnAnyTimberTreeChanged?.Invoke(this);
                return true;
            }

            // Tree felled — check backpack weight/capacity before transitioning to Stump so logs are never lost.
            var inv = InventoryManager.Instance;
            var logItem = GameDataCatalog.GetItem(def.logItemId);
            if (inv == null || logItem == null)
            {
                remainingChops = 1;
                message = Localized("wood.chop.inventory_full", "Backpack full or overweight — drop or store logs first.");
                return false;
            }

            int yieldCount = CalculateHarvestYield(def);
            inv.TryAddItem(logItem, yieldCount, InventoryManager.ItemGrantSource.Collected, out int addedCount);
            if (addedCount <= 0)
            {
                remainingChops = 1;
                message = Localized("wood.chop.inventory_full", "Backpack full or overweight — process or sell logs first.");
                return false;
            }

            growthStage = TimberGrowthStage.Stump;
            remainingChops = 0;
            regrowthProgress = 0f;
            sapTended = false;
            felledWorldDay = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.Day : 1;

            RefreshVisuals();
            WhisperingWilds.Audio.AudioManager.Instance?.PlayOccupationSFX("sfx_woodcut_fell", transform.position, 0.25f, 0.95f);
            WorldPersistenceManager.Instance?.MarkDirty();
            OnAnyTimberTreeChanged?.Invoke(this);

            string logName = WoodcutterState.LocalizeItemName(logItem, def.logItemId);
            message = Localized("wood.chop.felled", "Felled {0}! Gathered {1}x {2}.", speciesName, addedCount, logName);
            return true;
        }

        public bool TryQuickCare(out string message)
        {
            EnsureConfiguration();
            if (!IsMature)
            {
                if (!sapTended)
                {
                    sapTended = true;
                    regrowthProgress = Mathf.Clamp01(regrowthProgress + 0.12f);
                    RefreshVisuals();
                    WorldPersistenceManager.Instance?.MarkDirty();
                    OnAnyTimberTreeChanged?.Invoke(this);
                    message = Localized("wood.tree.sap_tended", "Cleared brush around {0} sapling to speed regrowth.", LocalizeSpeciesName(Definition));
                    return true;
                }
            }

            bool cared = WoodcutterState.TryQuickCare(out message);
            OnAnyTimberTreeChanged?.Invoke(this);
            return cared;
        }

        /// <summary>
        /// Batched regrowth progression driven by <see cref="VegetationManager"/> from authoritative
        /// calendar days, seasons, and regional rainfall. Never ticks from Update().
        /// </summary>
        public void AdvanceDailySimulation(float daysElapsed, TamilNaduSeason season, WeatherType weather)
        {
            EnsureConfiguration();
            if (IsMature) return;

            float days = Mathf.Max(0f, daysElapsed);
            if (days <= 0f) return;

            var def = Definition;
            float stageDays = Mathf.Max(0.4f, def.regrowthDays / 3f);
            float step = days / stageDays;

            if (season == def.preferredSeason) step *= 1.25f;
            else if (season == TamilNaduSeason.Summer && def.monsoonSensitive && weather == WeatherType.HotClear) step *= 0.65f;

            if (weather == WeatherType.LightRain || weather == WeatherType.HeavyRain) step *= 1.20f;
            if (sapTended) step *= 1.30f;

            regrowthProgress += step;
            while (regrowthProgress >= 1.0f && growthStage != TimberGrowthStage.MatureTimber)
            {
                regrowthProgress -= 1.0f;
                growthStage = (TimberGrowthStage)((int)growthStage + 1);
            }

            if (growthStage == TimberGrowthStage.MatureTimber)
            {
                regrowthProgress = 0f;
                remainingChops = def.chopsRequired;
                sapTended = false;
            }

            RefreshVisuals();
            OnAnyTimberTreeChanged?.Invoke(this);
        }

        /// <summary>
        /// Phase 6 occupational Woodcutter/Forester routine:
        /// nurtures regenerating saplings/stumps (sapTended) or gathers 1 fallen firewood/bamboo bundle
        /// from a mature stand without felling the player's living trees.
        /// </summary>
        public bool NPCPerformForestryWork(out string producedItemId, out int producedQty)
        {
            EnsureConfiguration();
            producedItemId = string.Empty;
            producedQty = 0;

            if (!IsMature)
            {
                if (!sapTended)
                {
                    sapTended = true;
                    OnAnyTimberTreeChanged?.Invoke(this);
                    return true;
                }
                return false;
            }

            var def = Definition;
            producedItemId = def != null && !string.IsNullOrEmpty(def.logItemId)
                ? def.logItemId
                : WoodcutterContent.TimberFirewoodBundle;
            producedQty = 1;
            OnAnyTimberTreeChanged?.Invoke(this);
            return true;
        }

        public SavedTimberTreeState CaptureState()
        {
            EnsureConfiguration();
            return new SavedTimberTreeState
            {
                treeId = treeId,
                regionId = regionId,
                speciesId = speciesId,
                growthStage = (int)growthStage,
                remainingChops = remainingChops,
                regrowthProgress = regrowthProgress,
                sapTended = sapTended,
                felledWorldDay = felledWorldDay
            };
        }

        public void RestoreState(SavedTimberTreeState saved)
        {
            if (saved == null) return;
            if (!string.IsNullOrEmpty(saved.speciesId)) speciesId = saved.speciesId;
            if (Enum.IsDefined(typeof(TimberGrowthStage), saved.growthStage))
            {
                growthStage = (TimberGrowthStage)saved.growthStage;
            }

            var def = Definition;
            remainingChops = growthStage == TimberGrowthStage.MatureTimber
                ? Mathf.Clamp(saved.remainingChops > 0 ? saved.remainingChops : def.chopsRequired, 1, def.chopsRequired)
                : 0;
            regrowthProgress = Mathf.Clamp01(saved.regrowthProgress);
            sapTended = saved.sapTended;
            felledWorldDay = Mathf.Max(0, saved.felledWorldDay);

            EnsureConfiguration();
            RefreshVisuals();
            OnAnyTimberTreeChanged?.Invoke(this);
        }

        public float ComputeOverallRegrowthRatio()
        {
            if (IsMature) return 1.0f;
            return Mathf.Clamp01(((int)growthStage + regrowthProgress) / 3f);
        }

        private int CalculateHarvestYield(TimberSpeciesDefinition def)
        {
            int yieldCount = def.minYield;
            if (string.Equals(WoodcutterState.EquippedToolId, WoodcutterContent.ToolIronAxe, StringComparison.OrdinalIgnoreCase) &&
                WoodcutterState.AxeSharpness >= 0.70f)
            {
                yieldCount = def.maxYield;
            }
            else if (WoodcutterState.AxeSharpness >= 0.85f && def.maxYield > def.minYield)
            {
                yieldCount = def.minYield + 1;
            }
            return Mathf.Clamp(yieldCount, def.minYield, def.maxYield);
        }

        private void CacheVisualGeometry()
        {
            if (geometryCached) return;

            trunkTransform = transform.Find("Trunk");
            canopyTransform = transform.Find("Canopy");

            if (trunkTransform != null)
            {
                baseTrunkScale = trunkTransform.localScale;
                baseTrunkLocalPos = trunkTransform.localPosition;
            }
            if (canopyTransform != null)
            {
                baseCanopyScale = canopyTransform.localScale;
                baseCanopyLocalPos = canopyTransform.localPosition;
            }

            geometryCached = trunkTransform != null || canopyTransform != null;
        }

        private void RefreshVisuals()
        {
            CacheVisualGeometry();
            if (trunkTransform == null && canopyTransform == null) return;

            switch (growthStage)
            {
                case TimberGrowthStage.Stump:
                    if (trunkTransform != null)
                    {
                        trunkTransform.gameObject.SetActive(true);
                        float heightRatio = 0.20f;
                        trunkTransform.localScale = new Vector3(baseTrunkScale.x * 1.05f, baseTrunkScale.y * heightRatio, baseTrunkScale.z * 1.05f);
                        trunkTransform.localPosition = new Vector3(baseTrunkLocalPos.x, baseTrunkLocalPos.y * heightRatio, baseTrunkLocalPos.z);
                    }
                    if (canopyTransform != null) canopyTransform.gameObject.SetActive(false);
                    break;

                case TimberGrowthStage.Sapling:
                    if (trunkTransform != null)
                    {
                        trunkTransform.gameObject.SetActive(true);
                        float r = 0.38f;
                        trunkTransform.localScale = new Vector3(baseTrunkScale.x * 0.45f, baseTrunkScale.y * r, baseTrunkScale.z * 0.45f);
                        trunkTransform.localPosition = new Vector3(baseTrunkLocalPos.x, baseTrunkLocalPos.y * r, baseTrunkLocalPos.z);
                    }
                    if (canopyTransform != null)
                    {
                        canopyTransform.gameObject.SetActive(true);
                        canopyTransform.localScale = baseCanopyScale * 0.34f;
                        canopyTransform.localPosition = new Vector3(baseCanopyLocalPos.x, baseCanopyLocalPos.y * 0.40f, baseCanopyLocalPos.z);
                    }
                    break;

                case TimberGrowthStage.YoungTree:
                    if (trunkTransform != null)
                    {
                        trunkTransform.gameObject.SetActive(true);
                        float r = 0.70f;
                        trunkTransform.localScale = new Vector3(baseTrunkScale.x * 0.78f, baseTrunkScale.y * r, baseTrunkScale.z * 0.78f);
                        trunkTransform.localPosition = new Vector3(baseTrunkLocalPos.x, baseTrunkLocalPos.y * r, baseTrunkLocalPos.z);
                    }
                    if (canopyTransform != null)
                    {
                        canopyTransform.gameObject.SetActive(true);
                        canopyTransform.localScale = baseCanopyScale * 0.70f;
                        canopyTransform.localPosition = new Vector3(baseCanopyLocalPos.x, baseCanopyLocalPos.y * 0.72f, baseCanopyLocalPos.z);
                    }
                    break;

                default: // MatureTimber
                    if (trunkTransform != null)
                    {
                        trunkTransform.gameObject.SetActive(true);
                        trunkTransform.localScale = baseTrunkScale;
                        trunkTransform.localPosition = baseTrunkLocalPos;
                    }
                    if (canopyTransform != null)
                    {
                        canopyTransform.gameObject.SetActive(true);
                        canopyTransform.localScale = baseCanopyScale;
                        canopyTransform.localPosition = baseCanopyLocalPos;
                    }
                    break;
            }
        }

        public static string LocalizeStage(TimberGrowthStage stage)
        {
            string key = stage switch
            {
                TimberGrowthStage.Stump => "wood.stage.stump",
                TimberGrowthStage.Sapling => "wood.stage.sapling",
                TimberGrowthStage.YoungTree => "wood.stage.young",
                TimberGrowthStage.MatureTimber => "wood.stage.mature",
                _ => "wood.stage.mature"
            };
            return Localized(key, stage.ToString());
        }

        public static string LocalizeSpeciesName(TimberSpeciesDefinition def)
        {
            if (def == null) return string.Empty;
            var lm = LocalizationManager.Instance;
            bool tamil = lm != null && lm.CurrentLanguage == Language.Tamil;
            return tamil && !string.IsNullOrEmpty(def.tamilName) ? def.tamilName : def.englishName;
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

        private static void Notify(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            var hud = HUDManager.Instance;
            if (hud != null) hud.ShowNotification(message);
            else Debug.Log("[TimberTree] " + message);
        }
    }
}
