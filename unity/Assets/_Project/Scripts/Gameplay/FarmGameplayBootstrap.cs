using UnityEngine;
using UnityEngine.SceneManagement;
using WhisperingWilds.Data;
using WhisperingWilds.Economy;
using WhisperingWilds.Inventory;
using WhisperingWilds.NPC;
using WhisperingWilds.Persistence;
using WhisperingWilds.UI;
using WhisperingWilds.Vegetation;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Wires Phase 1B farmer gameplay into the already-authored Thanjavur Delta scene.
    ///
    /// No new scene or placeholder asset is created: real FarmPlot/CropInstance components are
    /// attached to runtime objects anchored on the existing paddy floor, and the existing
    /// Arumugam NPC is reused as the farm vendor. Everything is idempotent so direct scene loads,
    /// regional travel, and save restoration can all call it safely.
    /// </summary>
    public static class FarmGameplayBootstrap
    {
        public const string FarmRegionId = "delta";
        public const string ContainerName = "Phase1B_Thanjavur_Farm";

        private const string PaddyAnchorName = "Paddy_Basin_Floor";
        private const string SupplyPropName = "paddy_bundle";
        private const string ProducePropName = "granary";
        private const string FarmhousePropName = "village_house";
        private const string SluicePropName = "irrigation_sluice";
        private const string FarmerNpcId = "arumugam_farmer";

        private static readonly string[] PlotIds =
        {
            "delta_plot_01",
            "delta_plot_02",
            "delta_plot_03"
        };

        /// <summary>
        /// Creates the Thanjavur farm objects and farmer vendor when the active scene is the delta.
        /// Safe to call from VegetationManager.Start, save restoration, or region-load completion.
        /// </summary>
        public static bool EnsureThanjavurFarm()
        {
            FarmContent.EnsureInitialized();

            if (!IsThanjavurContext() || GameObject.Find(PaddyAnchorName) == null) return false;

            Transform anchor = GameObject.Find(PaddyAnchorName).transform;
            GameObject root = EnsureRoot(anchor.position);
            EnsurePlots(root);
            EnsureFarmerVendor();
            EnsureRoutineInteractables();

            Debug.Log("<color=#FFCC00><b>[Farm Bootstrap]</b></color> Thanjavur farm and Arumugam ledger are present.");
            return true;
        }

        /// <summary>
        /// Grants the one-time starter kit after the authoritative world state is known. Called by
        /// VegetationManager after saved plots are restored so a used kit is never issued twice.
        /// </summary>
        public static bool GrantStarterKitIfNeeded()
        {
            FarmContent.EnsureInitialized();

            var world = WorldPersistenceManager.Instance;
            var inventory = InventoryManager.Instance;
            if (world == null || inventory == null || world.IsFarmerStarterKitGranted) return false;
            if (UnityEngine.Object.FindObjectsByType<FarmPlot>().Length == 0) return false;

            (string itemId, int amount)[] kit =
            {
                (FarmContent.SeedPaddy, 6),
                (FarmContent.SeedBrinjal, 3),
                (FarmContent.SeedTomato, 3),
                (FarmContent.FertilizerCompost, 3),
                (FarmContent.WeatherProtection, 2)
            };

            int granted = 0;
            for (int i = 0; i < kit.Length; i++)
            {
                var item = GameDataCatalog.GetItem(kit[i].itemId);
                if (item == null) continue;
                inventory.TryAddItem(item, kit[i].amount, InventoryManager.ItemGrantSource.Rewarded, out int added);
                granted += added;
            }

            if (granted <= 0) return false;

            world.MarkFarmerStarterKitGranted();

            var hud = HUDManager.Instance;
            if (hud != null) hud.ShowNotificationKey("farm.seed.starter", 4f);
            Debug.Log($"<color=#00FF99><b>[Farm Bootstrap]</b></color> Arumugam granted {granted} starter supplies.");
            return true;
        }

        private static bool IsThanjavurContext()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName.IndexOf("Thanjavur", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;

            string regionId = RegionalSceneManager.Instance != null
                ? RegionalSceneManager.Instance.ActiveRegionId
                : string.Empty;
            return string.Equals(regionId, "thanjavur", System.StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(regionId, FarmRegionId, System.StringComparison.OrdinalIgnoreCase);
        }

        private static GameObject EnsureRoot(Vector3 anchorPosition)
        {
            GameObject root = GameObject.Find(ContainerName);
            if (root != null) return root;

            root = new GameObject(ContainerName);
            // The paddy floor is scaled 100 x 0.2 x 100, so the farm root is placed at its world
            // position rather than parented underneath that non-uniform transform.
            root.transform.position = anchorPosition + new Vector3(0f, 0.05f, 0f);
            return root;
        }

        private static void EnsurePlots(GameObject root)
        {
            Vector3[] offsets =
            {
                new Vector3(-3f, 0f, 3f),
                new Vector3(0f, 0f, 3f),
                new Vector3(3f, 0f, 3f)
            };

            for (int i = 0; i < PlotIds.Length; i++)
            {
                FarmPlot plot = FindPlot(PlotIds[i]);
                if (plot != null)
                {
                    var crop = plot.EnsureCropInstance();
                    if (crop != null) crop.SetVisualVisible(plot.HasActiveCrop);
                    continue;
                }

                var plotObject = new GameObject("FarmPlot_" + (i + 1));
                plotObject.transform.SetParent(root.transform, false);
                plotObject.transform.position = root.transform.position + offsets[i];

                var trigger = plotObject.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.center = new Vector3(0f, 0.06f, 0f);
                trigger.size = new Vector3(2.4f, 0.12f, 2.4f);

                plot = plotObject.AddComponent<FarmPlot>();
                plot.ConfigureForBootstrap(PlotIds[i], FarmRegionId, FarmContent.SeedPaddy, 0.18f);
                plot.EnsureCropInstance();
            }
        }

        private static FarmPlot FindPlot(string plotId)
        {
            var plots = UnityEngine.Object.FindObjectsByType<FarmPlot>();
            for (int i = 0; i < plots.Length; i++)
            {
                if (plots[i] != null && string.Equals(plots[i].PlotId, plotId, System.StringComparison.OrdinalIgnoreCase))
                {
                    return plots[i];
                }
            }
            return null;
        }

        private static void EnsureFarmerVendor()
        {
            NPCCharacter farmer = null;
            var residents = UnityEngine.Object.FindObjectsByType<NPCCharacter>();
            for (int i = 0; i < residents.Length; i++)
            {
                if (residents[i] == null) continue;
                if (string.Equals(residents[i].NpcId, FarmerNpcId, System.StringComparison.OrdinalIgnoreCase) ||
                    residents[i].DisplayNameEn.IndexOf("Arumugam", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    farmer = residents[i];
                    break;
                }
            }
            if (farmer == null) return;

            if (string.IsNullOrEmpty(farmer.DisplayNameTa) || farmer.DisplayNameTa.IndexOf('à') >= 0)
            {
                farmer.SetDisplayNameTa("ஆறுமுகம் (விவசாயி)");
            }

            var vendorSystem = farmer.GetComponent<VendorSystem>();
            if (vendorSystem == null) vendorSystem = farmer.gameObject.AddComponent<VendorSystem>();
            vendorSystem.vendorId = FarmerNpcId;
            vendorSystem.vendorName = "Arumugam";

            var vendor = farmer.GetComponent<VendorInteraction>();
            if (vendor == null) vendor = farmer.gameObject.AddComponent<VendorInteraction>();
            if (!HasFarmStock(vendor))
            {
                vendor.ApplyConfiguration(1200, 5000, BuildSellStock(), BuildBuyStock());
            }

            EnsureLedger(SupplyPropName, FarmVendorInteractable.LedgerMode.BuySupplies, vendor);
            EnsureLedger(ProducePropName, FarmVendorInteractable.LedgerMode.SellProduce, vendor);
        }

        private static bool HasFarmStock(VendorInteraction vendor)
        {
            return vendor.SellStock.Count >= 5 &&
                   vendor.BuyStock.Count >= 6 &&
                   ContainsItem(vendor.SellStock, FarmContent.SeedPaddy) &&
                   ContainsItem(vendor.BuyStock, FarmContent.ProduceRice);
        }

        private static bool ContainsItem(System.Collections.Generic.IReadOnlyList<VendorStockItem> stock, string itemId)
        {
            for (int i = 0; i < stock.Count; i++)
            {
                if (stock[i] != null && string.Equals(stock[i].itemId, itemId, System.StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static System.Collections.Generic.List<VendorStockItem> BuildSellStock()
        {
            return new System.Collections.Generic.List<VendorStockItem>
            {
                Stock(FarmContent.SeedPaddy, "Samba Paddy Seed", "சாம்பா நெல் விதை", 12, 30, 60),
                Stock(FarmContent.SeedBrinjal, "Country Brinjal Seed", "நாட்டு கத்தரி விதை", 10, 15, 30),
                Stock(FarmContent.SeedTomato, "Country Tomato Seed", "நாட்டுத் தக்காளி விதை", 10, 15, 30),
                Stock(FarmContent.FertilizerCompost, "Field Compost", "வயல் உரம்", 18, 12, 24),
                Stock(FarmContent.WeatherProtection, "Paddy Straw Mulch", "வைக்கோல் மூடு", 14, 12, 24)
            };
        }

        private static System.Collections.Generic.List<VendorStockItem> BuildBuyStock()
        {
            return new System.Collections.Generic.List<VendorStockItem>
            {
                Stock(FarmContent.ProduceRice, "Rice Grain", "அரிசி", 30, 0, 80),
                Stock(FarmContent.ProduceBrinjal, "Country Brinjal", "நாட்டு கத்தரிக்காய்", 18, 0, 50),
                Stock(FarmContent.ProduceTomato, "Country Tomato", "நாட்டுத் தக்காளி", 16, 0, 50),
                Stock(FarmContent.ProduceTea, "Tea Leaves", "தேயிலை", 24, 0, 30),
                Stock(FarmContent.ProduceBanana, "Banana Cluster", "வாழைக்குலை", 35, 0, 30),
                Stock(FarmContent.ProducePalmyra, "Palmyra Fruit", "பனங்காய்", 20, 0, 30)
            };
        }

        private static VendorStockItem Stock(string itemId, string nameEn, string nameTa,
            int unitPrice, int quantity, int maxQuantity)
        {
            return new VendorStockItem
            {
                itemId = itemId,
                displayNameEn = nameEn,
                displayNameTa = nameTa,
                unitPrice = unitPrice,
                quantity = quantity,
                maxQuantity = maxQuantity
            };
        }

        private static void EnsureLedger(string propName,
            FarmVendorInteractable.LedgerMode mode, VendorInteraction vendor)
        {
            GameObject prop = GameObject.Find(propName);
            if (prop == null) return;

            var ledger = prop.GetComponent<FarmVendorInteractable>();
            if (ledger == null) ledger = prop.gameObject.AddComponent<FarmVendorInteractable>();
            ledger.Configure(mode, vendor);

            // Existing set dressing already has colliders. Add a trigger only when a prop lacks one
            // so PlayerInteractor's OverlapSphere can still focus it.
            if (prop.GetComponent<Collider>() == null)
            {
                var trigger = prop.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.size = new Vector3(1.5f, 1.5f, 1.5f);
            }
        }

        private static void EnsureRoutineInteractables()
        {
            EnsureRoutine(FarmhousePropName, FarmRoutineInteractable.RoutineAction.FarmhouseRest);
            EnsureRoutine(SluicePropName, FarmRoutineInteractable.RoutineAction.IrrigationSluice);
        }

        private static void EnsureRoutine(string propName, FarmRoutineInteractable.RoutineAction action)
        {
            GameObject prop = GameObject.Find(propName);
            if (prop == null) return;

            var routine = prop.GetComponent<FarmRoutineInteractable>();
            if (routine == null) routine = prop.AddComponent<FarmRoutineInteractable>();
            routine.Configure(action);

            if (prop.GetComponentInChildren<Collider>() == null)
            {
                var trigger = prop.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.size = new Vector3(2.2f, 2.0f, 2.2f);
            }
        }
    }
}
