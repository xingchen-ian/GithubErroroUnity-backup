using UnityEngine;

namespace GameStructureSO.Core.Data
{
    /// <summary>
    /// 玩家数据
    /// 存储玩家的状态、属性等信息
    /// </summary>
    [CreateAssetMenu(fileName = "New Player Data", menuName = "Game Structure SO/Data/Player Data")]
    public class PlayerData : ScriptableObject
    {
        [Header("Player Stats")]
        [Tooltip("玩家名称")]
        public string playerName = "Player";

        [Tooltip("生命值")]
        [Range(0, 1000)]
        public float health = 100f;

        [Tooltip("最大生命值")]
        [Range(0, 1000)]
        public float maxHealth = 100f;

        [Tooltip("移动速度")]
        [Range(0, 20)]
        public float moveSpeed = 5f;

        [Tooltip("跳跃力")]
        [Range(0, 20)]
        public float jumpForce = 10f;

        [Header("Player Status")]
        [Tooltip("是否存活")]
        public bool isAlive = true;

        [Tooltip("当前等级")]
        public int level = 1;

        [Tooltip("经验值")]
        public int experience = 0;

        /// <summary>
        /// 重置玩家数据到初始状态
        /// </summary>
        public virtual void Reset()
        {
            health = maxHealth;
            isAlive = true;
            level = 1;
            experience = 0;
        }

        /// <summary>
        /// 受到伤害
        /// </summary>
        public virtual void TakeDamage(float damage)
        {
            health = Mathf.Max(0, health - damage);
            if (health <= 0)
            {
                isAlive = false;
            }
        }

        /// <summary>
        /// 恢复生命值
        /// </summary>
        public virtual void Heal(float amount)
        {
            health = Mathf.Min(maxHealth, health + amount);
        }
    }
}





