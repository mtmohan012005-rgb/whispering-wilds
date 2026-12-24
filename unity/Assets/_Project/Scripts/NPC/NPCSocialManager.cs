using System;
using System.Collections.Generic;
using UnityEngine;
using WhisperingWilds.Campaign;
using WhisperingWilds.Characters;
using WhisperingWilds.Data;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Inventory;
using WhisperingWilds.Localization;
using WhisperingWilds.Persistence;
using WhisperingWilds.World;

namespace WhisperingWilds.NPC
{
    /// <summary>
    /// Phase 4 Living Community &amp; Social Manager:
    /// Tracks daily player greetings &amp; gifts, relationship trust tiers synced with EndingController,
    /// autonomous NPC-to-NPC social conversations &amp; village rumors, and community perks for
    /// vendors and Santhai market stalls. Persisted cleanly in Schema v10.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NPCSocialManager : MonoBehaviour
    {
        public static NPCSocialManager Instance { get; private set; }

        public const int MaxFeedEntries = 20;

        private readonly Dictionary<string, SavedNpcSocialRecord> records =
            new Dictionary<string, SavedNpcSocialRecord>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, int> trustMirror =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private readonly List<string> recentSocialFeed = new List<string>();
        private readonly Dictionary<string, float> pairCooldowns =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        private float socialScanTimer;

        public event Action OnSocialStateChanged;
        public event Action<string, int, int> OnNpcTrustChanged; // npcId, newTrust, delta
        public event Action<string> OnCommunityChatter;

        public IReadOnlyList<string> RecentSocialFeed => recentSocialFeed;

        public static NPCSocialManager EnsureInstance()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<NPCSocialManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var go = new GameObject("NPCSocialManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<NPCSocialManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            NPCSocialCatalog.EnsureInitialized();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            socialScanTimer += Time.unscaledDeltaTime;
            if (socialScanTimer >= 12f)
            {
                socialScanTimer = 0f;
                ScanAndTriggerNpcSocialPairs(Time.unscaledTime);
            }
        }

        public static int GetCurrentWorldDayKey()
        {
            var time = WorldTimeSystem.Instance;
            if (time != null)
            {
                return (time.Year * 10000) + (time.Month * 100) + time.Day;
            }
            return 20261015;
        }

        private static int GetCurrentHour24()
        {
            return WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.WholeHour : 9;
        }

        private static WeatherType GetCurrentWeather()
        {
            return WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
        }

        private static bool IsTamil =>
            LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil;

        public static string L(string key, string fallback, params object[] args)
        {
            string pattern = fallback;
            var loc = LocalizationManager.Instance;
            if (loc != null && loc.HasKey(key))
            {
                string localized = loc.Get(key);
                if (!string.IsNullOrEmpty(localized) && !localized.StartsWith("[", StringComparison.Ordinal))
                {
                    pattern = localized;
                }
            }

            if (args != null && args.Length > 0)
            {
                try
                {
                    return string.Format(pattern, args);
                }
                catch
                {
                    return pattern;
                }
            }
            return pattern;
        }

        public SavedNpcSocialRecord GetOrCreateRecord(string npcId)
        {
            string key = string.IsNullOrWhiteSpace(npcId) ? "resident" : npcId.Trim().ToLowerInvariant();
            if (!records.TryGetValue(key, out var rec))
            {
                rec = new SavedNpcSocialRecord { npcId = key };
                records[key] = rec;
            }
            return rec;
        }

        public int GetTrust(string npcId)
        {
            if (string.IsNullOrWhiteSpace(npcId)) return 0;
            string key = npcId.Trim().ToLowerInvariant();

            int mirror = trustMirror.TryGetValue(key, out int localVal) ? localVal : 0;
            int endingVal = EndingController.Instance != null ? EndingController.Instance.GetTrust(key) : 0;
            int resolved = Mathf.Max(mirror, endingVal);
            if (resolved != mirror) trustMirror[key] = resolved;
            return resolved;
        }

        public EndingController.NPCRelationshipTier GetRelationshipTier(string npcId)
        {
            return EndingController.GetRelationshipTier(GetTrust(npcId));
        }

        public void AdjustTrust(string npcId, int delta)
        {
            if (string.IsNullOrWhiteSpace(npcId) || delta == 0) return;
            string key = npcId.Trim().ToLowerInvariant();

            int current = GetTrust(key);
            int next = Mathf.Clamp(current + delta, 0, 100);
            trustMirror[key] = next;

            if (EndingController.Instance != null)
            {
                EndingController.Instance.SetTrust(key, next);
            }

            MarkWorldDirty();
            OnNpcTrustChanged?.Invoke(key, next, next - current);
            OnSocialStateChanged?.Invoke();
        }

        public bool HasGreetedToday(string npcId)
        {
            var rec = GetOrCreateRecord(npcId);
            return rec.lastGreetDayKey == GetCurrentWorldDayKey();
        }

        public bool HasGiftedToday(string npcId)
        {
            var rec = GetOrCreateRecord(npcId);
            return rec.lastGiftDayKey == GetCurrentWorldDayKey();
        }

        public bool TryGreetNpc(NPCCharacter npc, out string message)
        {
            if (npc == null)
            {
                message = L("social.no_npc_nearby", "No villager nearby to greet.");
                return false;
            }

            if (npc.CurrentState == NPCState.Sleeping)
            {
                message = L("social.npc_sleeping", "{0} is resting for the night.", ResolveNpcName(npc));
                return false;
            }

            string npcId = npc.NpcId;
            var rec = GetOrCreateRecord(npcId);
            int dayKey = GetCurrentWorldDayKey();
            bool firstToday = rec.lastGreetDayKey != dayKey;

            WeatherType weather = GetCurrentWeather();
            int hour = GetCurrentHour24();

            if (firstToday)
            {
                rec.lastGreetDayKey = dayKey;
                rec.socialConversationsCount++;
                AdjustTrust(npcId, NPCSocialCatalog.MaxDailyGreetTrustGain);
                NPCMemoryStore.RecordMemory(npcId, $"greeted_day_{dayKey}");
                GameplayEventBus.ReportTalkedToNpc(npcId);
            }

            PlayNpcVoiceCue(npc, greeting: true, ambient: false);
            TriggerFriendlyAck(npc);

            int trust = GetTrust(npcId);
            NPCSocialCatalog.BuildPlayerGreetingMessage(
                npc.DisplayNameEn,
                string.IsNullOrEmpty(npc.DisplayNameTa) ? npc.DisplayNameEn : npc.DisplayNameTa,
                npc.Occupation,
                trust,
                weather,
                hour,
                out string en,
                out string ta);

            string quote = IsTamil ? ta : en;
            string tierName = NPCSocialCatalog.GetTierLabel(EndingController.GetRelationshipTier(trust), IsTamil);
            message = firstToday
                ? L("social.greet_success", "{0} (+{1} Trust • {2} {3}/100)", quote, NPCSocialCatalog.MaxDailyGreetTrustGain, tierName, trust)
                : L("social.greet_repeat", "{0} ({1} {2}/100)", quote, tierName, trust);

            if (firstToday)
            {
                AddSocialFeedEntry(L("social.feed_greeted", "Exchanged daily greetings with {0} ({1}).", ResolveNpcName(npc), tierName));
            }

            MarkWorldDirty();
            OnSocialStateChanged?.Invoke();
            return true;
        }

        public bool TryGiveBestGiftToNpc(NPCCharacter npc, out string message)
        {
            if (npc == null)
            {
                message = L("social.no_npc_nearby", "No villager nearby to offer a gift.");
                return false;
            }

            var inv = InventoryManager.Instance;
            if (inv == null)
            {
                message = L("social.inventory_unavailable", "Inventory not ready for gifting.");
                return false;
            }

            string bestItemId = FindBestGiftItemInInventory(inv, npc.NpcId, npc.Occupation);
            if (string.IsNullOrEmpty(bestItemId))
            {
                string hint = NPCSocialCatalog.GetPrimaryFavoriteHint(npc.NpcId, npc.Occupation);
                message = L("social.no_gift_items", "No giftable produce, food, or craft carried. ({0} loves {1}!)", ResolveNpcName(npc), hint);
                return false;
            }

            return TryGiftItemToNpc(npc, bestItemId, out message);
        }

        public bool TryGiftItemToNpc(NPCCharacter npc, string itemId, out string message)
        {
            if (npc == null)
            {
                message = L("social.no_npc_nearby", "No villager nearby.");
                return false;
            }

            if (npc.CurrentState == NPCState.Sleeping)
            {
                message = L("social.npc_sleeping", "{0} is resting for the night.", ResolveNpcName(npc));
                return false;
            }

            if (string.IsNullOrWhiteSpace(itemId) || !NPCSocialCatalog.IsGiftableItem(itemId))
            {
                message = L("social.not_giftable", "That item isn't suited as a neighborly gift.");
                return false;
            }

            var inv = InventoryManager.Instance;
            var itemData = GameDataCatalog.GetItem(itemId);
            if (inv == null || itemData == null || inv.GetItemCountById(itemId) <= 0)
            {
                message = L("social.missing_gift_item", "You don't have {0} in your bag.", MarketCatalog.GetItemDisplayName(itemData, itemId));
                return false;
            }

            int dayKey = GetCurrentWorldDayKey();
            var rec = GetOrCreateRecord(npc.NpcId);
            if (rec.lastGiftDayKey == dayKey)
            {
                message = L("social.gift_daily_cap", "{0} already received your kind gift today.", ResolveNpcName(npc));
                return false;
            }

            if (!inv.RemoveItem(itemData, 1))
            {
                message = L("social.missing_gift_item", "Could not retrieve {0} from inventory.", MarketCatalog.GetItemDisplayName(itemData, itemId));
                return false;
            }

            WeatherType weather = GetCurrentWeather();
            GiftAffinity affinity = NPCSocialCatalog.EvaluateGiftAffinity(npc.NpcId, npc.Occupation, itemId);
            int gain = NPCSocialCatalog.ComputeGiftTrustGain(npc.NpcId, npc.Occupation, itemId, weather);

            rec.lastGiftDayKey = dayKey;
            rec.giftsGivenCount++;
            rec.lastGiftItemId = itemId;

            AdjustTrust(npc.NpcId, gain);
            npc.RecordMemory($"gifted_{itemId}");

            PlayNpcVoiceCue(npc, greeting: true, ambient: false);
            TriggerFriendlyAck(npc);

            string npcName = ResolveNpcName(npc);
            string itemName = MarketCatalog.GetItemDisplayName(itemData, itemId);
            int trustAfter = GetTrust(npc.NpcId);
            string tierName = NPCSocialCatalog.GetTierLabel(EndingController.GetRelationshipTier(trustAfter), IsTamil);

            message = affinity switch
            {
                GiftAffinity.Favorite => L("social.gift_favorite",
                    "{0} beams warmly at your {1}! \"Just what I hoped for!\" (+{2} Trust • {3} {4}/100)",
                    npcName, itemName, gain, tierName, trustAfter),
                GiftAffinity.Liked => L("social.gift_liked",
                    "{0} smiles receiving {1}. \"Romba nandri!\" (+{2} Trust • {3} {4}/100)",
                    npcName, itemName, gain, tierName, trustAfter),
                _ => L("social.gift_neutral",
                    "{0} thanks you politely for {1}. (+{2} Trust • {3} {4}/100)",
                    npcName, itemName, gain, tierName, trustAfter)
            };

            AddSocialFeedEntry(L("social.feed_gifted", "Gifted {0} to {1} (+{2} Trust).", itemName, npcName, gain));
            MarkWorldDirty();
            OnSocialStateChanged?.Invoke();
            return true;
        }

        private static string FindBestGiftItemInInventory(InventoryManager inv, string npcId, NPCOccupation occupation)
        {
            string bestId = null;
            int bestScore = -1;

            foreach (var slot in inv.Slots)
            {
                if (slot == null || slot.item == null || slot.count <= 0) continue;
                string id = slot.item.itemId;
                if (!NPCSocialCatalog.IsGiftableItem(id)) continue;

                GiftAffinity aff = NPCSocialCatalog.EvaluateGiftAffinity(npcId, occupation, id);
                int score = aff == GiftAffinity.Favorite ? 100 : (aff == GiftAffinity.Liked ? 50 : 10);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestId = id;
                }
            }

            return bestId;
        }

        public void ScanAndTriggerNpcSocialPairs(float nowSeconds)
        {
            IReadOnlyList<NPCCharacter> npcs = NPCScheduleManager.Instance != null && NPCScheduleManager.Instance.RegisteredNPCs.Count >= 2
                ? NPCScheduleManager.Instance.RegisteredNPCs
                : FindObjectsByType<NPCCharacter>();
            if (npcs == null || npcs.Count < 2) return;

            for (int i = 0; i < npcs.Count; i++)
            {
                var a = npcs[i];
                if (!IsAvailableForNpcChat(a)) continue;

                for (int j = i + 1; j < npcs.Count; j++)
                {
                    var b = npcs[j];
                    if (!IsAvailableForNpcChat(b)) continue;

                    float dist = Vector3.Distance(a.transform.position, b.transform.position);
                    if (dist > 5.2f) continue;

                    string pairKey = string.CompareOrdinal(a.NpcId, b.NpcId) <= 0
                        ? $"{a.NpcId}|{b.NpcId}"
                        : $"{b.NpcId}|{a.NpcId}";

                    if (pairCooldowns.TryGetValue(pairKey, out float nextAllowed) && nowSeconds < nextAllowed)
                    {
                        continue;
                    }

                    pairCooldowns[pairKey] = nowSeconds + 90f;
                    TryFacilitateNpcSocialExchange(a, b, Mathf.RoundToInt(nowSeconds) + i + j);
                    return; // One chatter beat per scan cycle for natural pacing
                }
            }
        }

        public bool TryFacilitateNpcSocialExchange(NPCCharacter a, NPCCharacter b, int seed, out string chatterMessage)
        {
            chatterMessage = string.Empty;
            if (a == null || b == null || a == b) return false;
            if (!IsAvailableForNpcChat(a) || !IsAvailableForNpcChat(b)) return false;

            // Gently orient nearby neighbors toward each other without blocking nav paths
            FaceEachOther(a.transform, b.transform);
            PlayNpcVoiceCue(a, greeting: false, ambient: true);
            TriggerFriendlyAck(a);
            TriggerFriendlyAck(b);

            var recA = GetOrCreateRecord(a.NpcId);
            var recB = GetOrCreateRecord(b.NpcId);
            recA.npcToNpcChatsCount++;
            recB.npcToNpcChatsCount++;

            string regionId = NPCRoutineBootstrap.ResolveActiveRegionId();
            if (string.IsNullOrEmpty(regionId)) regionId = "chennai";
            string topDemandItem = ResolveTopDemandItemLabel(regionId);

            NPCSocialCatalog.PickNpcSocialChatter(
                a.DisplayNameEn,
                string.IsNullOrEmpty(a.DisplayNameTa) ? a.DisplayNameEn : a.DisplayNameTa,
                b.DisplayNameEn,
                string.IsNullOrEmpty(b.DisplayNameTa) ? b.DisplayNameEn : b.DisplayNameTa,
                GetCurrentWeather(),
                GetCurrentHour24(),
                topDemandItem,
                seed,
                out string en,
                out string ta);

            chatterMessage = IsTamil ? ta : en;
            AddSocialFeedEntry(chatterMessage);
            OnCommunityChatter?.Invoke(chatterMessage);
            OnSocialStateChanged?.Invoke();
            return true;
        }

        private bool TryFacilitateNpcSocialExchange(NPCCharacter a, NPCCharacter b, int seed)
        {
            return TryFacilitateNpcSocialExchange(a, b, seed, out _);
        }

        private static bool IsAvailableForNpcChat(NPCCharacter npc)
        {
            if (npc == null || !npc.gameObject.activeInHierarchy) return false;
            NPCState st = npc.CurrentState;
            if (st == NPCState.Socializing || st == NPCState.Idle || st == NPCState.Resting || st == NPCState.Serving)
            {
                return true;
            }
            if (st == NPCState.GoToTarget)
            {
                NPCState next = npc.ScheduledState;
                return next == NPCState.Socializing || next == NPCState.Idle || next == NPCState.Resting || next == NPCState.Serving;
            }
            return false;
        }

        private static void FaceEachOther(Transform a, Transform b)
        {
            Vector3 dirAB = b.position - a.position;
            dirAB.y = 0f;
            if (dirAB.sqrMagnitude > 0.04f)
            {
                a.rotation = Quaternion.LookRotation(dirAB);
                b.rotation = Quaternion.LookRotation(-dirAB);
            }

            var lookA = a.GetComponent<CharacterLookAtController>();
            if (lookA != null) lookA.SetTarget(b, true);

            var lookB = b.GetComponent<CharacterLookAtController>();
            if (lookB != null) lookB.SetTarget(a, true);
        }

        private static void TriggerFriendlyAck(NPCCharacter npc)
        {
            if (npc == null) return;
            var anim = npc.GetComponentInChildren<Animator>();
            if (anim != null && anim.enabled && anim.runtimeAnimatorController != null)
            {
                anim.SetTrigger("IdleAction");
            }
        }

        private static string ResolveTopDemandItemLabel(string regionId)
        {
            TamilNaduSeason season = WorldTimeSystem.Instance != null ? WorldTimeSystem.Instance.CurrentSeason : TamilNaduSeason.NortheastMonsoon;
            WeatherType weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.CurrentWeather : WeatherType.Clear;
            int worldDay = GetCurrentWorldDayKey();

            var topItems = MarketCatalog.GetTopDemandItems(regionId, season, weather, worldDay, 1);
            if (topItems != null && topItems.Count > 0)
            {
                string itemId = topItems[0].itemId;
                var item = GameDataCatalog.GetItem(itemId);
                return MarketCatalog.GetItemDisplayName(item, itemId);
            }
            return MarketCatalog.GetItemDisplayName(GameDataCatalog.GetItem(FarmContent.ProduceRice), "Rice");
        }

        public float GetRegionAverageTrust(string regionId)
        {
            var roster = NPCSocialCatalog.GetRegionalRoster(regionId);
            if (roster == null || roster.Count == 0)
            {
                int sum = 0;
                int count = 0;
                foreach (var kvp in trustMirror)
                {
                    sum += kvp.Value;
                    count++;
                }
                return count > 0 ? (float)sum / count : 0f;
            }

            int total = 0;
            for (int i = 0; i < roster.Count; i++)
            {
                total += GetTrust(roster[i].npcId);
            }
            return (float)total / roster.Count;
        }

        /// <summary>
        /// High local community trust boosts Santhai market stall footfall up to +25%.
        /// Returns 1.0f..1.25f.
        /// </summary>
        public float GetRegionBuyerBoostFactor(string regionId)
        {
            float avgTrust = GetRegionAverageTrust(regionId);
            return 1.0f + Mathf.Clamp(avgTrust / 400f, 0f, 0.25f);
        }

        public int GetNpcBarterBonusPercent(string npcId)
        {
            return NPCSocialCatalog.GetTrustBarterBonusPercent(GetTrust(npcId));
        }

        private void AddSocialFeedEntry(string entry)
        {
            if (string.IsNullOrWhiteSpace(entry)) return;
            recentSocialFeed.Insert(0, entry);
            while (recentSocialFeed.Count > MaxFeedEntries)
            {
                recentSocialFeed.RemoveAt(recentSocialFeed.Count - 1);
            }
        }

        private static string ResolveNpcName(NPCCharacter npc)
        {
            if (npc == null) return "Villager";
            return IsTamil && !string.IsNullOrEmpty(npc.DisplayNameTa) ? npc.DisplayNameTa : npc.DisplayNameEn;
        }

        private static void MarkWorldDirty()
        {
            if (WorldPersistenceManager.Instance != null)
            {
                WorldPersistenceManager.Instance.MarkDirty();
            }
        }

        public void CaptureToWorldState(WorldStateData data)
        {
            if (data == null) return;

            data.npcSocialRecords = new List<SavedNpcSocialRecord>(records.Count);
            foreach (var kvp in records)
            {
                var r = kvp.Value;
                if (r == null) continue;
                data.npcSocialRecords.Add(new SavedNpcSocialRecord
                {
                    npcId = r.npcId,
                    lastGreetDayKey = r.lastGreetDayKey,
                    lastGiftDayKey = r.lastGiftDayKey,
                    giftsGivenCount = r.giftsGivenCount,
                    socialConversationsCount = r.socialConversationsCount,
                    npcToNpcChatsCount = r.npcToNpcChatsCount,
                    lastGiftItemId = r.lastGiftItemId ?? ""
                });
            }

            // Capture authoritative trust map merged with EndingController
            var mergedTrust = new Dictionary<string, int>(trustMirror, StringComparer.OrdinalIgnoreCase);
            if (EndingController.Instance != null)
            {
                foreach (var kvp in EndingController.Instance.GetAllTrustScores())
                {
                    if (!mergedTrust.TryGetValue(kvp.Key, out int existing) || kvp.Value > existing)
                    {
                        mergedTrust[kvp.Key] = kvp.Value;
                    }
                }
            }

            data.npcTrustScores = new List<SavedNpcTrustEntry>(mergedTrust.Count);
            foreach (var kvp in mergedTrust)
            {
                data.npcTrustScores.Add(new SavedNpcTrustEntry { npcId = kvp.Key, trust = kvp.Value });
            }

            data.factionAffinities = new List<SavedFactionAffinityEntry>();
            if (EndingController.Instance != null)
            {
                data.factionAffinities.Add(new SavedFactionAffinityEntry { factionId = "heritage", affinity = EndingController.Instance.GetAffinity("heritage") });
                data.factionAffinities.Add(new SavedFactionAffinityEntry { factionId = "archaeological", affinity = EndingController.Instance.GetAffinity("archaeological") });
                data.factionAffinities.Add(new SavedFactionAffinityEntry { factionId = "agrarian", affinity = EndingController.Instance.GetAffinity("agrarian") });
            }

            data.npcMemories = NPCMemoryStore.SnapshotMemories();
            data.appliedDialogueChoiceIds = NPCMemoryStore.SnapshotAppliedChoices();
            data.npcSocialFeed = new List<string>(recentSocialFeed);
        }

        public void RestoreFromWorldState(WorldStateData data)
        {
            records.Clear();
            trustMirror.Clear();
            recentSocialFeed.Clear();
            pairCooldowns.Clear();

            if (data == null)
            {
                OnSocialStateChanged?.Invoke();
                return;
            }

            if (data.npcSocialRecords != null)
            {
                for (int i = 0; i < data.npcSocialRecords.Count; i++)
                {
                    var r = data.npcSocialRecords[i];
                    if (r == null || string.IsNullOrEmpty(r.npcId)) continue;
                    records[r.npcId] = new SavedNpcSocialRecord
                    {
                        npcId = r.npcId,
                        lastGreetDayKey = r.lastGreetDayKey,
                        lastGiftDayKey = r.lastGiftDayKey,
                        giftsGivenCount = r.giftsGivenCount,
                        socialConversationsCount = r.socialConversationsCount,
                        npcToNpcChatsCount = r.npcToNpcChatsCount,
                        lastGiftItemId = r.lastGiftItemId ?? ""
                    };
                }
            }

            if (data.schemaVersion >= 10 && EndingController.Instance != null)
            {
                var existingKeys = new List<string>(EndingController.Instance.GetAllTrustScores().Keys);
                for (int i = 0; i < existingKeys.Count; i++)
                {
                    EndingController.Instance.SetTrust(existingKeys[i], 0);
                }
            }

            if (data.npcTrustScores != null)
            {
                for (int i = 0; i < data.npcTrustScores.Count; i++)
                {
                    var t = data.npcTrustScores[i];
                    if (t == null || string.IsNullOrEmpty(t.npcId)) continue;
                    int clamped = Mathf.Clamp(t.trust, 0, 100);
                    trustMirror[t.npcId] = clamped;
                    if (EndingController.Instance != null)
                    {
                        EndingController.Instance.SetTrust(t.npcId, clamped);
                    }
                }
            }

            if (data.factionAffinities != null && EndingController.Instance != null)
            {
                for (int i = 0; i < data.factionAffinities.Count; i++)
                {
                    var f = data.factionAffinities[i];
                    if (f != null && !string.IsNullOrEmpty(f.factionId))
                    {
                        EndingController.Instance.SetAffinity(f.factionId, f.affinity);
                    }
                }
            }

            if (data.npcMemories != null && data.npcMemories.Count > 0)
            {
                NPCMemoryStore.RestoreMemories(data.npcMemories);
            }
            if (data.appliedDialogueChoiceIds != null && data.appliedDialogueChoiceIds.Count > 0)
            {
                NPCMemoryStore.RestoreAppliedChoices(data.appliedDialogueChoiceIds);
            }
            if (data.npcSocialFeed != null)
            {
                for (int i = 0; i < data.npcSocialFeed.Count && i < MaxFeedEntries; i++)
                {
                    if (!string.IsNullOrEmpty(data.npcSocialFeed[i]))
                    {
                        recentSocialFeed.Add(data.npcSocialFeed[i]);
                    }
                }
            }

            OnSocialStateChanged?.Invoke();
        }

        public void ResetForTests()
        {
            records.Clear();
            trustMirror.Clear();
            recentSocialFeed.Clear();
            pairCooldowns.Clear();
            socialScanTimer = 0f;
            if (EndingController.Instance != null)
            {
                foreach (var profile in NPCSocialCatalog.AllProfiles)
                {
                    EndingController.Instance.SetTrust(profile.npcId, 0);
                }
            }
            OnSocialStateChanged?.Invoke();
        }

        private static void PlayNpcVoiceCue(NPCCharacter npc, bool greeting, bool ambient)
        {
            if (npc == null) return;
            bool tamil = LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil;
            var barkPlayer = npc.GetComponent<NPCVoiceBarkPlayer>();
            if (barkPlayer != null)
            {
                if (ambient) barkPlayer.PlayAmbientChatter(npc.Occupation, tamil);
                else if (greeting) barkPlayer.PlayGreetingBark(npc.Occupation, tamil);
                else barkPlayer.PlayDialogueCue(npc.Occupation, tamil);
                return;
            }

            if (WhisperingWilds.Audio.AudioManager.Instance == null) return;
            string key = ambient
                ? "chatter_murmur"
                : (greeting
                    ? "greet_warm"
                    : (npc.Occupation == NPCOccupation.Elder ? "dialogue_elder" : "dialogue_artisan"));
            AudioClip clip = NPCVoiceBarkPlayer.LoadLocalizedCueClip(key, tamil);
            if (clip != null)
            {
                WhisperingWilds.Audio.AudioManager.Instance.PlayDialogue(clip, ambient ? 0.55f : 0.8f);
            }
        }
    }
}
