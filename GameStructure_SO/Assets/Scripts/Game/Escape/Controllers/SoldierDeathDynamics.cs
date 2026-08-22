using System.Collections.Generic;
using UnityEngine;

namespace GameStructureSO.Game.Escape.Controllers
{
    /// <summary>
    /// 死亡时的动态表现：优先启用已配置好的骨骼 ragdoll；若模型没有 ragdoll，则退化为根节点胶囊体物理倒地。
    /// </summary>
    [DisallowMultipleComponent]
    public class SoldierDeathDynamics : MonoBehaviour
    {
        [Header("Ragdoll")]
        [Tooltip("如果角色骨骼上已经配置 Rigidbody/Collider/Joint，则死亡时启用 ragdoll。")]
        [SerializeField] private bool useRagdollWhenAvailable = true;

        [Tooltip("死亡时关闭 Animator，让物理系统接管身体。")]
        [SerializeField] private bool disableAnimatorOnDeath = true;

        [Header("Fallback Body Physics")]
        [Tooltip("没有骨骼 ragdoll 时，根节点物理身体的质量。")]
        [SerializeField] private float fallbackMass = 70f;

        [Tooltip("没有骨骼 ragdoll 时，根节点物理身体的线性阻尼。")]
        [SerializeField] private float fallbackDrag = 0.4f;

        [Tooltip("没有骨骼 ragdoll 时，根节点物理身体的角阻尼。")]
        [SerializeField] private float fallbackAngularDrag = 0.15f;

        [Header("Death Camera Target")]
        [Tooltip("死亡摄影机观察点相对尸体包围盒中心的垂直偏移。")]
        [SerializeField] private float deathCameraTargetVerticalOffset = 0.15f;

        [Tooltip("死亡摄影机观察点跟随尸体中心的平滑速度。")]
        [SerializeField] private float deathCameraTargetFollowSpeed = 12f;

        private readonly List<Rigidbody> ragdollBodies = new List<Rigidbody>();
        private readonly List<Collider> ragdollColliders = new List<Collider>();

        private Animator animator;
        private CharacterController characterController;
        private Rigidbody fallbackBody;
        private CapsuleCollider fallbackCollider;
        private Transform deathCameraTarget;
        private bool deathStarted;

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            characterController = GetComponent<CharacterController>();
            CacheRagdollParts();
            SetRagdollEnabled(false, Vector3.zero, Vector3.forward, 0f, 0f);
        }

        public void PlayDeath(Vector3 impactPosition, Vector3 attackDirection, float impulse, float torque)
        {
            if (deathStarted) return;
            deathStarted = true;

            Vector3 impulseDirection = attackDirection.sqrMagnitude > 0.0001f
                ? attackDirection.normalized
                : (transform.position - impactPosition).normalized;

            if (impulseDirection.sqrMagnitude < 0.0001f)
                impulseDirection = -transform.forward;

            if (disableAnimatorOnDeath && animator != null)
                animator.enabled = false;

            if (characterController != null)
                characterController.enabled = false;

            if (useRagdollWhenAvailable && ragdollBodies.Count > 0)
            {
                SetRagdollEnabled(true, impactPosition, impulseDirection, impulse, torque);
                return;
            }

            PlayFallbackBodyPhysics(impulseDirection, impulse, torque);
        }

        private void LateUpdate()
        {
            if (!deathStarted || deathCameraTarget == null) return;

            Vector3 targetPosition = ComputeCorpseCenter();
            float t = 1f - Mathf.Exp(-deathCameraTargetFollowSpeed * Time.deltaTime);
            deathCameraTarget.position = Vector3.Lerp(deathCameraTarget.position, targetPosition, t);
        }

        public Transform GetDeathCameraTarget()
        {
            if (deathCameraTarget == null)
            {
                GameObject targetObject = new GameObject("DeathCameraCorpseTarget");
                deathCameraTarget = targetObject.transform;
            }

            deathCameraTarget.position = ComputeCorpseCenter();
            return deathCameraTarget;
        }

        private void CacheRagdollParts()
        {
            ragdollBodies.Clear();
            ragdollColliders.Clear();

            Rigidbody[] bodies = GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < bodies.Length; i++)
            {
                Rigidbody body = bodies[i];
                if (body == null || body.gameObject == gameObject) continue;

                ragdollBodies.Add(body);

                Collider[] colliders = body.GetComponentsInChildren<Collider>(true);
                for (int j = 0; j < colliders.Length; j++)
                {
                    Collider col = colliders[j];
                    if (col == null || col.isTrigger || ragdollColliders.Contains(col)) continue;
                    ragdollColliders.Add(col);
                }
            }
        }

        private void SetRagdollEnabled(bool enabled, Vector3 impactPosition, Vector3 impulseDirection, float impulse, float torque)
        {
            for (int i = 0; i < ragdollBodies.Count; i++)
            {
                Rigidbody body = ragdollBodies[i];
                if (body == null) continue;

                body.isKinematic = !enabled;
                body.useGravity = enabled;
                body.detectCollisions = enabled;
                body.collisionDetectionMode = enabled ? CollisionDetectionMode.ContinuousDynamic : CollisionDetectionMode.Discrete;

                if (enabled)
                {
                    body.AddForce(impulseDirection * impulse, ForceMode.Impulse);
                    body.AddExplosionForce(impulse, impactPosition, 3f, 0.5f, ForceMode.Impulse);
                    body.AddTorque(Random.onUnitSphere * torque, ForceMode.Impulse);
                }
            }

            for (int i = 0; i < ragdollColliders.Count; i++)
            {
                if (ragdollColliders[i] != null)
                    ragdollColliders[i].enabled = enabled;
            }
        }

        private void PlayFallbackBodyPhysics(Vector3 impulseDirection, float impulse, float torque)
        {
            EnsureFallbackCollider();

            if (fallbackBody == null)
                fallbackBody = gameObject.AddComponent<Rigidbody>();

            fallbackBody.isKinematic = false;
            fallbackBody.useGravity = true;
            fallbackBody.detectCollisions = true;
            fallbackBody.mass = Mathf.Max(1f, fallbackMass);
            fallbackBody.linearDamping = Mathf.Max(0f, fallbackDrag);
            fallbackBody.angularDamping = Mathf.Max(0f, fallbackAngularDrag);
            fallbackBody.constraints = RigidbodyConstraints.None;
            fallbackBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            fallbackBody.AddForce((impulseDirection + Vector3.up * 0.35f) * impulse, ForceMode.Impulse);
            fallbackBody.AddTorque((transform.right + Random.onUnitSphere * 0.35f) * torque, ForceMode.Impulse);
        }

        private void EnsureFallbackCollider()
        {
            if (fallbackCollider == null)
                fallbackCollider = GetComponent<CapsuleCollider>();

            if (fallbackCollider == null)
                fallbackCollider = gameObject.AddComponent<CapsuleCollider>();

            if (characterController != null)
            {
                fallbackCollider.center = characterController.center;
                fallbackCollider.radius = characterController.radius;
                fallbackCollider.height = Mathf.Max(characterController.height, characterController.radius * 2f);
            }

            fallbackCollider.direction = 1;
            fallbackCollider.isTrigger = false;
            fallbackCollider.enabled = true;
        }

        private Vector3 ComputeCorpseCenter()
        {
            bool hasBounds = false;
            Bounds corpseBounds = default;

            for (int i = 0; i < ragdollColliders.Count; i++)
            {
                Collider col = ragdollColliders[i];
                if (col == null || !col.enabled) continue;

                if (!hasBounds)
                {
                    corpseBounds = col.bounds;
                    hasBounds = true;
                }
                else
                {
                    corpseBounds.Encapsulate(col.bounds);
                }
            }

            if (fallbackCollider != null && fallbackCollider.enabled)
            {
                if (!hasBounds)
                {
                    corpseBounds = fallbackCollider.bounds;
                    hasBounds = true;
                }
                else
                {
                    corpseBounds.Encapsulate(fallbackCollider.bounds);
                }
            }

            if (hasBounds)
                return corpseBounds.center + Vector3.up * deathCameraTargetVerticalOffset;

            return transform.position + Vector3.up * 0.8f;
        }
    }
}
