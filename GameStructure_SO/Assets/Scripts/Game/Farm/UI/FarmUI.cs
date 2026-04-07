using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameStructureSO.Game.Farm.Data;
using GameStructureSO.Game.Farm.Managers;
using GameStructureSO.Game.Farm.Events;
using GameStructureSO.Game.Farm.Controllers;

namespace GameStructureSO.Game.Farm.UI
{
    /// <summary>
    /// 农场UI管理器
    /// 管理农场相关的UI显示
    /// </summary>
    public class FarmUI : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("金币文本")]
        [SerializeField] private TextMeshProUGUI coinsText;

        [Tooltip("经验值文本")]
        [SerializeField] private TextMeshProUGUI experienceText;

        [Tooltip("农场等级文本")]
        [SerializeField] private TextMeshProUGUI levelText;

        [Tooltip("种子库存面板")]
        [SerializeField] private Transform seedInventoryPanel;

        [Tooltip("种子UI预制体")]
        [SerializeField] private GameObject seedUIPrefab;

        [Header("Plot Info Panel")]
        [Tooltip("地块信息面板")]
        [SerializeField] private GameObject plotInfoPanel;

        [Tooltip("地块名称文本")]
        [SerializeField] private TextMeshProUGUI plotNameText;

        [Tooltip("植物名称文本")]
        [SerializeField] private TextMeshProUGUI plantNameText;

        [Tooltip("生长进度条")]
        [SerializeField] private Slider growthProgressBar;

        [Tooltip("水分进度条")]
        [SerializeField] private Slider waterProgressBar;

        [Header("Shop Panel")]
        [Tooltip("商店面板")]
        [SerializeField] private GameObject shopPanel;

        [Tooltip("商店物品容器")]
        [SerializeField] private Transform shopItemContainer;

        [Tooltip("商店物品UI预制体")]
        [SerializeField] private GameObject shopItemPrefab;

        [Header("Events")]
        [Tooltip("金币变化事件")]
        [SerializeField] private CoinEvent onCoinEvent;

        private PlotController selectedPlot;

        private void Start()
        {
            InitializeUI();
            SubscribeToEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        /// <summary>
        /// 初始化UI
        /// </summary>
        private void InitializeUI()
        {
            UpdateCoinsDisplay();
            UpdateExperienceDisplay();
            UpdateLevelDisplay();
            UpdateSeedInventory();
        }

        /// <summary>
        /// 订阅事件
        /// </summary>
        private void SubscribeToEvents()
        {
            if (onCoinEvent != null)
            {
                // 这里需要实现事件监听，简化处理
            }
        }

        /// <summary>
        /// 取消订阅事件
        /// </summary>
        private void UnsubscribeFromEvents()
        {
            // 取消订阅
        }

        /// <summary>
        /// 更新金币显示
        /// </summary>
        public void UpdateCoinsDisplay()
        {
            if (coinsText != null && FarmManager.Instance != null && FarmManager.Instance.FarmData != null)
            {
                coinsText.text = $"金币: {FarmManager.Instance.FarmData.coins}";
            }
        }

        /// <summary>
        /// 更新经验值显示
        /// </summary>
        public void UpdateExperienceDisplay()
        {
            if (experienceText != null && FarmManager.Instance != null && FarmManager.Instance.FarmData != null)
            {
                experienceText.text = $"经验: {FarmManager.Instance.FarmData.farmExperience}";
            }
        }

        /// <summary>
        /// 更新等级显示
        /// </summary>
        public void UpdateLevelDisplay()
        {
            if (levelText != null && FarmManager.Instance != null && FarmManager.Instance.FarmData != null)
            {
                levelText.text = $"等级: {FarmManager.Instance.FarmData.farmLevel}";
            }
        }

        /// <summary>
        /// 更新种子库存显示
        /// </summary>
        public void UpdateSeedInventory()
        {
            if (seedInventoryPanel == null || seedUIPrefab == null) return;
            if (FarmManager.Instance == null || FarmManager.Instance.FarmData == null) return;

            // 清除现有UI
            foreach (Transform child in seedInventoryPanel)
            {
                Destroy(child.gameObject);
            }

            // 创建种子UI
            foreach (var seedInventory in FarmManager.Instance.FarmData.seedInventory)
            {
                GameObject seedUI = Instantiate(seedUIPrefab, seedInventoryPanel);
                var seedUIComponent = seedUI.GetComponent<SeedUI>();
                if (seedUIComponent != null)
                {
                    seedUIComponent.Initialize(seedInventory.seed, seedInventory.quantity, this);
                }
            }
        }

        /// <summary>
        /// 显示地块信息
        /// </summary>
        public void ShowPlotInfo(PlotController plot)
        {
            selectedPlot = plot;
            if (plotInfoPanel != null)
            {
                plotInfoPanel.SetActive(true);
                UpdatePlotInfo();
            }
        }

        /// <summary>
        /// 隐藏地块信息
        /// </summary>
        public void HidePlotInfo()
        {
            selectedPlot = null;
            if (plotInfoPanel != null)
            {
                plotInfoPanel.SetActive(false);
            }
        }

        /// <summary>
        /// 更新地块信息
        /// </summary>
        private void UpdatePlotInfo()
        {
            if (selectedPlot == null) return;

            // 更新文本和进度条
            if (plotNameText != null)
            {
                plotNameText.text = $"地块信息";
            }

            if (plantNameText != null)
            {
                if (selectedPlot.CanHarvest())
                {
                    plantNameText.text = "可以收获";
                }
                else
                {
                    plantNameText.text = selectedPlot.GetGrowthProgress() > 0 ? "生长中..." : "未种植";
                }
            }

            if (growthProgressBar != null)
            {
                growthProgressBar.value = selectedPlot.GetGrowthProgress();
            }

            if (waterProgressBar != null)
            {
                waterProgressBar.value = selectedPlot.waterLevel / 100f;
            }
        }

        /// <summary>
        /// 打开商店
        /// </summary>
        public void OpenShop()
        {
            if (shopPanel != null)
            {
                shopPanel.SetActive(true);
                UpdateShop();
            }
        }

        /// <summary>
        /// 关闭商店
        /// </summary>
        public void CloseShop()
        {
            if (shopPanel != null)
            {
                shopPanel.SetActive(false);
            }
        }

        /// <summary>
        /// 更新商店
        /// </summary>
        private void UpdateShop()
        {
            // 这里需要种子数据列表，简化处理
            // 实际应该从配置或资源中加载所有可购买的种子
        }

        private void Update()
        {
            // 持续更新地块信息
            if (selectedPlot != null && plotInfoPanel != null && plotInfoPanel.activeSelf)
            {
                UpdatePlotInfo();
            }
        }
    }
}

