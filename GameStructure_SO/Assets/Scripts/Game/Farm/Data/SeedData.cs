using UnityEngine;

namespace GameStructureSO.Game.Farm.Data
{
    /// <summary>
    /// 种子数据
    /// 定义种子的属性和价格
    /// </summary>
    [CreateAssetMenu(fileName = "New Seed Data", menuName = "Game Structure SO/Farm/Seed Data")]
    public class SeedData : ScriptableObject
    {
        [Header("Seed Info")]
        [Tooltip("种子名称")]
        public string seedName = "胡萝卜种子";

        [Tooltip("种子ID")]
        public int seedID = 1;

        [Tooltip("种子图标")]
        public Sprite icon;

        [Tooltip("种子预制体")]
        public GameObject seedPrefab;

        [Header("Plant Reference")]
        [Tooltip("对应的植物数据")]
        public PlantData plantData;

        [Header("Shop Settings")]
        [Tooltip("购买价格")]
        public int buyPrice = 10;

        [Tooltip("出售价格（收获物）")]
        public int sellPrice = 20;

        [Tooltip("是否在商店中可用")]
        public bool availableInShop = true;

        [Header("Inventory")]
        [Tooltip("初始拥有数量")]
        public int initialQuantity = 5;

        /// <summary>
        /// 计算利润
        /// </summary>
        public int CalculateProfit()
        {
            if (plantData == null) return 0;
            return (plantData.harvestAmount * sellPrice) - buyPrice;
        }
    }
}





