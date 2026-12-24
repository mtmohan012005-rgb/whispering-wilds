using System;
using UnityEngine;

namespace WhisperingWilds.Player
{
    /// <summary>
    /// Lightweight player emote/gesture system for expressive, human-like social actions.
    /// Plays upper-body/full-body gestures through the Animator when available and falls back
    /// to the closest existing interaction/pose clips. Designed to be safe with locomotion:
    /// emotes cancel on movement, jump, or explicit cancel.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerEmoteController : MonoBehaviour
    {
        public enum EmoteType
        {
            None = 0,
            Wave = 1,
            Greet = 2,
            Nod = 3,
            Point = 4,
            Sit = 5,
            Celebrate = 6
        }

        [Header("References")]
        [SerializeField] private Animator animator;
        [SerializeField] private PlayerInputHandler inputHandler;
        [SerializeField] private PlayerMovement movement;

        [Header("Emote Settings")]
        [Tooltip("Seconds before a looping/hold emote auto-exits (Sit). One-shot emotes use clip/timeout.")]
        [SerializeField] private float holdEmoteMaxDuration = 8f;
        [SerializeField] private float oneShotEmoteDuration = 1.6f;
        [SerializeField] private float cancelMoveThreshold = 0.15f;
        [SerializeField] private float blendIn = 0.12f;
        [SerializeField] private float blendOut = 0.15f;

        [Header("Runtime State")]
        [SerializeField] private EmoteType currentEmote = EmoteType.None;
        [SerializeField] private bool isEmoting;
        [SerializeField] private float emoteTimer;

        private static readonly int HashEmoteTrigger = Animator.StringToHash("EmoteTrigger");
        private static readonly int HashEmoteId = Animator.StringToHash("EmoteId");
        private static readonly int HashIsEmoting = Animator.StringToHash("IsEmoting");
        private static readonly int HashInteractTrigger = Animator.StringToHash("InteractTrigger");
        private static readonly int HashInteractionType = Animator.StringToHash("InteractionType");

        public bool IsEmoting => isEmoting;
        public EmoteType CurrentEmote => currentEmote;
        public event Action<EmoteType> OnEmoteStarted;
        public event Action<EmoteType> OnEmoteStopped;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (inputHandler == null) inputHandler = GetComponent<PlayerInputHandler>();
            if (movement == null) movement = GetComponent<PlayerMovement>();
        }

        private void Update()
        {
            if (inputHandler == null) return;

            if (inputHandler.EmoteWaveTriggered) { inputHandler.ConsumeEmoteWave(); PlayEmote(EmoteType.Wave); }
            else if (inputHandler.EmoteGreetTriggered) { inputHandler.ConsumeEmoteGreet(); PlayEmote(EmoteType.Greet); }
            else if (inputHandler.EmoteNodTriggered) { inputHandler.ConsumeEmoteNod(); PlayEmote(EmoteType.Nod); }
            else if (inputHandler.EmotePointTriggered) { inputHandler.ConsumeEmotePoint(); PlayEmote(EmoteType.Point); }
            else if (inputHandler.EmoteSitTriggered) { inputHandler.ConsumeEmoteSit(); ToggleSit(); }
            else if (inputHandler.EmoteCelebrateTriggered) { inputHandler.ConsumeEmoteCelebrate(); PlayEmote(EmoteType.Celebrate); }

            if (!isEmoting) return;

            emoteTimer += Time.deltaTime;

            // Cancel expressive emotes when player intentionally moves/jumps/interacts/cancels.
            if (ShouldCancelForGameplay())
            {
                StopEmote();
                return;
            }

            bool hold = currentEmote == EmoteType.Sit;
            float max = hold ? holdEmoteMaxDuration : oneShotEmoteDuration;
            if (emoteTimer >= max)
            {
                StopEmote();
            }
        }

        public void PlayEmote(EmoteType emote)
        {
            if (emote == EmoteType.None) return;
            if (animator == null || !animator.gameObject.activeInHierarchy) return;
            if (movement != null && !movement.IsGrounded) return;

            bool wasEmoting = isEmoting;
            EmoteType previous = currentEmote;

            currentEmote = emote;
            isEmoting = true;
            emoteTimer = 0f;

            // Preferred path: dedicated emote parameters/states if present in controller.
            bool hasEmoteParams = HasParameter(HashEmoteTrigger, AnimatorControllerParameterType.Trigger)
                                  && HasParameter(HashEmoteId, AnimatorControllerParameterType.Int);
            if (hasEmoteParams)
            {
                animator.SetInteger(HashEmoteId, (int)emote);
                animator.ResetTrigger(HashEmoteTrigger);
                animator.SetTrigger(HashEmoteTrigger);
                if (HasParameter(HashIsEmoting, AnimatorControllerParameterType.Bool))
                    animator.SetBool(HashIsEmoting, true);
            }
            else
            {
                // Fallback: reuse existing interaction/pose states for human-readable gestures.
                PlayFallbackGesture(emote);
            }

            if (!wasEmoting || previous != emote)
                OnEmoteStarted?.Invoke(emote);
        }

        public void ToggleSit()
        {
            if (isEmoting && currentEmote == EmoteType.Sit)
            {
                StopEmote();
                return;
            }
            PlayEmote(EmoteType.Sit);
        }

        public void StopEmote()
        {
            if (!isEmoting) return;

            EmoteType stopped = currentEmote;
            isEmoting = false;
            currentEmote = EmoteType.None;
            emoteTimer = 0f;

            if (animator != null && animator.gameObject.activeInHierarchy)
            {
                if (HasParameter(HashIsEmoting, AnimatorControllerParameterType.Bool))
                    animator.SetBool(HashIsEmoting, false);

                // Return smoothly to locomotion/ground state when possible.
                if (HasState(0, Animator.StringToHash("Ground")))
                    animator.CrossFade("Ground", blendOut, 0, 0f);
            }

            OnEmoteStopped?.Invoke(stopped);
        }

        private void PlayFallbackGesture(EmoteType emote)
        {
            // Map emotes to the most natural available authored/procedural poses.
            // Wave/Greet/Nod/Point -> Interact inspect pose (attentive human gesture)
            // Celebrate -> Harvest action pose (expressive full-body action)
            // Sit -> Crouch pose/state if available, else Interact
            switch (emote)
            {
                case EmoteType.Celebrate:
                    if (HasState(0, Animator.StringToHash("Harvest")))
                    {
                        animator.CrossFade("Harvest", blendIn, 0, 0f);
                    }
                    else if (HasParameter(HashInteractTrigger, AnimatorControllerParameterType.Trigger))
                    {
                        if (HasParameter(HashInteractionType, AnimatorControllerParameterType.Int))
                            animator.SetInteger(HashInteractionType, (int)InteractionType.Inspect);
                        animator.SetTrigger(HashInteractTrigger);
                    }
                    break;
                case EmoteType.Sit:
                    // Prefer crouch idle for a grounded/resting human pose when no dedicated sit state exists.
                    if (movement != null)
                    {
                        // Nudge movement into crouch posture if supported.
                        // (Crouch toggle state is owned by input/movement; animator follows Crouching bool.)
                    }
                    if (HasState(0, Animator.StringToHash("Crouch")))
                        animator.CrossFade("Crouch", blendIn, 0, 0f);
                    else
                        CrossFadeInteractFallback();
                    break;
                default:
                    CrossFadeInteractFallback();
                    break;
            }
        }

        private void CrossFadeInteractFallback()
        {
            if (HasState(0, Animator.StringToHash("Interact")))
            {
                animator.CrossFade("Interact", blendIn, 0, 0f);
                return;
            }

            if (HasParameter(HashInteractTrigger, AnimatorControllerParameterType.Trigger))
            {
                if (HasParameter(HashInteractionType, AnimatorControllerParameterType.Int))
                    animator.SetInteger(HashInteractionType, (int)InteractionType.Talk);
                animator.ResetTrigger(HashInteractTrigger);
                animator.SetTrigger(HashInteractTrigger);
            }
        }

        private bool ShouldCancelForGameplay()
        {
            if (inputHandler == null) return false;

            if (inputHandler.JumpTriggered || inputHandler.CancelTriggered)
                return true;

            // Starting core interactions should take priority over emotes.
            if (inputHandler.InteractTriggered || inputHandler.PrimaryActionTriggered)
                return true;

            Vector2 move = inputHandler.MoveInput;
            if (move.sqrMagnitude > cancelMoveThreshold * cancelMoveThreshold)
                return currentEmote != EmoteType.Sit || move.sqrMagnitude > 0.35f * 0.35f;

            return false;
        }

        private bool HasParameter(int hash, AnimatorControllerParameterType type)
        {
            if (animator == null) return false;
            foreach (var p in animator.parameters)
            {
                if (p.nameHash == hash && p.type == type) return true;
            }
            return false;
        }

        private bool HasState(int layer, int stateHash)
        {
            if (animator == null) return false;
            if (layer < 0 || layer >= animator.layerCount) return false;
            return animator.HasState(layer, stateHash);
        }

        private void OnDisable()
        {
            if (isEmoting) StopEmote();
        }
    }
}
