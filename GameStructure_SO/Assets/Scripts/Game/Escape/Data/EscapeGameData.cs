using System.Collections.Generic;
using UnityEngine;

namespace GameStructureSO.Game.Escape.Data
{
    /// <summary>
    /// 逃脱游戏数据
    /// 存储游戏的整体状态
    /// </summary>
    [CreateAssetMenu(fileName = "New Escape Game Data", menuName = "Game Structure SO/Escape/Escape Game Data")]
    public class EscapeGameData : ScriptableObject
    {
        [Header("Game Info")]
        [Tooltip("游戏名称")]
        public string gameName = "战场逃脱";

        [Tooltip("目标逃脱点位置")]
        public Vector3 escapePoint = Vector3.zero;

        [Tooltip("逃脱距离")]
        [Range(5, 50)]
        public float escapeDistance = 10f;

        [Header("Scene Settings")]
        [Tooltip("游戏场景名称（用于重新开始）")]
        public string gameSceneName = "EscapeGame";

        [Tooltip("游戏成功场景名称")]
        public string successSceneName = "EscapeSuccess";

        [Tooltip("游戏失败场景名称")]
        public string gameOverSceneName = "EscapeGameOver";

        [Tooltip("主菜单场景名称")]
        public string mainMenuSceneName = "MainMenu";

        [Tooltip("游戏结束后的延迟时间（秒，用于显示效果）")]
        [Range(1f, 15f)]
        public float gameOverDelay = 8f;

        [Tooltip("游戏成功后的延迟时间（秒）")]
        [Range(1f, 10f)]
        public float successDelay = 2f;

        [Tooltip("血量归零后到触发游戏结束的延迟（秒，用于显示攻击动画）")]
        [Range(0f, 5f)]
        public float deathAnimationDelay = 3f;

        [Tooltip("死亡观察时间（秒，观察尸体后允许按键继续）")]
        [Range(0f, 10f)]
        public float deathObservationTime = 3f;

        [Header("Game State")]
        [Tooltip("当前游戏状态")]
        public GameState currentState = GameState.Playing;

        [Tooltip("是否被发现")]
        public bool isDetected = false;

        [Tooltip("被发现次数")]
        public int detectionCount = 0;

        [Tooltip("逃脱时间（秒）")]
        public float escapeTime = 0f;

        [Header("Player State")]
        [Tooltip("当前生命值")]
        [Range(0, 200)]
        public float currentHealth = 50f;

        [Tooltip("当前体力")]
        [Range(0, 100)]
        public float currentStamina = 100f;

        [Tooltip("是否在掩体中")]
        public bool isInCover = false;

        [Tooltip("当前掩体类型")]
        public CoverType currentCoverType = CoverType.Grass;

        [Header("Drone State")]
        [Tooltip("活跃的无人机数量")]
        public int activeDroneCount = 0;

        [Tooltip("已摧毁的无人机数量")]
        public int destroyedDroneCount = 0;

        [Header("Statistics")]
        [Tooltip("总游戏时间")]
        public float totalGameTime = 0f;

        [Tooltip("在掩体中的时间")]
        public float timeInCover = 0f;

        [Tooltip("移动距离")]
        public float totalDistanceMoved = 0f;

        /// <summary>
        /// 检查是否到达逃脱点
        /// </summary>
        public bool IsAtEscapePoint(Vector3 playerPosition)
        {
            float distance = Vector3.Distance(playerPosition, escapePoint);
            return distance <= escapeDistance;
        }

        /// <summary>
        /// 受到伤害
        /// </summary>
        public void TakeDamage(float damage)
        {
            currentHealth = Mathf.Max(0f, currentHealth - damage);
            if (currentHealth <= 0f)
            {
                currentState = GameState.GameOver;
            }
        }

        /// <summary>
        /// 恢复生命值
        /// </summary>
        public void Heal(float amount)
        {
            currentHealth = Mathf.Min(200f, currentHealth + amount);
        }

        /// <summary>
        /// 消耗体力
        /// </summary>
        public void ConsumeStamina(float amount)
        {
            currentStamina = Mathf.Max(0f, currentStamina - amount);
        }

        /// <summary>
        /// 恢复体力
        /// </summary>
        public void RecoverStamina(float amount)
        {
            currentStamina = Mathf.Min(100f, currentStamina + amount);
        }
    }

    /// <summary>
    /// 游戏状态枚举
    /// </summary>
    public enum GameState
    {
        Playing,    // 游戏中
        Detected,   // 被发现
        Escaped,    // 逃脱成功
        GameOver    // 游戏结束
    }
}

