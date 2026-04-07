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

        [Tooltip("目标匍匐时重新发现概率倍率（0~1，越小越难被重新发现；丢失目标后再次检测时生效）")]
        [Range(0f, 1f)]
        public float crawlRediscoveryChanceMultiplier = 0.5f;

        [Header("Attack Settings")]
        [Tooltip("攻击模式：0=投弹攻击, 1=自杀攻击")]
        [Range(0, 1)]
        public int attackMode = 0;

        [Tooltip("投弹攻击伤害")]
        [Range(0, 100)]
        public float bombDamage = 30f;

        [Tooltip("投弹攻击范围")]
        [Range(1, 20)]
        public float bombRadius = 5f;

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

