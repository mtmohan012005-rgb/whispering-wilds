using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WhisperingWilds.UI
{
    /// <summary>
    /// Professional AAA Menu Button Animator for The Whispering Wilds (காட்டு வழி • தடம்).
    /// 
    /// Features:
    /// - Smooth hover scale increase (1.00 -> 1.04) with smooth easing
    /// - Press scale dip (0.97) with instant responsive tactile feedback
    /// - Antique-gold border illumination & background highlight
    /// - Left gold accent indicator reveal
    /// - Audio triggers on hover (ui_hover) and on click (ui_click)
    /// - Full EventSystem support (mouse pointer, keyboard navigation, gamepad selection)
    /// - Operates on unscaled real time (Time.unscaledDeltaTime) so it stays fluid at Time.timeScale = 0
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public class MenuButtonAnimator : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        [Header("Visual Settings")]
        [Tooltip("Scale multiplier when hovered")]
        [SerializeField] private float hoverScale = 1.025f;
        [Tooltip("Scale multiplier when pressed")]
        [SerializeField] private float pressScale = 0.98f;
        [Tooltip("How quickly the button scales to its target")]
        [SerializeField] private float transitionSpeed = 12f;

        [Header("Colors")]
        [SerializeField] private Color normalBorderColor = new Color(0.831f, 0.686f, 0.216f, 0.45f);
        [SerializeField] private Color hoverBorderColor = new Color(0.95f, 0.82f, 0.38f, 1.0f);
        [SerializeField] private Color pressedBorderColor = new Color(1.0f, 0.90f, 0.55f, 1.0f);
        [SerializeField] private Color normalTextColor = new Color(0.949f, 0.910f, 0.835f, 0.96f);
        [SerializeField] private Color hoverTextColor = new Color(1.0f, 0.97f, 0.90f, 1.0f);
        [SerializeField] private Color normalBackgroundColor = new Color(0.08f, 0.09f, 0.10f, 0.72f);
        [SerializeField] private Color hoverBackgroundColor = new Color(0.14f, 0.13f, 0.10f, 0.86f);
        [SerializeField] private Color pressedBackgroundColor = new Color(0.20f, 0.17f, 0.10f, 0.92f);
        [SerializeField] private Color selectedBackgroundColor = new Color(0.16f, 0.14f, 0.10f, 0.90f);

        [Header("Audio")]
        [SerializeField] private AudioClip hoverClip;
        [SerializeField] private AudioClip clickClip;

        private Button _button;
        private Image _image;
        private Outline _outline;
        private RectTransform _rect;
        private Text _text;
        private Transform _leftAccent;
        private Vector3 _targetScale = Vector3.one;
        private bool _isHovered = false;
        private bool _isPressed = false;
        private bool _isFocused = false;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _image = GetComponent<Image>();
            _rect = GetComponent<RectTransform>();
            _outline = GetComponent<Outline>();
            _text = GetComponentInChildren<Text>();
            _leftAccent = transform.Find("LeftAccent");

            EnsureOutline();
            LoadAudioClips();
        }

        private void EnsureOutline()
        {
            if (_outline == null)
            {
                _outline = gameObject.AddComponent<Outline>();
                _outline.effectColor = normalBorderColor;
                _outline.effectDistance = new Vector2(1f, -1f);
                _outline.useGraphicAlpha = true;
            }
        }

        private void LoadAudioClips()
        {
            if (clickClip == null)
            {
                clickClip = Resources.Load<AudioClip>("Audio/UI/ui_click")
                    ?? Resources.Load<AudioClip>("Audio/ui_click")
                    ?? Resources.Load<AudioClip>("ui_click")
                    ?? Resources.Load<AudioClip>("Audio/UI/Click")
                    ?? Resources.Load<AudioClip>("Audio/UI/menu_click");
            }
        }

        private void OnEnable()
        {
            if (_button != null)
            {
                _button.onClick.RemoveListener(OnButtonClicked);
                _button.onClick.AddListener(OnButtonClicked);
            }
            _isHovered = false;
            _isPressed = false;
            _isFocused = false;
            _targetScale = Vector3.one;
            if (_rect != null) _rect.localScale = Vector3.one;
            ApplyVisualState();
        }

        private void OnDisable()
        {
            if (_button != null)
            {
                _button.onClick.RemoveListener(OnButtonClicked);
            }
            if (_clickFeedbackCoroutine != null)
            {
                StopCoroutine(_clickFeedbackCoroutine);
                _clickFeedbackCoroutine = null;
            }
            _isHovered = false;
            _isPressed = false;
            _isFocused = false;
            _targetScale = Vector3.one;
            if (_rect != null) _rect.localScale = Vector3.one;
            ApplyVisualState();
        }

        public void ResetVisualStateImmediate()
        {
            _isHovered = false;
            _isPressed = false;
            _isFocused = false;
            _targetScale = Vector3.one;
            if (_rect != null) _rect.localScale = Vector3.one;
            ApplyVisualState();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            _isHovered = true;
            _targetScale = new Vector3(hoverScale, hoverScale, 1f);
            // Hover audio intentionally disabled (no unnecessary mouse-hover beeps).
            ApplyVisualState();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            _isPressed = false;
            if (!_isFocused)
            {
                _targetScale = Vector3.one;
            }
            ApplyVisualState();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            _isPressed = true;
            _targetScale = new Vector3(pressScale, pressScale, 1f);
            ApplyVisualState();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
            if (_isHovered || _isFocused)
            {
                _targetScale = new Vector3(hoverScale, hoverScale, 1f);
            }
            else
            {
                _targetScale = Vector3.one;
            }
            ApplyVisualState();
        }

        public void OnSelect(BaseEventData eventData)
        {
            _isFocused = true;
            if (!_isHovered)
            {
                _targetScale = new Vector3(hoverScale, hoverScale, 1f);
            }
            ApplyVisualState();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _isFocused = false;
            if (!_isHovered && !_isPressed)
            {
                _targetScale = Vector3.one;
            }
            ApplyVisualState();
        }

        private Coroutine _clickFeedbackCoroutine;

        private void OnButtonClicked()
        {
            PlayClickSound();
            _targetScale = new Vector3(pressScale, pressScale, 1f);
            if (!isActiveAndEnabled || !gameObject.activeInHierarchy)
            {
                ApplyVisualState();
                return;
            }
            if (_clickFeedbackCoroutine != null) StopCoroutine(_clickFeedbackCoroutine);
            _clickFeedbackCoroutine = StartCoroutine(ClickFeedback());
        }

        private System.Collections.IEnumerator ClickFeedback()
        {
            // Short golden press glow, then return to hover/normal state.
            float duration = 0.12f;
            float elapsed = 0f;
            Color baseOutline = _outline != null ? _outline.effectColor : pressedBorderColor;
            Color baseImage = _image != null ? _image.color : pressedBackgroundColor;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float pulse = 1f - Mathf.Abs(t - 0.5f) * 2f;
                if (_outline != null)
                {
                    _outline.effectColor = Color.Lerp(baseOutline, pressedBorderColor, 0.6f + pulse * 0.4f);
                }
                if (_image != null)
                {
                    _image.color = Color.Lerp(baseImage, pressedBackgroundColor, 0.4f + pulse * 0.6f);
                }
                yield return null;
            }
            ApplyVisualState();
            _clickFeedbackCoroutine = null;
        }

        private bool IsAudioSettingsControl()
        {
            Transform current = transform;
            while (current != null)
            {
                if (string.Equals(current.name, "Page_Audio", System.StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                current = current.parent;
            }
            return false;
        }

        private void PlayHoverSound()
        {
            // Hover sound intentionally suppressed to avoid fatiguing/unwanted UI beeps.
        }

        private void PlayClickSound()
        {
            if (IsAudioSettingsControl()) return;
            if (clickClip != null && WhisperingWilds.Audio.AudioManager.Instance != null)
            {
                WhisperingWilds.Audio.AudioManager.Instance.PlayUISound(clickClip, 0.55f);
            }
        }

        private void ApplyVisualState()
        {
            bool highlighted = _isHovered || _isFocused;
            bool selected = _isFocused;

            if (_outline != null)
            {
                if (_isPressed)
                {
                    _outline.effectColor = pressedBorderColor;
                    _outline.effectDistance = new Vector2(1.5f, -1.5f);
                }
                else if (highlighted)
                {
                    _outline.effectColor = hoverBorderColor;
                    _outline.effectDistance = new Vector2(1.2f, -1.2f);
                }
                else
                {
                    _outline.effectColor = normalBorderColor;
                    _outline.effectDistance = new Vector2(1f, -1f);
                }
            }

            if (_image != null)
            {
                if (_isPressed) _image.color = pressedBackgroundColor;
                else if (highlighted) _image.color = hoverBackgroundColor;
                else if (selected) _image.color = selectedBackgroundColor;
                else _image.color = normalBackgroundColor;
            }

            if (_text != null)
            {
                _text.color = highlighted ? hoverTextColor : normalTextColor;
            }

            if (_leftAccent != null)
            {
                _leftAccent.gameObject.SetActive(highlighted || selected);
            }
        }

        private void Update()
        {
            if (_rect == null) return;

            // Smooth scale transition using unscaled time
            Vector3 current = _rect.localScale;
            Vector3 desired = _targetScale;
            _rect.localScale = Vector3.Lerp(current, desired, Time.unscaledDeltaTime * transitionSpeed);
        }
    }
}
