using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using WhisperingWilds.Campaign;
using WhisperingWilds.Localization;
using WhisperingWilds.NPC;

namespace WhisperingWilds.UI
{
    /// <summary>
    /// Event-driven HUD card surfaced when focusing any Tamil Nadu resident NPC.
    /// Displays live routine state (work/social/monsoon shelter), relationship tier,
    /// trust gauge, favorite gift hint, and quick [E] Talk / [Q] Greet / [F] Gift controls.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NPCSocialHUD : MonoBehaviour
    {
        public static NPCSocialHUD Instance { get; private set; }

        private NPCCharacter focusedNpc;
        private GameObject cardRoot;
        private Text titleText;
        private Text activityText;
        private Text trustText;
        private Text societyText;
        private Image trustFill;
        private Text hintText;
        private Text chatterBannerText;
        private Coroutine chatterHideRoutine;

        public static NPCSocialHUD EnsureAttachedToHUDCanvas()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<NPCSocialHUD>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            Transform parent = null;
            if (HUDManager.Instance != null)
            {
                var canvas = HUDManager.Instance.GetComponentInParent<Canvas>();
                parent = canvas != null ? canvas.transform : HUDManager.Instance.transform;
            }

            if (parent == null)
            {
                var hudCanvas = GameObject.Find("HUD_Canvas");
                if (hudCanvas != null) parent = hudCanvas.transform;
            }

            if (parent == null) return null;

            var go = new GameObject("NPCSocialHUD", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<NPCSocialHUD>();
            Instance = hud;
            return hud;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            BuildUI();
        }

        private void OnEnable()
        {
            if (NPCSocialManager.Instance != null)
            {
                NPCSocialManager.Instance.OnSocialStateChanged += Refresh;
                NPCSocialManager.Instance.OnCommunityChatter += HandleCommunityChatter;
            }
            if (NPCSocietyManager.Instance != null)
            {
                NPCSocietyManager.Instance.OnSocietyStateChanged += Refresh;
            }
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged += OnLanguageChanged;
            }
        }

        private void OnDisable()
        {
            if (NPCSocialManager.Instance != null)
            {
                NPCSocialManager.Instance.OnSocialStateChanged -= Refresh;
                NPCSocialManager.Instance.OnCommunityChatter -= HandleCommunityChatter;
            }
            if (NPCSocietyManager.Instance != null)
            {
                NPCSocietyManager.Instance.OnSocietyStateChanged -= Refresh;
            }
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged -= OnLanguageChanged;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnLanguageChanged(Language lang) => Refresh();

        public void SetFocusedNpc(NPCCharacter npc)
        {
            focusedNpc = npc;
            if (NPCSocialManager.Instance != null)
            {
                NPCSocialManager.Instance.OnSocialStateChanged -= Refresh;
                NPCSocialManager.Instance.OnSocialStateChanged += Refresh;
                NPCSocialManager.Instance.OnCommunityChatter -= HandleCommunityChatter;
                NPCSocialManager.Instance.OnCommunityChatter += HandleCommunityChatter;
            }
            if (NPCSocietyManager.Instance != null)
            {
                NPCSocietyManager.Instance.OnSocietyStateChanged -= Refresh;
                NPCSocietyManager.Instance.OnSocietyStateChanged += Refresh;
            }
            Refresh();
        }

        public void ClearFocusedNpc(NPCCharacter npc)
        {
            if (focusedNpc == npc)
            {
                focusedNpc = null;
                Refresh();
            }
        }

        private void HandleCommunityChatter(string chatter)
        {
            if (chatterBannerText == null || string.IsNullOrEmpty(chatter)) return;
            chatterBannerText.text = chatter;
            chatterBannerText.gameObject.SetActive(true);
            if (chatterHideRoutine != null) StopCoroutine(chatterHideRoutine);
            chatterHideRoutine = StartCoroutine(HideChatterAfterDelay());
        }

        private IEnumerator HideChatterAfterDelay()
        {
            yield return new WaitForSecondsRealtime(6f);
            if (chatterBannerText != null) chatterBannerText.gameObject.SetActive(false);
        }

        public void Refresh()
        {
            if (cardRoot == null) return;

            if (focusedNpc == null)
            {
                cardRoot.SetActive(false);
                return;
            }

            cardRoot.SetActive(true);
            var mgr = NPCSocialManager.EnsureInstance();
            bool tamil = LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil;

            string name = tamil && !string.IsNullOrEmpty(focusedNpc.DisplayNameTa)
                ? focusedNpc.DisplayNameTa
                : focusedNpc.DisplayNameEn;
            string prof = !string.IsNullOrEmpty(focusedNpc.Profession) ? focusedNpc.Profession : focusedNpc.Occupation.ToString();

            int trust = mgr.GetTrust(focusedNpc.NpcId);
            var tier = EndingController.GetRelationshipTier(trust);
            string tierLabel = NPCSocialCatalog.GetTierLabel(tier, tamil);
            string activity = focusedNpc.GetCurrentActivitySummary(tamil);
            string favHint = NPCSocialCatalog.GetPrimaryFavoriteHint(focusedNpc.NpcId, focusedNpc.Occupation);

            titleText.text = $"{name} • {prof}";
            activityText.text = NPCSocialManager.L("social.hud.routine", "Routine: {0}", activity);
            trustText.text = NPCSocialManager.L("social.hud.trust", "{0} ({1}/100) • Loves: {2}", tierLabel, trust, favHint);

            if (societyText != null)
            {
                var agent = NPCSocietyManager.Instance != null ? NPCSocietyManager.Instance.GetAgent(focusedNpc.NpcId) : null;
                if (agent != null && agent.Wallet != null)
                {
                    societyText.text = NPCSocialManager.L(
                        "social.society.hud_line",
                        "Wallet: {0}c  •  Hunger: {1:F0}%  •  Energy: {2:F0}%",
                        agent.Wallet.CoinBalance,
                        agent.hunger,
                        agent.energy);
                    societyText.gameObject.SetActive(true);
                    LocalizedFontProvider.Apply(societyText);
                }
                else
                {
                    societyText.text = string.Empty;
                    societyText.gameObject.SetActive(false);
                }
            }

            if (trustFill != null) trustFill.fillAmount = Mathf.Clamp01(trust / 100f);

            string greetHint = mgr.HasGreetedToday(focusedNpc.NpcId)
                ? NPCSocialManager.L("social.hud.greeted_today", "[E] Talk • [Q] Chat • [F] Gift • [N] Community")
                : NPCSocialManager.L("social.hud.greet_ready", "[E] Talk • [Q] Greet (+3) • [F] Gift Best • [N] Community");
            hintText.text = greetHint;

            LocalizedFontProvider.Apply(titleText);
            LocalizedFontProvider.Apply(activityText);
            LocalizedFontProvider.Apply(trustText);
            LocalizedFontProvider.Apply(hintText);
        }

        private void BuildUI()
        {
            var rt = GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 128f);
            rt.sizeDelta = new Vector2(540f, 154f);

            cardRoot = new GameObject("SocialCard", typeof(RectTransform), typeof(Image));
            cardRoot.transform.SetParent(transform, false);
            var cardRt = cardRoot.GetComponent<RectTransform>();
            cardRt.anchorMin = Vector2.zero;
            cardRt.anchorMax = Vector2.one;
            cardRt.offsetMin = Vector2.zero;
            cardRt.offsetMax = Vector2.zero;

            var bg = cardRoot.GetComponent<Image>();
            bg.color = new Color(0.06f, 0.11f, 0.15f, 0.90f);

            var font = LocalizedFontProvider.Font;

            titleText = CreateText(cardRoot.transform, "Title", font, 17, FontStyle.Bold, new Color(1f, 0.87f, 0.45f),
                new Vector2(14f, -8f), new Vector2(512f, 24f));

            activityText = CreateText(cardRoot.transform, "Activity", font, 13, FontStyle.Normal, new Color(0.75f, 0.94f, 0.86f),
                new Vector2(14f, -34f), new Vector2(512f, 20f));

            trustText = CreateText(cardRoot.transform, "Trust", font, 13, FontStyle.Normal, Color.white,
                new Vector2(14f, -55f), new Vector2(512f, 20f));

            societyText = CreateText(cardRoot.transform, "Society", font, 12, FontStyle.Normal, new Color(0.95f, 0.86f, 0.62f),
                new Vector2(14f, -75f), new Vector2(512f, 18f));
            societyText.gameObject.SetActive(false);

            // Trust progress bar
            var barBgGo = new GameObject("TrustBarBg", typeof(RectTransform), typeof(Image));
            barBgGo.transform.SetParent(cardRoot.transform, false);
            var barBgRt = barBgGo.GetComponent<RectTransform>();
            barBgRt.anchorMin = new Vector2(0f, 1f);
            barBgRt.anchorMax = new Vector2(0f, 1f);
            barBgRt.pivot = new Vector2(0f, 1f);
            barBgRt.anchoredPosition = new Vector2(14f, -97f);
            barBgRt.sizeDelta = new Vector2(512f, 8f);
            barBgGo.GetComponent<Image>().color = new Color(0.16f, 0.22f, 0.28f, 1f);

            var barFillGo = new GameObject("TrustBarFill", typeof(RectTransform), typeof(Image));
            barFillGo.transform.SetParent(barBgGo.transform, false);
            var barFillRt = barFillGo.GetComponent<RectTransform>();
            barFillRt.anchorMin = Vector2.zero;
            barFillRt.anchorMax = Vector2.one;
            barFillRt.offsetMin = Vector2.zero;
            barFillRt.offsetMax = Vector2.zero;
            trustFill = barFillGo.GetComponent<Image>();
            trustFill.color = new Color(0.28f, 0.85f, 0.56f, 1f);
            trustFill.type = Image.Type.Filled;
            trustFill.fillMethod = Image.FillMethod.Horizontal;

            hintText = CreateText(cardRoot.transform, "Hint", font, 12, FontStyle.Bold, new Color(0.84f, 0.90f, 0.98f),
                new Vector2(14f, -112f), new Vector2(512f, 28f));

            // Floating ambient community chatter toast
            var chatterGo = new GameObject("ChatterToast", typeof(RectTransform), typeof(Text));
            chatterGo.transform.SetParent(transform, false);
            var cRt = chatterGo.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 1f);
            cRt.anchorMax = new Vector2(0.5f, 1f);
            cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(0f, 10f);
            cRt.sizeDelta = new Vector2(560f, 30f);
            chatterBannerText = chatterGo.GetComponent<Text>();
            chatterBannerText.font = font;
            chatterBannerText.fontSize = 13;
            chatterBannerText.alignment = TextAnchor.MiddleCenter;
            chatterBannerText.color = new Color(1f, 0.92f, 0.68f);
            chatterGo.SetActive(false);

            cardRoot.SetActive(false);
        }

        private static Text CreateText(Transform parent, string name, Font font, int size, FontStyle style, Color color,
            Vector2 pos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            var txt = go.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            return txt;
        }
    }
}
