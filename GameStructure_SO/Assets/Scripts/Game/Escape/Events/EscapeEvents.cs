using UnityEngine;
using GameStructureSO.Core.Events;
using GameStructureSO.Game.Escape.Data;

namespace GameStructureSO.Game.Escape.Events
{
    /// <summary>
    /// 被发现事件（带数据）
    /// </summary>
    [CreateAssetMenu(fileName = "New Detection Event", menuName = "Game Structure SO/Escape/Events/Detection Event")]
    public class DetectionEvent : GameEventWithData<DetectionEventData> { }

    /// <summary>
    /// 攻击事件（带数据）
    /// </summary>
    [CreateAssetMenu(fileName = "New Attack Event", menuName = "Game Structure SO/Escape/Events/Attack Event")]
    public class AttackEvent : GameEventWithData<AttackEventData> { }

    /// <summary>
    /// 伤害事件（带数据）
    /// </summary>
    [CreateAssetMenu(fileName = "New Damage Event", menuName = "Game Structure SO/Escape/Events/Damage Event")]
    public class DamageEvent : GameEventWithData<DamageEventData> { }

    /// <summary>
    /// 进入掩体事件（带数据）
    /// </summary>
    [CreateAssetMenu(fileName = "New Enter Cover Event", menuName = "Game Structure SO/Escape/Events/Enter Cover Event")]
    public class EnterCoverEvent : GameEventWithData<EnterCoverEventData> { }

    /// <summary>
    /// 离开掩体事件
    /// </summary>
    [CreateAssetMenu(fileName = "New Exit Cover Event", menuName = "Game Structure SO/Escape/Events/Exit Cover Event")]
    public class ExitCoverEvent : GameEvent { }

    /// <summary>
    /// 逃脱成功事件
    /// </summary>
    [CreateAssetMenu(fileName = "New Escape Success Event", menuName = "Game Structure SO/Escape/Events/Escape Success Event")]
    public class EscapeSuccessEvent : GameEvent { }

    /// <summary>
    /// 游戏结束事件（带数据）
    /// </summary>
    [CreateAssetMenu(fileName = "New Game Over Event", menuName = "Game Structure SO/Escape/Events/Game Over Event")]
    public class GameOverEvent : GameEventWithData<GameOverEventData> { }

    /// <summary>
    /// 被发现事件数据
    /// </summary>
    [System.Serializable]
    public class DetectionEventData
    {
        public DroneData drone;
        public Vector3 detectionPosition;
        public float detectionChance;
    }

    /// <summary>
    /// 攻击事件数据
    /// </summary>
    [System.Serializable]
    public class AttackEventData
    {
        public DroneData drone;
        public Vector3 attackPosition;
        public AttackType attackType;
        public float damage;
        public Vector3 dronePosition;
        public Vector3 targetPosition;
        public Vector3 attackDirection;
        public float attackPitchDownAngle;
        public AttackAngleBucket angleBucket;
    }

    /// <summary>
    /// 伤害事件数据
    /// </summary>
    [System.Serializable]
    public class DamageEventData
    {
        public float damage;
        public float currentHealth;
        public float maxHealth;
        public Vector3 damagePosition;
    }

    /// <summary>
    /// 进入掩体事件数据
    /// </summary>
    [System.Serializable]
    public class EnterCoverEventData
    {
        public CoverData cover;
        public CoverType coverType;
        public float stealthBonus;
    }

    /// <summary>
    /// 游戏结束事件数据
    /// </summary>
    [System.Serializable]
    public class GameOverEventData
    {
        public GameState gameState;
        public float survivalTime;
        public int detectionCount;
    }

    /// <summary>
    /// 攻击类型枚举
    /// </summary>
    public enum AttackType
    {
        Bomb,       // 投弹攻击
        Suicide     // 自杀攻击
    }
}





