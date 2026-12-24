using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using WhisperingWilds.Characters;
using WhisperingWilds.Gameplay;
using WhisperingWilds.UI;
using WhisperingWilds.World;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace WhisperingWilds.NPC
{
    /// <summary>
    /// Idempotently wires Phase 4 regional community anchors, weather-aware structured daily
    /// schedules, social profiles, and (in Editor scene baking) authored regional NPC residents
    /// across all nine playable Tamil Nadu scenes.
    /// </summary>
    public static class NPCRoutineBootstrap
    {
        private static readonly string[] AllSceneRegionTokens =
        {
            "Chennai", "Thanjavur", "delta", "Pichavaram", "Chettinad",
            "Mamallapuram", "Nilgiris", "Madurai", "Agasthyamalai", "Kanyakumari"
        };

        public static bool EnsureActiveRegionCommunity()
        {
            NPCSocialCatalog.EnsureInitialized();
            string regionId = ResolveActiveRegionId();
            if (string.IsNullOrEmpty(regionId)) return false;

            EnsureManagersAndSocialUI(regionId);
            var anchors = EnsureRegionalAnchors(regionId);
            EnsureRegionalVillagersAndSchedules(regionId, anchors);
            return true;
        }

        private static void EnsureManagersAndSocialUI(string regionId)
        {
            if (!Application.isPlaying) return;

            NPCScheduleManager.EnsureInstance();
            NPCSocialManager.EnsureInstance();
            NPCSocietyManager.EnsureInstance().EnsureRegionRosterRegistered(regionId);
            WhisperingWilds.Online.PlayerTradeManager.EnsureInstance();
            WhisperingWilds.Online.MultiplayerSocialManager.EnsureInstance();
            WhisperingWilds.Online.RealtimeManager.Instance?.SetLocalRegion(regionId);

            if (NPCPerformanceTierManager.Instance == null && UnityEngine.Object.FindAnyObjectByType<NPCPerformanceTierManager>() == null)
            {
                var tierGo = new GameObject("NPCPerformanceTierManager");
                UnityEngine.Object.DontDestroyOnLoad(tierGo);
                tierGo.AddComponent<NPCPerformanceTierManager>();
            }

            NPCSocialHUD.EnsureAttachedToHUDCanvas();
            NPCSocialUI.EnsureInstance();
            MultiplayerChatHUD.EnsureAttachedToHUDCanvas();
            MultiplayerSocialUI.EnsureInstance();
        }

        public static string ResolveActiveRegionId()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (!string.IsNullOrEmpty(sceneName))
            {
                if (sceneName.IndexOf("Chennai", StringComparison.OrdinalIgnoreCase) >= 0) return "chennai";
                if (sceneName.IndexOf("Thanjavur", StringComparison.OrdinalIgnoreCase) >= 0 || sceneName.IndexOf("delta", StringComparison.OrdinalIgnoreCase) >= 0) return "thanjavur";
                if (sceneName.IndexOf("Pichavaram", StringComparison.OrdinalIgnoreCase) >= 0) return "pichavaram";
                if (sceneName.IndexOf("Chettinad", StringComparison.OrdinalIgnoreCase) >= 0) return "chettinad";
                if (sceneName.IndexOf("Mamallapuram", StringComparison.OrdinalIgnoreCase) >= 0) return "mamallapuram";
                if (sceneName.IndexOf("Nilgiris", StringComparison.OrdinalIgnoreCase) >= 0) return "nilgiris";
                if (sceneName.IndexOf("Madurai", StringComparison.OrdinalIgnoreCase) >= 0) return "madurai";
                if (sceneName.IndexOf("Agasthyamalai", StringComparison.OrdinalIgnoreCase) >= 0) return "agasthyamalai";
                if (sceneName.IndexOf("Kanyakumari", StringComparison.OrdinalIgnoreCase) >= 0) return "kanyakumari";
            }

            if (RegionalSceneManager.Instance != null && !string.IsNullOrEmpty(RegionalSceneManager.Instance.ActiveRegionId))
            {
                return MarketCatalog.NormalizeRegionId(RegionalSceneManager.Instance.ActiveRegionId);
            }

            return string.Empty;
        }

        private static Vector3 ResolveRegionOrigin(string regionId)
        {
            if (regionId == "chettinad")
            {
                var courtyard = GameObject.Find("Courtyard");
                if (courtyard != null) return courtyard.transform.position;
            }
            if (regionId == "pichavaram")
            {
                var dock = GameObject.Find("Wooden_Boat_Dock");
                if (dock != null) return dock.transform.position + new Vector3(-2f, 0.2f, -1f);
            }

            var spawn = GameObject.Find("SpawnPoint");
            if (spawn != null) return spawn.transform.position;

            var market = UnityEngine.Object.FindAnyObjectByType<PlayerShopStallInteractable>();
            if (market != null) return market.transform.position;

            return Vector3.zero;
        }

        private static Dictionary<string, NPCActivityAnchor> EnsureRegionalAnchors(string regionId)
        {
            var anchorMap = new Dictionary<string, NPCActivityAnchor>(StringComparer.OrdinalIgnoreCase);
            var existing = UnityEngine.Object.FindObjectsByType<NPCActivityAnchor>();
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null && !string.IsNullOrEmpty(existing[i].AnchorId))
                {
                    anchorMap[existing[i].AnchorId] = existing[i];
                }
            }

            var roster = NPCSocialCatalog.GetRegionalRoster(regionId);
            if (roster == null || roster.Count == 0) return anchorMap;

            string rootName = $"Phase4_{CultureTitle(regionId)}_CommunityAnchors";
            GameObject root = GameObject.Find(rootName);
            if (root == null)
            {
                root = new GameObject(rootName);
                root.transform.position = Vector3.zero;
            }

            Vector3 origin = ResolveRegionOrigin(regionId);

            // Create/reuse up to three clear semantic anchors (Work, Social/Mandapam, Home/Shelter) for non-Chennai regions
            for (int i = 0; i < roster.Count; i++)
            {
                var t = roster[i];
                if (!string.IsNullOrEmpty(t.workAnchorId) && !anchorMap.ContainsKey(t.workAnchorId))
                {
                    Vector3 pos = origin + new Vector3(-4.0f + (i * 2.4f), 0f, 5.0f);
                    anchorMap[t.workAnchorId] = CreateAnchor(root.transform, t.workAnchorId, AnchorActivityType.MarketStall, $"{CultureTitle(regionId)} Work Spot", pos);
                }
                if (!string.IsNullOrEmpty(t.socialAnchorId) && !anchorMap.ContainsKey(t.socialAnchorId))
                {
                    Vector3 pos = origin + new Vector3(3.2f, 0f, 3.8f);
                    anchorMap[t.socialAnchorId] = CreateAnchor(root.transform, t.socialAnchorId, AnchorActivityType.SocialBench, $"{CultureTitle(regionId)} Community Verandah", pos);
                }
                if (!string.IsNullOrEmpty(t.homeAnchorId) && !anchorMap.ContainsKey(t.homeAnchorId))
                {
                    Vector3 pos = origin + new Vector3(-6.0f, 0f, -4.5f);
                    anchorMap[t.homeAnchorId] = CreateAnchor(root.transform, t.homeAnchorId, AnchorActivityType.HomeResting, $"{CultureTitle(regionId)} Shelter Verandah", pos);
                }
            }

            return anchorMap;
        }

        private static NPCActivityAnchor CreateAnchor(Transform parent, string id, AnchorActivityType type, string label, Vector3 pos)
        {
            var go = new GameObject("Anchor_" + id);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var anchor = go.AddComponent<NPCActivityAnchor>();

            // Configure serialized fields safely via reflection/helper so inspector shows exact IDs
            var typeField = typeof(NPCActivityAnchor).GetField("anchorId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            typeField?.SetValue(anchor, id);
            var actField = typeof(NPCActivityAnchor).GetField("activityType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            actField?.SetValue(anchor, type);
            var locField = typeof(NPCActivityAnchor).GetField("locationName", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            locField?.SetValue(anchor, label);
            return anchor;
        }

        private static void EnsureRegionalVillagersAndSchedules(string regionId, Dictionary<string, NPCActivityAnchor> anchors)
        {
            var roster = NPCSocialCatalog.GetRegionalRoster(regionId);
            if (roster == null || roster.Count == 0) return;

            var sceneNpcs = UnityEngine.Object.FindObjectsByType<NPCCharacter>();
            var byId = new Dictionary<string, NPCCharacter>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < sceneNpcs.Length; i++)
            {
                if (sceneNpcs[i] != null && !string.IsNullOrEmpty(sceneNpcs[i].NpcId))
                {
                    byId[sceneNpcs[i].NpcId] = sceneNpcs[i];
                }
            }

            GameObject npcRoot = GameObject.Find("--- NPCS ---");
            if (npcRoot == null)
            {
                npcRoot = new GameObject($"Phase4_{CultureTitle(regionId)}_CommunityNPCs");
            }

            Vector3 origin = ResolveRegionOrigin(regionId);

            for (int i = 0; i < roster.Count; i++)
            {
                var tmpl = roster[i];
                byId.TryGetValue(tmpl.npcId, out var npc);

#if UNITY_EDITOR
                if (npc == null && !Application.isPlaying)
                {
                    npc = InstantiateEditorVillager(npcRoot.transform, tmpl, origin, i);
                    if (npc != null) byId[tmpl.npcId] = npc;
                }
#endif
                if (npc == null) continue;

                anchors.TryGetValue(tmpl.workAnchorId ?? "", out var workA);
                anchors.TryGetValue(tmpl.homeAnchorId ?? "", out var homeA);
                anchors.TryGetValue(tmpl.socialAnchorId ?? "", out var socialA);

                npc.SetAnchors(
                    workA != null ? workA.transform : null,
                    homeA != null ? homeA.transform : null,
                    socialA != null ? socialA.transform : null);

                // Populate bilingual structured schedule cleanly if NPC has none yet
                if (!npc.HasStructuredSchedule)
                {
                    var schedule = BuildDefaultDailySchedule(tmpl, workA, homeA, socialA, npc.transform.position);
                    npc.SetStructuredSchedule(schedule);
                }

                // Ensure regional villager has conversational nodes if scene gave none
                if ((npc.DialogueNodes == null || npc.DialogueNodes.Count == 0) && !string.IsNullOrEmpty(tmpl.bioEn))
                {
                    npc.SetDialogueNodes(BuildConversationalDialogue(tmpl));
                }

                if (Application.isPlaying)
                {
                    NPCScheduleManager.Instance?.RegisterNPC(npc);
                    NPCPerformanceTierManager.Instance?.RegisterNPC(npc);
                    NPCSocietyManager.EnsureInstance().GetOrRegisterAgent(npc.NpcId, npc.Occupation, regionId);
                }
            }
        }

#if UNITY_EDITOR
        private static NPCCharacter InstantiateEditorVillager(Transform parent, RegionalVillagerTemplate tmpl, Vector3 origin, int index)
        {
            string prefabPath = CharacterPrefabCatalog.ResolveCharacter(tmpl.modelKey)
                ?? CharacterPrefabCatalog.FarmerPrefabPath;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[NPCRoutineBootstrap] Could not load character prefab '{prefabPath}' for {tmpl.npcId}");
                return null;
            }

            GameObject go = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (go == null) go = UnityEngine.Object.Instantiate(prefab, parent);

            go.name = $"NPC_{tmpl.displayNameEn.Replace(" ", "_")}";
            Vector3 offset = new Vector3(-3.2f + (index * 2.6f), 0f, 4.2f + (index % 2) * 1.4f);
            go.transform.position = origin + offset;
            go.transform.rotation = Quaternion.Euler(0f, 165f + (index * 25f), 0f);

            var npc = go.GetComponent<NPCCharacter>() ?? go.AddComponent<NPCCharacter>();
            npc.ConfigureCommunityProfile(tmpl.npcId, tmpl.displayNameEn, tmpl.displayNameTa, tmpl.occupation, tmpl.professionEn, tmpl.bioEn);
            if (go.GetComponent<Collider>() == null)
            {
                var col = go.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 0.9f, 0f);
                col.radius = 0.45f;
                col.height = 1.8f;
            }
            if (go.GetComponent<NPCVoiceBarkPlayer>() == null)
            {
                go.AddComponent<NPCVoiceBarkPlayer>();
            }
            return npc;
        }
#endif

        private static List<NPCScheduleAction> BuildDefaultDailySchedule(
            RegionalVillagerTemplate tmpl,
            NPCActivityAnchor workA,
            NPCActivityAnchor homeA,
            NPCActivityAnchor socialA,
            Vector3 fallbackPos)
        {
            Transform wT = workA != null ? workA.transform : null;
            Transform hT = homeA != null ? homeA.transform : null;
            Transform sT = socialA != null ? socialA.transform : wT;
            Vector3 wPos = wT != null ? wT.position : fallbackPos;
            Vector3 hPos = hT != null ? hT.position : fallbackPos;
            Vector3 sPos = sT != null ? sT.position : fallbackPos;

            bool isMerchant = NPCSocialCatalog.IsMerchantOccupation(tmpl.occupation);
            NPCState morningState = tmpl.occupation == NPCOccupation.Elder ? NPCState.Prayer :
                (isMerchant ? NPCState.Serving : NPCState.Working);

            var actions = new List<NPCScheduleAction>
            {
                new NPCScheduleAction
                {
                    startHour24 = 6, durationHours = 6f, state = morningState,
                    targetAnchor = wT, targetPosition = wPos,
                    locationName = workA != null ? workA.LocationName : "Workplace",
                    activityDescriptionEn = tmpl.professionEn + " (Morning)",
                    activityDescriptionTa = tmpl.professionTa
                },
                new NPCScheduleAction
                {
                    startHour24 = 12, durationHours = 2f, state = NPCState.Eating,
                    targetAnchor = sT, targetPosition = sPos,
                    locationName = socialA != null ? socialA.LocationName : "Verandah",
                    activityDescriptionEn = "Midday meal & tea",
                    activityDescriptionTa = "மதிய உணவு & ஓய்வு"
                }
            };

            if (!isMerchant && tmpl.occupation != NPCOccupation.Cook)
            {
                actions.Add(new NPCScheduleAction
                {
                    startHour24 = 14, durationHours = 2f,
                    state = NPCState.Working,
                    targetAnchor = wT, targetPosition = wPos,
                    locationName = workA != null ? workA.LocationName : "Workplace",
                    activityDescriptionEn = tmpl.professionEn + " (Afternoon)",
                    activityDescriptionTa = tmpl.professionTa
                });
                actions.Add(new NPCScheduleAction
                {
                    startHour24 = 16, durationHours = 2f,
                    state = NPCState.Shopping,
                    targetAnchor = sT, targetPosition = sPos,
                    locationName = socialA != null ? socialA.LocationName : "Santhai Market",
                    activityDescriptionEn = "Visiting Santhai market stalls",
                    activityDescriptionTa = "சந்தையில் பொருட்கள் வாங்குகிறார்"
                });
            }
            else
            {
                actions.Add(new NPCScheduleAction
                {
                    startHour24 = 14, durationHours = 4f,
                    state = isMerchant ? NPCState.Serving : NPCState.Working,
                    targetAnchor = wT, targetPosition = wPos,
                    locationName = workA != null ? workA.LocationName : "Workplace",
                    activityDescriptionEn = tmpl.professionEn + " (Afternoon)",
                    activityDescriptionTa = tmpl.professionTa
                });
            }

            actions.Add(new NPCScheduleAction
            {
                startHour24 = 18, durationHours = 3f,
                state = tmpl.occupation == NPCOccupation.Elder ? NPCState.Prayer : NPCState.Socializing,
                targetAnchor = sT, targetPosition = sPos,
                locationName = socialA != null ? socialA.LocationName : "Village Square",
                activityDescriptionEn = "Evening community gathering",
                activityDescriptionTa = "மாலை ஊர் உரையாடல்"
            });

            actions.Add(new NPCScheduleAction
            {
                startHour24 = 21, durationHours = 9f, state = NPCState.Sleeping,
                targetAnchor = hT, targetPosition = hPos,
                locationName = homeA != null ? homeA.LocationName : "Home",
                activityDescriptionEn = "Night rest at home",
                activityDescriptionTa = "இரவு ஓய்வு"
            });

            return actions;
        }

        private static List<DialogueNode> BuildConversationalDialogue(RegionalVillagerTemplate tmpl)
        {
            string favHint = NPCSocialCatalog.GetPrimaryFavoriteHint(tmpl.npcId, tmpl.occupation);
            return new List<DialogueNode>
            {
                new DialogueNode
                {
                    nodeIndex = 0,
                    speakerTextEn = $"Vanakkam! I'm {tmpl.displayNameEn}, {tmpl.professionEn}. {tmpl.bioEn}",
                    speakerTextTa = $"வணக்கம்! நான் {tmpl.displayNameTa} ({tmpl.professionTa}). {tmpl.bioTa}",
                    choices = new List<DialogueChoice>
                    {
                        new DialogueChoice
                        {
                            choiceId = $"social_ask_{tmpl.npcId}",
                            choiceTextEn = "How is the community & market today?",
                            choiceTextTa = "இன்று ஊர் நிலவரமும் சந்தையும் எப்படி உள்ளது?",
                            nextNodeIndex = 1,
                            trustDelta = 2,
                            targetNpcId = tmpl.npcId
                        },
                        new DialogueChoice
                        {
                            choiceId = $"social_bye_{tmpl.npcId}",
                            choiceTextEn = "Take care—I'll check back soon.",
                            choiceTextTa = "நன்றி—பிறகு சந்திக்கிறேன்.",
                            nextNodeIndex = -1
                        }
                    }
                },
                new DialogueNode
                {
                    nodeIndex = 1,
                    speakerTextEn = $"We follow the sun and monsoon together here! Tip: folks say I especially love receiving {favHint} as a neighborly gift ([F]).",
                    speakerTextTa = $"சூரியனும் பருவமழையும் எங்கள் அன்றாடத்தை வழிநடத்துகின்றன! எனக்குப் பிடித்த அன்பளிப்பு: {favHint} ([F]).",
                    choices = new List<DialogueChoice>
                    {
                        new DialogueChoice
                        {
                            choiceId = $"social_close_{tmpl.npcId}",
                            choiceTextEn = "Good to know! See you around the square.",
                            choiceTextTa = "நல்லது! சந்தையில் மீண்டும் சந்திப்போம்.",
                            nextNodeIndex = -1
                        }
                    }
                }
            };
        }

        private static string CultureTitle(string regionId)
        {
            if (string.IsNullOrEmpty(regionId)) return "TamilNadu";
            return char.ToUpperInvariant(regionId[0]) + regionId.Substring(1);
        }
    }
}
