using System.Collections.Generic;
using UnityEngine;

namespace GameStructureSO.Game.Farm.Data
{
    /// <summary>
    /// 农场数据
    /// 存储农场的整体状态
    /// </summary>
    [CreateAssetMenu(fileName = "New Farm Data", menuName = "Game Structure SO/Farm/Farm Data")]
    public class FarmData : ScriptableObject
    {
        [Header("Farm Info")]
        [Tooltip("农场名称")]
        public string farmName = "我的农场";

        [Tooltip("农场等级")]
        public int farmLevel = 1;

        [Tooltip("农场经验值")]
        public int farmExperience = 0;

        [Header("Resources")]
        [Tooltip("金币")]
        public int coins = 100;

        [Tooltip("拥有的种子列表")]
        public List<SeedInventory> seedInventory = new List<SeedInventory>();

        [Header("Farm Stats")]
        [Tooltip("总收获次数")]
        public int totalHarvests = 0;

        [Tooltip("总种植次数")]
        public int totalPlants = 0;

        [Tooltip("解锁的地块数量")]
        public int unlockedPlots = 1;

        /// <summary>
        /// 添加金币
        /// </summary>
        public void AddCoins(int amount)
        {
            coins += amount;
        }

        /// <summary>
        /// 花费金币
        /// </summary>
        public bool SpendCoins(int amount)
        {
            if (coins >= amount)
            {
                coins -= amount;
                return true;
            }
            return false;
        }

        /// <summary>
        /// 添加种子到库存
        /// </summary>
        public void AddSeed(SeedData seed, int quantity = 1)
        {
            var inventory = seedInventory.Find(s => s.seed == seed);
            if (inventory != null)
            {
                inventory.quantity += quantity;
            }
            else
            {
                seedInventory.Add(new SeedInventory { seed = seed, quantity = quantity });
            }
        }

        /// <summary>
        /// 使用种子
        /// </summary>
        public bool UseSeed(SeedData seed)
        {
            var inventory = seedInventory.Find(s => s.seed == seed);
            if (inventory != null && inventory.quantity > 0)
            {
                inventory.quantity--;
                if (inventory.quantity <= 0)
                {
                    seedInventory.Remove(inventory);
                }
                return true;
            }
            return false;
        }

        /// <summary>
        /// 获取种子数量
        /// </summary>
        public int GetSeedQuantity(SeedData seed)
        {
            var inventory = seedInventory.Find(s => s.seed == seed);
            return inventory != null ? inventory.quantity : 0;
        }

        /// <summary>
        /// 添加经验值
        /// </summary>
        public void AddExperience(int amount)
        {
            farmExperience += amount;
            // 可以在这里添加升级逻辑
        }
    }

    /// <summary>
    /// 种子库存
    /// </summary>
    [System.Serializable]
    public class SeedInventory
    {
        public SeedData seed;
        public int quantity;
    }
}





