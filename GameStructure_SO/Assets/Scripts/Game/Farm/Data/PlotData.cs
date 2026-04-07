using UnityEngine;

namespace GameStructureSO.Game.Farm.Data
{
    /// <summary>
    /// 地块数据
    /// 定义地块的状态和属性
    /// </summary>
    [CreateAssetMenu(fileName = "New Plot Data", menuName = "Game Structure SO/Farm/Plot Data")]
    public class PlotData : ScriptableObject
    {
        [Header("Plot Info")]
        [Tooltip("地块名称")]
        public string plotName = "地块";

        [Tooltip("地块ID")]
        public int plotID = 1;

        [Header("Plot Status")]
        [Tooltip("是否已解锁")]
        public bool isUnlocked = true;

        [Tooltip("是否已开垦")]
        public bool isTilled = false;

        [Tooltip("是否已种植")]
        public bool isPlanted = false;

        [Tooltip("当前种植的植物数据")]
        public PlantData currentPlant;

        [Tooltip("种植时间")]
        public float plantTime = 0f;

        [Header("Soil Quality")]
        [Tooltip("土壤质量（0-100）")]
        [Range(0, 100)]
        public float soilQuality = 50f;

        [Tooltip("当前水分（0-100）")]
        [Range(0, 100)]
        public float waterLevel = 50f;

        /// <summary>
        /// 检查是否可以种植
        /// </summary>
        public bool CanPlant()
        {
            return isUnlocked && isTilled && !isPlanted;
        }

        /// <summary>
        /// 检查是否可以收获
        /// </summary>
        public bool CanHarvest()
        {
            if (!isPlanted || currentPlant == null) return false;
            float elapsedTime = Time.time - plantTime;
            return currentPlant.CanHarvest(elapsedTime);
        }

        /// <summary>
        /// 种植植物
        /// </summary>
        public void Plant(PlantData plant)
        {
            if (!CanPlant()) return;
            
            currentPlant = plant;
            isPlanted = true;
            plantTime = Time.time;
        }

        /// <summary>
        /// 收获植物
        /// </summary>
        public void Harvest()
        {
            if (!CanHarvest()) return;
            
            currentPlant = null;
            isPlanted = false;
            plantTime = 0f;
        }

        /// <summary>
        /// 开垦土地
        /// </summary>
        public void Till()
        {
            if (!isUnlocked) return;
            isTilled = true;
        }

        /// <summary>
        /// 浇水
        /// </summary>
        public void Water(float amount)
        {
            waterLevel = Mathf.Clamp(waterLevel + amount, 0f, 100f);
        }
    }
}





