using UnityEngine;
using System.Collections;
using GameStructureSO.Game.Escape.Data;
using GameStructureSO.Game.Escape.Managers;
using GameStructureSO.Game.Escape.Events;
using GameStructureSO.Game.Escape.UI;

namespace GameStructureSO.Game.Escape.Controllers
{
    /// <summary>
    /// 无人机控制器
    /// 控制无人机的巡逻、发现和攻击行为
    /// </summary>
    public class DroneController : MonoBehaviour
    {
        [Header("Data References")]
        [Tooltip("无人机数据")]
        [SerializeField] private DroneData droneData;

        public DroneData DroneData => droneData;

        [Header("Patrol Settings")]
        [Tooltip("巡逻中心点")]
        [SerializeField] private Vector3 patrolCenter = Vector3.zero;

        [Tooltip("巡逻点（用于固定路线模式）")]
        private Vector3[] patrolPoints;

        [Tooltip("当前目标巡逻点索引（用于固定路线模式）")]
        private int currentPatrolIndex = 0;

        [Tooltip("当前随机巡逻目标点")]
        private Vector3 randomPatrolTarget;

        [Tooltip("是否已到达随机巡逻目标")]
        private bool hasReachedRandomTarget = true;

        [Tooltip("随机巡逻等待计时器")]
        private float randomPatrolWaitTimer = 0f;

        [Header("Camera Settings")]
        [Tooltip("无人机摄影机（用于显示发现画面）")]
        [SerializeField] private Camera droneCamera;

        [Tooltip("摄影机偏移位置（相对于无人机）")]
        [SerializeField] private Vector3 cameraOffset = new Vector3(0f, 0.5f, 0f);

        [Header("State")]
        [Tooltip("是否已发现目标")]
        private bool hasDetectedTarget = false;

        [Tooltip("是否正在攻击")]
        private bool isAttacking = false;

        [Tooltip("攻击阶段")]
        private AttackPhase currentAttackPhase = AttackPhase.None;

        [Tooltip("目标位置")]
        private Vector3 targetPosition = Vector3.zero;

        [Tooltip("目标引用")]
        private Transform targetTransform;

        [Tooltip("飞离目标后的位置")]
        private Vector3 retreatPosition = Vector3.zero;

        [Tooltip("丢失追踪的计时器")]
        private float loseTrackingTimer = 0f;

        [Tooltip("是否正在丢失追踪")]
        private bool isLosingTracking = false;

        private Vector3 currentVelocity;
        private float lastDetectionCheck = 0f;
        private DroneCameraUI cameraUI;
        private AttackType selectedAttackType = AttackType.Bomb;
        private Vector3 lastSuicideAttackStartPosition;
        private Collider[] droneColliders;
        private bool[] droneColliderOriginalStates;
        private Renderer[] droneRenderers;
        private bool[] droneRendererOriginalStates;
        private bool isRespawning;
        private Coroutine attackRoutine;

        public AttackType SelectedAttackType => selectedAttackType;

        private void Start()
        {
            SelectAttackTypeForRun();
            InitializePatrol();
            InitializeCamera();
        }

        private void SelectAttackTypeForRun()
        {
            if (droneData == null) return;

            if (droneData.randomizeAttackMode)
            {
                selectedAttackType = Random.value < 0.5f ? AttackType.Bomb : AttackType.Suicide;
            }
            else
            {
                selectedAttackType = droneData.attackMode == 1 ? AttackType.Suicide : AttackType.Bomb;
            }

            Debug.Log($"[DroneController] Selected attack type for this run: {selectedAttackType}");
        }

        /// <summary>
        /// 初始化摄影机
        /// </summary>
        private void InitializeCamera()
        {
            // 如果没有指定摄影机，创建一个
            if (droneCamera == null)
            {
                GameObject cameraObj = new GameObject("DroneCamera");
                cameraObj.transform.SetParent(transform);
                cameraObj.transform.localPosition = cameraOffset;
                droneCamera = cameraObj.AddComponent<Camera>();
            }

            // 设置摄影机属性
            droneCamera.fieldOfView = 60f;
            droneCamera.enabled = false; // 初始禁用，发现目标后启用

            // 查找DroneCameraUI
            cameraUI = FindFirstObjectByType<DroneCameraUI>();
        }

        private void Update()
        {
            if (droneData == null) return;
            if (isRespawning) return;

            // 更新摄影机位置
            UpdateCameraPosition();

            // 士兵已死后停止一切攻击与发现
            if (IsPlayerDefeated())
            {
                if (isAttacking || hasDetectedTarget)
                    AbortAttackOnPlayerDeath();
                return;
            }

            // 检查是否丢失追踪
            if (hasDetectedTarget)
            {
                CheckLoseTracking();
            }

            if (hasDetectedTarget && !isAttacking)
            {
                StartAttack();
            }
            else if (hasDetectedTarget && isAttacking && currentAttackPhase == AttackPhase.MovingToTarget)
            {
                // 在移动到目标上方的过程中，继续移动
                MoveToTargetAbove();
            }
            else if (hasDetectedTarget && isAttacking && currentAttackPhase == AttackPhase.Retreating)
            {
                // 在飞离目标的过程中，继续移动
                MoveAwayFromTarget();
            }
            else if (!hasDetectedTarget && !isAttacking)
            {
                Patrol();
                CheckDetection();
            }
        }

        private static bool IsPlayerDefeated()
        {
            return EscapeManager.Instance != null && EscapeManager.Instance.IsPlayerDefeated;
        }

        /// <summary>
        /// 士兵阵亡后立刻中止攻击（停止投弹协程，不再追击）。
        /// 已投下的炸弹协程保留，落地时只会播特效、不再造成伤害。
        /// </summary>
        public void AbortAttackOnPlayerDeath()
        {
            if (attackRoutine != null)
            {
                StopCoroutine(attackRoutine);
                attackRoutine = null;
            }

            isAttacking = false;
            currentAttackPhase = AttackPhase.None;
            hasDetectedTarget = false;
            targetTransform = null;
            isLosingTracking = false;
            loseTrackingTimer = 0f;
            SetDroneCollisionEnabled(true);

            if (cameraUI != null)
                cameraUI.HideDroneCamera();
        }

        /// <summary>
        /// 更新摄影机位置
        /// </summary>
        private void UpdateCameraPosition()
        {
            if (droneCamera != null)
            {
                droneCamera.transform.position = transform.position + cameraOffset;
            }
        }

        /// <summary>
        /// 检查是否丢失追踪
        /// </summary>
        private void CheckLoseTracking()
        {
            if (targetTransform == null) return;

            SoldierController player = targetTransform.GetComponent<SoldierController>();
            if (player == null) return;

            CoverController currentCover = player.CurrentCover;
            CoverData coverData = currentCover != null ? currentCover.CoverData : null;

            // 如果玩家在可以丢失追踪的掩体中
            if (coverData != null && coverData.canLoseTracking)
            {
                if (!isLosingTracking)
                {
                    // 开始丢失追踪计时
                    isLosingTracking = true;
                    loseTrackingTimer = 0f;
                    Debug.Log($"[DroneController] Player entered cover that can lose tracking: {coverData.coverName}");
                }

                loseTrackingTimer += Time.deltaTime;

                // 达到延迟时间后，丢失追踪
                if (loseTrackingTimer >= coverData.loseTrackingDelay)
                {
                    OnTargetLost();
                }
            }
            else
            {
                // 玩家不在可以丢失追踪的掩体中，重置计时器
                if (isLosingTracking)
                {
                    isLosingTracking = false;
                    loseTrackingTimer = 0f;
                    Debug.Log("[DroneController] Player left cover, tracking resumed");
                }
            }
        }

        /// <summary>
        /// 初始化巡逻
        /// </summary>
        private void InitializePatrol()
        {
            if (droneData == null) return;

            if (droneData.patrolMode == 0)
            {
                // 固定路线模式：初始化巡逻点
                patrolPoints = new Vector3[droneData.patrolPointCount];
                float angleStep = 360f / droneData.patrolPointCount;

                for (int i = 0; i < droneData.patrolPointCount; i++)
                {
                    float angle = i * angleStep * Mathf.Deg2Rad;
                    float x = Mathf.Cos(angle) * droneData.patrolRadius;
                    float z = Mathf.Sin(angle) * droneData.patrolRadius;
                    patrolPoints[i] = patrolCenter + new Vector3(x, droneData.patrolHeight, z);
                }

                transform.position = patrolPoints[0];
            }
            else
            {
                // 随机移动模式：设置初始位置和随机目标
                transform.position = patrolCenter + new Vector3(0f, droneData.patrolHeight, 0f);
                hasReachedRandomTarget = true;
                randomPatrolWaitTimer = 0f;
                SelectNewRandomPatrolTarget();
            }
        }

        /// <summary>
        /// 巡逻
        /// </summary>
        private void Patrol()
        {
            if (droneData == null) return;

            if (droneData.patrolMode == 0)
            {
                // 固定路线模式
                PatrolFixedRoute();
            }
            else
            {
                // 随机移动模式
                PatrolRandom();
            }
        }

        /// <summary>
        /// 固定路线巡逻
        /// </summary>
        private void PatrolFixedRoute()
        {
            if (patrolPoints == null || patrolPoints.Length == 0) return;

            Vector3 targetPoint = patrolPoints[currentPatrolIndex];
            MoveDroneWithObstacleAvoidance(targetPoint, droneData.patrolSpeed);
            transform.LookAt(targetPoint);

            // 到达巡逻点，前往下一个
            if (Vector3.Distance(transform.position, targetPoint) < 2f)
            {
                currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Length;
            }
        }

        /// <summary>
        /// 随机移动巡逻
        /// </summary>
        private void PatrolRandom()
        {
            // 如果已到达目标点，等待一段时间后选择新目标
            if (hasReachedRandomTarget)
            {
                randomPatrolWaitTimer += Time.deltaTime;

                if (randomPatrolWaitTimer >= droneData.randomPatrolWaitTime)
                {
                    // 选择新的随机目标点
                    SelectNewRandomPatrolTarget();
                    randomPatrolWaitTimer = 0f;
                }
                else
                {
                    // 等待中，可以添加悬停动画
                    return;
                }
            }

            // 移动到随机目标点
            float distance = Vector3.Distance(transform.position, randomPatrolTarget);

            if (distance > 1f)
            {
                MoveDroneWithObstacleAvoidance(randomPatrolTarget, droneData.patrolSpeed);
                transform.LookAt(randomPatrolTarget);
            }
            else
            {
                // 到达目标点
                hasReachedRandomTarget = true;
            }
        }

        /// <summary>
        /// 选择新的随机巡逻目标点
        /// </summary>
        private void SelectNewRandomPatrolTarget()
        {
            // 在巡逻范围内随机选择一个方向
            float randomAngle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float randomDistance = Random.Range(
                droneData.randomPatrolMinDistance,
                droneData.randomPatrolMaxDistance
            );

            // 计算新目标点（相对于巡逻中心）
            Vector3 offset = new Vector3(
                Mathf.Cos(randomAngle) * randomDistance,
                0f,
                Mathf.Sin(randomAngle) * randomDistance
            );

            randomPatrolTarget = patrolCenter + offset;
            randomPatrolTarget.y = droneData.patrolHeight;

            hasReachedRandomTarget = false;

            Debug.Log($"[DroneController] New random patrol target: {randomPatrolTarget}");
        }

        /// <summary>
        /// 玩家是否在本机扫描距离与角度内
        /// </summary>
        public bool IsPlayerInDetectionCone(SoldierController player)
        {
            if (player == null || droneData == null) return false;
            Vector3 playerPosition = player.transform.position;
            Vector3 dronePosition = transform.position;
            if (!droneData.IsInDetectionRange(dronePosition, playerPosition)) return false;
            if (!droneData.IsInDetectionAngle(dronePosition, transform.forward, playerPosition)) return false;
            return true;
        }

        /// <summary>
        /// 若本机扫描到该士兵时的发现概率（0~100）。
        /// 含隐蔽值、掩体倍率、匍匐倍率；完全隐藏掩体为 0。
        /// 不检查距离/角度（供 UI 显示姿态/掩体带来的「被可见率」）。
        /// </summary>
        public float GetDetectionChanceIfScanned(SoldierController player)
        {
            if (player == null || droneData == null) return 0f;

            CoverController currentCover = player.CurrentCover;
            CoverData coverData = currentCover != null ? currentCover.CoverData : null;

            if (coverData != null && coverData.isFullCover)
                return 0f;

            float playerStealth = player.GetCurrentStealth();
            float chance = droneData.CalculateDetectionChance(playerStealth);

            if (coverData != null)
                chance *= coverData.detectionChanceMultiplier;

            // 匍匐倍率：静止才大幅降低发现率；爬行时用接近 1 的倍率（默认不减免）
            if (player.IsCrawling)
            {
                if (!player.IsMoving && droneData.crawlRediscoveryChanceMultiplier >= 0f)
                    chance *= droneData.crawlRediscoveryChanceMultiplier;
                else if (player.IsMoving && droneData.crawlMovingDetectionChanceMultiplier >= 0f)
                    chance *= droneData.crawlMovingDetectionChanceMultiplier;
            }

            return Mathf.Clamp(chance, 0f, 100f);
        }

        /// <summary>
        /// 检查发现目标
        /// </summary>
        private void CheckDetection()
        {
            if (Time.time - lastDetectionCheck < droneData.detectionCheckInterval) return;
            lastDetectionCheck = Time.time;

            SoldierController player = FindFirstObjectByType<SoldierController>();
            if (player == null) return;

            if (!IsPlayerInDetectionCone(player)) return;

            float finalDetectionChance = GetDetectionChanceIfScanned(player);
            if (finalDetectionChance <= 0f) return;

            if (Random.Range(0f, 100f) < finalDetectionChance)
            {
                OnTargetDetected(player, player.transform.position);
            }
        }

        /// <summary>
        /// 发现目标
        /// </summary>
        private void OnTargetDetected(SoldierController player, Vector3 position)
        {
            hasDetectedTarget = true;
            targetTransform = player.transform;
            targetPosition = position;

            if (EscapeManager.Instance != null)
            {
                EscapeManager.Instance.OnPlayerDetected(droneData, position, droneData.baseDetectionChance);
            }

            // 激活无人机摄影机画面
            if (cameraUI != null && droneCamera != null)
            {
                cameraUI.ShowDroneCamera(this, droneCamera);
            }

            Debug.Log($"[DroneController] Target detected at {position}");
        }

        /// <summary>
        /// 开始攻击
        /// </summary>
        private void StartAttack()
        {
            if (isAttacking) return;
            if (IsPlayerDefeated()) return;

            isAttacking = true;
            currentAttackPhase = AttackPhase.MovingToTarget;
            attackRoutine = StartCoroutine(AttackSequence());
        }

        /// <summary>
        /// 移动到目标上方
        /// </summary>
        private void MoveToTargetAbove()
        {
            if (targetTransform == null) return;

            Vector3 targetAbove = targetTransform.position + Vector3.up * droneData.attackHeight;
            float distance = Vector3.Distance(transform.position, targetAbove);

            // 使用阈值判断，只要大概在目标上方就可以
            if (distance > droneData.arrivalThreshold)
            {
                MoveDroneWithObstacleAvoidance(targetAbove, droneData.patrolSpeed);
                transform.LookAt(targetAbove);
            }
        }

        /// <summary>
        /// 检查是否到达目标上方（使用阈值判断）
        /// </summary>
        private bool IsAboveTarget()
        {
            if (targetTransform == null || droneData == null) return false;

            Vector3 targetAbove = targetTransform.position + Vector3.up * droneData.attackHeight;
            float distance = Vector3.Distance(transform.position, targetAbove);
            
            // 检查水平距离和垂直距离
            float horizontalDistance = Vector3.Distance(
                new Vector3(transform.position.x, 0, transform.position.z),
                new Vector3(targetTransform.position.x, 0, targetTransform.position.z)
            );
            float verticalDistance = Mathf.Abs(transform.position.y - targetAbove.y);

            // 只要水平距离和垂直距离都在阈值内，就认为到达了
            return distance <= droneData.arrivalThreshold || 
                   (horizontalDistance <= droneData.arrivalThreshold * 0.8f && 
                    verticalDistance <= droneData.attackHeight * 0.3f);
        }

        /// <summary>
        /// 飞离目标
        /// </summary>
        private void MoveAwayFromTarget()
        {
            if (targetTransform == null) return;

            Vector3 direction = (transform.position - targetTransform.position).normalized;
            float distance = Vector3.Distance(transform.position, targetTransform.position);

            if (distance < droneData.retreatDistance)
            {
                MoveDroneWithObstacleAvoidance(transform.position + direction * droneData.retreatDistance, droneData.retreatSpeed);
                transform.LookAt(targetTransform.position);
            }
            else
            {
                // 到达飞离位置，等待自杀攻击
                currentAttackPhase = AttackPhase.WaitingForSuicide;
            }
        }

        /// <summary>
        /// 攻击序列
        /// </summary>
        private IEnumerator AttackSequence()
        {
            try
            {
                if (droneData == null || targetTransform == null) yield break;

                if (selectedAttackType == AttackType.Suicide)
                {
                    yield return SuicideOnlyAttackSequence();
                    yield break;
                }

                yield return BombOnlyAttackSequence();
            }
            finally
            {
                attackRoutine = null;
            }
        }

        private IEnumerator BombOnlyAttackSequence()
        {
            if (droneData == null || targetTransform == null) yield break;

            // 阶段1: 飞到目标上方
            currentAttackPhase = AttackPhase.MovingToTarget;
            
            // 使用阈值判断，只要大概在目标上方就可以开始投弹
            while (!IsAboveTarget())
            {
                if (targetTransform == null) yield break;
                yield return null; // 等待移动到目标上方（在Update中处理）
            }

            Debug.Log($"[DroneController] Reached position above target (threshold: {droneData.arrivalThreshold}m)");

            // 阶段2: 在目标上方停留一段时间
            currentAttackPhase = AttackPhase.Hovering;
            yield return new WaitForSeconds(droneData.hoverTime);
            Debug.Log("[DroneController] Hovering complete, starting bombing");

            // 阶段3: 投弹攻击（只投2个炸弹）
            currentAttackPhase = AttackPhase.Bombing;
            int bombsToDrop = Mathf.Min(2, droneData.bombCount);
            
            for (int i = 0; i < bombsToDrop; i++)
            {
                if (IsPlayerDefeated())
                {
                    AbortAttackOnPlayerDeath();
                    yield break;
                }

                if (targetTransform != null)
                {
                    DropBomb(targetTransform.position);
                }

                yield return new WaitForSeconds(droneData.bombInterval);
            }

            Debug.Log("[DroneController] Bombing complete, retreating");

            // 阶段4: 飞离目标
            currentAttackPhase = AttackPhase.Retreating;
            retreatPosition = targetTransform.position + (transform.position - targetTransform.position).normalized * droneData.retreatDistance;
            
            while (targetTransform != null && Vector3.Distance(transform.position, targetTransform.position) < droneData.retreatDistance)
            {
                yield return null; // 等待飞离目标（在Update中处理）
            }

            Debug.Log("[DroneController] Bomb attack complete, returning to patrol");

            ResetAttackStateAfterNonLethalAttack();
        }

        private IEnumerator SuicideOnlyAttackSequence()
        {
            if (droneData == null || targetTransform == null) yield break;

            Debug.Log("[DroneController] Suicide attack mode selected, preparing direct dive");
            currentAttackPhase = AttackPhase.WaitingForSuicide;
            yield return new WaitForSeconds(droneData.suicideWaitTime);

            Debug.Log("[DroneController] Starting suicide attack");

            currentAttackPhase = AttackPhase.SuicideAttack;
            yield return SuicideAttack();
        }

        /// <summary>
        /// 投弹
        /// </summary>
        private void DropBomb(Vector3 targetPos)
        {
            if (IsPlayerDefeated()) return;

            if (droneData.bombPrefab != null)
            {
                Vector3 bombSpawnPos = transform.position;
                GameObject bomb = Instantiate(droneData.bombPrefab, bombSpawnPos, Quaternion.identity);
                
                // 这里可以添加炸弹的物理逻辑
                // 简化处理：直接爆炸
                StartCoroutine(ExplodeBomb(bomb, targetPos, droneData.bombRadius, bombSpawnPos));
            }
        }

        /// <summary>
        /// 炸弹爆炸
        /// </summary>
        private IEnumerator ExplodeBomb(GameObject bomb, Vector3 targetPos, float radius, Vector3 dronePositionAtRelease)
        {
            // 等待炸弹落地（简化处理）
            yield return new WaitForSeconds(1f);

            Vector3 impactPosition = ResolveBombImpactPosition(dronePositionAtRelease, targetPos);

            // 士兵已死后只保留爆炸表现，不再造成伤害
            SoldierController player = FindObjectOfType<SoldierController>();
            if (player != null && !IsPlayerDefeated() && !player.IsDead)
            {
                float distance = Vector3.Distance(player.transform.position, impactPosition);
                if (distance <= radius)
                {
                    if (EscapeManager.Instance != null)
                    {
                        EscapeManager.Instance.OnAttackImpactImminent(
                            droneData,
                            impactPosition,
                            AttackType.Bomb,
                            droneData.bombDamage,
                            dronePositionAtRelease,
                            impactPosition
                        );
                    }

                    player.TakeDamage(
                        droneData.bombDamage,
                        impactPosition,
                        AttackType.Bomb,
                        droneData,
                        dronePositionAtRelease,
                        impactPosition
                    );
                }
            }

            // 创建爆炸效果
            if (droneData.explosionEffect != null)
            {
                GameObject explosion = Instantiate(droneData.explosionEffect, impactPosition, Quaternion.identity);
                
                // 确保AudioSource播放（在自身或子对象中查找）
                AudioSource audioSource = explosion.GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = explosion.GetComponentInChildren<AudioSource>();
                }
                
                if (audioSource != null)
                {
                    // 确保AudioSource启用
                    audioSource.enabled = true;
                    
                    // 如果AudioClip已设置，播放音频
                    if (audioSource.clip != null)
                    {
                        if (!audioSource.isPlaying)
                        {
                            audioSource.Play();
                            Debug.Log($"[DroneController] Explosion audio playing: {audioSource.clip.name}");
                        }
                        else
                        {
                            Debug.Log($"[DroneController] Explosion audio already playing: {audioSource.clip.name}");
                        }
                    }
                    else
                    {
                        Debug.LogWarning("[DroneController] Explosion AudioSource has no AudioClip assigned!");
                    }
                }
                else
                {
                    Debug.LogWarning("[DroneController] Explosion prefab has no AudioSource component!");
                }
            }

            Destroy(bomb);
        }

        private Vector3 ResolveBombImpactPosition(Vector3 bombStartPosition, Vector3 targetPos)
        {
            Vector3 movement = targetPos - bombStartPosition;
            if (TryFindBlockingHit(
                    bombStartPosition,
                    movement,
                    Mathf.Max(0.01f, droneData.bombImpactProbeRadius),
                    out BlockingHit hit,
                    false))
            {
                return hit.point;
            }

            return targetPos;
        }

        /// <summary>
        /// 自杀攻击
        /// </summary>
        private IEnumerator SuicideAttack()
        {
            if (targetTransform == null) yield break;

            Vector3 targetBasePos = targetTransform.position;
            Vector3 approachDirection = RandomHorizontalDirection();
            float approachDistance = Random.Range(
                droneData.suicideApproachMinDistance,
                Mathf.Max(droneData.suicideApproachMinDistance, droneData.suicideApproachMaxDistance)
            );
            float approachHeight = Random.Range(
                droneData.suicideApproachMinHeight,
                Mathf.Max(droneData.suicideApproachMinHeight, droneData.suicideApproachMaxHeight)
            );
            Vector3 attackStartPos = targetBasePos + approachDirection * approachDistance + Vector3.up * approachHeight;

            yield return MoveToSuicideStartPoint(attackStartPos);

            if (targetTransform == null) yield break;

            SetDroneCollisionEnabled(false);

            lastSuicideAttackStartPosition = transform.position;
            bool slowApproach = Random.value < droneData.suicideSlowApproachChance;
            Vector3 targetPos = slowApproach
                ? targetTransform.position + Vector3.up * droneData.suicideBodyTargetHeight
                : targetTransform.position;

            float speed = slowApproach ? droneData.suicideSlowApproachSpeed : droneData.suicideSpeed;
            Vector3 startPos = transform.position;
            float distance = Vector3.Distance(startPos, targetPos);
            float duration = Mathf.Max(0.1f, distance / Mathf.Max(0.1f, speed));

            Debug.Log($"[DroneController] Starting suicide attack. Mode={(slowApproach ? "SlowApproach" : "Dive")}, Distance={distance:F1}m, Height={approachHeight:F1}m, Duration={duration:F2}s");

            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (targetTransform != null)
                {
                    targetPos = slowApproach
                        ? targetTransform.position + Vector3.up * droneData.suicideBodyTargetHeight
                        : targetTransform.position;
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (slowApproach)
                {
                    t = Mathf.SmoothStep(0f, 1f, t);
                }

                Vector3 previousPosition = transform.position;
                Vector3 nextPosition = Vector3.Lerp(startPos, targetPos, t);

                ResolveSuicideMovement(
                    previousPosition,
                    nextPosition,
                    targetPos,
                    slowApproach,
                    out Vector3 resolvedPosition,
                    out bool shouldDetonate);

                if (shouldDetonate)
                {
                    transform.position = resolvedPosition;
                    transform.LookAt(targetPos);

                    if (slowApproach)
                    {
                        yield return WaitBeforeSlowDetonation();
                    }

                    OnSuicideExplosion(resolvedPosition);
                    yield break;
                }

                transform.position = resolvedPosition;
                transform.LookAt(targetPos);

                yield return null;
            }

            Debug.Log("[DroneController] Reached target, exploding");

            if (slowApproach)
            {
                yield return WaitBeforeSlowDetonation();
            }
            else
            {
                yield return new WaitForSeconds(0.2f);
            }

            // 爆炸
            OnSuicideExplosion(targetPos);
        }

        private IEnumerator WaitBeforeSlowDetonation()
        {
            float delay = Random.Range(
                droneData.suicideSlowDetonationDelayRange.x,
                Mathf.Max(droneData.suicideSlowDetonationDelayRange.x, droneData.suicideSlowDetonationDelayRange.y)
            );
            yield return new WaitForSeconds(delay);
        }

        private IEnumerator MoveToSuicideStartPoint(Vector3 attackStartPos)
        {
            float speed = Mathf.Max(0.1f, droneData.suicideSetupSpeed);

            while (Vector3.Distance(transform.position, attackStartPos) > droneData.arrivalThreshold)
            {
                MoveDroneWithObstacleAvoidance(attackStartPos, speed);
                transform.LookAt(attackStartPos);
                yield return null;
            }
        }

        private void MoveDroneWithObstacleAvoidance(Vector3 targetPosition, float speed)
        {
            Vector3 toTarget = targetPosition - transform.position;
            float distanceToTarget = toTarget.magnitude;
            if (distanceToTarget <= 0.001f) return;

            Vector3 direction = toTarget / distanceToTarget;
            float step = Mathf.Min(speed * Time.deltaTime, distanceToTarget);
            Vector3 desiredMovement = direction * step;
            Vector3 resolvedMovement = ResolveObstacleAvoidanceMovement(transform.position, desiredMovement);
            transform.position += resolvedMovement;
        }

        private Vector3 ResolveObstacleAvoidanceMovement(Vector3 origin, Vector3 desiredMovement)
        {
            float movementDistance = desiredMovement.magnitude;
            if (movementDistance <= 0.001f) return desiredMovement;

            Vector3 direction = desiredMovement / movementDistance;
            float probeRadius = Mathf.Max(0.01f, droneData.obstacleAvoidanceProbeRadius);

            if (!TryFindBlockingHit(origin, desiredMovement, probeRadius, out BlockingHit hit, true))
            {
                return desiredMovement;
            }

            if (Vector3.Distance(origin, hit.point) <= 0.001f)
            {
                Vector3 recoveryDirection = (hit.normal + Vector3.up * droneData.obstacleAvoidanceUpBias).normalized;
                if (recoveryDirection.sqrMagnitude < 0.001f)
                {
                    recoveryDirection = Vector3.up;
                }
                return recoveryDirection * movementDistance;
            }

            Vector3 around = Vector3.ProjectOnPlane(direction, hit.normal);
            if (around.sqrMagnitude < 0.001f)
            {
                around = Vector3.Cross(Vector3.up, direction);
            }

            Vector3 side = Vector3.Cross(Vector3.up, hit.normal);
            if (Vector3.Dot(side, direction) < 0f)
            {
                side = -side;
            }

            Vector3 avoidanceDirection =
                around.normalized +
                side.normalized * droneData.obstacleAvoidanceSideBias +
                Vector3.up * droneData.obstacleAvoidanceUpBias;

            if (avoidanceDirection.sqrMagnitude < 0.001f)
            {
                avoidanceDirection = Vector3.up;
            }

            return avoidanceDirection.normalized * movementDistance;
        }

        private Vector3 RandomHorizontalDirection()
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)).normalized;
        }

        private void ResolveSuicideMovement(
            Vector3 previousPosition,
            Vector3 desiredPosition,
            Vector3 targetPos,
            bool slowApproach,
            out Vector3 resolvedPosition,
            out bool shouldDetonate)
        {
            float detonationDistance = slowApproach
                ? droneData.suicideSlowDetonationDistance
                : droneData.suicideDiveDetonationDistance;

            if (Vector3.Distance(desiredPosition, targetPos) <= detonationDistance)
            {
                resolvedPosition = desiredPosition;
                shouldDetonate = true;
                return;
            }

            Vector3 movement = desiredPosition - previousPosition;
            float movementDistance = movement.magnitude;
            if (movementDistance <= 0.001f)
            {
                resolvedPosition = desiredPosition;
                shouldDetonate = false;
                return;
            }

            if (TryFindBlockingHit(
                    previousPosition,
                    movement,
                    droneData.suicideImpactProbeRadius,
                    out BlockingHit hit,
                    false))
            {
                if (hit.collider.GetComponentInParent<SoldierController>() != null ||
                    (!slowApproach && Vector3.Distance(previousPosition, targetPos) <= droneData.suicideTerminalDistance))
                {
                    resolvedPosition = hit.point;
                    shouldDetonate = true;
                    return;
                }

                resolvedPosition = GetObstacleAvoidancePosition(previousPosition, movement, hit.normal, movementDistance);
                shouldDetonate = false;
                return;
            }

            resolvedPosition = desiredPosition;
            shouldDetonate = false;
        }

        private bool TryFindBlockingHit(Vector3 origin, Vector3 movement, float radius, out BlockingHit hit, bool ignorePlayer)
        {
            hit = new BlockingHit();

            float movementDistance = movement.magnitude;
            if (movementDistance <= 0.001f)
            {
                return false;
            }

            Vector3 direction = movement / movementDistance;
            int layerMask = droneData.obstacleLayerMask.value;
            float safeRadius = Mathf.Max(0.01f, radius);

            if (Physics.SphereCast(
                    origin,
                    safeRadius,
                    direction,
                    out RaycastHit sphereHit,
                    movementDistance + safeRadius,
                    layerMask,
                    QueryTriggerInteraction.Ignore) &&
                IsBlockingHit(sphereHit.collider, ignorePlayer))
            {
                hit = BlockingHit.FromRaycastHit(sphereHit);
                return true;
            }

            if (Physics.Linecast(
                    origin,
                    origin + movement,
                    out RaycastHit lineHit,
                    layerMask,
                    QueryTriggerInteraction.Ignore) &&
                IsBlockingHit(lineHit.collider, ignorePlayer))
            {
                hit = BlockingHit.FromRaycastHit(lineHit);
                return true;
            }

            Collider[] overlaps = Physics.OverlapSphere(
                origin + movement,
                safeRadius,
                layerMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < overlaps.Length; i++)
            {
                if (!IsBlockingHit(overlaps[i], ignorePlayer)) continue;

                Vector3 closestPoint = overlaps[i].ClosestPoint(origin + movement);
                hit = new BlockingHit
                {
                    collider = overlaps[i],
                    point = closestPoint,
                    normal = (origin - closestPoint).sqrMagnitude > 0.001f
                        ? (origin - closestPoint).normalized
                        : Vector3.up,
                    distance = movementDistance
                };
                return true;
            }

            return false;
        }

        private struct BlockingHit
        {
            public Collider collider;
            public Vector3 point;
            public Vector3 normal;
            public float distance;

            public static BlockingHit FromRaycastHit(RaycastHit hit)
            {
                return new BlockingHit
                {
                    collider = hit.collider,
                    point = hit.point,
                    normal = hit.normal,
                    distance = hit.distance
                };
            }
        }

        private bool IsBlockingHit(Collider hitCollider, bool ignorePlayer)
        {
            if (hitCollider == null) return false;
            if (IsOwnCollider(hitCollider)) return false;
            if (ignorePlayer && hitCollider.GetComponentInParent<SoldierController>() != null) return false;
            return true;
        }

        private Vector3 GetObstacleAvoidancePosition(Vector3 previousPosition, Vector3 movement, Vector3 obstacleNormal, float movementDistance)
        {
            Vector3 forwardAroundObstacle = Vector3.ProjectOnPlane(movement.normalized, obstacleNormal);
            if (forwardAroundObstacle.sqrMagnitude < 0.001f)
            {
                forwardAroundObstacle = Vector3.Cross(Vector3.up, movement.normalized);
            }

            Vector3 avoidanceDirection = (forwardAroundObstacle.normalized + Vector3.up * droneData.suicideAvoidanceUpBias).normalized;
            return previousPosition + avoidanceDirection * movementDistance;
        }

        private bool IsOwnCollider(Collider hitCollider)
        {
            EnsureDroneColliderCache();
            if (hitCollider == null || droneColliders == null) return false;

            for (int i = 0; i < droneColliders.Length; i++)
            {
                if (hitCollider == droneColliders[i])
                {
                    return true;
                }
            }

            return false;
        }

        private void SetDroneCollisionEnabled(bool enabled, bool force = false)
        {
            if (!force && !droneData.disableCollisionDuringSuicideAttack) return;

            EnsureDroneColliderCache();

            for (int i = 0; i < droneColliders.Length; i++)
            {
                if (droneColliders[i] != null)
                {
                    droneColliders[i].enabled = enabled ? droneColliderOriginalStates[i] : false;
                }
            }
        }

        private void EnsureDroneColliderCache()
        {
            if (droneColliders != null) return;

            droneColliders = GetComponentsInChildren<Collider>();
            droneColliderOriginalStates = new bool[droneColliders.Length];
            for (int i = 0; i < droneColliders.Length; i++)
            {
                droneColliderOriginalStates[i] = droneColliders[i] != null && droneColliders[i].enabled;
            }
        }

        /// <summary>
        /// 自杀爆炸
        /// </summary>
        private void OnSuicideExplosion(Vector3 position)
        {
            // 检查玩家是否在爆炸范围内
            SoldierController player = FindObjectOfType<SoldierController>();
            if (player != null && !IsPlayerDefeated() && !player.IsDead)
            {
                float distance = Vector3.Distance(player.transform.position, position);
                if (distance <= droneData.suicideRadius)
                {
                    if (EscapeManager.Instance != null)
                    {
                        EscapeManager.Instance.OnAttackImpactImminent(
                            droneData,
                            position,
                            AttackType.Suicide,
                            droneData.suicideDamage,
                            lastSuicideAttackStartPosition,
                            targetTransform != null ? targetTransform.position : position
                        );
                    }

                    player.TakeDamage(
                        droneData.suicideDamage,
                        position,
                        AttackType.Suicide,
                        droneData,
                        lastSuicideAttackStartPosition,
                        targetTransform != null ? targetTransform.position : position,
                        true,
                        droneData.suicideKnockbackDistance,
                        droneData.suicideKnockbackDuration,
                        droneData.suicideKnockbackUpVelocity
                    );
                }
            }

            // 创建爆炸效果
            if (droneData.explosionEffect != null)
            {
                GameObject explosion = Instantiate(droneData.explosionEffect, position, Quaternion.identity);
                
                // 确保AudioSource播放（在自身或子对象中查找）
                AudioSource audioSource = explosion.GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = explosion.GetComponentInChildren<AudioSource>();
                }
                
                if (audioSource != null)
                {
                    // 确保AudioSource启用
                    audioSource.enabled = true;
                    
                    // 如果AudioClip已设置，播放音频
                    if (audioSource.clip != null)
                    {
                        if (!audioSource.isPlaying)
                        {
                            audioSource.Play();
                            Debug.Log($"[DroneController] Suicide explosion audio playing: {audioSource.clip.name}");
                        }
                        else
                        {
                            Debug.Log($"[DroneController] Suicide explosion audio already playing: {audioSource.clip.name}");
                        }
                    }
                    else
                    {
                        Debug.LogWarning("[DroneController] Explosion AudioSource has no AudioClip assigned!");
                    }
                }
                else
                {
                    Debug.LogWarning("[DroneController] Explosion prefab has no AudioSource component!");
                }
            }

            // 隐藏无人机摄影机画面
            if (cameraUI != null)
            {
                cameraUI.HideDroneCamera();
            }

            if (droneData.respawnAfterSuicideExplosion)
            {
                StartCoroutine(RespawnAfterExplosion());
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private IEnumerator RespawnAfterExplosion()
        {
            isRespawning = true;
            hasDetectedTarget = false;
            targetTransform = null;
            isAttacking = false;
            currentAttackPhase = AttackPhase.None;
            isLosingTracking = false;
            loseTrackingTimer = 0f;
            SetDroneVisible(false);
            SetDroneCollisionEnabled(false, true);

            float delay = Random.Range(
                droneData.respawnDelayRange.x,
                Mathf.Max(droneData.respawnDelayRange.x, droneData.respawnDelayRange.y)
            );
            yield return new WaitForSeconds(delay);

            if (IsPlayerDefeated())
            {
                yield break;
            }

            SelectAttackTypeForRun();
            transform.position = PickRespawnPosition();
            transform.rotation = Quaternion.identity;
            SetDroneVisible(true);
            SetDroneCollisionEnabled(true, true);
            InitializePatrolAfterRespawn();
            isRespawning = false;

            Debug.Log($"[DroneController] Drone respawned after {delay:F1}s. AttackType={selectedAttackType}");
        }

        private Vector3 PickRespawnPosition()
        {
            Vector3 center = patrolCenter;
            SoldierController player = FindFirstObjectByType<SoldierController>();
            if (player != null)
            {
                center = player.transform.position;
            }
            patrolCenter = center;

            Vector3 direction = RandomHorizontalDirection();
            float distance = Random.Range(
                droneData.respawnMinDistance,
                Mathf.Max(droneData.respawnMinDistance, droneData.respawnMaxDistance)
            );

            Vector3 position = center + direction * distance;
            position.y = droneData.respawnHeight;
            return position;
        }

        private void InitializePatrolAfterRespawn()
        {
            patrolPoints = null;
            currentPatrolIndex = 0;
            hasReachedRandomTarget = true;
            randomPatrolWaitTimer = 0f;
            lastDetectionCheck = Time.time;
            SelectNewRandomPatrolTarget();
        }

        private void SetDroneVisible(bool visible)
        {
            if (droneRenderers == null)
            {
                droneRenderers = GetComponentsInChildren<Renderer>();
                droneRendererOriginalStates = new bool[droneRenderers.Length];
                for (int i = 0; i < droneRenderers.Length; i++)
                {
                    droneRendererOriginalStates[i] = droneRenderers[i] != null && droneRenderers[i].enabled;
                }
            }

            for (int i = 0; i < droneRenderers.Length; i++)
            {
                if (droneRenderers[i] != null)
                {
                    droneRenderers[i].enabled = visible ? droneRendererOriginalStates[i] : false;
                }
            }

            if (droneCamera != null)
            {
                droneCamera.enabled = false;
            }
        }

        private void ResetAttackStateAfterNonLethalAttack()
        {
            hasDetectedTarget = false;
            targetTransform = null;
            isAttacking = false;
            currentAttackPhase = AttackPhase.None;
            isLosingTracking = false;
            loseTrackingTimer = 0f;

            if (cameraUI != null)
            {
                cameraUI.HideDroneCamera();
            }
        }

        /// <summary>
        /// 丢失目标（当士兵逃脱、进入掩体或无人机被摧毁时调用）
        /// </summary>
        public void OnTargetLost()
        {
            hasDetectedTarget = false;
            targetTransform = null;
            isLosingTracking = false;
            loseTrackingTimer = 0f;

            // 停止攻击
            if (isAttacking)
            {
                if (attackRoutine != null)
                {
                    StopCoroutine(attackRoutine);
                    attackRoutine = null;
                }

                isAttacking = false;
                currentAttackPhase = AttackPhase.None;
                SetDroneCollisionEnabled(true);
            }

            // 隐藏无人机摄影机画面
            if (cameraUI != null)
            {
                cameraUI.HideDroneCamera();
            }

            Debug.Log("[DroneController] Target lost - returning to patrol");
        }

        /// <summary>
        /// 攻击阶段枚举
        /// </summary>
        private enum AttackPhase
        {
            None,               // 无攻击
            MovingToTarget,     // 移动到目标上方
            Hovering,           // 在目标上方停留
            Bombing,            // 投弹
            Retreating,        // 飞离目标
            WaitingForSuicide,  // 等待自杀攻击时机
            SuicideAttack       // 自杀攻击
        }

        private void OnDrawGizmos()
        {
            if (droneData == null) return;

            // 绘制发现范围
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, droneData.detectionRange);

            // 绘制巡逻点
            if (patrolPoints != null)
            {
                Gizmos.color = Color.blue;
                foreach (var point in patrolPoints)
                {
                    Gizmos.DrawWireSphere(point, 1f);
                }
            }
        }
    }
}
