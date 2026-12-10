using UnityEngine;

namespace GameStructureSO.Game.Escape.Data
{
    /// <summary>
    /// 无人机数据
    /// 定义无人机的属性和行为
    /// </summary>
    [CreateAssetMenu(fileName = "New Drone Data", menuName = "Game Structure SO/Escape/Drone Data")]
    public class DroneData : ScriptableObject
    {
        [Header("Drone Info")]
        [Tooltip("无人机名称")]
        public string droneName = "巡逻无人机";

        [Tooltip("无人机ID")]
        public int droneID = 1;

        [Header("Patrol Settings")]
        [Tooltip("巡逻速度")]
        [Range(0, 20)]
        public float patrolSpeed = 8f;

        [Tooltip("巡逻高度")]
        [Range(5, 50)]
        public float patrolHeight = 15f;

        [Tooltip("巡逻范围半径")]
        [Range(10, 100)]
        public float patrolRadius = 50f;

        [Tooltip("巡逻模式：0=固定路线, 1=随机移动")]
        [Range(0, 1)]
        public int patrolMode = 1;

        [Tooltip("随机移动：到达目标点后等待时间（秒）")]
        [Range(0f, 10f)]
        public float randomPatrolWaitTime = 2f;

        [Tooltip("随机移动：最小移动距离")]
        [Range(5f, 50f)]
        public float randomPatrolMinDistance = 10f;

        [Tooltip("随机移动：最大移动距离")]
        [Range(10f, 100f)]
        public float randomPatrolMaxDistance = 30f;

        [Header("Legacy Patrol Settings (用于固定路线模式)")]
        [Tooltip("巡逻点数量（仅用于固定路线模式）")]
        [Range(2, 10)]
        public int patrolPointCount = 4;

        [Header("Detection Settings")]
        [Tooltip("发现范围（米）")]
        [Range(5, 50)]
        public float detectionRange = 20f;

        [Tooltip("发现角度（度）")]
        [Range(30, 180)]
        public float detectionAngle = 90f;

        [Tooltip("基础发现概率（每秒）")]
        [Range(0, 100)]
        public float baseDetectionChance = 30f;

        [Tooltip("发现检查间隔（秒）")]
        [Range(0.1f, 2f)]
        public float detectionCheckInterval = 0.5f;

        [Tooltip("目标匍匐且静止时的发现概率倍率（0~1，越小越难发现；仅趴着不动时生效）")]
        [Range(0f, 1f)]
        public float crawlRediscoveryChanceMultiplier = 0.5f;

        [Tooltip("目标匍匐移动时的发现概率倍率（建议接近 1，爬行时仍较容易被发现）")]
        [Range(0f, 1.5f)]
        public float crawlMovingDetectionChanceMultiplier = 1f;

        [Header("Attack Settings")]
        [Tooltip("每次运行时随机选择攻击模式。开启后 attackMode 只作为 Inspector 里的默认显示值。")]
        public bool randomizeAttackMode = true;

        [Tooltip("攻击模式：0=投弹攻击, 1=自杀攻击")]
        [Range(0, 1)]
        public int attackMode = 0;

        [Tooltip("投弹攻击伤害")]
        [Range(0, 100)]
        public float bombDamage = 30f;

        [Tooltip("投弹攻击范围")]
        [Range(1, 20)]
        public float bombRadius = 5f;

        [Tooltip("炸弹下落路径探测半径，用于命中屋顶/墙面")]
        [Range(0.01f, 2f)]
        public float bombImpactProbeRadius = 0.2f;

        [Tooltip("投弹攻击次数")]
        [Range(1, 5)]
        public int bombCount = 3;

        [Tooltip("投弹间隔（秒）")]
        [Range(0.5f, 3f)]
        public float bombInterval = 1f;

        [Tooltip("飞到目标上方的高度")]
        [Range(10, 30)]
        public float attackHeight = 20f;

        [Tooltip("到达目标上方的距离阈值（米，只要在这个范围内就算到达）")]
        [Range(2f, 10f)]
        public float arrivalThreshold = 5f;

        [Tooltip("在目标上方停留时间（秒）")]
        [Range(0.5f, 5f)]
        public float hoverTime = 2f;

        [Tooltip("投弹后飞离目标的距离")]
        [Range(10, 50)]
        public float retreatDistance = 30f;

        [Tooltip("飞离目标的速度")]
        [Range(5, 20)]
        public float retreatSpeed = 12f;

        [Tooltip("自杀攻击前的等待时间（秒）")]
        [Range(1f, 10f)]
        public float suicideWaitTime = 3f;

        [Tooltip("自杀攻击伤害")]
        [Range(0, 200)]
        public float suicideDamage = 100f;

        [Tooltip("自杀攻击范围")]
        [Range(1, 30)]
        public float suicideRadius = 10f;

        [Tooltip("自杀攻击速度")]
        [Range(10, 50)]
        public float suicideSpeed = 30f;

        [Header("Suicide Approach Variation")]
        [Tooltip("自杀攻击起冲点距离目标的最小水平距离")]
        [Range(2f, 40f)]
        public float suicideApproachMinDistance = 6f;

        [Tooltip("自杀攻击起冲点距离目标的最大水平距离")]
        [Range(4f, 80f)]
        public float suicideApproachMaxDistance = 28f;

        [Tooltip("自杀攻击起冲点的最低高度")]
        [Range(0.5f, 40f)]
        public float suicideApproachMinHeight = 2.5f;

        [Tooltip("自杀攻击起冲点的最高高度")]
        [Range(1f, 60f)]
        public float suicideApproachMaxHeight = 24f;

        [Tooltip("自杀攻击进入起冲点时的移动速度")]
        [Range(2f, 30f)]
        public float suicideSetupSpeed = 10f;

        [Tooltip("低速贴近爆炸的概率。0=总是高速冲击，1=总是慢速贴近")]
        [Range(0f, 1f)]
        public float suicideSlowApproachChance = 0.35f;

        [Tooltip("低速贴近爆炸时的移动速度")]
        [Range(0.5f, 12f)]
        public float suicideSlowApproachSpeed = 3f;

        [Tooltip("低速贴近时，最后瞄向士兵身体的大致高度")]
        [Range(0.1f, 2.5f)]
        public float suicideBodyTargetHeight = 1.1f;

        [Tooltip("慢速贴近到目标附近后，爆炸前停留时间范围")]
        public Vector2 suicideSlowDetonationDelayRange = new Vector2(0.2f, 1.2f);

        [Tooltip("慢速贴近距离目标多近时主动引爆，避免无人机把角色顶走")]
        [Range(0.2f, 5f)]
        public float suicideSlowDetonationDistance = 1.2f;

        [Tooltip("高速俯冲距离目标多近时主动引爆")]
        [Range(0.1f, 3f)]
        public float suicideDiveDetonationDistance = 0.6f;

        [Tooltip("自杀攻击路径探测半径，用于提前发现士兵或建筑物碰撞")]
        [Range(0.05f, 2f)]
        public float suicideImpactProbeRadius = 0.35f;

        [Tooltip("高速俯冲进入该距离后视为终端冲刺，撞到建筑物会爆炸；距离更远时尝试绕开")]
        [Range(1f, 20f)]
        public float suicideTerminalDistance = 5f;

        [Tooltip("非终端阶段遇到障碍物时向上绕行的比例")]
        [Range(0f, 2f)]
        public float suicideAvoidanceUpBias = 0.45f;

        [Header("Obstacle Avoidance")]
        [Tooltip("普通飞行避障探测半径")]
        [Range(0.05f, 3f)]
        public float obstacleAvoidanceProbeRadius = 0.45f;

        [Tooltip("普通飞行避障向上绕行比例")]
        [Range(0f, 3f)]
        public float obstacleAvoidanceUpBias = 0.8f;

        [Tooltip("普通飞行避障横向绕行比例")]
        [Range(0f, 3f)]
        public float obstacleAvoidanceSideBias = 0.8f;

        [Tooltip("阻挡检测层。默认 Everything；如果只想让建筑/地面挡无人机，可在 Inspector 中指定 Layer")]
        public LayerMask obstacleLayerMask = ~0;

        [Tooltip("自杀攻击期间关闭无人机自身碰撞体，避免物理上推开玩家")]
        public bool disableCollisionDuringSuicideAttack = true;

        [Header("Suicide Knockback")]
        [Tooltip("自杀爆炸把士兵短距离推开的水平距离，单位米")]
        [Range(0f, 5f)]
        public float suicideKnockbackDistance = 1f;

        [Tooltip("自杀爆炸短距离击退持续时间")]
        [Range(0.05f, 1f)]
        public float suicideKnockbackDuration = 0.25f;

        [Tooltip("自杀爆炸短距离击退的向上速度，保持很小即可")]
        [Range(0f, 5f)]
        public float suicideKnockbackUpVelocity = 0.6f;

        [Header("Drone Respawn Pressure")]
        [Tooltip("无人机自杀爆炸或撞毁后是否重新出现，保持场景中的持续压力")]
        public bool respawnAfterSuicideExplosion = true;

        [Tooltip("无人机爆炸后重新出现的随机等待时间")]
        public Vector2 respawnDelayRange = new Vector2(5f, 12f);

        [Tooltip("重生点距离玩家/巡逻中心的最小水平距离")]
        [Range(5f, 100f)]
        public float respawnMinDistance = 18f;

        [Tooltip("重生点距离玩家/巡逻中心的最大水平距离")]
        [Range(10f, 160f)]
        public float respawnMaxDistance = 45f;

        [Tooltip("重生高度")]
        [Range(2f, 60f)]
        public float respawnHeight = 18f;

        [Header("Visual Settings")]
        [Tooltip("无人机预制体")]
        public GameObject dronePrefab;

        [Tooltip("炸弹预制体")]
        public GameObject bombPrefab;

        [Tooltip("爆炸特效")]
        public GameObject explosionEffect;

        /// <summary>
        /// 计算发现概率（基于目标隐蔽值）
        /// </summary>
        public float CalculateDetectionChance(float targetStealth)
        {
            float chance = baseDetectionChance;
            chance -= targetStealth * 0.5f; // 隐蔽值越高，发现概率越低
            return Mathf.Clamp(chance, 0f, 100f);
        }

        /// <summary>
        /// 检查是否在发现范围内
        /// </summary>
        public bool IsInDetectionRange(Vector3 dronePos, Vector3 targetPos)
        {
            float distance = Vector3.Distance(dronePos, targetPos);
            return distance <= detectionRange;
        }

        /// <summary>
        /// 检查是否在发现角度内
        /// </summary>
        public bool IsInDetectionAngle(Vector3 dronePos, Vector3 droneForward, Vector3 targetPos)
        {
            Vector3 directionToTarget = (targetPos - dronePos).normalized;
            float angle = Vector3.Angle(droneForward, directionToTarget);
            return angle <= detectionAngle / 2f;
        }
    }
}
