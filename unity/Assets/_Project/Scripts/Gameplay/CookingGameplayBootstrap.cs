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
    /// Idempotently wires Phase 2 Cooking &amp; Food Production kitchens (Ammi-Kallu prep table,
    /// Viragu Aduppu clay hearth, Earthen Cool-Pot storage safe, pantry spice stall &amp; eatery counter)
    /// across authored Tamil Nadu regions without creating duplicate assets or disturbing existing quests.
    /// </summary>
    public static class CookingGameplayBootstrap
    {
        public const string ChennaiKitchenContainer = "Phase2_Chennai_Kitchen";
        public const string ThanjavurKitchenContainer = "Phase2_Thanjavur_Kitchen";
        public const string PichavaramKitchenContainer = "Phase2_Pichavaram_Kitchen";
        public const string ChettinadKitchenContainer = "Phase2_Chettinad_Kitchen";
        public const string NilgirisKitchenContainer = "Phase2_Nilgiris_Kitchen";

        public static bool EnsureActiveRegionKitchen()
        {
            CookingContent.EnsureInitialized();

            bool wired = EnsureChennaiKitchen()
                      || EnsureThanjavurKitchen()
                      || EnsurePichavaramKitchen()
                      || EnsureChettinadKitchen()
                      || EnsureNilgirisKitchen();

            if (wired && Application.isPlaying)
            {
                PlayerVitalsManager.EnsureInstance();
                CookingStatusHUD.EnsureAttachedToHUDCanvas();
                PlayerVitalsHUD.EnsureAttachedToHUDCanvas();
            }

            return wired;
        }

        public static bool EnsureChennaiKitchen()
        {
            CookingContent.EnsureInitialized();
            if (!IsRegionScene("Chennai", "chennai")) return false;

            GameObject teaAnchor = GameObject.Find("NPCAnchor_chennai_tea_kadai");
            GameObject spawn = GameObject.Find("SpawnPoint");
            Vector3 anchor = teaAnchor != null ? teaAnchor.transform.position : (spawn != null ? spawn.transform.position + new Vector3(4f, 0f, 3f) : new Vector3(4f, 0f, 4f));

            VendorInteraction vendor = ResolveOrCreateCulinaryVendor(
                CookingCatalog.RegionChennai,
                "chennai_tea_kadai",
                "Kannan",
                "Kannan (Tea Kadai & Eatery)",
                "கண்ணன் (தேநீர்க்கடை)",
                "Chennai George Town",
                anchor + new Vector3(1.5f, 0f, 0f));

            BuildKitchenCluster(
                ChennaiKitchenContainer,
                CookingCatalog.RegionChennai,
                anchor + new Vector3(0f, 0f, 2.2f),
                CookingCatalog.PrepChennai,
                CookingCatalog.HearthChennai,
                CookingCatalog.StorageChennai,
                vendor,
                startSheltered: true);

            return true;
        }

        public static bool EnsureThanjavurKitchen()
        {
            CookingContent.EnsureInitialized();
            if (!IsRegionScene("Thanjavur", "thanjavur", "delta")) return false;

            GameObject paddyFloor = GameObject.Find("Paddy_Basin_Floor");
            GameObject cattleShed = GameObject.Find("cattle_shed");
            Vector3 anchor = cattleShed != null
                ? cattleShed.transform.position + new Vector3(-7.5f, 0f, -2.5f)
                : (paddyFloor != null ? paddyFloor.transform.position + new Vector3(-6f, 0f, -6f) : new Vector3(5f, 0f, 14f));

            VendorInteraction vendor = ResolveOrCreateCulinaryVendor(
                CookingCatalog.RegionThanjavur,
                LivestockGameplayBootstrap.HerderNpcId,
                "Kalaiyarasi",
                "Kalaiyarasi (Dairy Keeper)",
                "கலையரசி (பால் பண்ணையாளர்)",
                "Thanjavur Delta",
                anchor + new Vector3(-2.5f, 0f, 0f));

            BuildKitchenCluster(
                ThanjavurKitchenContainer,
                CookingCatalog.RegionThanjavur,
                anchor,
                CookingCatalog.PrepThanjavur,
                CookingCatalog.HearthThanjavur,
                CookingCatalog.StorageThanjavur,
                vendor,
                startSheltered: true);

            return true;
        }

        public static bool EnsurePichavaramKitchen()
        {
            CookingContent.EnsureInitialized();
            if (!IsRegionScene("Pichavaram", "pichavaram")) return false;

            GameObject dock = GameObject.Find("Wooden_Boat_Dock");
            Vector3 anchor = dock != null ? dock.transform.position + new Vector3(4.5f, 0.2f, -3.5f) : new Vector3(6f, 0.3f, 2f);

            VendorInteraction vendor = ResolveOrCreateCulinaryVendor(
                CookingCatalog.RegionPichavaram,
                "mani_fisherman",
                "Mani",
                "Mani (Fisherman & Grill)",
                "மணி (மீனவர்)",
                "Pichavaram Wetlands",
                anchor + new Vector3(-2f, 0f, 0f));

            BuildKitchenCluster(
                PichavaramKitchenContainer,
                CookingCatalog.RegionPichavaram,
                anchor,
                CookingCatalog.PrepPichavaram,
                CookingCatalog.HearthPichavaram,
                CookingCatalog.StoragePichavaram,
                vendor,
                startSheltered: true);

            return true;
        }

        public static bool EnsureChettinadKitchen()
        {
            CookingContent.EnsureInitialized();
            if (!IsRegionScene("Chettinad", "chettinad")) return false;

            GameObject courtyard = GameObject.Find("Courtyard");
            if (courtyard == null) return false;

            // Keep well clear of Courtyard_Desk & Dry_Well quest interactables
            Vector3 anchor = new Vector3(-5.2f, 0f, 3.6f);

            VendorInteraction vendor = ResolveOrCreateCulinaryVendor(
                CookingCatalog.RegionChettinad,
                ChettinadMansionContent.NpcVelu,
                "Velu",
                "Velu (Housekeeper)",
                "வேலு (பாரம்பரியக் கலைஞர்)",
                "Chettinad",
                anchor + new Vector3(1.8f, 0f, -1.2f));

            BuildKitchenCluster(
                ChettinadKitchenContainer,
                CookingCatalog.RegionChettinad,
                anchor,
                CookingCatalog.PrepChettinad,
                CookingCatalog.HearthChettinad,
                CookingCatalog.StorageChettinad,
                vendor,
                startSheltered: true);

            return true;
        }

        public static bool EnsureNilgirisKitchen()
        {
            CookingContent.EnsureInitialized();
            if (!IsRegionScene("Nilgiris", "nilgiris")) return false;

            GameObject spawn = GameObject.Find("SpawnPoint");
            Vector3 anchor = spawn != null ? spawn.transform.position + new Vector3(4.2f, 0f, 2.5f) : new Vector3(4f, 0f, 3f);

            VendorInteraction vendor = ResolveOrCreateCulinaryVendor(
                CookingCatalog.RegionNilgiris,
                "nilgiris_tea_stall_keeper",
                "Selvi",
                "Selvi (Nilgiris Tea Stall)",
                "செல்வி (நீலகிரி தேநீர்க்கடை)",
                "Nilgiris Highlands",
                anchor + new Vector3(2.2f, 0f, 0f));

            BuildKitchenCluster(
                NilgirisKitchenContainer,
                CookingCatalog.RegionNilgiris,
                anchor,
                CookingCatalog.PrepNilgiris,
                CookingCatalog.HearthNilgiris,
                CookingCatalog.StorageNilgiris,
                vendor,
                startSheltered: true);

            return true;
        }

        public static bool GrantStarterKitIfNeeded()
        {
            CookingContent.EnsureInitialized();
            var world = WorldPersistenceManager.Instance;
            var inv = InventoryManager.Instance;
            if (world == null || inv == null || world.IsCookingStarterKitGranted) return false;
            if (Object.FindObjectsByType<CookingHearthInteractable>().Length == 0) return false;

            (string itemId, int qty)[] kit =
            {
                (CookingContent.BlackGram, 3),
                (CookingContent.PigeonPea, 3),
                (CookingContent.TamarindPulp, 3),
                (CookingContent.RoastedMasala, 3),
                (CookingContent.CleanPotWater, 4),
                (WoodcutterContent.TimberFirewoodBundle, 2),
                (CookingContent.DishIdliSambar, 1)
            };

            int granted = 0;
            for (int i = 0; i < kit.Length; i++)
            {
                var item = GameDataCatalog.GetItem(kit[i].itemId);
                if (item == null) continue;
                inv.TryAddItem(item, kit[i].qty, InventoryManager.ItemGrantSource.Rewarded, out int added);
                granted += added;
            }

            if (granted <= 0) return false;

            CookingState.RecordPreparedOrCookedBatch(CookingContent.DishIdliSambar, CulinaryQuality.Home, 1, 1.0f);
            world.MarkCookingStarterKitGranted();
            HUDManager.Instance?.ShowNotificationKey("cooking.starter.kit", 4f);
            return true;
        }

        private static void BuildKitchenCluster(
            string containerName,
            string regionId,
            Vector3 basePos,
            string prepId,
            string hearthId,
            string storageId,
            VendorInteraction vendor,
            bool startSheltered)
        {
            GameObject root = GameObject.Find(containerName);
            if (root == null)
            {
                root = new GameObject(containerName);
                root.transform.position = Vector3.zero;
            }

            Shader lit = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");

            GameObject prepGo = EnsureProp(root.transform, "Kitchen_PrepBench", basePos + new Vector3(-2.4f, 0.50f, 0f),
                new Vector3(1.5f, 0.85f, 0.9f), PrimitiveType.Cube, lit, new Color(0.55f, 0.48f, 0.42f));
            var prep = prepGo.GetComponent<CookingPrepStationInteractable>();
            if (prep == null)
            {
                prep = prepGo.AddComponent<CookingPrepStationInteractable>();
                prep.ConfigureForBootstrap(prepId, regionId);
            }

            GameObject hearthGo = EnsureProp(root.transform, "Kitchen_ClayHearth", basePos,
                new Vector3(1.1f, 0.80f, 1.1f), PrimitiveType.Cylinder, lit, new Color(0.68f, 0.34f, 0.22f));
            var hearth = hearthGo.GetComponent<CookingHearthInteractable>();
            if (hearth == null)
            {
                hearth = hearthGo.AddComponent<CookingHearthInteractable>();
                hearth.ConfigureForBootstrap(hearthId, regionId, startSheltered);
            }

            GameObject storageGo = EnsureProp(root.transform, "Kitchen_CoolPotStorage", basePos + new Vector3(2.2f, 0.50f, 0f),
                new Vector3(1.0f, 0.90f, 1.0f), PrimitiveType.Cylinder, lit, new Color(0.45f, 0.56f, 0.62f));
            var storage = storageGo.GetComponent<CookingStorageInteractable>();
            if (storage == null)
            {
                storage = storageGo.AddComponent<CookingStorageInteractable>();
                storage.ConfigureForBootstrap(storageId, regionId);
            }

            GameObject spiceGo = EnsureProp(root.transform, "Kitchen_PantrySpicesCounter", basePos + new Vector3(-1.3f, 0.50f, -2.1f),
                new Vector3(1.3f, 0.80f, 0.8f), PrimitiveType.Cube, lit, new Color(0.76f, 0.52f, 0.20f));
            var buyCounter = spiceGo.GetComponent<CookingVendorInteractable>() ?? spiceGo.AddComponent<CookingVendorInteractable>();
            buyCounter.Configure(CookingVendorInteractable.CounterMode.BuyPantrySpices, regionId, vendor);

            GameObject eateryGo = EnsureProp(root.transform, "Kitchen_EateryCounter", basePos + new Vector3(1.3f, 0.50f, -2.1f),
                new Vector3(1.4f, 0.85f, 0.8f), PrimitiveType.Cube, lit, new Color(0.86f, 0.68f, 0.26f));
            var sellCounter = eateryGo.GetComponent<CookingVendorInteractable>() ?? eateryGo.AddComponent<CookingVendorInteractable>();
            sellCounter.Configure(CookingVendorInteractable.CounterMode.SellCookedMeals, regionId, vendor);
        }

        private static VendorInteraction ResolveOrCreateCulinaryVendor(
            string regionId,
            string preferredNpcId,
            string nameToken,
            string nameEn,
            string nameTa,
            string originRegion,
            Vector3 fallbackPos)
        {
            NPCCharacter target = null;
            var npcs = Object.FindObjectsByType<NPCCharacter>();
            for (int i = 0; i < npcs.Length; i++)
            {
                var npc = npcs[i];
                if (npc == null) continue;
                if (string.Equals(npc.NpcId, preferredNpcId, System.StringComparison.OrdinalIgnoreCase) ||
                    npc.DisplayNameEn.IndexOf(nameToken, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    target = npc;
                    break;
                }
            }

            if (target == null)
            {
                // Fallback to any existing VendorInteraction in scene
                var existingVendors = Object.FindObjectsByType<VendorInteraction>();
                if (existingVendors.Length > 0)
                {
                    target = existingVendors[0].GetComponent<NPCCharacter>();
                }
            }

            if (target == null)
            {
                var go = new GameObject(nameEn);
                go.transform.position = fallbackPos;
                go.AddComponent<NPCNavigationController>();
                target = go.AddComponent<NPCCharacter>();
                target.SetCharacterProfile(nameEn, nameTa, originRegion, $"Traditional culinary merchant in {originRegion}.");

                var idField = typeof(NPCCharacter).GetField("npcId", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                idField?.SetValue(target, preferredNpcId);
            }

            if (target.GetComponent<Collider>() == null)
            {
                var col = target.gameObject.AddComponent<CapsuleCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 1.0f, 0f);
                col.radius = 0.55f;
                col.height = 2.0f;
            }

            var vs = target.GetComponent<VendorSystem>() ?? target.gameObject.AddComponent<VendorSystem>();
            if (string.IsNullOrEmpty(vs.vendorId)) vs.vendorId = preferredNpcId;
            if (string.IsNullOrEmpty(vs.vendorName)) vs.vendorName = nameToken;

            var vi = target.GetComponent<VendorInteraction>() ?? target.gameObject.AddComponent<VendorInteraction>();
            vi.AppendStockIfMissing(BuildCulinarySellStock(), BuildCulinaryBuyStock(regionId));
            return vi;
        }

        private static List<VendorStockItem> BuildCulinarySellStock() => new List<VendorStockItem>
        {
            Stock(CookingContent.BlackGram, "Split Urad Black Gram", "உளுந்தம் பருப்பு", 10, 30, 60),
            Stock(CookingContent.PigeonPea, "Toor Dhal Split Peas", "துவரம் பருப்பு", 10, 30, 60),
            Stock(CookingContent.TamarindPulp, "Aged Country Tamarind", "பழைய புளி", 8, 30, 60),
            Stock(CookingContent.RoastedMasala, "Chettinad Roasted Masala", "வறுத்த மசாலாப் பொடி", 16, 25, 50),
            Stock(CookingContent.CleanPotWater, "Clay-Pot Spring Water", "மண்பானைக் குடிநீர்", 5, 40, 80),
            Stock(WoodcutterContent.TimberFirewoodBundle, "Split Firewood Bundle", "உடைத்த விறகுக் கட்டு", 14, 20, 40)
        };

        private static List<VendorStockItem> BuildCulinaryBuyStock(string regionId)
        {
            var list = new List<VendorStockItem>();
            IReadOnlyList<string> dishIds = CookingContent.GetOrderedDishIds();
            for (int i = 0; i < dishIds.Count; i++)
            {
                string id = dishIds[i];
                var item = GameDataCatalog.GetItem(id);
                var def = CookingCatalog.GetDishByItem(id);
                if (item == null) continue;

                int payout = Mathf.RoundToInt(item.baseValue * 0.72f);
                if (def != null && !string.IsNullOrEmpty(def.specialtyRegionId) &&
                    string.Equals(def.specialtyRegionId, regionId, System.StringComparison.OrdinalIgnoreCase))
                {
                    payout = Mathf.RoundToInt(payout * 1.15f);
                }

                list.Add(Stock(id, item.itemNameEn, item.itemNameTa, payout, 0, 50));
            }
            return list;
        }

        private static VendorStockItem Stock(string itemId, string nameEn, string nameTa, int price, int qty, int maxQty) =>
            new VendorStockItem
            {
                itemId = itemId,
                displayNameEn = nameEn,
                displayNameTa = nameTa,
                unitPrice = price,
                quantity = qty,
                maxQuantity = maxQty
            };

        private static bool IsRegionScene(string sceneToken, params string[] regionTokens)
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (!string.IsNullOrEmpty(sceneName) && sceneName.IndexOf(sceneToken, System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            string regionId = RegionalSceneManager.Instance != null ? RegionalSceneManager.Instance.ActiveRegionId : string.Empty;
            for (int i = 0; i < regionTokens.Length; i++)
            {
                if (string.Equals(regionId, regionTokens[i], System.StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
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

            bool hasTrigger = false;
            foreach (var col in go.GetComponents<Collider>())
            {
                if (col.isTrigger)
                {
                    hasTrigger = true;
                    break;
                }
            }
            if (!hasTrigger)
            {
                var trigger = go.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.size = new Vector3(1.9f, 1.9f, 1.9f);
            }

            return go;
        }
    }
}
