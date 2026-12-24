using UnityEngine;
using UnityEngine.UI;
using WhisperingWilds.Gameplay;
using WhisperingWilds.Localization;

namespace WhisperingWilds.UI
{
    /// <summary>
    /// Compact bottom-right reactive vitals strip on <c>HUD_Canvas</c> displaying
    /// Energy, Fullness (Hunger), Hydration, and Warmth buff state without per-frame allocations.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerVitalsHUD : MonoBehaviour
    {
        public static PlayerVitalsHUD Instance { get; private set; }

        [SerializeField] private GameObject hudRoot;
        [SerializeField] private Image energyFill;
        [SerializeField] private Image hungerFill;
        [SerializeField] private Image hydrationFill;
        [SerializeField] private Text summaryText;
        [SerializeField] private Text hintText;

        private bool subscribed;

        public static PlayerVitalsHUD EnsureAttachedToHUDCanvas()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<PlayerVitalsHUD>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var hudMgr = HUDManager.Instance != null ? HUDManager.Instance : FindAnyObjectByType<HUDManager>();
            GameObject canvasHost = hudMgr != null ? hudMgr.gameObject : GameObject.Find("HUD_Canvas");
            if (canvasHost == null) return null;

            return canvasHost.AddComponent<PlayerVitalsHUD>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            EnsureVisualPanel();
        }

        private void OnEnable() => SubscribeEvents();
        private void OnDisable() => UnsubscribeEvents();

        private void Start()
        {
            PlayerVitalsManager.EnsureInstance();
            EnsureVisualPanel();
            SubscribeEvents();
            ApplyFonts();
            RefreshHUD();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (Instance == this) Instance = null;
        }

        private void SubscribeEvents()
        {
            if (subscribed) return;
            subscribed = true;

            if (PlayerVitalsManager.Instance != null)
            {
                PlayerVitalsManager.Instance.OnVitalsChanged += RefreshHUD;
            }
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged += OnLanguageChanged;
            }
        }

        private void UnsubscribeEvents()
        {
            if (!subscribed) return;
            subscribed = false;

            if (PlayerVitalsManager.Instance != null)
            {
                PlayerVitalsManager.Instance.OnVitalsChanged -= RefreshHUD;
            }
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged -= OnLanguageChanged;
            }
        }

        private void OnLanguageChanged(Language _)
        {
            ApplyFonts();
            RefreshHUD();
        }

        public void RefreshHUD()
        {
            if (hudRoot == null) return;

            var vm = PlayerVitalsManager.Instance;
            if (vm == null) return;

            if (energyFill != null) energyFill.fillAmount = Mathf.Clamp01(vm.Energy / PlayerVitalsManager.MaxVitalValue);
            if (hungerFill != null) hungerFill.fillAmount = Mathf.Clamp01(vm.Hunger / PlayerVitalsManager.MaxVitalValue);
            if (hydrationFill != null) hydrationFill.fillAmount = Mathf.Clamp01(vm.Hydration / PlayerVitalsManager.MaxVitalValue);

            if (summaryText != null)
            {
                string warmthPart = vm.HasWarmthBuff
                    ? " | " + CookingState.L("vitals.hud.warm", "Warm {0}s", Mathf.CeilToInt(vm.WarmthBuffSeconds))
                    : string.Empty;

                summaryText.text = CookingState.L("vitals.hud.summary",
                    "E:{0}  F:{1}  H:{2}{3}",
                    Mathf.RoundToInt(vm.Energy),
                    Mathf.RoundToInt(vm.Hunger),
                    Mathf.RoundToInt(vm.Hydration),
                    warmthPart);
            }

            if (hintText != null)
            {
                hintText.text = CookingState.L("vitals.hud.hint", "[H] Eat/Drink  |  [I] Satchel");
            }
        }

        private void ApplyFonts()
        {
            if (summaryText != null) LocalizedFontProvider.Apply(summaryText);
            if (hintText != null) LocalizedFontProvider.Apply(hintText);
        }

        private void EnsureVisualPanel()
        {
            if (hudRoot != null) return;

            GameObject root = new GameObject("PlayerVitalsPanel", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(transform, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.98f, 0.03f);
            rect.anchorMax = new Vector2(0.98f, 0.03f);
            rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(276f, 88f);

            root.GetComponent<Image>().color = new Color(0.06f, 0.08f, 0.10f, 0.82f);

            summaryText = CreateText(root.transform, "Summary", new Vector2(10f, -8f), new Vector2(256f, 20f), 12, FontStyle.Bold, Color.white);
            energyFill = CreateBar(root.transform, "EnergyBar", new Vector2(10f, -32f), new Color(0.32f, 0.86f, 0.44f, 1f));
            hungerFill = CreateBar(root.transform, "HungerBar", new Vector2(10f, -44f), new Color(0.95f, 0.66f, 0.24f, 1f));
            hydrationFill = CreateBar(root.transform, "HydrationBar", new Vector2(10f, -56f), new Color(0.28f, 0.74f, 0.96f, 1f));
            hintText = CreateText(root.transform, "Hint", new Vector2(10f, -66f), new Vector2(256f, 18f), 11, FontStyle.Italic, new Color(0.84f, 0.88f, 0.92f));

            hudRoot = root;
        }

        private static Image CreateBar(Transform parent, string name, Vector2 pos, Color fillColor)
        {
            var bg = new GameObject(name, typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(parent, false);
            var rect = bg.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(256f, 7f);
            bg.GetComponent<Image>().color = new Color(0.18f, 0.20f, 0.22f, 1f);

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(bg.transform, false);
            var fRect = fillGo.GetComponent<RectTransform>();
            fRect.anchorMin = Vector2.zero;
            fRect.anchorMax = Vector2.one;
            fRect.offsetMin = Vector2.zero;
            fRect.offsetMax = Vector2.zero;

            var img = fillGo.GetComponent<Image>();
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.color = fillColor;
            return img;
        }

        private static Text CreateText(Transform parent, string name, Vector2 pos, Vector2 size, int fontSize, FontStyle style, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            var t = go.GetComponent<Text>();
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAnchor.MiddleLeft;
            LocalizedFontProvider.Apply(t);
            return t;
        }
    }
}
