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
    /// Wires Phase 1F multi-region working occupations into existing authored Tamil Nadu scenes:
    /// - 06_Mamallapuram_Shore: Sundaram's Stone Carver quarry, bench &amp; sesame-oil seasoning bed
    /// - 05_Chettinad_Mansion: Velu's Athangudi tile press, water-soak tank &amp; Burmese teak joinery
    /// - 09_Madurai_Meenakshi: Meenakshi's jasmine &amp; marigold harvest crates, garland loom &amp; temple bazaar
    /// Zero duplicate 3D assets; idempotent across scene loads and save restoration.
    /// </summary>
    public static class ArtisanGameplayBootstrap
    {
        public const string CarverContainerName = "Phase1F_Mamallapuram_Carving";
        public const string ChettinadContainerName = "Phase1F_Chettinad_Artisan";
        public const string MaduraiContainerName = "Phase1F_Madurai_Garland";

        public static void EnsureActiveRegionOccupations()
        {
            ArtisanContent.EnsureInitialized();

            bool wired = EnsureMamallapuramCarver()
                      || EnsureChettinadArtisan()
                      || EnsureMaduraiWeaver();

            if (wired && Application.isPlaying)
            {
                ArtisanStatusHUD.EnsureAttachedToHUDCanvas();
            }
        }

        public static bool EnsureMamallapuramCarver()
        {
            ArtisanContent.EnsureInitialized();
            if (!IsRegionScene("Mamallapuram", "mamallapuram")) return false;

            GameObject workshop = GameObject.Find("Stone_Workshop");
            GameObject benchGo = GameObject.Find("Workshop_Bench");
            if (workshop == null && benchGo == null) return false;

            Vector3 anchor = workshop != null ? workshop.transform.position : benchGo.transform.position;
            VendorInteraction sundaramVendor = EnsureVendorNpc(
                MamallapuramShoreContent.NpcSundaram,
                "Sundaram",
                "Sundaram (Stone Carver)",
                "சுந்தரம் (கற்சிற்பி)",
                "Mamallapuram",
                anchor + new Vector3(-2.5f, 0f, -1.5f),
                BuildCarverSellStock(),
                BuildCarverBuyStock(),
                expectedBuyItemId: ArtisanContent.CuredNandiRelief);

            // Attach quarrying directly to existing authored Granite_Block_01..04 props
            string[] blockNames = { "Granite_Block_01", "Granite_Block_02", "Granite_Block_03", "Granite_Block_04" };
            string[] nodeIds =
            {
                ArtisanCatalog.NodeMamallapuramGranite1,
                ArtisanCatalog.NodeMamallapuramGranite2,
                ArtisanCatalog.NodeMamallapuramGranite3,
                ArtisanCatalog.NodeMamallapuramGranite4
            };

            for (int i = 0; i < blockNames.Length; i++)
            {
                GameObject block = GameObject.Find(blockNames[i]);
                if (block == null) continue;
                var node = block.GetComponent<ArtisanResourceNodeInteractable>();
                if (node == null)
                {
                    node = block.AddComponent<ArtisanResourceNodeInteractable>();
                    node.ConfigureForBootstrap(nodeIds[i], "mamallapuram");
                }
                EnsureTriggerCollider(block);
            }

            // Attach workbench crafting directly to existing authored Workshop_Bench
            if (benchGo != null)
            {
                var bench = benchGo.GetComponent<ArtisanStationInteractable>();
                if (bench == null)
                {
                    bench = benchGo.AddComponent<ArtisanStationInteractable>();
                    bench.ConfigureBench("mamallapuram_carving_bench", "mamallapuram", ArtisanOccupationKind.StoneCarver,
                        ArtisanContent.RecipeCarveStoneLamp,
                        ArtisanContent.RecipeCarveMortar,
                        ArtisanContent.RecipeShapeRelief);
                }
                EnsureTriggerCollider(benchGo);
            }

            GameObject root = EnsureContainer(CarverContainerName);
            Shader lit = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");

            GameObject oilBed = EnsureProp(root.transform, "Carver_OilCuringBed", anchor + new Vector3(-2.2f, 0.45f, 2.2f),
                new Vector3(1.5f, 0.7f, 1.1f), PrimitiveType.Cube, lit, new Color(0.42f, 0.35f, 0.25f));
            var curing = oilBed.GetComponent<ArtisanStationInteractable>();
            if (curing == null)
            {
                curing = oilBed.AddComponent<ArtisanStationInteractable>();
                curing.ConfigureCuring(ArtisanCatalog.CuringMamallapuramOilBed, "mamallapuram");
            }

            GameObject supplyRack = EnsureProp(root.transform, "Carver_SupplyRack", anchor + new Vector3(2.8f, 0.75f, 1.8f),
                new Vector3(1.1f, 1.1f, 0.7f), PrimitiveType.Cube, lit, new Color(0.54f, 0.40f, 0.28f));
            var buy = supplyRack.GetComponent<ArtisanVendorInteractable>() ?? supplyRack.AddComponent<ArtisanVendorInteractable>();
            buy.Configure(ArtisanVendorInteractable.DepotAction.BuySupplies, ArtisanOccupationKind.StoneCarver, sundaramVendor);

            GameObject exportCrate = EnsureProp(root.transform, "Carver_ExportCrate", anchor + new Vector3(-3.8f, 0.55f, 0.2f),
                new Vector3(1.2f, 0.8f, 1.0f), PrimitiveType.Cube, lit, new Color(0.48f, 0.36f, 0.22f));
            var sell = exportCrate.GetComponent<ArtisanVendorInteractable>() ?? exportCrate.AddComponent<ArtisanVendorInteractable>();
            sell.Configure(ArtisanVendorInteractable.DepotAction.SellGoods, ArtisanOccupationKind.StoneCarver, sundaramVendor);

            GameObject bellGo = EnsureProp(root.transform, "Carver_ShiftBell", anchor + new Vector3(3.4f, 1.0f, -1.2f),
                new Vector3(0.55f, 1.3f, 0.55f), PrimitiveType.Cylinder, lit, new Color(0.65f, 0.52f, 0.24f));
            var bell = bellGo.GetComponent<ArtisanVendorInteractable>() ?? bellGo.AddComponent<ArtisanVendorInteractable>();
            bell.Configure(ArtisanVendorInteractable.DepotAction.ShiftBell, ArtisanOccupationKind.StoneCarver, sundaramVendor);

            Debug.Log("<color=#66DDFF><b>[Artisan Bootstrap]</b></color> Mamallapuram Stone Carver workshop & Sundaram commission depot ready.");
            return true;
        }

        public static bool EnsureChettinadArtisan()
        {
            ArtisanContent.EnsureInitialized();
            if (!IsRegionScene("Chettinad", "chettinad")) return false;

            GameObject courtyard = GameObject.Find("Courtyard");
            if (courtyard == null) return false;

            VendorInteraction veluVendor = EnsureVendorNpc(
                ChettinadMansionContent.NpcVelu,
                "Velu",
                "Velu (Housekeeper)",
                "வேலு (பாரம்பரியக் கலைஞர்)",
                "Chettinad",
                new Vector3(2.5f, 0f, 10.5f),
                BuildTileSellStock(),
                BuildTileBuyStock(),
                expectedBuyItemId: ArtisanContent.AthangudiFloralTile);

            GameObject root = EnsureContainer(ChettinadContainerName);
            Shader lit = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");

            // Keep Courtyard_Desk & Dry_Well quest interactables untouched by placing companion craft stations beside them
            GameObject oxidePit = EnsureProp(root.transform, "Chettinad_OxidePit", new Vector3(-4.2f, 0.35f, 9.2f),
                new Vector3(1.3f, 0.5f, 1.1f), PrimitiveType.Cylinder, lit, new Color(0.70f, 0.32f, 0.22f));
            var oxideNode = oxidePit.GetComponent<ArtisanResourceNodeInteractable>();
            if (oxideNode == null)
            {
                oxideNode = oxidePit.AddComponent<ArtisanResourceNodeInteractable>();
                oxideNode.ConfigureForBootstrap(ArtisanCatalog.NodeChettinadOxidePit, "chettinad");
            }

            GameObject teakStack = EnsureProp(root.transform, "Chettinad_TeakStack", new Vector3(4.6f, 0.45f, 9.8f),
                new Vector3(1.5f, 0.7f, 0.9f), PrimitiveType.Cube, lit, new Color(0.45f, 0.26f, 0.14f));
            var teakNode = teakStack.GetComponent<ArtisanResourceNodeInteractable>();
            if (teakNode == null)
            {
                teakNode = teakStack.AddComponent<ArtisanResourceNodeInteractable>();
                teakNode.ConfigureForBootstrap(ArtisanCatalog.NodeChettinadTeakStack, "chettinad");
            }

            GameObject pressBench = EnsureProp(root.transform, "Chettinad_TilePressBench", new Vector3(-1.8f, 0.5f, 7.6f),
                new Vector3(1.6f, 0.85f, 0.9f), PrimitiveType.Cube, lit, new Color(0.58f, 0.36f, 0.24f));
            var bench = pressBench.GetComponent<ArtisanStationInteractable>();
            if (bench == null)
            {
                bench = pressBench.AddComponent<ArtisanStationInteractable>();
                bench.ConfigureBench("chettinad_tile_bench", "chettinad", ArtisanOccupationKind.ChettinadTile,
                    ArtisanContent.RecipePressTile,
                    ArtisanContent.RecipeCarveTeak);
            }

            GameObject curingTank = EnsureProp(root.transform, "Chettinad_CuringTank", new Vector3(-3.3f, 0.45f, 6.2f),
                new Vector3(1.2f, 0.65f, 1.0f), PrimitiveType.Cube, lit, new Color(0.28f, 0.50f, 0.56f));
            var tank = curingTank.GetComponent<ArtisanStationInteractable>();
            if (tank == null)
            {
                tank = curingTank.AddComponent<ArtisanStationInteractable>();
                tank.ConfigureCuring(ArtisanCatalog.CuringChettinadWaterTank, "chettinad");
            }

            GameObject supplyChest = EnsureProp(root.transform, "Chettinad_SupplyChest", new Vector3(2.8f, 0.45f, 7.6f),
                new Vector3(1.0f, 0.7f, 0.7f), PrimitiveType.Cube, lit, new Color(0.52f, 0.34f, 0.18f));
            var buy = supplyChest.GetComponent<ArtisanVendorInteractable>() ?? supplyChest.AddComponent<ArtisanVendorInteractable>();
            buy.Configure(ArtisanVendorInteractable.DepotAction.BuySupplies, ArtisanOccupationKind.ChettinadTile, veluVendor);

            GameObject tradeLedger = EnsureProp(root.transform, "Chettinad_ExportLedger", new Vector3(3.1f, 0.45f, 5.6f),
                new Vector3(0.9f, 0.75f, 0.7f), PrimitiveType.Cube, lit, new Color(0.56f, 0.24f, 0.18f));
            var sell = tradeLedger.GetComponent<ArtisanVendorInteractable>() ?? tradeLedger.AddComponent<ArtisanVendorInteractable>();
            sell.Configure(ArtisanVendorInteractable.DepotAction.SellGoods, ArtisanOccupationKind.ChettinadTile, veluVendor);

            GameObject bellGo = EnsureProp(root.transform, "Chettinad_ShiftBell", new Vector3(0.2f, 0.9f, 5.2f),
                new Vector3(0.5f, 1.2f, 0.5f), PrimitiveType.Cylinder, lit, new Color(0.72f, 0.58f, 0.24f));
            var bell = bellGo.GetComponent<ArtisanVendorInteractable>() ?? bellGo.AddComponent<ArtisanVendorInteractable>();
            bell.Configure(ArtisanVendorInteractable.DepotAction.ShiftBell, ArtisanOccupationKind.ChettinadTile, veluVendor);

            Debug.Log("<color=#FFAA44><b>[Artisan Bootstrap]</b></color> Chettinad Athangudi Tile & Teak workshop wired with Velu.");
            return true;
        }

        public static bool EnsureMaduraiWeaver()
        {
            ArtisanContent.EnsureInitialized();
            if (!IsRegionScene("Madurai", "madurai", "madurai_meenakshi")) return false;

            GameObject bazaar = GameObject.Find("Jasmine_Bazaar_Stalls");
            if (bazaar == null && GameObject.Find("Temple_Courtyard_Stone") == null) return false;

            VendorInteraction meenakshiVendor = EnsureVendorNpc(
                SangamHorizonsContent.NpcMeenakshiWeaver,
                "Meenakshi",
                "Meenakshi (Flower Weaver)",
                "மீனாட்சி (பூக்கட்டும் கலைஞர்)",
                "Madurai",
                new Vector3(-1.5f, 0f, -15.5f),
                BuildGarlandSellStock(),
                BuildGarlandBuyStock(),
                expectedBuyItemId: ArtisanContent.KadambamStrand);

            GameObject root = EnsureContainer(MaduraiContainerName);
            Shader lit = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");

            GameObject malliCrate = EnsureProp(root.transform, "Madurai_MalliCrate", new Vector3(-18.0f, 0.65f, -16.2f),
                new Vector3(1.2f, 0.7f, 0.9f), PrimitiveType.Cylinder, lit, new Color(0.95f, 0.96f, 0.88f));
            var malliNode = malliCrate.GetComponent<ArtisanResourceNodeInteractable>();
            if (malliNode == null)
            {
                malliNode = malliCrate.AddComponent<ArtisanResourceNodeInteractable>();
                malliNode.ConfigureForBootstrap(ArtisanCatalog.NodeMaduraiMalliCrate, "madurai");
            }

            GameObject marigoldCrate = EnsureProp(root.transform, "Madurai_MarigoldCrate", new Vector3(-15.5f, 0.65f, -16.2f),
                new Vector3(1.2f, 0.7f, 0.9f), PrimitiveType.Cylinder, lit, new Color(0.95f, 0.62f, 0.14f));
            var marigoldNode = marigoldCrate.GetComponent<ArtisanResourceNodeInteractable>();
            if (marigoldNode == null)
            {
                marigoldNode = marigoldCrate.AddComponent<ArtisanResourceNodeInteractable>();
                marigoldNode.ConfigureForBootstrap(ArtisanCatalog.NodeMaduraiMarigoldCrate, "madurai");
            }

            GameObject loomGo = EnsureProp(root.transform, "Madurai_GarlandLoom", new Vector3(-6.0f, 0.75f, -16.0f),
                new Vector3(1.6f, 0.9f, 1.0f), PrimitiveType.Cube, lit, new Color(0.78f, 0.34f, 0.24f));
            var loom = loomGo.GetComponent<ArtisanStationInteractable>();
            if (loom == null)
            {
                loom = loomGo.AddComponent<ArtisanStationInteractable>();
                loom.ConfigureBench("madurai_garland_loom", "madurai", ArtisanOccupationKind.MaduraiGarland,
                    ArtisanContent.RecipeWeaveMalli,
                    ArtisanContent.RecipeWeaveMarigold,
                    ArtisanContent.RecipePrepPetalBundle);
            }

            GameObject coolerGo = EnsureProp(root.transform, "Madurai_CoolerTray", new Vector3(-3.6f, 0.6f, -16.0f),
                new Vector3(1.2f, 0.6f, 1.0f), PrimitiveType.Cylinder, lit, new Color(0.28f, 0.64f, 0.60f));
            var tray = coolerGo.GetComponent<ArtisanStationInteractable>();
            if (tray == null)
            {
                tray = coolerGo.AddComponent<ArtisanStationInteractable>();
                tray.ConfigureCuring(ArtisanCatalog.CuringMaduraiCoolerTray, "madurai");
            }

            GameObject supplyBasket = EnsureProp(root.transform, "Madurai_SupplyBasket", new Vector3(4.5f, 0.65f, -16.0f),
                new Vector3(1.1f, 0.75f, 0.9f), PrimitiveType.Cube, lit, new Color(0.32f, 0.62f, 0.42f));
            var buy = supplyBasket.GetComponent<ArtisanVendorInteractable>() ?? supplyBasket.AddComponent<ArtisanVendorInteractable>();
            buy.Configure(ArtisanVendorInteractable.DepotAction.BuySupplies, ArtisanOccupationKind.MaduraiGarland, meenakshiVendor);

            GameObject saleCounter = EnsureProp(root.transform, "Madurai_TempleCounter", new Vector3(7.2f, 0.75f, -16.0f),
                new Vector3(1.5f, 0.85f, 1.0f), PrimitiveType.Cube, lit, new Color(0.92f, 0.74f, 0.24f));
            var sell = saleCounter.GetComponent<ArtisanVendorInteractable>() ?? saleCounter.AddComponent<ArtisanVendorInteractable>();
            sell.Configure(ArtisanVendorInteractable.DepotAction.SellGoods, ArtisanOccupationKind.MaduraiGarland, meenakshiVendor);

            GameObject bellGo = EnsureProp(root.transform, "Madurai_BazaarBell", new Vector3(16.5f, 1.0f, -16.2f),
                new Vector3(0.55f, 1.3f, 0.55f), PrimitiveType.Cylinder, lit, new Color(0.86f, 0.66f, 0.22f));
            var bell = bellGo.GetComponent<ArtisanVendorInteractable>() ?? bellGo.AddComponent<ArtisanVendorInteractable>();
            bell.Configure(ArtisanVendorInteractable.DepotAction.ShiftBell, ArtisanOccupationKind.MaduraiGarland, meenakshiVendor);

            Debug.Log("<color=#FF77BB><b>[Artisan Bootstrap]</b></color> Madurai Jasmine Bazaar & Meenakshi garland looms ready.");
            return true;
        }

        public static bool GrantStarterKitsIfNeeded()
        {
            ArtisanContent.EnsureInitialized();
            var world = WorldPersistenceManager.Instance;
            var inv = InventoryManager.Instance;
            if (world == null || inv == null) return false;

            bool grantedAny = false;

            if (!world.IsArtisanCarverKitGranted && IsRegionScene("Mamallapuram", "mamallapuram") &&
                Object.FindObjectsByType<ArtisanResourceNodeInteractable>().Length > 0)
            {
                if (GrantKit(inv, (ArtisanContent.TemperedChisel, 1), (ArtisanContent.WhetstoneBlock, 2), (ArtisanContent.CarvingOil, 2)))
                {
                    world.MarkArtisanCarverKitGranted();
                    HUDManager.Instance?.ShowNotificationKey("artisan.starter.carver", 4f);
                    grantedAny = true;
                }
            }

            if (!world.IsArtisanTileKitGranted && IsRegionScene("Chettinad", "chettinad") &&
                Object.FindObjectsByType<ArtisanResourceNodeInteractable>().Length > 0)
            {
                if (GrantKit(inv, (ArtisanContent.BrassTileMould, 1), (ArtisanContent.MineralOxide, 3), (ArtisanContent.TeakPolish, 2)))
                {
                    world.MarkArtisanTileKitGranted();
                    HUDManager.Instance?.ShowNotificationKey("artisan.starter.tile", 4f);
                    grantedAny = true;
                }
            }

            if (!world.IsArtisanWeaverKitGranted && IsRegionScene("Madurai", "madurai", "madurai_meenakshi") &&
                Object.FindObjectsByType<ArtisanResourceNodeInteractable>().Length > 0)
            {
                if (GrantKit(inv, (ArtisanContent.RosewaterAtomizer, 1), (ArtisanContent.CottonTwine, 4)))
                {
                    world.MarkArtisanWeaverKitGranted();
                    HUDManager.Instance?.ShowNotificationKey("artisan.starter.weaver", 4f);
                    grantedAny = true;
                }
            }

            return grantedAny;
        }

        private static bool GrantKit(InventoryManager inv, params (string itemId, int qty)[] kit)
        {
            int addedTotal = 0;
            for (int i = 0; i < kit.Length; i++)
            {
                ItemData item = GameDataCatalog.GetItem(kit[i].itemId);
                if (item == null) continue;
                inv.TryAddItem(item, kit[i].qty, InventoryManager.ItemGrantSource.Rewarded, out int added);
                addedTotal += added;
            }
            return addedTotal > 0;
        }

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

        private static VendorInteraction EnsureVendorNpc(
            string npcId,
            string vendorName,
            string nameEn,
            string nameTa,
            string originRegion,
            Vector3 fallbackPos,
            List<VendorStockItem> sellStock,
            List<VendorStockItem> buyStock,
            string expectedBuyItemId)
        {
            NPCCharacter target = null;
            var npcs = Object.FindObjectsByType<NPCCharacter>();
            for (int i = 0; i < npcs.Length; i++)
            {
                var npc = npcs[i];
                if (npc == null) continue;
                if (string.Equals(npc.NpcId, npcId, System.StringComparison.OrdinalIgnoreCase) ||
                    npc.DisplayNameEn.IndexOf(vendorName, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    target = npc;
                    break;
                }
            }

            if (target == null)
            {
                var go = new GameObject(nameEn);
                go.transform.position = fallbackPos;
                go.AddComponent<NPCNavigationController>();
                target = go.AddComponent<NPCCharacter>();
                target.SetCharacterProfile(nameEn, nameTa, originRegion, $"Regional master craftsperson in {originRegion}.");

                var idField = typeof(NPCCharacter).GetField("npcId", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                idField?.SetValue(target, npcId);
            }

            if (string.IsNullOrEmpty(target.DisplayNameTa) || target.DisplayNameTa.IndexOf('à') >= 0)
            {
                target.SetDisplayNameTa(nameTa);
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
            vs.vendorId = npcId;
            vs.vendorName = vendorName;

            var vi = target.GetComponent<VendorInteraction>() ?? target.gameObject.AddComponent<VendorInteraction>();
            bool hasExpected = false;
            for (int i = 0; i < vi.BuyStock.Count; i++)
            {
                if (string.Equals(vi.BuyStock[i]?.itemId, expectedBuyItemId, System.StringComparison.OrdinalIgnoreCase))
                {
                    hasExpected = true;
                    break;
                }
            }
            if (!hasExpected)
            {
                vi.ApplyConfiguration(2200, 8000, sellStock, buyStock);
            }

            return vi;
        }

        private static List<VendorStockItem> BuildCarverSellStock() => new List<VendorStockItem>
        {
            Stock(ArtisanContent.TemperedChisel, "Tempered Granite Chisel", "பதப்படுத்திய கல் உளி", 55, 3, 6),
            Stock(ArtisanContent.WhetstoneBlock, "Shore Whetstone", "உளி தீட்டும் சாணைக்கல்", 14, 20, 40),
            Stock(ArtisanContent.CarvingOil, "Gingelly Seasoning Oil", "நல்லெண்ணெய் பதனம்", 18, 20, 40)
        };

        private static List<VendorStockItem> BuildCarverBuyStock() => new List<VendorStockItem>
        {
            Stock(ArtisanContent.RawGranite, "Pallava Blue Granite", "பல்லவ நீலக் கருங்கல்", 22, 0, 80),
            Stock(ArtisanContent.MortarPestle, "Ammi-Kallu Spice Stone", "அம்மிக்கல் உரல்", 74, 0, 60),
            Stock(ArtisanContent.StoneLamp, "Carved Granite Vilakku", "கருங்கல் குத்துவிளக்கு", 88, 0, 60),
            Stock(ArtisanContent.CuredNandiRelief, "Seasoned Relief Medallion", "பதப்படுத்திய நந்தி சிற்பம்", 195, 0, 40)
        };

        private static List<VendorStockItem> BuildTileSellStock() => new List<VendorStockItem>
        {
            Stock(ArtisanContent.BrassTileMould, "Athangudi Brass Frame", "ஆத்தங்குடி பித்தளை அச்சு", 60, 2, 4),
            Stock(ArtisanContent.MineralOxide, "Chettinad Mineral Oxide", "செட்டிநாடு தாது வண்ணப்பொடி", 16, 25, 50),
            Stock(ArtisanContent.TeakPolish, "Linseed Teak Polish", "தேக்கு மர மெருகெண்ணெய்", 18, 25, 50)
        };

        private static List<VendorStockItem> BuildTileBuyStock() => new List<VendorStockItem>
        {
            Stock(ArtisanContent.TeakScrap, "Seasoned Teak Timber", "பதப்படுத்திய தேக்கு மரம்", 24, 0, 80),
            Stock(ArtisanContent.TeakDoorRosette, "Carved Teak Door Rosette", "தேக்குக் கதவுப் பூ வேலைப்பாடு", 110, 0, 50),
            Stock(ArtisanContent.AthangudiFloralTile, "Cured Athangudi Tile", "பதப்படுத்திய ஆத்தங்குடி ஓடு", 135, 0, 60)
        };

        private static List<VendorStockItem> BuildGarlandSellStock() => new List<VendorStockItem>
        {
            Stock(ArtisanContent.RosewaterAtomizer, "Brass Paneer Atomizer", "பித்தளை பன்னீர் தெளிப்பான்", 45, 3, 6),
            Stock(ArtisanContent.CottonTwine, "Spun Banana-Fibre Twine", "வாழைநார் கயிறு", 8, 40, 80)
        };

        private static List<VendorStockItem> BuildGarlandBuyStock() => new List<VendorStockItem>
        {
            Stock(ArtisanContent.MalliBuds, "Fresh Madurai Malli Buds", "புதிய மதுரை மல்லி மொட்டுகள்", 18, 0, 90),
            Stock(ArtisanContent.MarigoldFestoon, "Temple Marigold Toranam", "கோயில் செண்டுமல்லி தோரணம்", 58, 0, 60),
            Stock(ArtisanContent.MalliGarland, "Madurai Malli String", "மதுரை மல்லிகை சரம்", 64, 0, 60),
            Stock(ArtisanContent.KadambamStrand, "Scented Kadambam Garland", "நறுமணக் கதம்ப மாலை", 145, 0, 50)
        };

        private static VendorStockItem Stock(string itemId, string nameEn, string nameTa, int price, int qty, int maxQty)
        {
            return new VendorStockItem
            {
                itemId = itemId,
                displayNameEn = nameEn,
                displayNameTa = nameTa,
                unitPrice = price,
                quantity = qty,
                maxQuantity = maxQty
            };
        }

        private static GameObject EnsureContainer(string name)
        {
            GameObject root = GameObject.Find(name);
            if (root == null)
            {
                root = new GameObject(name);
                root.transform.position = Vector3.zero;
            }
            return root;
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

            EnsureTriggerCollider(go);
            return go;
        }

        private static void EnsureTriggerCollider(GameObject go)
        {
            if (go == null) return;
            foreach (var col in go.GetComponents<Collider>())
            {
                if (col.isTrigger) return;
            }

            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1.8f, 1.8f, 1.8f);
        }

        public static List<DialogueNode> BuildMaduraiDialogueFor(string npcId)
        {
            if (!string.Equals(npcId, SangamHorizonsContent.NpcMeenakshiWeaver, System.StringComparison.OrdinalIgnoreCase))
            {
                return new List<DialogueNode>();
            }

            return new List<DialogueNode>
            {
                new DialogueNode
                {
                    nodeIndex = 0,
                    speakerTextEn = "Welcome to the Madurai jasmine bazaar! Gather crisp malli buds in the cool morning hours, steep kadambam petals with rosewater, and weave garlands for the gopuram steps.",
                    speakerTextTa = "மதுரை மல்லிகைச் சந்தைக்கு நல்வரவு! அதிகாலைக் குளிரில் புதிய மல்லி மொட்டுகளைப் பறித்து, பன்னீரில் ஊறவைத்து கோயிலுக்கு மாலை தொடுங்கள்.",
                    choices = new List<DialogueChoice>
                    {
                        new DialogueChoice
                        {
                            choiceTextEn = "I will check the flower crates and loom.",
                            choiceTextTa = "பூக் கூடைகளையும் தறியையும் பார்க்கிறேன்.",
                            nextNodeIndex = -1
                        }
                    }
                }
            };
        }
    }
}
