using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using WhisperingWilds.Data;
using WhisperingWilds.Online;
using WhisperingWilds.UI;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Idempotently wires Phase 3 Santhai market stalls and regional wholesale contract notice boards
    /// across Tamil Nadu scenes, keeping clear of existing farm plots, kitchens, and quest props.
    /// </summary>
    public static class MarketGameplayBootstrap
    {
        public static bool EnsureActiveRegionMarket()
        {
            GameplayContentRegistry.EnsureAllInitialized();

            bool wired = EnsureChennaiMarket()
                      || EnsureThanjavurMarket()
                      || EnsurePichavaramMarket()
                      || EnsureChettinadMarket()
                      || EnsureMamallapuramMarket()
                      || EnsureNilgirisMarket()
                      || EnsureMaduraiMarket()
                      || EnsureAgasthyamalaiMarket()
                      || EnsureKanyakumariMarket();

            if (wired && Application.isPlaying)
            {
                MarketEconomyManager.EnsureInstance();
                PlayerTradeManager.EnsureInstance();
                MarketEconomyHUD.EnsureAttachedToHUDCanvas();
                MarketShopUI.EnsureInstance();
            }

            return wired;
        }

        public static bool EnsureChennaiMarket()
        {
            if (!IsRegionScene("Chennai", "chennai")) return false;
            GameObject spawn = GameObject.Find("SpawnPoint");
            Vector3 basePos = spawn != null ? spawn.transform.position + new Vector3(-5.2f, 0f, 3.8f) : new Vector3(-5.2f, 0f, 3.8f);
            BuildMarketCluster("Phase3_Chennai_Market", "chennai", basePos);
            return true;
        }

        public static bool EnsureThanjavurMarket()
        {
            if (!IsRegionScene("Thanjavur", "thanjavur", "delta")) return false;
            GameObject spawn = GameObject.Find("SpawnPoint");
            Vector3 basePos = spawn != null ? spawn.transform.position + new Vector3(-6.5f, 0f, 4.5f) : new Vector3(-8f, 0f, 4.5f);
            BuildMarketCluster("Phase3_Thanjavur_Market", "thanjavur", basePos);
            return true;
        }

        public static bool EnsurePichavaramMarket()
        {
            if (!IsRegionScene("Pichavaram", "pichavaram")) return false;
            GameObject dock = GameObject.Find("Wooden_Boat_Dock");
            Vector3 basePos = dock != null ? dock.transform.position + new Vector3(-6.5f, 0.2f, -3.5f) : new Vector3(-6f, 0.3f, 2f);
            BuildMarketCluster("Phase3_Pichavaram_Market", "pichavaram", basePos);
            return true;
        }

        public static bool EnsureChettinadMarket()
        {
            if (!IsRegionScene("Chettinad", "chettinad")) return false;
            if (GameObject.Find("Courtyard") == null) return false;
            BuildMarketCluster("Phase3_Chettinad_Market", "chettinad", new Vector3(5.6f, 0f, -3.8f));
            return true;
        }

        public static bool EnsureMamallapuramMarket()
        {
            if (!IsRegionScene("Mamallapuram", "mamallapuram")) return false;
            GameObject spawn = GameObject.Find("SpawnPoint");
            Vector3 basePos = spawn != null ? spawn.transform.position + new Vector3(-6.0f, 0f, 3.5f) : new Vector3(-6f, 0f, 4f);
            BuildMarketCluster("Phase3_Mamallapuram_Market", "mamallapuram", basePos);
            return true;
        }

        public static bool EnsureNilgirisMarket()
        {
            if (!IsRegionScene("Nilgiris", "nilgiris")) return false;
            GameObject spawn = GameObject.Find("SpawnPoint");
            Vector3 basePos = spawn != null ? spawn.transform.position + new Vector3(-5.8f, 0f, 3.2f) : new Vector3(-5.5f, 0f, 3.5f);
            BuildMarketCluster("Phase3_Nilgiris_Market", "nilgiris", basePos);
            return true;
        }

        public static bool EnsureMaduraiMarket()
        {
            if (!IsRegionScene("Madurai", "madurai", "madurai_meenakshi")) return false;
            GameObject spawn = GameObject.Find("SpawnPoint");
            Vector3 basePos = spawn != null ? spawn.transform.position + new Vector3(-5.5f, 0f, 3.2f) : new Vector3(-5.5f, 0f, 3.5f);
            BuildMarketCluster("Phase3_Madurai_Market", "madurai", basePos);
            return true;
        }

        public static bool EnsureAgasthyamalaiMarket()
        {
            if (!IsRegionScene("Agasthyamalai", "agasthyamalai", "agasthyamalai_wilds")) return false;
            GameObject spawn = GameObject.Find("SpawnPoint");
            Vector3 basePos = spawn != null ? spawn.transform.position + new Vector3(-5.5f, 0f, 3.2f) : new Vector3(-5.5f, 0f, 3.5f);
            BuildMarketCluster("Phase3_Agasthyamalai_Market", "agasthyamalai", basePos);
            return true;
        }

        public static bool EnsureKanyakumariMarket()
        {
            if (!IsRegionScene("Kanyakumari", "kanyakumari", "kanyakumari_cape")) return false;
            GameObject spawn = GameObject.Find("SpawnPoint");
            Vector3 basePos = spawn != null ? spawn.transform.position + new Vector3(-5.5f, 0f, 3.2f) : new Vector3(-5.5f, 0f, 3.5f);
            BuildMarketCluster("Phase3_Kanyakumari_Market", "kanyakumari", basePos);
            return true;
        }

        private static void BuildMarketCluster(string containerName, string regionId, Vector3 basePos)
        {
            GameObject root = GameObject.Find(containerName);
            if (root == null)
            {
                root = new GameObject(containerName);
                root.transform.position = Vector3.zero;
            }

            Shader lit = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");

            // 1. Player Santhai Market Stall counter + festive awning
            GameObject stallGo = EnsureProp(root.transform, "Market_SanthaiStall", basePos + new Vector3(0f, 0.50f, 0f),
                new Vector3(2.2f, 0.90f, 1.1f), PrimitiveType.Cube, lit, new Color(0.58f, 0.36f, 0.18f));
            var stall = stallGo.GetComponent<PlayerShopStallInteractable>();
            if (stall == null)
            {
                stall = stallGo.AddComponent<PlayerShopStallInteractable>();
                stall.ConfigureForBootstrap($"stall_{regionId}", regionId);
            }

            EnsureVisualChild(stallGo.transform, "Market_StallAwning", new Vector3(0f, 1.45f, 0f),
                new Vector3(2.6f, 0.14f, 1.5f), PrimitiveType.Cube, lit, new Color(0.84f, 0.26f, 0.18f));

            // 2. Wholesale Guild Notice Board beside the stall
            GameObject boardGo = EnsureProp(root.transform, "Market_WholesaleBoard", basePos + new Vector3(2.8f, 0.95f, 0f),
                new Vector3(1.5f, 1.35f, 0.25f), PrimitiveType.Cube, lit, new Color(0.24f, 0.42f, 0.32f));
            var board = boardGo.GetComponent<WholesaleOrderBoardInteractable>();
            if (board == null)
            {
                board = boardGo.AddComponent<WholesaleOrderBoardInteractable>();
                board.ConfigureForBootstrap($"board_{regionId}", regionId);
            }
        }

        private static readonly string[] AllSceneRegionTokens =
        {
            "Chennai", "Thanjavur", "delta", "Pichavaram", "Chettinad",
            "Mamallapuram", "Nilgiris", "Madurai", "Agasthyamalai", "Kanyakumari"
        };

        private static bool IsRegionScene(string sceneToken, params string[] regionTokens)
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (!string.IsNullOrEmpty(sceneName) && sceneName.IndexOf(sceneToken, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            // If the active scene name clearly belongs to another region, do not let a stale
            // DontDestroyOnLoad RegionalSceneManager.ActiveRegionId misidentify this scene.
            if (!string.IsNullOrEmpty(sceneName))
            {
                for (int i = 0; i < AllSceneRegionTokens.Length; i++)
                {
                    if (sceneName.IndexOf(AllSceneRegionTokens[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return false;
                    }
                }
            }

            string regionId = RegionalSceneManager.Instance != null ? RegionalSceneManager.Instance.ActiveRegionId : string.Empty;
            for (int i = 0; i < regionTokens.Length; i++)
            {
                if (string.Equals(regionId, regionTokens[i], StringComparison.OrdinalIgnoreCase))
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

            ApplyColor(go, name, shader, color);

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
                trigger.size = new Vector3(1.8f, 1.8f, 2.2f);
            }

            return go;
        }

        private static void EnsureVisualChild(Transform parent, string name, Vector3 localPos, Vector3 localScale,
            PrimitiveType primitive, Shader shader, Color color)
        {
            if (parent.Find(name) != null) return;
            var go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            ApplyColor(go, name, shader, color);
        }

        private static void ApplyColor(GameObject go, string matPrefix, Shader shader, Color color)
        {
            if (shader == null) return;
            var mat = new Material(shader) { name = matPrefix + "_Mat" };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = mat;
        }
    }
}
