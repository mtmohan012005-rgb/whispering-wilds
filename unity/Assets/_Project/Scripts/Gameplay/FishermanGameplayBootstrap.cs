using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using WhisperingWilds.Data;
using WhisperingWilds.Economy;
using WhisperingWilds.Inventory;
using WhisperingWilds.NPC;
using WhisperingWilds.Persistence;
using WhisperingWilds.UI;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Wires Phase 1D Fisherman daily-life gameplay into the Pichavaram Wetlands scene.
    /// Anchors fishing spots along <c>Wooden_Boat_Dock</c> and <c>mangrove_boat</c>, adds
    /// a mud-crab trap, dockside karuvadu drying rack, tide-bell shelter, net-mending bench,
    /// configures Mani's <see cref="VendorInteraction"/>, and attaches <see cref="FishermanStatusHUD"/>.
    /// Completely idempotent across scene loads and save restoration.
    /// </summary>
    public static class FishermanGameplayBootstrap
    {
        public const string FisheryRegionId = "pichavaram";
        public const string DockContainerName = "Phase1D_Pichavaram_Fishery";
        public const string FishermanNpcId = "mani_fisher";

        public static bool EnsurePichavaramFishery()
        {
            FishermanContent.EnsureInitialized();

            if (!IsPichavaramContext()) return false;
            if (GameObject.Find("Wooden_Boat_Dock") == null && GameObject.Find("Tidal_Estuary_Water") == null)
            {
                return false;
            }

            VendorInteraction vendor = EnsureFishermanVendor();
            EnsureDockFisheryStations(vendor);

            if (Application.isPlaying)
            {
                FishermanStatusHUD.EnsureAttachedToHUDCanvas();
            }

            Debug.Log("<color=#44DDFF><b>[Fisherman Bootstrap]</b></color> Pichavaram fishery dock, spots, drying rack, and Mani trade are ready.");
            return true;
        }

        public static bool GrantStarterKitIfNeeded()
        {
            FishermanContent.EnsureInitialized();

            var world = WorldPersistenceManager.Instance;
            var inventory = InventoryManager.Instance;
            if (world == null || inventory == null || world.IsFishermanStarterKitGranted) return false;
            if (Object.FindObjectsByType<FishingSpotInteractable>().Length == 0) return false;

            (string itemId, int amount)[] kit =
            {
                (FishermanContent.GearBambooRod, 1),
                (FishermanContent.BaitEarthworm, 5),
                (FishermanContent.SaltPack, 2),
                (FishermanContent.CrabTrap, 1)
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

            world.MarkFishermanStarterKitGranted();
            var hud = HUDManager.Instance;
            if (hud != null) hud.ShowNotificationKey("fish.starter.kit", 4f);
            Debug.Log($"<color=#00FF99><b>[Fisherman Bootstrap]</b></color> Mani granted {granted} starter fishing supplies.");
            return true;
        }

        private static bool IsPichavaramContext()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName.IndexOf("Pichavaram", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;

            string regionId = RegionalSceneManager.Instance != null
                ? RegionalSceneManager.Instance.ActiveRegionId
                : string.Empty;
            return string.Equals(regionId, FisheryRegionId, System.StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(regionId, "pichavaram_wetlands", System.StringComparison.OrdinalIgnoreCase);
        }

        private static VendorInteraction EnsureFishermanVendor()
        {
            NPCCharacter fisher = null;
            var npcs = Object.FindObjectsByType<NPCCharacter>();
            for (int i = 0; i < npcs.Length; i++)
            {
                var npc = npcs[i];
                if (npc == null) continue;
                if (string.Equals(npc.NpcId, FishermanNpcId, System.StringComparison.OrdinalIgnoreCase) ||
                    npc.DisplayNameEn.IndexOf("Mani", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    fisher = npc;
                    break;
                }
            }

            if (fisher == null) return null;

            if (string.IsNullOrEmpty(fisher.DisplayNameTa) || fisher.DisplayNameTa.IndexOf('à') >= 0)
            {
                fisher.SetDisplayNameTa("மணி (மீனவர்)");
            }

            if (fisher.GetComponent<Collider>() == null)
            {
                var col = fisher.gameObject.AddComponent<CapsuleCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 1.0f, 0f);
                col.radius = 0.55f;
                col.height = 2.0f;
            }

            var vendorSystem = fisher.GetComponent<VendorSystem>();
            if (vendorSystem == null) vendorSystem = fisher.gameObject.AddComponent<VendorSystem>();
            vendorSystem.vendorId = FishermanNpcId;
            vendorSystem.vendorName = "Mani";

            var vendor = fisher.GetComponent<VendorInteraction>();
            if (vendor == null) vendor = fisher.gameObject.AddComponent<VendorInteraction>();

            if (!HasFishermanStock(vendor))
            {
                vendor.ApplyConfiguration(1800, 6500, BuildSellStock(), BuildBuyStock());
            }

            return vendor;
        }

        private static bool HasFishermanStock(VendorInteraction vendor)
        {
            if (vendor == null || vendor.SellStock.Count < 6 || vendor.BuyStock.Count < 9) return false;
            bool hasNet = false;
            for (int i = 0; i < vendor.SellStock.Count; i++)
            {
                if (string.Equals(vendor.SellStock[i]?.itemId, FishermanContent.GearCastNet, System.StringComparison.OrdinalIgnoreCase))
                {
                    hasNet = true;
                    break;
                }
            }
            return hasNet;
        }

        private static List<VendorStockItem> BuildSellStock()
        {
            return new List<VendorStockItem>
            {
                Stock(FishermanContent.GearBambooRod, "Bamboo Creek Rod", "மூங்கில் தூண்டில்", 40, 4, 8),
                Stock(FishermanContent.GearCastNet, "Weighted Cast Net", "வீசு வலை", 120, 3, 6),
                Stock(FishermanContent.BaitEarthworm, "Creek Earthworm Bait", "மண்புழு இரை", 6, 30, 60),
                Stock(FishermanContent.BaitPrawnPaste, "Spiced Prawn Bait", "இறால் பசை இரை", 14, 20, 40),
                Stock(FishermanContent.SaltPack, "Coastal Sea Salt Pack", "கடல் உப்பு பொட்டலம்", 10, 30, 60),
                Stock(FishermanContent.CrabTrap, "Woven Mud Crab Trap", "நண்டு கூடு", 35, 5, 10)
            };
        }

        private static List<VendorStockItem> BuildBuyStock()
        {
            return new List<VendorStockItem>
            {
                Stock(FishermanContent.FishMullet, "Estuary Grey Mullet", "மடவை மீன்", 24, 0, 80),
                Stock(FishermanContent.FishPearlspot, "Backwater Pearlspot", "கரிமீன்", 34, 0, 80),
                Stock(FishermanContent.FishTigerPrawn, "Pichavaram Tiger Prawn", "வரி இறால்", 44, 0, 80),
                Stock(FishermanContent.FishHilsa, "Kaveri Hilsa Shad", "உள்ளம் மீன்", 70, 0, 50),
                Stock(FishermanContent.FishMudCrab, "Mangrove Mud Crab", "கழி நண்டு", 62, 0, 50),
                Stock(FishermanContent.CuredMullet, "Sun-Dried Mullet Karuvadu", "மடவை கருவாடு", 68, 0, 60),
                Stock(FishermanContent.CuredPearlspot, "Cured Karimeen Cutlet", "கரிமீன் கருவாடு", 96, 0, 60),
                Stock(FishermanContent.CuredPrawns, "Salt-Pickled Prawns", "உப்பு இறால்", 118, 0, 60),
                Stock(FishermanContent.CuredHilsa, "Cured Hilsa Fillet", "பதப்படுத்திய உள்ளம் மீன்", 168, 0, 40)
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

        private static void EnsureDockFisheryStations(VendorInteraction vendor)
        {
            GameObject root = GameObject.Find(DockContainerName);
            if (root == null)
            {
                root = new GameObject(DockContainerName);
                root.transform.position = Vector3.zero;
            }

            Shader lit = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");

            // 1. Five Fishing Spots anchored around Wooden_Boat_Dock & moored mangrove boat
            EnsureFishingSpot(root.transform, "FishSpot_EastCreek", FishingWaterCatalog.SpotEastCreek,
                new Vector3(3.6f, 0.35f, 1.5f), lit, new Color(0.16f, 0.56f, 0.68f));
            EnsureFishingSpot(root.transform, "FishSpot_SouthChannel", FishingWaterCatalog.SpotSouthChannel,
                new Vector3(0.0f, 0.35f, -7.2f), lit, new Color(0.10f, 0.42f, 0.62f));
            EnsureFishingSpot(root.transform, "FishSpot_BoatEdge", FishingWaterCatalog.SpotBoatEdge,
                new Vector3(-3.4f, 0.35f, 3.8f), lit, new Color(0.20f, 0.60f, 0.70f));
            EnsureFishingSpot(root.transform, "FishSpot_NorthShade", FishingWaterCatalog.SpotNorthShade,
                new Vector3(2.8f, 0.35f, 7.2f), lit, new Color(0.18f, 0.58f, 0.62f));
            EnsureFishingSpot(root.transform, "FishSpot_Sandbar", FishingWaterCatalog.SpotSandbar,
                new Vector3(-3.4f, 0.35f, -5.0f), lit, new Color(0.26f, 0.62f, 0.64f));

            // 2. Woven Mangrove Crab Trap beside moored boat
            GameObject trapGo = EnsureProp(root.transform, "Fisherman_CrabTrap", new Vector3(-3.3f, 0.45f, 0.8f),
                new Vector3(0.85f, 0.45f, 0.85f), PrimitiveType.Cylinder, lit, new Color(0.46f, 0.34f, 0.18f));
            var trap = trapGo.GetComponent<CrabTrapInteractable>() ?? trapGo.AddComponent<CrabTrapInteractable>();
            if (string.IsNullOrEmpty(trap.TrapId)) trap.Configure("pichavaram_crab_trap_01", FisheryRegionId);

            // 3. Sun-Drying Karuvadu Rack
            GameObject rackGo = EnsureProp(root.transform, "Fisherman_DryingRack", new Vector3(-2.4f, 0.85f, -2.5f),
                new Vector3(1.8f, 0.9f, 0.9f), PrimitiveType.Cube, lit, new Color(0.55f, 0.38f, 0.22f));
            if (rackGo.GetComponent<FishermanDryingRackInteractable>() == null)
            {
                rackGo.AddComponent<FishermanDryingRackInteractable>();
            }

            // 4. Dock Net-Mending Bench
            GameObject benchGo = EnsureProp(root.transform, "Fisherman_NetBench", new Vector3(-2.6f, 0.65f, 5.2f),
                new Vector3(1.3f, 0.6f, 0.7f), PrimitiveType.Cube, lit, new Color(0.40f, 0.28f, 0.18f));
            var bench = benchGo.GetComponent<FishermanRoutineInteractable>() ?? benchGo.AddComponent<FishermanRoutineInteractable>();
            bench.Configure(FishermanRoutineInteractable.RoutineAction.NetMendingBench);

            // 5. Tide-Bell Shelter (Morning / Afternoon / Evening / Dawn shift routine)
            GameObject shelterGo = EnsureProp(root.transform, "Fisherman_TideBellShelter", new Vector3(2.8f, 1.0f, -3.5f),
                new Vector3(1.8f, 1.4f, 1.4f), PrimitiveType.Cube, lit, new Color(0.32f, 0.24f, 0.16f));
            var shelter = shelterGo.GetComponent<FishermanRoutineInteractable>() ?? shelterGo.AddComponent<FishermanRoutineInteractable>();
            shelter.Configure(FishermanRoutineInteractable.RoutineAction.TideBellShelter);

            // 6. Tackle & Bait Rack (Buy gear, bait, salt, traps)
            GameObject tackleRack = EnsureProp(root.transform, "Fisherman_TackleRack", new Vector3(2.4f, 0.85f, 1.6f),
                new Vector3(1.2f, 1.1f, 0.6f), PrimitiveType.Cube, lit, new Color(0.38f, 0.26f, 0.16f));
            var buyVendor = tackleRack.GetComponent<FishermanVendorInteractable>() ?? tackleRack.AddComponent<FishermanVendorInteractable>();
            buyVendor.Configure(FishermanVendorInteractable.DockVendorMode.BuyTackleAndBait, vendor);

            // 7. Catch & Karuvadu Basket (Sell fresh & cured seafood)
            GameObject basketGo = EnsureProp(root.transform, "Fisherman_CatchBasket", new Vector3(2.5f, 0.65f, 4.4f),
                new Vector3(1.1f, 0.65f, 1.1f), PrimitiveType.Cylinder, lit, new Color(0.56f, 0.42f, 0.22f));
            var sellVendor = basketGo.GetComponent<FishermanVendorInteractable>() ?? basketGo.AddComponent<FishermanVendorInteractable>();
            sellVendor.Configure(FishermanVendorInteractable.DockVendorMode.SellSeafood, vendor);
        }

        private static void EnsureFishingSpot(Transform parent, string name, string spotId,
            Vector3 pos, Shader shader, Color color)
        {
            GameObject go = EnsureProp(parent, name, pos, new Vector3(1.2f, 0.16f, 1.2f), PrimitiveType.Cylinder, shader, color);
            var spot = go.GetComponent<FishingSpotInteractable>();
            if (spot == null)
            {
                spot = go.AddComponent<FishingSpotInteractable>();
                spot.ConfigureForBootstrap(spotId, FisheryRegionId);
            }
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
            trigger.size = new Vector3(1.8f, 1.8f, 1.8f);
            return go;
        }
    }
}
