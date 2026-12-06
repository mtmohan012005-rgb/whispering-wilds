using System.Collections.Generic;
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
    /// Wires Phase 1C Woodcutter daily-life gameplay into the Agasthyamalai Wilds scene.
    /// Attaches <see cref="TimberTreeInstance"/> components onto existing <c>Shola_Tree_01..08</c>
    /// scene trees without altering or regenerating terrain, sets up forestry camp stations,
    /// binds Maruthan's <see cref="VendorInteraction"/>, and attaches <see cref="ForestryStatusHUD"/>.
    /// Completely idempotent across scene loads and save restoration.
    /// </summary>
    public static class WoodcutterGameplayBootstrap
    {
        public const string ForestRegionId = "agasthyamalai";
        public const string CampContainerName = "Phase1C_Agasthyamalai_Camp";
        public const string ForesterNpcId = "maruthan_forester";

        private static readonly (string objectName, string treeId, string speciesId)[] SceneTreeMap =
        {
            ("Shola_Tree_01", "agasthya_tree_01", TimberSpeciesCatalog.SpeciesTeak),
            ("Shola_Tree_02", "agasthya_tree_02", TimberSpeciesCatalog.SpeciesBamboo),
            ("Shola_Tree_03", "agasthya_tree_03", TimberSpeciesCatalog.SpeciesFuelwood),
            ("Shola_Tree_04", "agasthya_tree_04", TimberSpeciesCatalog.SpeciesTeak),
            ("Shola_Tree_05", "agasthya_tree_05", TimberSpeciesCatalog.SpeciesBamboo),
            ("Shola_Tree_06", "agasthya_tree_06", TimberSpeciesCatalog.SpeciesFuelwood),
            ("Shola_Tree_07", "agasthya_tree_07", TimberSpeciesCatalog.SpeciesBamboo),
            ("Shola_Tree_08", "agasthya_tree_08", TimberSpeciesCatalog.SpeciesVengai)
        };

        public static bool EnsureAgasthyamalaiForest()
        {
            WoodcutterContent.EnsureInitialized();

            if (!IsAgasthyamalaiContext()) return false;
            if (GameObject.Find("Shola_Tree_01") == null && GameObject.Find("Medicinal_Montane_Ridge") == null)
            {
                return false;
            }

            EnsureTimberTrees();
            VendorInteraction vendor = EnsureForesterVendor();
            EnsureForestryCamp(vendor);

            if (Application.isPlaying)
            {
                ForestryStatusHUD.EnsureAttachedToHUDCanvas();
            }

            Debug.Log("<color=#66DD88><b>[Woodcutter Bootstrap]</b></color> Agasthyamalai timber grove, camp, and Maruthan depot are ready.");
            return true;
        }

        public static bool GrantStarterKitIfNeeded()
        {
            WoodcutterContent.EnsureInitialized();

            var world = WorldPersistenceManager.Instance;
            var inventory = InventoryManager.Instance;
            if (world == null || inventory == null || world.IsWoodcutterStarterKitGranted) return false;
            if (Object.FindObjectsByType<TimberTreeInstance>().Length == 0) return false;

            (string itemId, int amount)[] kit =
            {
                (WoodcutterContent.ToolBillhook, 1),
                (WoodcutterContent.Whetstone, 2),
                (WoodcutterContent.ResinGrip, 2)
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

            world.MarkWoodcutterStarterKitGranted();
            var hud = HUDManager.Instance;
            if (hud != null) hud.ShowNotificationKey("wood.starter.kit", 4f);
            Debug.Log($"<color=#00FF99><b>[Woodcutter Bootstrap]</b></color> Maruthan granted {granted} starter forestry supplies.");
            return true;
        }

        private static bool IsAgasthyamalaiContext()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName.IndexOf("Agasthyamalai", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;

            string regionId = RegionalSceneManager.Instance != null
                ? RegionalSceneManager.Instance.ActiveRegionId
                : string.Empty;
            return string.Equals(regionId, ForestRegionId, System.StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(regionId, "agasthyamalai_wilds", System.StringComparison.OrdinalIgnoreCase);
        }

        private static void EnsureTimberTrees()
        {
            for (int i = 0; i < SceneTreeMap.Length; i++)
            {
                var spec = SceneTreeMap[i];
                GameObject treeGo = GameObject.Find(spec.objectName);
                if (treeGo == null) continue;

                var tree = treeGo.GetComponent<TimberTreeInstance>();
                if (tree == null)
                {
                    tree = treeGo.AddComponent<TimberTreeInstance>();
                    tree.ConfigureForBootstrap(spec.treeId, ForestRegionId, spec.speciesId);
                }
                else
                {
                    tree.EnsureConfiguration();
                }

                // Ensure reachable interaction trigger even around thick canopy trees.
                var existingCollider = treeGo.GetComponent<BoxCollider>();
                if (existingCollider == null)
                {
                    var col = treeGo.AddComponent<BoxCollider>();
                    col.isTrigger = true;
                    col.center = new Vector3(0f, 1.2f, 0f);
                    col.size = new Vector3(2.2f, 2.4f, 2.2f);
                }
            }
        }

        private static VendorInteraction EnsureForesterVendor()
        {
            NPCCharacter forester = null;
            var npcs = Object.FindObjectsByType<NPCCharacter>();
            for (int i = 0; i < npcs.Length; i++)
            {
                var npc = npcs[i];
                if (npc == null) continue;
                if (string.Equals(npc.NpcId, ForesterNpcId, System.StringComparison.OrdinalIgnoreCase) ||
                    npc.DisplayNameEn.IndexOf("Maruthan", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    forester = npc;
                    break;
                }
            }

            if (forester == null) return null;

            if (string.IsNullOrEmpty(forester.DisplayNameTa) || forester.DisplayNameTa.IndexOf('à') >= 0)
            {
                forester.SetDisplayNameTa("மருதன் (வனக்காவலர்)");
            }

            var vendorSystem = forester.GetComponent<VendorSystem>();
            if (vendorSystem == null) vendorSystem = forester.gameObject.AddComponent<VendorSystem>();
            vendorSystem.vendorId = ForesterNpcId;
            vendorSystem.vendorName = "Maruthan";

            var vendor = forester.GetComponent<VendorInteraction>();
            if (vendor == null) vendor = forester.gameObject.AddComponent<VendorInteraction>();

            if (!HasWoodcutterStock(vendor))
            {
                vendor.ApplyConfiguration(1800, 6000, BuildSellStock(), BuildBuyStock());
            }

            return vendor;
        }

        private static bool HasWoodcutterStock(VendorInteraction vendor)
        {
            if (vendor == null || vendor.SellStock.Count < 4 || vendor.BuyStock.Count < 8) return false;
            bool hasAxe = false;
            for (int i = 0; i < vendor.SellStock.Count; i++)
            {
                if (string.Equals(vendor.SellStock[i]?.itemId, WoodcutterContent.ToolIronAxe, System.StringComparison.OrdinalIgnoreCase))
                {
                    hasAxe = true;
                    break;
                }
            }
            return hasAxe;
        }

        private static List<VendorStockItem> BuildSellStock()
        {
            return new List<VendorStockItem>
            {
                Stock(WoodcutterContent.ToolBillhook, "Forest Billhook", "காட்டு வெட்டுக்கத்தி", 45, 4, 8),
                Stock(WoodcutterContent.ToolIronAxe, "Iron Woodcutting Axe", "இரும்பு கோடரி", 110, 3, 6),
                Stock(WoodcutterContent.Whetstone, "Silica Whetstone", "சாணைக்கல்", 16, 20, 40),
                Stock(WoodcutterContent.ResinGrip, "Pine Resin Grip", "பிசின் கைப்பிடி", 18, 20, 40)
            };
        }

        private static List<VendorStockItem> BuildBuyStock()
        {
            // Payout is multiplied by VendorSystem.baseBuyMultiplier (0.5), so processed timber
            // earns noticeably more per log pair than raw logs.
            return new List<VendorStockItem>
            {
                Stock(WoodcutterContent.LogFuelwood, "Dry Scrub Fuelwood", "விறகுக் கட்டை", 20, 0, 80),
                Stock(WoodcutterContent.LogBamboo, "Hill Bamboo Culm", "மலை மூங்கில்", 24, 0, 80),
                Stock(WoodcutterContent.LogTeak, "Shola Teak Log", "தேக்கு மரம்", 48, 0, 60),
                Stock(WoodcutterContent.LogVengai, "Heartwood Vengai Log", "வேங்கை மரம்", 64, 0, 40),
                Stock(WoodcutterContent.TimberFirewoodBundle, "Split Firewood Bundle", "பிளந்த விறகு கட்டு", 48, 0, 60),
                Stock(WoodcutterContent.TimberBambooPoles, "Lashed Bamboo Poles", "கட்டப்பட்ட மூங்கில் கம்புகள்", 58, 0, 60),
                Stock(WoodcutterContent.TimberTeakPlank, "Planed Teak Plank", "தேக்குப் பலகை", 110, 0, 50),
                Stock(WoodcutterContent.TimberVengaiBeam, "Dressed Vengai Beam", "வேங்கை உத்திரம்", 150, 0, 40)
            };
        }

        private static VendorStockItem Stock(string itemId, string nameEn, string nameTa, int unitPrice, int qty, int maxQty)
        {
            return new VendorStockItem
            {
                itemId = itemId,
                displayNameEn = nameEn,
                displayNameTa = nameTa,
                unitPrice = unitPrice,
                quantity = qty,
                maxQuantity = maxQty
            };
        }

        private static void EnsureForestryCamp(VendorInteraction vendor)
        {
            GameObject root = GameObject.Find(CampContainerName);
            if (root == null)
            {
                root = new GameObject(CampContainerName);
                root.transform.position = Vector3.zero;
            }

            Shader lit = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");

            // 1. Timber Sawhorse Workbench
            GameObject sawhorse = EnsureProp(root.transform, "Woodcutter_Sawhorse", new Vector3(-3.5f, 0.45f, 3.5f),
                new Vector3(1.6f, 0.9f, 0.9f), PrimitiveType.Cube, lit, new Color(0.45f, 0.28f, 0.14f));
            if (sawhorse.GetComponent<WoodcutterStationInteractable>() == null)
            {
                sawhorse.AddComponent<WoodcutterStationInteractable>();
            }

            // 2. Camp Whetstone Wheel
            GameObject wheel = EnsureProp(root.transform, "Woodcutter_Whetstone", new Vector3(-5.2f, 0.55f, 2.0f),
                new Vector3(0.75f, 0.55f, 0.75f), PrimitiveType.Cylinder, lit, new Color(0.45f, 0.48f, 0.50f));
            var wheelRoutine = wheel.GetComponent<WoodcutterRoutineInteractable>() ?? wheel.AddComponent<WoodcutterRoutineInteractable>();
            wheelRoutine.Configure(WoodcutterRoutineInteractable.RoutineAction.WhetstoneWheel);

            // 3. Forester Camp Shelter (Morning/Afternoon/Evening progression)
            GameObject shelter = EnsureProp(root.transform, "Woodcutter_CampShelter", new Vector3(-4.5f, 0.6f, -3.5f),
                new Vector3(2.2f, 1.2f, 1.6f), PrimitiveType.Cube, lit, new Color(0.32f, 0.24f, 0.16f));
            var campRoutine = shelter.GetComponent<WoodcutterRoutineInteractable>() ?? shelter.AddComponent<WoodcutterRoutineInteractable>();
            campRoutine.Configure(WoodcutterRoutineInteractable.RoutineAction.CampfireRest);

            // 4. Supply Rack (Buy tools/whetstones/resin)
            GameObject rack = EnsureProp(root.transform, "Woodcutter_SupplyRack", new Vector3(3.2f, 0.65f, 2.5f),
                new Vector3(1.3f, 1.3f, 0.6f), PrimitiveType.Cube, lit, new Color(0.38f, 0.26f, 0.15f));
            var buyLedger = rack.GetComponent<WoodcutterVendorInteractable>() ?? rack.AddComponent<WoodcutterVendorInteractable>();
            buyLedger.Configure(WoodcutterVendorInteractable.DepotMode.BuySupplies, vendor);

            // 5. Timber Depot Stack (Sell logs & planks)
            GameObject depot = EnsureProp(root.transform, "Woodcutter_TimberDepot", new Vector3(5.2f, 0.55f, 1.4f),
                new Vector3(1.8f, 1.1f, 1.4f), PrimitiveType.Cube, lit, new Color(0.50f, 0.34f, 0.18f));
            var sellLedger = depot.GetComponent<WoodcutterVendorInteractable>() ?? depot.AddComponent<WoodcutterVendorInteractable>();
            sellLedger.Configure(WoodcutterVendorInteractable.DepotMode.SellTimber, vendor);
        }

        private static GameObject EnsureProp(Transform parent, string name, Vector3 pos, Vector3 scale,
            PrimitiveType primitive, Shader shader, Color color)
        {
            Transform existing = parent.Find(name);
            if (existing != null) return existing.gameObject;

            var go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;

            if (shader != null)
            {
                var mat = new Material(shader) { name = name + "_Mat" };
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = mat;
            }

            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1.5f, 1.5f, 1.5f);
            return go;
        }
    }
}
