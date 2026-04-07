using UnityEngine;
using GameStructureSO.Game.Farm.Data;
using GameStructureSO.Game.Farm.Events;
using GameStructureSO.Core.Managers;
using GameStructureSO.Utilities;

namespace GameStructureSO.Game.Farm.Managers
{
    /// <summary>
    /// 农场管理器
    /// 管理农场的核心逻辑
    /// </summary>
    public class FarmManager : Singleton<FarmManager>
    {
        [Header("Data References")]
        [Tooltip("农场数据")]
        [SerializeField] private FarmData farmData;

        [Header("Events")]
        [Tooltip("种植事件")]
        [SerializeField] private PlantEvent onPlantEvent;

        [Tooltip("收获事件")]
        [SerializeField] private HarvestEvent onHarvestEvent;

        [Tooltip("浇水事件")]
        [SerializeField] private WaterEvent onWaterEvent;

        [Tooltip("金币变化事件")]
        [SerializeField] private CoinEvent onCoinEvent;

        public FarmData FarmData => farmData;

        private void Start()
        {
            InitializeFarm();
        }

        /// <summary>
        /// 初始化农场
        /// </summary>
        private void InitializeFarm()
        {
            if (farmData == null)
            {
                Debug.LogError("[FarmManager] FarmData is not assigned!");
                return;
            }

            // 初始化种子库存
            InitializeSeedInventory();
            
            Debug.Log($"[FarmManager] Farm initialized: {farmData.farmName}");
        }

        /// <summary>
        /// 初始化种子库存
        /// </summary>
        private void InitializeSeedInventory()
        {
            // 这里可以从配置或保存的数据中加载
            // 示例：添加初始种子
        }

        /// <summary>
        /// 种植植物
        /// </summary>
        public bool PlantSeed(PlotData plot, SeedData seed)
        {
            if (plot == null || seed == null || seed.plantData == null)
            {
                Debug.LogWarning("[FarmManager] Cannot plant: Invalid plot or seed");
                return false;
            }

            if (!plot.CanPlant())
            {
                Debug.LogWarning("[FarmManager] Cannot plant: Plot is not ready");
                return false;
            }

            if (!farmData.UseSeed(seed))
            {
                Debug.LogWarning("[FarmManager] Cannot plant: Not enough seeds");
                return false;
            }

            plot.Plant(seed.plantData);
            farmData.totalPlants++;

            // 触发事件
            if (onPlantEvent != null)
            {
                onPlantEvent.Raise(new PlantEventData
                {
                    plot = plot,
                    plant = seed.plantData,
                    seed = seed
                });
            }

            Debug.Log($"[FarmManager] Planted {seed.plantData.plantName} on plot {plot.plotID}");
            return true;
        }

        /// <summary>
        /// 收获植物
        /// </summary>
        public bool HarvestPlant(PlotData plot)
        {
            if (plot == null || !plot.CanHarvest())
            {
                Debug.LogWarning("[FarmManager] Cannot harvest: Plot is not ready");
                return false;
            }

            PlantData plant = plot.currentPlant;
            int harvestAmount = plant.harvestAmount;
            int coinsEarned = 0;

            // 计算收益（需要找到对应的种子数据）
            // 这里简化处理，实际应该从种子数据获取售价
            coinsEarned = harvestAmount * 20; // 假设每个收获物20金币

            farmData.AddCoins(coinsEarned);
            farmData.AddExperience(plant.experienceReward);
            farmData.totalHarvests++;

            plot.Harvest();

            // 触发事件
            if (onHarvestEvent != null)
            {
                onHarvestEvent.Raise(new HarvestEventData
                {
                    plot = plot,
                    plant = plant,
                    harvestAmount = harvestAmount,
                    coinsEarned = coinsEarned
                });
            }

            UpdateCoins(coinsEarned, false);

            Debug.Log($"[FarmManager] Harvested {harvestAmount} {plant.plantName}, earned {coinsEarned} coins");
            return true;
        }

        /// <summary>
        /// 浇水
        /// </summary>
        public void WaterPlot(PlotData plot, float amount = 20f)
        {
            if (plot == null) return;

            plot.Water(amount);

            // 触发事件
            if (onWaterEvent != null)
            {
                onWaterEvent.Raise(new WaterEventData
                {
                    plot = plot,
                    waterAmount = amount
                });
            }

            Debug.Log($"[FarmManager] Watered plot {plot.plotID} with {amount} water");
        }

        /// <summary>
        /// 购买种子
        /// </summary>
        public bool BuySeed(SeedData seed, int quantity = 1)
        {
            if (seed == null) return false;

            int totalCost = seed.buyPrice * quantity;
            if (farmData.SpendCoins(totalCost))
            {
                farmData.AddSeed(seed, quantity);
                UpdateCoins(-totalCost, true);
                Debug.Log($"[FarmManager] Bought {quantity} {seed.seedName} for {totalCost} coins");
                return true;
            }

            Debug.LogWarning($"[FarmManager] Not enough coins to buy {seed.seedName}");
            return false;
        }

        /// <summary>
        /// 开垦土地
        /// </summary>
        public void TillPlot(PlotData plot)
        {
            if (plot == null) return;
            plot.Till();
            Debug.Log($"[FarmManager] Tilled plot {plot.plotID}");
        }

        /// <summary>
        /// 更新金币并触发事件
        /// </summary>
        private void UpdateCoins(int changeAmount, bool isSpending)
        {
            if (onCoinEvent != null)
            {
                onCoinEvent.Raise(new CoinEventData
                {
                    newAmount = farmData.coins,
                    changeAmount = changeAmount,
                    isSpending = isSpending
                });
            }
        }

        /// <summary>
        /// 获取种子数量
        /// </summary>
        public int GetSeedQuantity(SeedData seed)
        {
            return farmData.GetSeedQuantity(seed);
        }
    }
}

