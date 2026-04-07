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

        private void Start()
        {
            InitializePatrol();
            InitializeCamera();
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

            // 更新摄影机位置
            UpdateCameraPosition();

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
            Vector3 direction = (targetPoint - transform.position).normalized;

            transform.position += direction * droneData.patrolSpeed * Time.deltaTime;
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
            Vector3 direction = (randomPatrolTarget - transform.position).normalized;
            float distance = Vector3.Distance(transform.position, randomPatrolTarget);

            if (distance > 1f)
            {
                transform.position += direction * droneData.patrolSpeed * Time.deltaTime;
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
        /// 检查发现目标
        /// </summary>
        private void CheckDetection()
        {
            if (Time.time - lastDetectionCheck < droneData.detectionCheckInterval) return;
            lastDetectionCheck = Time.time;

            // 查找玩家
            SoldierController player = FindFirstObjectByType<SoldierController>();
            if (player == null) return;

            Vector3 playerPosition = player.transform.position;
            Vector3 dronePosition = transform.position;

            // 检查距离
            if (!droneData.IsInDetectionRange(dronePosition, playerPosition)) return;

            // 检查角度
            if (!droneData.IsInDetectionAngle(dronePosition, transform.forward, playerPosition)) return;

            // 获取玩家当前掩体
            CoverController currentCover = player.CurrentCover;
            CoverData coverData = currentCover != null ? currentCover.CoverData : null;

            // 如果玩家在完全隐藏的掩体中，无法被发现
            if (coverData != null && coverData.isFullCover)
            {
                return; // 完全隐藏，无法检测
            }

            // 计算基础发现概率
            float playerStealth = player.GetCurrentStealth();
            float baseDetectionChance = droneData.CalculateDetectionChance(playerStealth);

            // 应用掩体的发现概率倍率
            float finalDetectionChance = baseDetectionChance;
            if (coverData != null)
            {
                finalDetectionChance *= coverData.detectionChanceMultiplier;
            }

            // 匍匐时（无论受伤与否）重新发现概率降低：丢失目标后再发现更难
            if (player.IsCrawling && droneData.crawlRediscoveryChanceMultiplier >= 0f)
            {
                finalDetectionChance *= droneData.crawlRediscoveryChanceMultiplier;
            }

            // 随机检测
            if (Random.Range(0f, 100f) < finalDetectionChance)
            {
                OnTargetDetected(player, playerPosition);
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

            isAttacking = true;
            currentAttackPhase = AttackPhase.MovingToTarget;
            StartCoroutine(AttackSequence());
        }

        /// <summary>
        /// 移动到目标上方
        /// </summary>
        private void MoveToTargetAbove()
        {
            if (targetTransform == null) return;

            Vector3 targetAbove = targetTransform.position + Vector3.up * droneData.attackHeight;
            Vector3 direction = (targetAbove - transform.position).normalized;
            float distance = Vector3.Distance(transform.position, targetAbove);

            // 使用阈值判断，只要大概在目标上方就可以
            if (distance > droneData.arrivalThreshold)
            {
                transform.position += direction * droneData.patrolSpeed * Time.deltaTime;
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
                transform.position += direction * droneData.retreatSpeed * Time.deltaTime;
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
            if (droneData == null || targetTransform == null) yield break;

            // 阶段1: 飞到目标上方
            currentAttackPhase = AttackPhase.MovingToTarget;
            Vector3 targetAbove = targetTransform.position + Vector3.up * droneData.attackHeight;
            
            // 使用阈值判断，只要大概在目标上方就可以开始投弹
            while (!IsAboveTarget())
            {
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
                if (targetTransform != null)
                {
                    DropBomb(targetTransform.position);
                }

                if (EscapeManager.Instance != null)
                {
                    EscapeManager.Instance.OnPlayerAttacked(
                        droneData,
                        targetTransform.position,
                        AttackType.Bomb,
                        droneData.bombDamage,
                        transform.position,
                        targetTransform.position
                    );
                }

                yield return new WaitForSeconds(droneData.bombInterval);
            }

            Debug.Log("[DroneController] Bombing complete, retreating");

            // 阶段4: 飞离目标
            currentAttackPhase = AttackPhase.Retreating;
            retreatPosition = targetTransform.position + (transform.position - targetTransform.position).normalized * droneData.retreatDistance;
            
            while (Vector3.Distance(transform.position, targetTransform.position) < droneData.retreatDistance)
            {
                yield return null; // 等待飞离目标（在Update中处理）
            }

            Debug.Log("[DroneController] Retreat complete, waiting for suicide attack");

            // 阶段5: 等待时机进行自杀攻击
            currentAttackPhase = AttackPhase.WaitingForSuicide;
            yield return new WaitForSeconds(droneData.suicideWaitTime);

            Debug.Log("[DroneController] Starting suicide attack");

            // 阶段6: 自杀攻击
            currentAttackPhase = AttackPhase.SuicideAttack;
            StartCoroutine(SuicideAttack());
        }

        /// <summary>
        /// 投弹
        /// </summary>
        private void DropBomb(Vector3 targetPos)
        {
            if (droneData.bombPrefab != null)
            {
                Vector3 bombSpawnPos = transform.position;
                GameObject bomb = Instantiate(droneData.bombPrefab, bombSpawnPos, Quaternion.identity);
                
                // 这里可以添加炸弹的物理逻辑
                // 简化处理：直接爆炸
                StartCoroutine(ExplodeBomb(bomb, targetPos, droneData.bombRadius));
            }
        }

        /// <summary>
        /// 炸弹爆炸
        /// </summary>
        private IEnumerator ExplodeBomb(GameObject bomb, Vector3 targetPos, float radius)
        {
            // 等待炸弹落地（简化处理）
            yield return new WaitForSeconds(1f);

            // 检查玩家是否在爆炸范围内
            SoldierController player = FindObjectOfType<SoldierController>();
            if (player != null)
            {
                float distance = Vector3.Distance(player.transform.position, targetPos);
                if (distance <= radius)
                {
                    player.TakeDamage(droneData.bombDamage, targetPos);
                }
            }

            // 创建爆炸效果
            if (droneData.explosionEffect != null)
            {
                GameObject explosion = Instantiate(droneData.explosionEffect, targetPos, Quaternion.identity);
                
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

        /// <summary>
        /// 自杀攻击
        /// </summary>
        private IEnumerator SuicideAttack()
        {
            if (targetTransform == null) yield break;

            Vector3 startPos = transform.position;
            Vector3 targetPos = targetTransform.position;
            float distance = Vector3.Distance(startPos, targetPos);
            float duration = distance / droneData.suicideSpeed;

            Debug.Log($"[DroneController] Starting suicide attack. Distance: {distance:F1}m, Duration: {duration:F2}s");

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                transform.position = Vector3.Lerp(startPos, targetPos, t);
                transform.LookAt(targetPos);

                yield return null;
            }

            Debug.Log("[DroneController] Reached target, exploding");

            // 到达目标位置，等待一小段时间让玩家看到碰撞
            yield return new WaitForSeconds(0.2f);

            // 爆炸
            OnSuicideExplosion(targetPos);
        }

        /// <summary>
        /// 自杀爆炸
        /// </summary>
        private void OnSuicideExplosion(Vector3 position)
        {
            // 检查玩家是否在爆炸范围内
            SoldierController player = FindObjectOfType<SoldierController>();
            if (player != null)
            {
                float distance = Vector3.Distance(player.transform.position, position);
                if (distance <= droneData.suicideRadius)
                {
                    player.TakeDamage(droneData.suicideDamage, position);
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

            // 触发攻击事件
            if (EscapeManager.Instance != null)
            {
                EscapeManager.Instance.OnPlayerAttacked(
                    droneData,
                    position,
                    AttackType.Suicide,
                    droneData.suicideDamage,
                    transform.position,
                    targetTransform != null ? targetTransform.position : position
                );
            }

            // 隐藏无人机摄影机画面
            if (cameraUI != null)
            {
                cameraUI.HideDroneCamera();
            }

            // 销毁无人机
            Destroy(gameObject);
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
                StopAllCoroutines();
                isAttacking = false;
                currentAttackPhase = AttackPhase.None;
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

