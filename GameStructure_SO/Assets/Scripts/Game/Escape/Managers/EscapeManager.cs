using UnityEngine;
using GameStructureSO.Game.Escape.Data;
using GameStructureSO.Game.Escape.Events;
using GameStructureSO.Game.Escape.Services;
using GameStructureSO.Game.Escape.UI;
using GameStructureSO.Utilities;
using System.Collections;

namespace GameStructureSO.Game.Escape.Managers
{
    /// <summary>
    /// 逃脱游戏管理器
    /// 管理游戏的核心逻辑
    /// </summary>
    public class EscapeManager : Singleton<EscapeManager>
    {
        [Header("Data References")]
        [Tooltip("游戏数据")]
        [SerializeField] private EscapeGameData gameData;

        [Tooltip("士兵数据")]
        [SerializeField] private SoldierData soldierData;

        [Header("Events")]
        [Tooltip("被发现事件")]
        [SerializeField] private DetectionEvent onDetectionEvent;

        [Tooltip("攻击事件")]
        [SerializeField] private AttackEvent onAttackEvent;

        [Tooltip("伤害事件")]
        [SerializeField] private DamageEvent onDamageEvent;

        [Tooltip("进入掩体事件")]
        [SerializeField] private EnterCoverEvent onEnterCoverEvent;

        [Tooltip("离开掩体事件")]
        [SerializeField] private ExitCoverEvent onExitCoverEvent;

        [Tooltip("逃脱成功事件")]
        [SerializeField] private EscapeSuccessEvent onEscapeSuccessEvent;

        [Tooltip("游戏结束事件")]
        [SerializeField] private GameOverEvent onGameOverEvent;

        [Header("Final Attack Video")]
        [Tooltip("是否启用低血量最后一击视频联动")]
        [SerializeField] private bool enableFinalAttackVideo = true;

        [Tooltip("低血量阈值（当前生命值小于等于该值时触发最终视频判定）")]
        [SerializeField] private float finalAttackHealthThreshold = 15f;

        [Tooltip("视频素材库（按攻击类型+角度匹配）")]
        [SerializeField] private VideoLibraryData videoLibrary;

        [Tooltip("全屏视频播放管理器")]
        [SerializeField] private VideoPlaybackManager videoPlaybackManager;

        public EscapeGameData GameData => gameData;
        public SoldierData SoldierData => soldierData;
        public bool HasRoundEnded => hasRoundEnded;

        /// <summary>
        /// 士兵已阵亡或本局已结束。用于立刻打断无人机攻击（不必等 DelayedGameOver）。
        /// </summary>
        public bool IsPlayerDefeated =>
            hasRoundEnded || (gameData != null && gameData.currentHealth <= 0f);

        private bool hasRoundEnded;
        private bool finalAttackVideoPlayed;

        private void Start()
        {
            EnsureVideoDependencies();
            InitializeGame();
        }

        private void Update()
        {
            if (gameData != null && gameData.currentState == GameState.Playing)
            {
                gameData.totalGameTime += Time.deltaTime;
                gameData.escapeTime += Time.deltaTime;

                if (gameData.isInCover)
                {
                    gameData.timeInCover += Time.deltaTime;
                }
            }
        }

        /// <summary>
        /// 初始化游戏
        /// </summary>
        private void InitializeGame()
        {
            if (gameData == null || soldierData == null)
            {
                Debug.LogError("[EscapeManager] GameData or SoldierData is not assigned!");
                return;
            }

            gameData.currentHealth = soldierData.initialHealth;
            gameData.currentStamina = soldierData.stamina;
            gameData.currentState = GameState.Playing;
            gameData.isDetected = false;
            gameData.detectionCount = 0;
            gameData.escapeTime = 0f;
            gameData.totalGameTime = 0f;
            gameData.timeInCover = 0f;
            hasRoundEnded = false;
            finalAttackVideoPlayed = false;

            Debug.Log($"[EscapeManager] Game initialized. Health: {gameData.currentHealth}");
        }

        /// <summary>
        /// 玩家被发现
        /// </summary>
        public void OnPlayerDetected(DroneData drone, Vector3 position, float detectionChance)
        {
            if (gameData == null) return;

            gameData.isDetected = true;
            gameData.detectionCount++;

            if (onDetectionEvent != null)
            {
                onDetectionEvent.Raise(new DetectionEventData
                {
                    drone = drone,
                    detectionPosition = position,
                    detectionChance = detectionChance
                });
            }

            Debug.Log($"[EscapeManager] Player detected by {drone.droneName} at {position}");
        }

        /// <summary>
        /// 玩家受到攻击
        /// </summary>
        public void OnPlayerAttacked(
            DroneData drone,
            Vector3 position,
            AttackType attackType,
            float damage,
            Vector3 dronePosition,
            Vector3 targetPosition)
        {
            if (gameData == null || hasRoundEnded) return;
            // 已阵亡后忽略后续攻击（DelayedGameOver 期间 hasRoundEnded 仍为 false）
            if (gameData.currentHealth <= 0f) return;

            gameData.TakeDamage(damage);
            var angleBucket = VideoMatchService.ComputeAngleBucket(dronePosition, targetPosition, out float pitchDownAngle);
            Vector3 attackDirection = (targetPosition - dronePosition).sqrMagnitude > 0.0001f
                ? (targetPosition - dronePosition).normalized
                : Vector3.down;

            if (onAttackEvent != null)
            {
                onAttackEvent.Raise(new AttackEventData
                {
                    drone = drone,
                    attackPosition = position,
                    attackType = attackType,
                    damage = damage,
                    dronePosition = dronePosition,
                    targetPosition = targetPosition,
                    attackDirection = attackDirection,
                    attackPitchDownAngle = pitchDownAngle,
                    angleBucket = angleBucket
                });
            }

            if (onDamageEvent != null)
            {
                onDamageEvent.Raise(new DamageEventData
                {
                    damage = damage,
                    currentHealth = gameData.currentHealth,
                    maxHealth = soldierData.maxHealth,
                    damagePosition = position
                });
            }

            Debug.Log($"[EscapeManager] Player attacked. Damage: {damage}, Health: {gameData.currentHealth}");
            TryPlayFinalAttackVideo(attackType, angleBucket, pitchDownAngle, 0f);

            if (gameData.currentHealth <= 0f)
            {
                // 立即禁用玩家控制，防止继续移动/操作
                var soldier = FindFirstObjectByType<Controllers.SoldierController>();
                if (soldier != null)
                {
                    soldier.SetControlEnabled(false);
                    soldier.PlayDeathDynamics(position, attackDirection);
                }

                // 立刻打断所有无人机攻击，避免血量为 0 后继续投弹
                AbortAllDroneAttacks();

                // 延迟触发游戏结束，让玩家能看到完整的攻击动画
                StartCoroutine(DelayedGameOver());
            }
        }

        private void AbortAllDroneAttacks()
        {
            Controllers.DroneController[] drones =
                FindObjectsByType<Controllers.DroneController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < drones.Length; i++)
            {
                if (drones[i] != null)
                    drones[i].AbortAttackOnPlayerDeath();
            }
        }

        public void OnAttackImpactImminent(
            DroneData drone,
            Vector3 position,
            AttackType attackType,
            float damage,
            Vector3 dronePosition,
            Vector3 targetPosition)
        {
            if (gameData == null || hasRoundEnded) return;

            var angleBucket = VideoMatchService.ComputeAngleBucket(dronePosition, targetPosition, out float pitchDownAngle);
            TryPlayFinalAttackVideo(attackType, angleBucket, pitchDownAngle, damage);
        }

        private void EnsureVideoDependencies()
        {
#if UNITY_EDITOR
            if (videoLibrary == null || videoLibrary.clips == null || videoLibrary.clips.Count == 0)
            {
                videoLibrary = UnityEditor.AssetDatabase.LoadAssetAtPath<VideoLibraryData>(
                    "Assets/Videos/ClipData/VideoLibrary.asset");
            }
#endif
            if (videoPlaybackManager == null)
            {
                videoPlaybackManager = FindFirstObjectByType<VideoPlaybackManager>(FindObjectsInactive.Include);
            }
            if (videoPlaybackManager == null)
            {
                var playbackObject = new GameObject("VideoPlaybackManager");
                videoPlaybackManager = playbackObject.AddComponent<VideoPlaybackManager>();
            }
        }

        private void TryPlayFinalAttackVideo(AttackType attackType, AttackAngleBucket angleBucket, float pitchDownAngle, float incomingDamage)
        {
            if (!enableFinalAttackVideo || finalAttackVideoPlayed || hasRoundEnded || gameData == null) return;

            EnsureVideoDependencies();

            float predictedHealth = Mathf.Max(0f, gameData.currentHealth - incomingDamage);
            if (predictedHealth > finalAttackHealthThreshold) return;
            if (videoLibrary == null)
            {
                Debug.LogWarning("[EscapeManager] Video library not assigned, skip final attack video.");
                return;
            }
            if (videoLibrary.clips == null || videoLibrary.clips.Count == 0)
            {
                Debug.LogWarning("[EscapeManager] Video library is empty. Run Sync Video Library or generate ClipData.");
                return;
            }

            if (videoPlaybackManager == null)
            {
                Debug.LogWarning("[EscapeManager] VideoPlaybackManager not found, skip final attack video.");
                return;
            }

            var selected = VideoMatchService.Match(videoLibrary, attackType, angleBucket, out string matchLevel);
            if (selected == null || selected.clip == null)
            {
                Debug.LogWarning("[EscapeManager] No matched final attack video.");
                return;
            }

            var droneCameraUI = FindFirstObjectByType<DroneCameraUI>();
            if (droneCameraUI != null)
            {
                droneCameraUI.HideDroneCamera();
            }

            bool played = videoPlaybackManager.PlayClip(selected.clip);
            if (!played) return;

            finalAttackVideoPlayed = true;
            Debug.Log($"[EscapeManager] Final attack video played. AttackType={attackType}, Bucket={angleBucket}, Angle={pitchDownAngle:F1}, Level={matchLevel}, Clip={selected.name}");
        }

        /// <summary>
        /// 玩家进入掩体
        /// </summary>
        public void OnPlayerEnterCover(CoverData cover)
        {
            if (gameData == null) return;

            gameData.isInCover = true;
            gameData.currentCoverType = cover.coverType;

            if (onEnterCoverEvent != null)
            {
                onEnterCoverEvent.Raise(new EnterCoverEventData
                {
                    cover = cover,
                    coverType = cover.coverType,
                    stealthBonus = cover.stealthBonus
                });
            }

            Debug.Log($"[EscapeManager] Player entered cover: {cover.coverName}");
        }

        /// <summary>
        /// 玩家离开掩体
        /// </summary>
        public void OnPlayerExitCover()
        {
            if (gameData == null) return;

            gameData.isInCover = false;

            if (onExitCoverEvent != null)
            {
                onExitCoverEvent.Raise();
            }

            Debug.Log("[EscapeManager] Player exited cover");
        }

        /// <summary>
        /// 检查是否到达逃脱点
        /// </summary>
        public void CheckEscapePoint(Vector3 playerPosition)
        {
            if (gameData == null || hasRoundEnded) return;

            if (gameData.IsAtEscapePoint(playerPosition))
            {
                TriggerEscapeSuccess("EscapePoint");
            }
        }

        /// <summary>
        /// 逃脱成功
        /// </summary>
        public void TriggerEscapeSuccess(string reason = "EscapePoint")
        {
            if (gameData == null || hasRoundEnded) return;

            hasRoundEnded = true;

            gameData.currentState = GameState.Escaped;

            if (onEscapeSuccessEvent != null)
            {
                onEscapeSuccessEvent.Raise();
            }

            Debug.Log($"[EscapeManager] Escape successful ({reason})! Time: {gameData.escapeTime:F2}s");

            // 延迟加载成功场景，让事件和UI有时间更新
            StartCoroutine(LoadSceneWithDelay(gameData.successSceneName, gameData.successDelay));
        }

        /// <summary>
        /// 延迟触发游戏结束（让玩家能看到攻击动画）
        /// </summary>
        private IEnumerator DelayedGameOver()
        {
            if (videoPlaybackManager != null && (videoPlaybackManager.IsPlaybackActive || finalAttackVideoPlayed))
            {
                while (videoPlaybackManager.IsPlaybackActive)
                {
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSecondsRealtime(gameData.deathAnimationDelay);
            }

            OnGameOver();
        }

        [Header("Death Camera")]
        [Tooltip("死亡观察摄影机控制器")]
        [SerializeField] private Controllers.DeathCameraController deathCameraController;

        /// <summary>
        /// 游戏结束
        /// </summary>
        private void OnGameOver()
        {
            if (gameData == null || hasRoundEnded) return;

            hasRoundEnded = true;

            gameData.currentState = GameState.GameOver;

            if (onGameOverEvent != null)
            {
                onGameOverEvent.Raise(new GameOverEventData
                {
                    gameState = gameData.currentState,
                    survivalTime = gameData.totalGameTime,
                    detectionCount = gameData.detectionCount
                });
            }

            Debug.Log($"[EscapeManager] Game Over. Survival time: {gameData.totalGameTime:F2}s");

            // 启动死亡观察序列
            StartCoroutine(DeathObservationSequence());
        }

        /// <summary>
        /// 死亡观察序列
        /// </summary>
        private System.Collections.IEnumerator DeathObservationSequence()
        {
            // 等待无人机攻击完成（已经在DelayedGameOver中等待了deathAnimationDelay）
            // 这里再等待一段时间让尸体分崩离析
            yield return new WaitForSeconds(2f);

            // 查找士兵和头颅
            Controllers.SoldierController soldier = FindFirstObjectByType<Controllers.SoldierController>();
            if (soldier == null)
            {
                Debug.LogWarning("[EscapeManager] Soldier not found, loading scene directly");
                LoadGameOverScene();
                yield break;
            }

            Transform deathViewTarget = null;
            Controllers.SoldierDeathDynamics deathDynamics = soldier.GetComponent<Controllers.SoldierDeathDynamics>();
            if (deathDynamics != null)
                deathViewTarget = deathDynamics.GetDeathCameraTarget();

            if (deathViewTarget == null)
                deathViewTarget = FindHeadTransform(soldier.transform);

            // 激活死亡观察摄影机
            if (deathCameraController != null)
            {
                deathCameraController.Activate(soldier.transform, deathViewTarget);
            }
            else
            {
                Debug.LogWarning("[EscapeManager] Death camera controller not assigned, loading scene directly");
                LoadGameOverScene();
            }
        }

        /// <summary>
        /// 查找头颅Transform（在士兵的子对象中查找，或返回头部位置）
        /// </summary>
        private Transform FindHeadTransform(Transform soldierTransform)
        {
            // 尝试通过名称查找（常见的头部命名）
            string[] headNames = { "Head", "head", "Head_JNT", "Head_Joint", "mixamorig:Head" };
            
            foreach (string headName in headNames)
            {
                Transform head = FindChildRecursive(soldierTransform, headName);
                if (head != null)
                {
                    Debug.Log($"[EscapeManager] Found head transform: {headName}");
                    return head;
                }
            }

            // 如果找不到，在头部位置创建一个标记点（通常在Y轴上方1.5-1.8米）
            GameObject headMarker = new GameObject("HeadMarker");
            headMarker.transform.position = soldierTransform.position + Vector3.up * 1.6f;
            headMarker.transform.parent = soldierTransform;
            
            Debug.Log("[EscapeManager] Head transform not found, created marker at estimated head position");
            return headMarker.transform;
        }

        /// <summary>
        /// 递归查找子对象
        /// </summary>
        private Transform FindChildRecursive(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name.Contains(name))
                {
                    return child;
                }
                
                Transform found = FindChildRecursive(child, name);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        /// <summary>
        /// 加载游戏失败场景（由DeathCameraController调用）
        /// </summary>
        public void LoadGameOverScene()
        {
            if (gameData != null && !string.IsNullOrEmpty(gameData.gameOverSceneName))
            {
                Utilities.SceneLoader.LoadScene(gameData.gameOverSceneName);
            }
            else
            {
                Debug.LogError("[EscapeManager] Game over scene name is not set!");
            }
        }

        /// <summary>
        /// 延迟加载场景
        /// </summary>
        private IEnumerator LoadSceneWithDelay(string sceneName, float delay)
        {
            yield return new WaitForSeconds(delay);
            
            if (!string.IsNullOrEmpty(sceneName))
            {
                Utilities.SceneLoader.LoadScene(sceneName);
            }
            else
            {
                Debug.LogWarning("[EscapeManager] Scene name is empty, cannot load scene");
            }
        }

        /// <summary>
        /// 更新玩家状态
        /// </summary>
        public void UpdatePlayerState(bool isMoving, bool isRunning, bool isCrouching, bool isCrawling, float coverBonus = 0f)
        {
            if (gameData == null || soldierData == null) return;

            // 获取当前掩体的数据
            CoverData currentCoverData = null;
            if (gameData.isInCover)
            {
                // 从SoldierController获取当前掩体
                var soldier = FindFirstObjectByType<Controllers.SoldierController>();
                if (soldier != null && soldier.CurrentCover != null)
                {
                    currentCoverData = soldier.CurrentCover.CoverData;
                }
            }

            // 更新体力
            float staminaRegenRate = soldierData.staminaRegenRate;
            if (currentCoverData != null)
            {
                staminaRegenRate += currentCoverData.staminaRegenBonus;
            }

            if (isRunning && gameData.currentStamina > 0f)
            {
                gameData.ConsumeStamina(soldierData.staminaDrainRate * Time.deltaTime);
            }
            else if (!isRunning && gameData.currentStamina < soldierData.stamina)
            {
                gameData.RecoverStamina(staminaRegenRate * Time.deltaTime);
            }

            // 更新生命值（基础恢复 + 掩体加成）
            float healthRegenRate = soldierData.healthRegenRate;
            if (currentCoverData != null)
            {
                healthRegenRate += currentCoverData.healthRegenBonus;
            }

            if (healthRegenRate > 0f && gameData.currentHealth < soldierData.maxHealth)
            {
                float healAmount = healthRegenRate * Time.deltaTime;
                gameData.Heal(healAmount);
                
                // 每5秒输出一次恢复信息（避免日志过多）
                if (Time.frameCount % 300 == 0 && currentCoverData != null && currentCoverData.healthRegenBonus > 0f)
                {
                    Debug.Log($"[EscapeManager] Health regen from cover: +{healAmount:F2} (Total rate: {healthRegenRate:F2}/s)");
                }
            }
        }

        /// <summary>
        /// 获取当前隐蔽值
        /// </summary>
        public float GetCurrentStealth(bool isMoving, bool isRunning, bool isCrouching, bool isCrawling, float coverBonus = 0f)
        {
            if (soldierData == null) return 0f;
            return soldierData.GetStealthValue(isMoving, isRunning, isCrouching, isCrawling, coverBonus);
        }
    }
}

