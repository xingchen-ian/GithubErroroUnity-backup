using UnityEngine;

namespace GameStructureSO.Game.Escape.Data
{
    /// <summary>
    /// 掩体/地形数据
    /// 定义不同掩体的隐蔽属性
    /// </summary>
    [CreateAssetMenu(fileName = "New Cover Data", menuName = "Game Structure SO/Escape/Cover Data")]
    public class CoverData : ScriptableObject
    {
        [Header("Cover Info")]
        [Tooltip("掩体名称")]
        public string coverName = "草地";

        [Tooltip("掩体类型")]
        public CoverType coverType = CoverType.Grass;

        [Tooltip("掩体ID")]
        public int coverID = 1;

        [Header("Detection Settings")]
        [Tooltip("发现概率倍率（0-1，越低越难被发现，0=完全隐藏）")]
        [Range(0f, 1f)]
        public float detectionChanceMultiplier = 0.5f;

        [Tooltip("是否完全隐藏（在掩体内时完全不可见，发现概率为0）")]
        public bool isFullCover = false;

        [Tooltip("是否可以让无人机丢失追踪（进入掩体后，已追踪的无人机会丢失目标）")]
        public bool canLoseTracking = false;

        [Tooltip("丢失追踪的延迟时间（秒，进入掩体后多久丢失追踪）")]
        [Range(0f, 5f)]
        public float loseTrackingDelay = 2f;

        [Header("Legacy Stealth (Deprecated - 保留用于兼容)")]
        [Tooltip("隐蔽加成（已废弃，使用detectionChanceMultiplier代替）")]
        [Range(0, 100)]
        [System.Obsolete("Use detectionChanceMultiplier instead")]
        public float stealthBonus = 20f;

        [Header("Movement Settings")]
        [Tooltip("在掩体内的移动速度倍率")]
        [Range(0.1f, 1f)]
        public float movementSpeedMultiplier = 0.8f;

        [Tooltip("是否可以蹲下通过")]
        public bool canCrouchThrough = true;

        [Header("Health Settings")]
        [Tooltip("生命值恢复加成（每秒恢复的生命值）")]
        [Range(0f, 10f)]
        public float healthRegenBonus = 0f;

        [Tooltip("体力恢复加成（每秒恢复的体力）")]
        [Range(0f, 20f)]
        public float staminaRegenBonus = 0f;

        [Header("Visual Settings")]
        [Tooltip("掩体材质")]
        public Material coverMaterial;

        [Tooltip("掩体预制体")]
        public GameObject coverPrefab;

        [Tooltip("进入掩体时的粒子效果")]
        public GameObject enterEffect;

        [Header("Size Settings")]
        [Tooltip("掩体范围半径")]
        [Range(1, 20)]
        public float coverRadius = 5f;

        [Tooltip("掩体高度")]
        [Range(0.5f, 10f)]
        public float coverHeight = 2f;
    }

    /// <summary>
    /// 掩体类型枚举
    /// </summary>
    public enum CoverType
    {
        Grass,      // 草地
        Rocks,      // 乱石
        Bush,       // 灌木丛
        Forest,     // 树林
        Cave,       // 山洞
        Building,   // 建筑物
        Debris      // 废墟
    }
}

