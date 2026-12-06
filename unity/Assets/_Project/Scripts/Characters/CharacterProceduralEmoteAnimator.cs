using UnityEngine;
using WhisperingWilds.Player;

namespace WhisperingWilds.Characters
{
    /// <summary>
    /// Procedural bone-level posing layered on top of authored animation to give each emote a
    /// distinct, human-readable gesture even when bespoke mocap clips are unavailable.
    /// This is a real runtime animation system (not external assets): it drives bone transforms
    /// in LateUpdate with smoothed, emote-specific targets.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerEmoteController))]
    public class CharacterProceduralEmoteAnimator : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private PlayerEmoteController emoteController;

        [Header("Bones (auto-resolved)")]
        [SerializeField] private Transform head;
        [SerializeField] private Transform chest;
        [SerializeField] private Transform spine;
        [SerializeField] private Transform rightUpperArm;
        [SerializeField] private Transform rightLowerArm;
        [SerializeField] private Transform rightHand;
        [SerializeField] private Transform leftUpperArm;
        [SerializeField] private Transform leftLowerArm;

        [Header("Tuning")]
        [SerializeField] private float blendSpeed = 8f;
        [SerializeField] private float gestureStrength = 1f;

        private float weight;
        private PlayerEmoteController.EmoteType activeEmote;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (emoteController == null) emoteController = GetComponent<PlayerEmoteController>();
            ResolveBones();
        }

        private void OnEnable()
        {
            if (emoteController != null)
            {
                emoteController.OnEmoteStarted += HandleStarted;
                emoteController.OnEmoteStopped += HandleStopped;
            }
            ResolveBones();
        }

        private void OnDisable()
        {
            if (emoteController != null)
            {
                emoteController.OnEmoteStarted -= HandleStarted;
                emoteController.OnEmoteStopped -= HandleStopped;
            }
        }

        private void HandleStarted(PlayerEmoteController.EmoteType emote)
        {
            activeEmote = emote;
        }

        private void HandleStopped(PlayerEmoteController.EmoteType emote)
        {
            if (activeEmote == emote) activeEmote = PlayerEmoteController.EmoteType.None;
        }

        private void ResolveBones()
        {
            if (animator == null || !animator.isHuman) return;
            if (head == null) head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (chest == null) chest = animator.GetBoneTransform(HumanBodyBones.Chest) ?? animator.GetBoneTransform(HumanBodyBones.UpperChest);
            if (spine == null) spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            if (rightUpperArm == null) rightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if (rightLowerArm == null) rightLowerArm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            if (rightHand == null) rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (leftUpperArm == null) leftUpperArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            if (leftLowerArm == null) leftLowerArm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        }

        private void LateUpdate()
        {
            if (emoteController == null || animator == null) return;
            bool emoting = emoteController.IsEmoting;
            float targetWeight = emoting ? 1f : 0f;
            weight = Mathf.MoveTowards(weight, targetWeight, Time.deltaTime * blendSpeed);
            if (weight <= 0.001f) return;

            var emote = emoting ? emoteController.CurrentEmote : activeEmote;
            float t = Time.time;
            float w = Mathf.Clamp01(weight) * gestureStrength;

            switch (emote)
            {
                case PlayerEmoteController.EmoteType.Wave:
                    ApplyWave(t, w);
                    break;
                case PlayerEmoteController.EmoteType.Greet:
                    ApplyGreet(t, w);
                    break;
                case PlayerEmoteController.EmoteType.Nod:
                    ApplyNod(t, w);
                    break;
                case PlayerEmoteController.EmoteType.Point:
                    ApplyPoint(t, w);
                    break;
                case PlayerEmoteController.EmoteType.Sit:
                    ApplySit(t, w);
                    break;
                case PlayerEmoteController.EmoteType.Celebrate:
                    ApplyCelebrate(t, w);
                    break;
            }
        }

        private void ApplyWave(float t, float w)
        {
            // Raise right arm and oscillate forearm/hand in a friendly wave.
            float wave = Mathf.Sin(t * 10f) * 22f;
            Rotate(rightUpperArm, new Vector3(-70f, -10f, 55f), w);
            Rotate(rightLowerArm, new Vector3(-15f, 0f, 25f + wave), w);
            Rotate(rightHand, new Vector3(0f, 0f, wave * 0.5f), w * 0.6f);
            Rotate(chest, new Vector3(0f, 6f, 0f), w * 0.4f);
            Rotate(head, new Vector3(2f, 8f, 0f), w * 0.5f);
        }

        private void ApplyGreet(float t, float w)
        {
            // Respectful greeting/bow with slight hand gesture.
            float bow = (Mathf.Sin(t * 2.2f) * 0.5f + 0.5f);
            Rotate(spine, new Vector3(8f * bow, 0f, 0f), w);
            Rotate(chest, new Vector3(10f * bow, 0f, 0f), w);
            Rotate(head, new Vector3(12f * bow, 0f, 0f), w);
            Rotate(rightUpperArm, new Vector3(-25f, 10f, 20f), w * 0.6f);
            Rotate(leftUpperArm, new Vector3(-20f, -10f, -15f), w * 0.5f);
        }

        private void ApplyNod(float t, float w)
        {
            float nod = Mathf.Sin(t * 5.5f) * 10f;
            Rotate(head, new Vector3(nod, 0f, 0f), w);
            Rotate(chest, new Vector3(nod * 0.25f, 0f, 0f), w * 0.5f);
            Rotate(spine, new Vector3(nod * 0.1f, 0f, 0f), w * 0.3f);
        }

        private void ApplyPoint(float t, float w)
        {
            float emphasis = Mathf.Sin(t * 3.5f) * 2f;
            Rotate(chest, new Vector3(2f, 12f, 0f), w);
            Rotate(head, new Vector3(0f, 10f, 0f), w * 0.7f);
            Rotate(rightUpperArm, new Vector3(-55f + emphasis, 25f, 10f), w);
            Rotate(rightLowerArm, new Vector3(-5f, 0f, 0f), w);
            Rotate(leftUpperArm, new Vector3(-5f, -5f, -8f), w * 0.4f);
        }

        private void ApplySit(float t, float w)
        {
            // Resting seated posture emphasis (pairs with crouch/idle pose).
            float breathe = Mathf.Sin(t * 1.8f) * 1.5f;
            Rotate(spine, new Vector3(18f + breathe, 0f, 0f), w * 0.6f);
            Rotate(chest, new Vector3(10f, 0f, 0f), w * 0.5f);
            Rotate(head, new Vector3(-4f, Mathf.Sin(t * 0.4f) * 6f, 0f), w * 0.5f);
            Rotate(leftUpperArm, new Vector3(-15f, 8f, -10f), w * 0.4f);
            Rotate(rightUpperArm, new Vector3(-15f, -8f, 10f), w * 0.4f);
        }

        private void ApplyCelebrate(float t, float w)
        {
            float pump = Mathf.Sin(t * 7f);
            float arms = Mathf.Abs(pump);
            Rotate(chest, new Vector3(-6f, 0f, 0f), w);
            Rotate(head, new Vector3(-8f, 0f, 0f), w * 0.7f);
            Rotate(rightUpperArm, new Vector3(-110f + arms * 10f, -10f, 35f), w);
            Rotate(leftUpperArm, new Vector3(-105f + arms * 10f, 10f, -35f), w);
            Rotate(rightLowerArm, new Vector3(-20f, 0f, 10f * pump), w);
            Rotate(leftLowerArm, new Vector3(-20f, 0f, -10f * pump), w);
        }

        private static void Rotate(Transform bone, Vector3 localEulerOffset, float w)
        {
            if (bone == null || w <= 0f) return;
            bone.localRotation = bone.localRotation * Quaternion.Euler(localEulerOffset * Mathf.Clamp01(w));
        }
    }
}
