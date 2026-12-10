using UnityEngine;

namespace GameStructureSO.Game.Escape.Data
{
    /// <summary>
    /// 士兵数据
    /// 定义士兵的属性和状态
    /// </summary>
    [CreateAssetMenu(fileName = "New Soldier Data", menuName = "Game Structure SO/Escape/Soldier Data")]
    public class SoldierData : ScriptableObject
    {
        [Header("Soldier Info")]
        [Tooltip("士兵名称")]
        public string soldierName = "受伤的士兵";

        [Tooltip("士兵ID")]
        public int soldierID = 1;

        [Header("Health Settings")]
        [Tooltip("最大生命值")]
        [Range(0, 200)]
        public float maxHealth = 100f;

        [Tooltip("初始生命值（受伤状态）")]
        [Range(0, 200)]
        public float initialHealth = 50f;

        [Tooltip("生命值恢复速度（每秒）")]
        [Range(0, 10)]
        public float healthRegenRate = 0f;

        [Tooltip("血量低于等于此值时强制匍匐（只能匍匐移动）；高于此值时玩家可自由选择站立/半蹲/匍匐")]
        [Range(0, 100)]
        public float forcedCrawlHealthThreshold = 60f;

        [Header("Movement Settings")]
        [Tooltip("移动速度")]
        [Range(0, 10)]
        public float moveSpeed = 3f;

        [Tooltip("跑步速度")]
        [Range(0, 10)]
        public float runSpeed = 5f;

        [Tooltip("蹲下（半蹲）移动速度")]
        [Range(0, 10)]
        public float crouchSpeed = 1.5f;

        [Tooltip("匍匐移动速度")]
        [Range(0, 10)]
        public float crawlSpeed = 0.8f;

        [Tooltip("站立时碰撞体高度（与 CharacterController 一致）")]
        [Range(0.5f, 3f)]
        public float standingHeight = 2f;

        [Tooltip("半蹲时碰撞体高度")]
        [Range(0.3f, 2f)]
        public float crouchHeight = 1f;

        [Tooltip("匍匐时碰撞体高度")]
        [Range(0.2f, 1f)]
        public float crawlHeight = 0.6f;

        [Tooltip("体力值")]
        [Range(0, 100)]
        public float stamina = 100f;

        [Tooltip("体力消耗速度（每秒）")]
        [Range(0, 50)]
        public float staminaDrainRate = 10f;

        [Tooltip("体力恢复速度（每秒）")]
        [Range(0, 50)]
        public float staminaRegenRate = 5f;

        [Header("Stealth Settings")]
        [Tooltip("基础隐蔽值（0-100，越高越难被发现）")]
        [Range(0, 100)]
        public float baseStealth = 30f;

        [Tooltip("移动时的隐蔽惩罚")]
        [Range(0, 50)]
        public float movementStealthPenalty = 10f;

        [Tooltip("跑步时的隐蔽惩罚")]
        [Range(0, 50)]
        public float runningStealthPenalty = 25f;

        [Tooltip("半蹲时的隐蔽加成")]
        [Range(0, 50)]
        public float crouchStealthBonus = 20f;

        [Tooltip("匍匐且静止时的隐蔽加成（趴着不动更难被发现）")]
        [Range(0, 50)]
        public float crawlStealthBonus = 30f;

        [Tooltip("匍匐移动时的隐蔽加成（应明显低于静止匍匐）")]
        [Range(0, 50)]
        public float crawlMovingStealthBonus = 5f;

        [Tooltip("匍匐移动时的隐蔽惩罚（爬行时动作更显眼）")]
        [Range(0, 50)]
        public float crawlMovementStealthPenalty = 18f;

        [Header("Knockback (轰炸击飞)")]
        [Tooltip("受击时水平击飞力度（远离爆炸点）")]
        [Range(0f, 20f)]
        public float knockbackForceHorizontal = 6f;

        [Tooltip("受击时竖直击飞力度（向上）")]
        [Range(0f, 20f)]
        public float knockbackForceUp = 8f;

        [Tooltip("击飞状态下重力（负值，与 ThirdPersonController 一致即可）")]
        public float knockbackGravity = -15f;

        [Tooltip("击飞持续时间（秒）；结束后若仍有血量则恢复控制，否则保持“尸体”状态")]
        [Range(0.5f, 5f)]
        public float knockbackDurationSeconds = 2f;

        /// <summary>
        /// 获取当前隐蔽值（基于状态：移动、跑步、半蹲、匍匐、掩体）
        /// 匍匐静止：高隐蔽；匍匐移动：加成小、惩罚大，更容易被发现。
        /// </summary>
        public float GetStealthValue(bool isMoving, bool isRunning, bool isCrouching, bool isCrawling, float coverBonus = 0f)
        {
            float stealth = baseStealth + coverBonus;

            if (isCrawling)
            {
                // 趴着不动才吃满匍匐加成；爬行时几乎没有姿态加成
                stealth += isMoving ? crawlMovingStealthBonus : crawlStealthBonus;
            }
            else if (isCrouching)
            {
                stealth += crouchStealthBonus;
            }

            if (isMoving)
            {
                if (isCrawling)
                    stealth -= crawlMovementStealthPenalty;
                else
                    stealth -= isRunning ? runningStealthPenalty : movementStealthPenalty;
            }

            return Mathf.Clamp(stealth, 0f, 100f);
        }
    }
}





