using UnityEngine;
using GameStructureSO.Game.Farm.Data;
using GameStructureSO.Game.Farm.Managers;

namespace GameStructureSO.Game.Farm.Controllers
{
    /// <summary>
    /// 地块控制器
    /// 管理单个地块的显示和交互
    /// </summary>
    public class PlotController : MonoBehaviour
    {
        [Header("Plot Data")]
        [Tooltip("地块数据")]
        [SerializeField] private PlotData plotData;

        [Header("Visual References")]
        [Tooltip("土地渲染器（用于显示状态）")]
        [SerializeField] private Renderer plotRenderer;

        [Tooltip("植物生成位置")]
        [SerializeField] private Transform plantSpawnPoint;

        [Header("Materials")]
        [Tooltip("未开垦材质")]
        [SerializeField] private Material untilledMaterial;

        [Tooltip("已开垦材质")]
        [SerializeField] private Material tilledMaterial;

        [Tooltip("已种植材质")]
        [SerializeField] private Material plantedMaterial;

        private GameObject currentPlantInstance;
        private PlantData currentPlantData;

        private void Start()
        {
            UpdateVisuals();
        }

        private void Update()
        {
            UpdatePlantGrowth();
        }

        /// <summary>
        /// 更新视觉效果
        /// </summary>
        private void UpdateVisuals()
        {
            if (plotRenderer == null) return;

            Material materialToUse = untilledMaterial;

            if (plotData.isTilled)
            {
                materialToUse = plotData.isPlanted ? plantedMaterial : tilledMaterial;
            }

            if (materialToUse != null)
            {
                plotRenderer.material = materialToUse;
            }
        }

        /// <summary>
        /// 更新植物生长
        /// </summary>
        private void UpdatePlantGrowth()
        {
            if (!plotData.isPlanted || plotData.currentPlant == null) return;

            float elapsedTime = Time.time - plotData.plantTime;
            int currentStage = plotData.currentPlant.GetCurrentStage(elapsedTime);

            // 更新植物模型（根据生长阶段）
            UpdatePlantModel(plotData.currentPlant, currentStage);
        }

        /// <summary>
        /// 更新植物模型
        /// </summary>
        private void UpdatePlantModel(PlantData plant, int stage)
        {
            // 这里可以根据生长阶段切换不同的模型
            // 简化处理：只在第一次种植时创建模型
            if (currentPlantInstance == null && plant.plantPrefab != null && plantSpawnPoint != null)
            {
                currentPlantInstance = Instantiate(plant.plantPrefab, plantSpawnPoint.position, plantSpawnPoint.rotation, transform);
                currentPlantData = plant;
            }
        }

        /// <summary>
        /// 种植种子
        /// </summary>
        public void PlantSeed(SeedData seed)
        {
            if (FarmManager.Instance != null)
            {
                if (FarmManager.Instance.PlantSeed(plotData, seed))
                {
                    UpdateVisuals();
                    // 清除旧的植物实例
                    if (currentPlantInstance != null)
                    {
                        Destroy(currentPlantInstance);
                        currentPlantInstance = null;
                    }
                }
            }
        }

        /// <summary>
        /// 收获植物
        /// </summary>
        public void Harvest()
        {
            if (FarmManager.Instance != null)
            {
                if (FarmManager.Instance.HarvestPlant(plotData))
                {
                    UpdateVisuals();
                    // 清除植物实例
                    if (currentPlantInstance != null)
                    {
                        Destroy(currentPlantInstance);
                        currentPlantInstance = null;
                    }
                }
            }
        }

        /// <summary>
        /// 浇水
        /// </summary>
        public void Water()
        {
            if (FarmManager.Instance != null)
            {
                FarmManager.Instance.WaterPlot(plotData);
            }
        }

        /// <summary>
        /// 开垦土地
        /// </summary>
        public void Till()
        {
            if (FarmManager.Instance != null)
            {
                FarmManager.Instance.TillPlot(plotData);
                UpdateVisuals();
            }
        }

        /// <summary>
        /// 交互（点击地块）
        /// </summary>
        public void Interact()
        {
            if (!plotData.isTilled)
            {
                Till();
            }
            else if (plotData.CanHarvest())
            {
                Harvest();
            }
            else if (!plotData.isPlanted)
            {
                // 显示种植菜单（需要UI系统）
                Debug.Log("[PlotController] Show planting menu");
            }
        }

        /// <summary>
        /// 检查是否可以收获（用于UI显示）
        /// </summary>
        public bool CanHarvest()
        {
            return plotData.CanHarvest();
        }

        /// <summary>
        /// 获取生长进度（用于UI显示）
        /// </summary>
        public float GetGrowthProgress()
        {
            if (!plotData.isPlanted || plotData.currentPlant == null) return 0f;
            float elapsedTime = Time.time - plotData.plantTime;
            return plotData.currentPlant.GetGrowthProgress(elapsedTime);
        }

        /// <summary>
        /// 获取水分等级（用于UI显示）
        /// </summary>
        public float waterLevel => plotData != null ? plotData.waterLevel : 0f;

        /// <summary>
        /// 获取地块数据（用于UI显示）
        /// </summary>
        public PlotData PlotData => plotData;

        private void OnMouseDown()
        {
            Interact();
        }
    }
}

