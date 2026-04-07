using UnityEngine;

namespace GameStructureSO.Core.Data
{
    /// <summary>
    /// 关卡数据
    /// 存储关卡配置信息
    /// </summary>
    [CreateAssetMenu(fileName = "New Level Data", menuName = "Game Structure SO/Data/Level Data")]
    public class LevelData : ScriptableObject
    {
        [Header("Level Info")]
        [Tooltip("关卡名称")]
        public string levelName = "Level 1";

        [Tooltip("关卡ID")]
        public int levelID = 1;

        [Tooltip("关卡描述")]
        [TextArea(3, 5)]
        public string description = "";

        [Header("Level Settings")]
        [Tooltip("关卡场景名称")]
        public string sceneName = "";

        [Tooltip("关卡难度")]
        [Range(1, 10)]
        public int difficulty = 1;

        [Tooltip("时间限制（秒，0表示无限制）")]
        public float timeLimit = 0f;

        [Header("Level Objectives")]
        [Tooltip("目标分数")]
        public int targetScore = 1000;

        [Tooltip("是否已解锁")]
        public bool isUnlocked = true;

        [Tooltip("是否已完成")]
        public bool isCompleted = false;

        /// <summary>
        /// 检查关卡是否完成
        /// </summary>
        public virtual bool CheckCompletion(int currentScore)
        {
            if (currentScore >= targetScore)
            {
                isCompleted = true;
                return true;
            }
            return false;
        }
    }
}





