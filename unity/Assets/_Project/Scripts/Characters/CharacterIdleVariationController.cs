using UnityEngine;

namespace WhisperingWilds.Characters
{
    /// <summary>
    /// Adds subtle, human-like idle micro-variations at runtime (breathing sway, weight shift,
    /// head drift) so characters feel alive without requiring bespoke mocap clips.
    /// Applied in LateUpdate on top of existing animation poses.
    /// </summary>
    [DisallowMultipleComponent]
    public class CharacterIdleVariationController : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private Transform chestBone;
        [SerializeField] private Transform headBone;
        [SerializeField] private Transform hipsBone;

        [Header("Behavior")]
        [SerializeField] private bool enableVariation = true;
        [Range(0f, 2f)] [SerializeField] private float intensity = 1f;
        [SerializeField] private float blendSpeed = 3f;

        [Header("Runtime")]
        [SerializeField] private float currentWeight;
        [SerializeField] private float seed;

        private Vector3 hipsBaseLocalPos;
        private bool hipsCached;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            seed = Random.value * 100f;
            ResolveBones();
        }

        private void OnEnable()
        {
            ResolveBones();
            CacheHips();
        }

        private void ResolveBones()
        {
            if (animator == null || !animator.isHuman) return;
            if (chestBone == null) chestBone = animator.GetBoneTransform(HumanBodyBones.Chest) ?? animator.GetBoneTransform(HumanBodyBones.Spine);
            if (headBone == null) headBone = animator.GetBoneTransform(HumanBodyBones.Head);
            if (hipsBone == null) hipsBone = animator.GetBoneTransform(HumanBodyBones.Hips);
        }

        private void CacheHips()
        {
            if (hipsBone != null && !hipsCached)
            {
                hipsBaseLocalPos = hipsBone.localPosition;
                hipsCached = true;
            }
        }

        /// <summary>Set whether variation should be active (e.g. disable during strong actions/emotes if desired).</summary>
        public void SetEnabled(bool enabled) => enableVariation = enabled;

        private void LateUpdate()
        {
            if (animator == null) return;
            if (chestBone == null && headBone == null) ResolveBones();

            // Active mostly when not moving fast; callers can also toggle enableVariation.
            float speed = 0f;
            if (animator.HasParameterOfType("Speed", AnimatorControllerParameterType.Float))
                speed = animator.GetFloat("Speed");
            // Fallback: approximate from transform movement not tracked here; speed param is primary.

            float desired = enableVariation ? Mathf.Clamp01(1f - Mathf.InverseLerp(0.15f, 1.2f, speed)) : 0f;
            currentWeight = Mathf.MoveTowards(currentWeight, desired, Time.deltaTime * blendSpeed);
            if (currentWeight <= 0.001f) return;

            float t = Time.time + seed;
            float w = currentWeight * intensity;

            // Breathing/upper-body sway
            if (chestBone != null)
            {
                float breath = Mathf.Sin(t * 1.6f) * 0.6f * w;
                float sway = Mathf.Sin(t * 0.35f) * 0.8f * w;
                Quaternion rot = Quaternion.Euler(breath, sway * 0.5f, sway);
                chestBone.localRotation = chestBone.localRotation * rot;
            }

            // Subtle head drift
            if (headBone != null)
            {
                float nod = Mathf.Sin(t * 0.9f + 0.7f) * 0.5f * w;
                float turn = Mathf.Sin(t * 0.27f + 1.3f) * 0.8f * w;
                Quaternion rot = Quaternion.Euler(nod, turn, Mathf.Sin(t * 0.4f) * 0.2f * w);
                headBone.localRotation = headBone.localRotation * rot;
            }

            // Gentle weight shift on hips
            if (hipsBone != null)
            {
                CacheHips();
                if (hipsCached)
                {
                    float shift = Mathf.Sin(t * 0.22f) * 0.003f * w;
                    float bob = Mathf.Sin(t * 1.6f) * 0.0015f * w;
                    hipsBone.localPosition = hipsBaseLocalPos + new Vector3(shift, bob, 0f);
                }
            }
        }
    }

    internal static class AnimatorParameterExtensions
    {
        public static bool HasParameterOfType(this Animator self, string name, AnimatorControllerParameterType type)
        {
            if (self == null) return false;
            foreach (var p in self.parameters)
            {
                if (p.type == type && p.name == name) return true;
            }
            return false;
        }
    }
}
