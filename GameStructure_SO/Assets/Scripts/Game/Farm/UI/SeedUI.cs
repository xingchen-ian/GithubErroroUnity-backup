using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameStructureSO.Game.Farm.Data;
using GameStructureSO.Game.Farm.Managers;

namespace GameStructureSO.Game.Farm.UI
{
    /// <summary>
    /// 种子UI组件
    /// 显示单个种子的信息
    /// </summary>
    public class SeedUI : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("种子图标")]
        [SerializeField] private Image iconImage;

        [Tooltip("种子名称文本")]
        [SerializeField] private TextMeshProUGUI nameText;

        [Tooltip("数量文本")]
        [SerializeField] private TextMeshProUGUI quantityText;

        [Tooltip("使用按钮")]
        [SerializeField] private Button useButton;

        private SeedData seedData;
        private int quantity;
        private FarmUI farmUI;

        /// <summary>
        /// 初始化种子UI
        /// </summary>
        public void Initialize(SeedData seed, int qty, FarmUI ui)
        {
            seedData = seed;
            quantity = qty;
            farmUI = ui;

            UpdateDisplay();

            if (useButton != null)
            {
                useButton.onClick.AddListener(OnUseButtonClicked);
            }
        }

        /// <summary>
        /// 更新显示
        /// </summary>
        private void UpdateDisplay()
        {
            if (seedData == null) return;

            if (iconImage != null && seedData.icon != null)
            {
                iconImage.sprite = seedData.icon;
            }

            if (nameText != null)
            {
                nameText.text = seedData.seedName;
            }

            if (quantityText != null)
            {
                quantityText.text = $"x{quantity}";
            }

            if (useButton != null)
            {
                useButton.interactable = quantity > 0;
            }
        }

        /// <summary>
        /// 使用按钮点击
        /// </summary>
        private void OnUseButtonClicked()
        {
            // 这里应该打开种植选择界面或直接种植到选中的地块
            Debug.Log($"[SeedUI] Use seed: {seedData.seedName}");
            // 实际实现需要与PlotController交互
        }
    }
}





