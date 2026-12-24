using UnityEngine;

namespace WhisperingWilds.Characters
{
    /// <summary>
    /// Runtime head/chest look-at for more human, attentive characters.
    /// Uses Animator bone transforms when available and blends smoothly toward a target
    /// (player, speaker, POI) with angle limits to avoid unnatural twisting.
    /// Works without authored IK passes or external mocap assets.
    /// </summary>
    [DisallowMultipleComponent]
    public class CharacterLookAtController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Animator animator;
        [SerializeField] private Transform lookTarget;

        [Header("Bones (auto-resolved if null)")]
        [SerializeField] private Transform headBone;
        [SerializeField] private Transform chestBone;

        [Header("Weights")]
        [Range(0f, 1f)] [SerializeField] private float headWeight = 0.7f;
        [Range(0f, 1f)] [SerializeField] private float chestWeight = 0.25f;
        [SerializeField] private float blendSpeed = 6f;

        [Header("Limits")]
        [SerializeField] private float maxViewAngle = 80f;
        [SerializeField] private float maxDistance = 12f;
        [SerializeField] private float minDistance = 0.4f;
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.55f, 0f);

        [Header("State")]
        [SerializeField] private bool enableLookAt = true;
        [SerializeField] private float currentWeight;

        public Transform LookTarget
        {
            get => lookTarget;
            set => lookTarget = value;
        }

        public bool EnableLookAt
        {
            get => enableLookAt;
            set => enableLookAt = value;
        }

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            ResolveBones();
        }

        private void OnEnable()
        {
            ResolveBones();
        }

        public void SetTarget(Transform target, bool enabled = true)
        {
            lookTarget = target;
            enableLookAt = enabled;
        }

        public void ClearTarget()
        {
            lookTarget = null;
        }

        private void ResolveBones()
        {
            if (animator == null) return;
            if (!animator.isHuman) return;

            if (headBone == null) headBone = animator.GetBoneTransform(HumanBodyBones.Head);
            if (chestBone == null)
            {
                chestBone = animator.GetBoneTransform(HumanBodyBones.Chest);
                if (chestBone == null) chestBone = animator.GetBoneTransform(HumanBodyBones.Spine);
            }
        }

        private void LateUpdate()
        {
            if (!enableLookAt || animator == null) { currentWeight = Mathf.MoveTowards(currentWeight, 0f, Time.deltaTime * blendSpeed); return; }
            if (headBone == null) ResolveBones();
            if (headBone == null) { currentWeight = Mathf.MoveTowards(currentWeight, 0f, Time.deltaTime * blendSpeed); return; }

            float desired = 0f;
            Vector3 aimPoint = Vector3.zero;
            if (lookTarget != null)
            {
                aimPoint = lookTarget.position + targetOffset;
                Vector3 to = aimPoint - headBone.position;
                float dist = to.magnitude;
                if (dist >= minDistance && dist <= maxDistance)
                {
                    float ang = Vector3.Angle(transform.forward, to.normalized);
                    if (ang <= maxViewAngle)
                    {
                        // Fade by angle/distance for natural behavior.
                        float angleFactor = 1f - Mathf.InverseLerp(maxViewAngle * 0.7f, maxViewAngle, ang);
                        float distFactor = 1f - Mathf.InverseLerp(maxDistance * 0.7f, maxDistance, dist);
                        desired = Mathf.Clamp01(angleFactor * distFactor);
                    }
                }
            }

            currentWeight = Mathf.MoveTowards(currentWeight, desired, Time.deltaTime * blendSpeed);
            if (currentWeight <= 0.001f || lookTarget == null) return;

            ApplyLookAt(headBone, aimPoint, headWeight * currentWeight);
            if (chestBone != null)
                ApplyLookAt(chestBone, aimPoint, chestWeight * currentWeight);
        }

        private static void ApplyLookAt(Transform bone, Vector3 worldPoint, float weight)
        {
            if (bone == null || weight <= 0f) return;
            Vector3 dir = worldPoint - bone.position;
            if (dir.sqrMagnitude < 0.0001f) return;

            Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            bone.rotation = Quaternion.Slerp(bone.rotation, targetRot, Mathf.Clamp01(weight));
        }
    }
}
