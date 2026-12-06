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
    /// Wires Phase 1E Livestock &amp; Dairy daily-life gameplay into the authored Thanjavur Delta scene.
    /// Anchors pens, stone water trough, dairy churn, fodder loft, and shed routine lantern around
    /// <c>cattle_shed</c> (14,0,20) and binds dairy sales onto the existing <c>bullock_cart</c> (6,0,12).
    /// Zero duplicate 3D assets; idempotent across scene loads and save restoration.
    /// </summary>
    public static class LivestockGameplayBootstrap
    {
        public const string LivestockRegionId = "delta";
        public const string ShedContainerName = "Phase1E_Thanjavur_Livestock";
        public const string HerderNpcId = "kalaiyarasi_herder";
        public const string HerderObjectName = "Kalaiyarasi (Dairy Keeper)";

        private const string ShedAnchorName = "cattle_shed";
        private const string BullockCartName = "bullock_cart";

        public static bool EnsureThanjavurLivestock()
        {
            LivestockContent.EnsureInitialized();

            if (!IsThanjavurContext()) return false;
            GameObject shed = GameObject.Find(ShedAnchorName);
            if (shed == null) return false;

            VendorInteraction herderVendor = EnsureHerderVendor(shed.transform.position);
            EnsureCattleShedStations(shed.transform.position, herderVendor);

            if (Application.isPlaying)
            {
                LivestockStatusHUD.EnsureAttachedToHUDCanvas();
            }

            Debug.Log("<color=#FFCC55><b>[Livestock Bootstrap]</b></color> Thanjavur cattle shed, four pens, dairy churn, bullock cart depot, and Kalaiyarasi cooperative ready.");
            return true;
        }

        public static bool GrantStarterKitIfNeeded()
        {
            LivestockContent.EnsureInitialized();

            var world = WorldPersistenceManager.Instance;
            var inventory = InventoryManager.Instance;
            if (world == null || inventory == null || world.IsLivestockStarterKitGranted) return false;
            if (Object.FindObjectsByType<LivestockPenInteractable>().Length == 0) return false;

            (string itemId, int amount)[] kit =
            {
                (LivestockContent.MilkPail, 1),
                (LivestockContent.FodderBundle, 4),
                (LivestockContent.PoultryGrain, 4),
                (LivestockContent.HerbalTonic, 2)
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

            world.MarkLivestockStarterKitGranted();
            var hud = HUDManager.Instance;
            if (hud != null) hud.ShowNotificationKey("livestock.starter.kit", 4f);
            Debug.Log($"<color=#00FF99><b>[Livestock Bootstrap]</b></color> Kalaiyarasi granted {granted} starter dairy supplies.");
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
                   string.Equals(regionId, LivestockRegionId, System.StringComparison.OrdinalIgnoreCase);
        }

        private static VendorInteraction EnsureHerderVendor(Vector3 shedPos)
        {
            NPCCharacter herder = null;
            var npcs = Object.FindObjectsByType<NPCCharacter>();
            for (int i = 0; i < npcs.Length; i++)
            {
                var npc = npcs[i];
                if (npc == null) continue;
                if (string.Equals(npc.NpcId, HerderNpcId, System.StringComparison.OrdinalIgnoreCase) ||
                    npc.DisplayNameEn.IndexOf("Kalaiyarasi", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    herder = npc;
                    break;
                }
            }

            if (herder == null)
            {
                GameObject herderGo = new GameObject(HerderObjectName);
                herderGo.transform.position = shedPos + new Vector3(-2.6f, 0f, -2.5f);
                herderGo.AddComponent<NPCNavigationController>();
                herder = herderGo.AddComponent<NPCCharacter>();
                herder.SetCharacterProfile("Kalaiyarasi (Dairy Keeper)", "கலையரசி (பால் பண்ணையாளர்)",
                    "Thanjavur Cattle Shed", "Tends Kangayam cattle, dairy buffaloes, and courtyard poultry near Arumugam's farm.");

                // Ensure valid npcId override matching HerderNpcId (SetCharacterProfile strips parentheses)
                var idField = typeof(NPCCharacter).GetField("npcId", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                idField?.SetValue(herder, HerderNpcId);
            }

            if (string.IsNullOrEmpty(herder.DisplayNameTa) || herder.DisplayNameTa.IndexOf('à') >= 0)
            {
                herder.SetDisplayNameTa("கலையரசி (பால் பண்ணையாளர்)");
            }

            if (herder.GetComponent<Collider>() == null)
            {
                var col = herder.gameObject.AddComponent<CapsuleCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 1.0f, 0f);
                col.radius = 0.55f;
                col.height = 2.0f;
            }

            var vendorSystem = herder.GetComponent<VendorSystem>() ?? herder.gameObject.AddComponent<VendorSystem>();
            vendorSystem.vendorId = HerderNpcId;
            vendorSystem.vendorName = "Kalaiyarasi";

            var vendor = herder.GetComponent<VendorInteraction>() ?? herder.gameObject.AddComponent<VendorInteraction>();
            if (!HasLivestockStock(vendor))
            {
                vendor.ApplyConfiguration(2000, 7500, BuildSellStock(), BuildBuyStock());
            }

            return vendor;
        }

        private static bool HasLivestockStock(VendorInteraction vendor)
        {
            if (vendor == null || vendor.SellStock.Count < 4 || vendor.BuyStock.Count < 8) return false;
            for (int i = 0; i < vendor.BuyStock.Count; i++)
            {
                if (string.Equals(vendor.BuyStock[i]?.itemId, LivestockContent.GoldenGhee, System.StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static List<VendorStockItem> BuildSellStock()
        {
            return new List<VendorStockItem>
            {
                Stock(LivestockContent.MilkPail, "Brass Milk Kudam", "பித்தளை பால் குடம்", 55, 2, 4),
                Stock(LivestockContent.FodderBundle, "Paddy Straw & Green Fodder", "வைக்கோல் மற்றும் பசுந்தீவனம்", 10, 30, 60),
                Stock(LivestockContent.PoultryGrain, "Broken Rice & Millet Feed", "குருணைத் தீவனம்", 8, 30, 60),
                Stock(LivestockContent.HerbalTonic, "Siddha Herbal Shed Tonic", "மூலிகை கால்நடை மருந்து", 22, 16, 30)
            };
        }

        private static List<VendorStockItem> BuildBuyStock()
        {
            return new List<VendorStockItem>
            {
                Stock(LivestockContent.FreshMilk, "Fresh Kangayam Milk", "பசும்பால்", 26, 0, 80),
                Stock(LivestockContent.BuffaloMilk, "Rich Buffalo Milk", "எருமைப் பால்", 32, 0, 80),
                Stock(LivestockContent.GoatMilk, "Village Goat Milk", "ஆட்டுப் பால்", 28, 0, 80),
                Stock(LivestockContent.CountryEggs, "Country Hen Eggs", "நாட்டுக்கோழி முட்டை", 22, 0, 80),
                Stock(LivestockContent.ShedManure, "Dried Shed Manure", "சாண உரம்", 12, 0, 80),
                Stock(LivestockContent.ClayPotCurd, "Clay-Pot Farm Curd", "மண்பானை தயிர்", 64, 0, 60),
                Stock(LivestockContent.ChurnedButter, "Hand-Churned Butter", "மத்து வெண்ணெய்", 78, 0, 50),
                Stock(LivestockContent.GoldenGhee, "Clarified Golden Ghee", "சுத்தமான நெய்", 185, 0, 40)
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

        private static void EnsureCattleShedStations(Vector3 shedPos, VendorInteraction herderVendor)
        {
            GameObject root = GameObject.Find(ShedContainerName);
            if (root == null)
            {
                root = new GameObject(ShedContainerName);
                root.transform.position = Vector3.zero;
            }

            Shader lit = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");

            // 1. Four authentic Village Pens anchored cleanly around cattle_shed (14,0,20)
            EnsureLivestockPen(root.transform, "LivestockPen_KangayamCow", LivestockCatalog.PenKangayamCow, LivestockCatalog.SpeciesCow,
                shedPos + new Vector3(-2.2f, 0.5f, 1.0f), new Vector3(1.6f, 0.9f, 1.2f), lit, new Color(0.68f, 0.65f, 0.60f));
            EnsureLivestockPen(root.transform, "LivestockPen_MurrahBuffalo", LivestockCatalog.PenMurrahBuffalo, LivestockCatalog.SpeciesBuffalo,
                shedPos + new Vector3(2.2f, 0.5f, 1.0f), new Vector3(1.7f, 0.95f, 1.3f), lit, new Color(0.22f, 0.22f, 0.25f));
            EnsureLivestockPen(root.transform, "LivestockPen_KodiyaduGoat", LivestockCatalog.PenKodiyaduGoat, LivestockCatalog.SpeciesGoat,
                shedPos + new Vector3(-2.4f, 0.38f, 4.0f), new Vector3(1.1f, 0.7f, 0.9f), lit, new Color(0.56f, 0.44f, 0.30f));
            EnsureLivestockPen(root.transform, "LivestockPen_CountryHens", LivestockCatalog.PenCountryHenCoop, LivestockCatalog.SpeciesHen,
                shedPos + new Vector3(2.4f, 0.35f, 4.0f), new Vector3(1.1f, 0.65f, 0.95f), lit, new Color(0.62f, 0.38f, 0.20f));

            // 2. Stone Water Trough beside the shed
            GameObject troughGo = EnsureProp(root.transform, "Livestock_WaterTrough", shedPos + new Vector3(0.0f, 0.35f, -2.0f),
                new Vector3(1.8f, 0.55f, 0.8f), PrimitiveType.Cube, lit, new Color(0.35f, 0.52f, 0.60f));
            var trough = troughGo.GetComponent<LivestockRoutineInteractable>() ?? troughGo.AddComponent<LivestockRoutineInteractable>();
            trough.Configure(LivestockRoutineInteractable.LivestockRoutineAction.WaterTrough);

            // 3. Dairy Churn & Compost Vat beside the shed entrance
            GameObject churnGo = EnsureProp(root.transform, "Livestock_DairyChurn", shedPos + new Vector3(-1.4f, 0.55f, -2.4f),
                new Vector3(0.85f, 0.9f, 0.85f), PrimitiveType.Cylinder, lit, new Color(0.76f, 0.56f, 0.22f));
            if (churnGo.GetComponent<DairyChurnInteractable>() == null)
            {
                churnGo.AddComponent<DairyChurnInteractable>();
            }

            // 4. Shed Routine Lantern (Morning turnout / Afternoon shade / Evening lockup & Dawn milking)
            GameObject lanternGo = EnsureProp(root.transform, "Livestock_ShedRoutineLantern", shedPos + new Vector3(1.6f, 1.0f, -2.4f),
                new Vector3(0.6f, 1.4f, 0.6f), PrimitiveType.Cube, lit, new Color(0.45f, 0.32f, 0.18f));
            var lantern = lanternGo.GetComponent<LivestockRoutineInteractable>() ?? lanternGo.AddComponent<LivestockRoutineInteractable>();
            lantern.Configure(LivestockRoutineInteractable.LivestockRoutineAction.ShedRoutineLantern);

            // 5. Fodder Loft Rack (Buy fodder, poultry grain, Siddha tonic, brass milk kudam)
            GameObject fodderRack = EnsureProp(root.transform, "Livestock_FodderRack", shedPos + new Vector3(3.4f, 0.7f, -1.6f),
                new Vector3(1.3f, 1.0f, 0.8f), PrimitiveType.Cube, lit, new Color(0.60f, 0.50f, 0.24f));
            var buyDepot = fodderRack.GetComponent<LivestockVendorInteractable>() ?? fodderRack.AddComponent<LivestockVendorInteractable>();
            buyDepot.Configure(LivestockVendorInteractable.LivestockDepotMode.BuyFeedAndTonic, herderVendor);

            // 6. Bind Dairy & Compost Sale Ledger directly onto existing authored bullock_cart!
            GameObject bullockCart = GameObject.Find(BullockCartName);
            if (bullockCart != null)
            {
                var sellDepot = bullockCart.GetComponent<LivestockVendorInteractable>() ?? bullockCart.AddComponent<LivestockVendorInteractable>();
                sellDepot.Configure(LivestockVendorInteractable.LivestockDepotMode.SellDairyAndProduce, herderVendor);
                if (bullockCart.GetComponentInChildren<Collider>() == null)
                {
                    var col = bullockCart.AddComponent<BoxCollider>();
                    col.isTrigger = true;
                    col.size = new Vector3(2.4f, 1.8f, 3.0f);
                }
            }
        }

        private static void EnsureLivestockPen(Transform parent, string name, string penId, string speciesId,
            Vector3 pos, Vector3 scale, Shader shader, Color color)
        {
            GameObject go = EnsureProp(parent, name, pos, scale, PrimitiveType.Cube, shader, color);
            var pen = go.GetComponent<LivestockPenInteractable>();
            if (pen == null)
            {
                pen = go.AddComponent<LivestockPenInteractable>();
                pen.ConfigureForBootstrap(penId, LivestockRegionId, speciesId);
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
