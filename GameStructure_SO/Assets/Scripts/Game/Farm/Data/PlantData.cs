using UnityEngine;

namespace GameStructureSO.Game.Farm.Data
{
    /// <summary>
    /// 植物数据
    /// 定义植物的所有属性
    /// </summary>
    [CreateAssetMenu(fileName = "New Plant Data", menuName = "Game Structure SO/Farm/Plant Data")]
    public class PlantData : ScriptableObject
    {
        [Header("Plant Info")]
        [Tooltip("植物名称")]
        public string plantName = "胡萝卜";

        [Tooltip("植物ID")]
        public int plantID = 1;

        [Tooltip("植物描述")]
        [TextArea(2, 4)]
        public string description = "";

        [Tooltip("植物图标")]
        public Sprite icon;

        [Tooltip("植物模型/预制体")]
        public GameObject plantPrefab;

        [Header("Growth Settings")]
        [Tooltip("生长阶段数量")]
        [Range(1, 5)]
        public int growthStages = 3;

        [Tooltip("每个生长阶段的时间（秒）")]
        public float[] stageDurations = new float[] { 10f, 15f, 20f };

        [Tooltip("总生长时间（秒）")]
        public float totalGrowthTime = 45f;

        [Header("Harvest Settings")]
        [Tooltip("收获物数量")]
        [Range(1, 10)]
        public int harvestAmount = 1;

        [Tooltip("收获物预制体")]
        public GameObject harvestItemPrefab;

        [Tooltip("收获经验值")]
        public int experienceReward = 10;

        [Header("Requirements")]
        [Tooltip("所需水分（0-100）")]
        [Range(0, 100)]
        public float waterRequirement = 50f;

        [Tooltip("所需阳光（0-100）")]
        [Range(0, 100)]
        public float sunlightRequirement = 70f;

        /// <summary>
        /// 获取当前生长阶段（基于已生长时间）
        /// </summary>
        public int GetCurrentStage(float elapsedTime)
        {
            float accumulatedTime = 0f;
            for (int i = 0; i < stageDurations.Length; i++)
            {
                accumulatedTime += stageDurations[i];
                if (elapsedTime < accumulatedTime)
                {
                    return i;
                }
            }
            return growthStages - 1; // 完全成熟
        }

        /// <summary>
        /// 检查是否可以收获
        /// </summary>
        public bool CanHarvest(float elapsedTime)
        {
            return elapsedTime >= totalGrowthTime;
        }

        /// <summary>
        /// 获取生长进度（0-1）
        /// </summary>
        public float GetGrowthProgress(float elapsedTime)
        {
            return Mathf.Clamp01(elapsedTime / totalGrowthTime);
        }
    }
}





