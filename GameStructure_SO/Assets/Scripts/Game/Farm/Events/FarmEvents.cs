using UnityEngine;
using GameStructureSO.Core.Events;
using GameStructureSO.Game.Farm.Data;

namespace GameStructureSO.Game.Farm.Events
{
    /// <summary>
    /// 种植事件（带数据）
    /// </summary>
    [CreateAssetMenu(fileName = "New Plant Event", menuName = "Game Structure SO/Farm/Events/Plant Event")]
    public class PlantEvent : GameEventWithData<PlantEventData> { }

    /// <summary>
    /// 收获事件（带数据）
    /// </summary>
    [CreateAssetMenu(fileName = "New Harvest Event", menuName = "Game Structure SO/Farm/Events/Harvest Event")]
    public class HarvestEvent : GameEventWithData<HarvestEventData> { }

    /// <summary>
    /// 浇水事件（带数据）
    /// </summary>
    [CreateAssetMenu(fileName = "New Water Event", menuName = "Game Structure SO/Farm/Events/Water Event")]
    public class WaterEvent : GameEventWithData<WaterEventData> { }

    /// <summary>
    /// 金币变化事件（带数据）
    /// </summary>
    [CreateAssetMenu(fileName = "New Coin Event", menuName = "Game Structure SO/Farm/Events/Coin Event")]
    public class CoinEvent : GameEventWithData<CoinEventData> { }

    /// <summary>
    /// 种植事件数据
    /// </summary>
    [System.Serializable]
    public class PlantEventData
    {
        public PlotData plot;
        public PlantData plant;
        public SeedData seed;
    }

    /// <summary>
    /// 收获事件数据
    /// </summary>
    [System.Serializable]
    public class HarvestEventData
    {
        public PlotData plot;
        public PlantData plant;
        public int harvestAmount;
        public int coinsEarned;
    }

    /// <summary>
    /// 浇水事件数据
    /// </summary>
    [System.Serializable]
    public class WaterEventData
    {
        public PlotData plot;
        public float waterAmount;
    }

    /// <summary>
    /// 金币事件数据
    /// </summary>
    [System.Serializable]
    public class CoinEventData
    {
        public int newAmount;
        public int changeAmount;
        public bool isSpending;
    }
}





