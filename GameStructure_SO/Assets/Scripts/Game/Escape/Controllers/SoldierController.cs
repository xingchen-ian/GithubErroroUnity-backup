using UnityEngine;
using GameStructureSO.Game.Escape.Data;
using GameStructureSO.Game.Escape.Events;
using GameStructureSO.Game.Escape.Managers;
using StarterAssets;

namespace GameStructureSO.Game.Escape.Controllers
{
    /// <summary>
    /// 士兵姿态：站立、半蹲、匍匐
    /// </summary>
    public enum SoldierPosture
    {
        Standing,
        Crouching,
        Crawling
    }

    /// <summary>
    /// 士兵控制器
    /// 与ThirdPersonController协同工作，处理游戏逻辑（状态、掩体、隐蔽值、姿态等）
    /// 姿态会改变 CharacterController 高度/中心与移动速度，移动仍由 ThirdPersonController 执行
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(CharacterController))]
    public class SoldierController : MonoBehaviour
    {
        [Header("Data References")]
        [Tooltip("士兵数据")]
        [SerializeField] private SoldierData soldierData;

        [Header("Component References")]
        [Tooltip("Third Person Controller组件（用于获取移动状态）")]
        private ThirdPersonController thirdPersonController;

        [Tooltip("Starter Assets Inputs组件（用于获取输入状态）")]
        private StarterAssetsInputs starterAssetsInputs;

        [Tooltip("角色控制器")]
        private CharacterController characterController;

        [Header("Speed Source")]
        [Tooltip("勾选后：站立时的走路/跑步速度以 ThirdPersonController 上当前值为准（在 Inspector 里改即可）；不勾选则使用 SoldierData 的 moveSpeed/runSpeed")]
        [SerializeField] private bool useThirdPersonControllerBaseSpeeds = false;

        [Header("Optional Animation")]
        [Tooltip("若需姿态动画，在此指定 Animator 并设置 Posture 参数名（0=站立 0.5=半蹲 1=匍匐）")]
        [SerializeField] private Animator postureAnimator;

        [Tooltip("Animator 中表示姿态的参数字符串（Float：0 站立，0.5 半蹲，1 匍匐）")]
        [SerializeField] private string postureParameterName = "Posture";

        [Header("Death Dynamics")]
        [Tooltip("血量归零时启用 ragdoll 或根节点物理倒地。若未指定，会在运行时自动添加。")]
        [SerializeField] private SoldierDeathDynamics deathDynamics;

        [Tooltip("死亡动态的冲击力度。")]
        [SerializeField] private float deathDynamicsImpulse = 6f;

        [Tooltip("死亡动态的旋转力度。")]
        [SerializeField] private float deathDynamicsTorque = 12f;

        [Header("State")]
        [Tooltip("当前掩体加成")]
        private float currentCoverBonus = 0f;

        [Tooltip("当前掩体")]
        private CoverController currentCover = null;

        [Tooltip("当前姿态")]
        private SoldierPosture currentPosture = SoldierPosture.Standing;

        [Tooltip("姿态切换时碰撞体插值速度")]
        [SerializeField] private float postureTransitionSpeed = 8f;

        private Vector3 lastPosition;
        private float initialControllerHeight;
        private Vector3 initialControllerCenter;
        private float targetHeight;
        private Vector3 targetCenter;
        private int _animIDPosture = -1;
        private float standingMoveSpeedCached;
        private float standingSprintSpeedCached;

        private bool controlEnabled = true;
        private bool isDead;

        private Vector3 knockbackVelocity;
        private float knockbackTimeLeft;
        private bool deadFalling;

        public bool IsDead => isDead;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            thirdPersonController = GetComponent<ThirdPersonController>();
            starterAssetsInputs = GetComponent<StarterAssetsInputs>();
            deathDynamics = GetComponent<SoldierDeathDynamics>();
            if (deathDynamics == null)
                deathDynamics = gameObject.AddComponent<SoldierDeathDynamics>();

            if (soldierData == null && EscapeManager.Instance != null)
            {
                soldierData = EscapeManager.Instance.SoldierData;
            }
        }

        private void Start()
        {
            lastPosition = transform.position;

            // 若未在 Inspector 指定 Posture Animator，尝试从本物体或子物体获取
            if (postureAnimator == null)
            {
                postureAnimator = GetComponent<Animator>();
                if (postureAnimator == null)
                    postureAnimator = GetComponentInChildren<Animator>();
                if (postureAnimator != null)
                    Debug.Log("[SoldierController] Posture Animator 未指定，已自动使用本物体或子物体上的 Animator。");
                else
                    Debug.LogWarning("[SoldierController] Posture Animator 未指定且未找到 Animator，姿态参数 Posture 不会更新。请在 Inspector 中指定或确保角色（含子物体）有 Animator。");
            }

            // 记录初始碰撞体尺寸，用于站立姿态
            if (characterController != null)
            {
                initialControllerHeight = characterController.height;
                initialControllerCenter = characterController.center;
                targetHeight = initialControllerHeight;
                targetCenter = initialControllerCenter;
            }

            if (postureAnimator != null && !string.IsNullOrEmpty(postureParameterName))
            {
                _animIDPosture = Animator.StringToHash(postureParameterName);
            }

            if (thirdPersonController != null)
            {
                if (useThirdPersonControllerBaseSpeeds)
                {
                    standingMoveSpeedCached = thirdPersonController.MoveSpeed;
                    standingSprintSpeedCached = thirdPersonController.SprintSpeed;
                }
                else if (soldierData != null)
                {
                    thirdPersonController.MoveSpeed = soldierData.moveSpeed;
                    thirdPersonController.SprintSpeed = soldierData.runSpeed;
                }
            }
        }

        private void Update()
        {
            // 击飞 / 死亡坠落：不受玩家控制，仅受重力与初速度
            if (knockbackTimeLeft > 0f || deadFalling)
            {
                UpdateKnockbackAndRagdoll();
                return;
            }
            if (!controlEnabled) return;

            UpdatePostureInput();
            // 匍匐/半蹲时禁止跳跃：清除跳跃输入，避免 ThirdPersonController 执行跳起
            if ((currentPosture == SoldierPosture.Crawling || currentPosture == SoldierPosture.Crouching) && starterAssetsInputs != null)
                starterAssetsInputs.jump = false;
            ApplyPostureToCharacterController();
            UpdateState();
            CheckEscapePoint();
            UpdateThirdPersonControllerSpeed();
            UpdatePostureAnimator();
        }

        /// <summary>
        /// 击飞 / 死亡坠落：应用速度与重力，击飞结束后若存活则恢复控制，若已死则持续受重力直到落地并保持静止。
        /// </summary>
        private void UpdateKnockbackAndRagdoll()
        {
            if (characterController == null || soldierData == null) return;

            float g = soldierData.knockbackGravity;
            float dt = Time.deltaTime;

            if (knockbackTimeLeft > 0f)
            {
                knockbackVelocity.y += g * dt;
                characterController.Move(knockbackVelocity * dt);
                knockbackTimeLeft -= dt;

                if (knockbackTimeLeft <= 0f)
                {
                    if (EscapeManager.Instance != null && EscapeManager.Instance.GameData != null &&
                        EscapeManager.Instance.GameData.currentHealth > 0f)
                    {
                        SetControlEnabled(true);
                    }
                    else
                    {
                        deadFalling = true;
                        knockbackVelocity = new Vector3(0f, knockbackVelocity.y, 0f);
                    }
                }
                return;
            }

            if (deadFalling)
            {
                knockbackVelocity.y += g * dt;
                characterController.Move(knockbackVelocity * dt);
                if (characterController.isGrounded)
                {
                    knockbackVelocity = Vector3.zero;
                    deadFalling = false;
                }
            }
        }

        /// <summary>
        /// 根据输入与血量更新姿态：血量≤阈值时强制匍匐；否则左 Ctrl = 半蹲，左 Ctrl + C = 匍匐
        /// </summary>
        private void UpdatePostureInput()
        {
            // 血量低于等于阈值时，只能匍匐：运动与动画均为匍匐
            if (soldierData != null && EscapeManager.Instance != null)
            {
                var gameData = EscapeManager.Instance.GameData;
                if (gameData != null && gameData.currentHealth <= soldierData.forcedCrawlHealthThreshold)
                {
                    currentPosture = SoldierPosture.Crawling;
                    return;
                }
            }

            // 血量高于阈值时，完全由玩家控制姿态
            bool holdCrouch = Input.GetKey(KeyCode.LeftControl);
            bool holdCrawl = Input.GetKey(KeyCode.C);

            if (holdCrouch && holdCrawl)
                currentPosture = SoldierPosture.Crawling;
            else if (holdCrouch)
                currentPosture = SoldierPosture.Crouching;
            else
                currentPosture = SoldierPosture.Standing;
        }

        /// <summary>
        /// 根据当前姿态设置 CharacterController 的目标高度与中心
        /// </summary>
        private void ApplyPostureToCharacterController()
        {
            if (characterController == null || soldierData == null) return;

            float h = initialControllerHeight;
            Vector3 c = initialControllerCenter;

            switch (currentPosture)
            {
                case SoldierPosture.Crouching:
                    h = soldierData.crouchHeight;
                    c = new Vector3(initialControllerCenter.x, soldierData.crouchHeight * 0.5f, initialControllerCenter.z);
                    break;
                case SoldierPosture.Crawling:
                    h = soldierData.crawlHeight;
                    c = new Vector3(initialControllerCenter.x, soldierData.crawlHeight * 0.5f, initialControllerCenter.z);
                    break;
                default:
                    h = soldierData.standingHeight > 0.01f ? soldierData.standingHeight : initialControllerHeight;
                    c = (soldierData.standingHeight > 0.01f)
                        ? new Vector3(initialControllerCenter.x, h * 0.5f, initialControllerCenter.z)
                        : initialControllerCenter;
                    break;
            }

            targetHeight = h;
            targetCenter = c;

            float t = Time.deltaTime * postureTransitionSpeed;
            characterController.height = Mathf.Lerp(characterController.height, targetHeight, t);
            characterController.center = Vector3.Lerp(characterController.center, targetCenter, t);
        }

        /// <summary>
        /// 更新姿态动画参数（若已指定 Animator）
        /// </summary>
        private void UpdatePostureAnimator()
        {
            if (postureAnimator == null || !postureAnimator.isActiveAndEnabled || _animIDPosture < 0) return;

            float value = currentPosture == SoldierPosture.Standing ? 0f
                : currentPosture == SoldierPosture.Crouching ? 0.5f : 1f;
            postureAnimator.SetFloat(_animIDPosture, value);
        }

        /// <summary>
        /// 更新ThirdPersonController的速度（姿态、掩体、体力）
        /// </summary>
        private void UpdateThirdPersonControllerSpeed()
        {
            if (thirdPersonController == null || soldierData == null) return;

            float baseMoveSpeed;
            float baseSprintSpeed;

            switch (currentPosture)
            {
                case SoldierPosture.Crouching:
                    baseMoveSpeed = soldierData != null ? soldierData.crouchSpeed : 1.5f;
                    baseSprintSpeed = baseMoveSpeed;
                    if (starterAssetsInputs != null) starterAssetsInputs.sprint = false;
                    break;
                case SoldierPosture.Crawling:
                    baseMoveSpeed = soldierData != null ? soldierData.crawlSpeed : 0.8f;
                    baseSprintSpeed = baseMoveSpeed;
                    if (starterAssetsInputs != null) starterAssetsInputs.sprint = false;
                    break;
                default:
                    if (useThirdPersonControllerBaseSpeeds)
                    {
                        baseMoveSpeed = standingMoveSpeedCached;
                        baseSprintSpeed = standingSprintSpeedCached;
                    }
                    else
                    {
                        baseMoveSpeed = soldierData != null ? soldierData.moveSpeed : 2f;
                        baseSprintSpeed = soldierData != null ? soldierData.runSpeed : 5.335f;
                    }
                    break;
            }

            // 应用掩体速度倍率
            if (currentCover != null && currentCover.CoverData != null)
            {
                float multiplier = currentCover.CoverData.movementSpeedMultiplier;
                baseMoveSpeed *= multiplier;
                baseSprintSpeed *= multiplier;
            }

            // 应用体力限制
            if (EscapeManager.Instance != null)
            {
                var gameData = EscapeManager.Instance.GameData;
                if (gameData != null && gameData.currentStamina <= 0f && starterAssetsInputs != null)
                {
                    starterAssetsInputs.sprint = false;
                }
            }

            thirdPersonController.MoveSpeed = baseMoveSpeed;
            thirdPersonController.SprintSpeed = baseSprintSpeed;
        }

        /// <summary>
        /// 更新状态
        /// </summary>
        private void UpdateState()
        {
            if (EscapeManager.Instance != null)
            {
                // 从ThirdPersonController和StarterAssetsInputs获取状态
                bool isMoving = GetIsMoving();
                bool isRunning = GetIsRunning();
                bool isCrouching = currentPosture == SoldierPosture.Crouching;
                bool isCrawling = currentPosture == SoldierPosture.Crawling;
                EscapeManager.Instance.UpdatePlayerState(isMoving, isRunning, isCrouching, isCrawling, currentCoverBonus);
            }
        }

        /// <summary>
        /// 获取是否在移动
        /// </summary>
        private bool GetIsMoving()
        {
            if (characterController == null) return false;
            Vector3 horizontalVelocity = new Vector3(characterController.velocity.x, 0f, characterController.velocity.z);
            return horizontalVelocity.magnitude > 0.1f;
        }

        /// <summary>
        /// 获取是否在跑步
        /// </summary>
        private bool GetIsRunning()
        {
            if (starterAssetsInputs != null)
            {
                return starterAssetsInputs.sprint && GetIsMoving();
            }
            return Input.GetKey(KeyCode.LeftShift) && GetIsMoving();
        }

        /// <summary>
        /// 是否半蹲
        /// </summary>
        private bool GetIsCrouching()
        {
            return currentPosture == SoldierPosture.Crouching;
        }

        /// <summary>
        /// 是否匍匐
        /// </summary>
        private bool GetIsCrawling()
        {
            return currentPosture == SoldierPosture.Crawling;
        }

        /// <summary>
        /// 检查逃脱点
        /// </summary>
        private void CheckEscapePoint()
        {
            if (EscapeManager.Instance != null)
            {
                EscapeManager.Instance.CheckEscapePoint(transform.position);
            }
        }

        /// <summary>
        /// 进入掩体
        /// </summary>
        public void EnterCover(CoverController cover)
        {
            if (cover == null || cover.CoverData == null) return;

            currentCover = cover;
            currentCoverBonus = cover.CoverData.stealthBonus;

            var coverData = cover.CoverData;
            Debug.Log($"[SoldierController] ===== Entered Cover: {coverData.coverName} =====");
            Debug.Log($"[SoldierController] Detection Chance Multiplier: {coverData.detectionChanceMultiplier}x");
            Debug.Log($"[SoldierController] Is Full Cover: {coverData.isFullCover}");
            Debug.Log($"[SoldierController] Can Lose Tracking: {coverData.canLoseTracking} (Delay: {coverData.loseTrackingDelay}s)");
            Debug.Log($"[SoldierController] Speed Multiplier: {coverData.movementSpeedMultiplier}x");
            Debug.Log($"[SoldierController] Health Regen Bonus: +{coverData.healthRegenBonus}/s");
            Debug.Log($"[SoldierController] Stamina Regen Bonus: +{coverData.staminaRegenBonus}/s");
            
            // 显示当前速度（从ThirdPersonController获取）
            if (thirdPersonController != null)
            {
                Debug.Log($"[SoldierController] Current Move Speed: {thirdPersonController.MoveSpeed} (Base: {soldierData.moveSpeed})");
                Debug.Log($"[SoldierController] Current Sprint Speed: {thirdPersonController.SprintSpeed} (Base: {soldierData.runSpeed})");
            }

            if (EscapeManager.Instance != null)
            {
                EscapeManager.Instance.OnPlayerEnterCover(cover.CoverData);
            }
        }

        /// <summary>
        /// 离开掩体
        /// </summary>
        public void ExitCover()
        {
            if (currentCover != null)
            {
                currentCover = null;
                currentCoverBonus = 0f;

                if (EscapeManager.Instance != null)
                {
                    EscapeManager.Instance.OnPlayerExitCover();
                }
            }
        }

        /// <summary>
        /// 获取当前隐蔽值
        /// </summary>
        public float GetCurrentStealth()
        {
            if (EscapeManager.Instance != null)
            {
                bool isMoving = GetIsMoving();
                bool isRunning = GetIsRunning();
                bool isCrouching = GetIsCrouching();
                bool isCrawling = GetIsCrawling();
                return EscapeManager.Instance.GetCurrentStealth(isMoving, isRunning, isCrouching, isCrawling, currentCoverBonus);
            }
            return 0f;
        }

        /// <summary>
        /// 受到伤害：触发击飞（被抛起）、暂时失去控制；若存活则击飞结束后恢复控制，若血量归零则一直保持“尸体”状态。
        /// </summary>
        public void TakeDamage(float damage, Vector3 damagePosition)
        {
            TakeDamage(
                damage,
                damagePosition,
                AttackType.Bomb,
                null,
                transform.position + Vector3.up * 10f,
                transform.position
            );
        }

        public void TakeDamage(
            float damage,
            Vector3 damagePosition,
            AttackType attackType,
            DroneData drone,
            Vector3 dronePosition,
            Vector3 targetPosition)
        {
            TakeDamage(
                damage,
                damagePosition,
                attackType,
                drone,
                dronePosition,
                targetPosition,
                false,
                0f,
                0f,
                0f
            );
        }

        public void TakeDamage(
            float damage,
            Vector3 damagePosition,
            AttackType attackType,
            DroneData drone,
            Vector3 dronePosition,
            Vector3 targetPosition,
            bool useCustomKnockback,
            float customKnockbackDistance,
            float customKnockbackDuration,
            float customKnockbackUpVelocity)
        {
            // 已死后忽略后续伤害与击飞，避免二次投弹继续推动尸体
            if (isDead) return;
            if (EscapeManager.Instance != null && EscapeManager.Instance.IsPlayerDefeated) return;

            if (soldierData != null && characterController != null)
            {
                Vector3 away = (transform.position - damagePosition);
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f)
                    away = transform.forward * -1f;
                away.Normalize();

                if (useCustomKnockback)
                {
                    float duration = Mathf.Max(0.05f, customKnockbackDuration);
                    float horizontalSpeed = Mathf.Max(0f, customKnockbackDistance) / duration;
                    knockbackVelocity = away * horizontalSpeed + Vector3.up * Mathf.Max(0f, customKnockbackUpVelocity);
                    knockbackTimeLeft = duration;
                }
                else
                {
                    knockbackVelocity = away * soldierData.knockbackForceHorizontal + Vector3.up * soldierData.knockbackForceUp;
                    knockbackTimeLeft = soldierData.knockbackDurationSeconds;
                }

                deadFalling = false;
                SetControlEnabled(false);
            }

            if (EscapeManager.Instance != null && EscapeManager.Instance.GameData != null)
            {
                EscapeManager.Instance.OnPlayerAttacked(
                    drone,
                    damagePosition,
                    attackType,
                    damage,
                    dronePosition,
                    targetPosition
                );
            }
        }

        /// <summary>
        /// 血量归零后的死亡表现入口。由 EscapeManager 在扣血完成后调用，以便拿到准确的致命攻击方向。
        /// </summary>
        public void PlayDeathDynamics(Vector3 impactPosition, Vector3 attackDirection)
        {
            if (isDead) return;

            isDead = true;
            knockbackTimeLeft = 0f;
            knockbackVelocity = Vector3.zero;
            deadFalling = false;
            SetControlEnabled(false);

            if (deathDynamics == null)
                deathDynamics = GetComponent<SoldierDeathDynamics>() ?? gameObject.AddComponent<SoldierDeathDynamics>();

            deathDynamics.PlayDeath(impactPosition, attackDirection, deathDynamicsImpulse, deathDynamicsTorque);
        }

        /// <summary>
        /// 获取移动距离
        /// </summary>
        public float GetDistanceMoved()
        {
            float distance = Vector3.Distance(transform.position, lastPosition);
            lastPosition = transform.position;
            return distance;
        }

        /// <summary>
        /// 启用或禁用玩家控制（血量归零时由 EscapeManager 调用禁用）
        /// 禁用时会清零 Animator 的 Speed/MotionSpeed，避免继续播放死亡前的移动动画（如匍匐前进）而重复循环。
        /// </summary>
        public void SetControlEnabled(bool enabled)
        {
            controlEnabled = enabled;
            if (thirdPersonController != null)
                thirdPersonController.enabled = enabled;
            if (starterAssetsInputs != null && !enabled)
            {
                starterAssetsInputs.move = Vector2.zero;
                starterAssetsInputs.sprint = false;
            }

            // 禁用时强制 Animator 进入“静止”：否则 ThirdPersonController 不再更新 Speed/MotionSpeed，会一直保持死亡前的值，导致重复播放最后动作
            if (!enabled)
            {
                Animator anim = postureAnimator != null ? postureAnimator : (GetComponent<Animator>() ?? GetComponentInChildren<Animator>());
                if (anim != null && anim.isActiveAndEnabled)
                {
                    anim.SetFloat(Animator.StringToHash("Speed"), 0f);
                    anim.SetFloat(Animator.StringToHash("MotionSpeed"), 0f);
                }
            }
        }

        // Getters
        public bool IsMoving => GetIsMoving();
        public bool IsRunning => GetIsRunning();
        public bool IsCrouching => GetIsCrouching();
        public bool IsCrawling => GetIsCrawling();
        public SoldierPosture CurrentPosture => currentPosture;
        public bool IsInCover => currentCover != null;
        public CoverController CurrentCover => currentCover;
        public bool ControlEnabled => controlEnabled;
    }
}
