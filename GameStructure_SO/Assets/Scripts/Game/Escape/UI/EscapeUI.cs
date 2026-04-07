using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameStructureSO.Game.Escape.Data;
using GameStructureSO.Game.Escape.Managers;
using GameStructureSO.Game.Escape.Events;
using GameStructureSO.Game.Escape.Controllers;

namespace GameStructureSO.Game.Escape.UI
{
    /// <summary>
    /// 逃脱游戏UI管理器
    /// 管理游戏相关的UI显示
    /// </summary>
    public class EscapeUI : MonoBehaviour
    {
        [Header("Health UI")]
        [Tooltip("生命值文本")]
        [SerializeField] private TextMeshProUGUI healthText;

        [Tooltip("生命值进度条")]
        [SerializeField] private Slider healthBar;

        [Header("Stamina UI")]
        [Tooltip("体力文本")]
        [SerializeField] private TextMeshProUGUI staminaText;

        [Tooltip("体力进度条")]
        [SerializeField] private Slider staminaBar;

        [Header("Stealth UI")]
        [Tooltip("隐蔽值文本")]
        [SerializeField] private TextMeshProUGUI stealthText;

        [Tooltip("隐蔽值进度条")]
        [SerializeField] private Slider stealthBar;

        [Header("Cover UI")]
        [Tooltip("掩体信息面板")]
        [SerializeField] private GameObject coverInfoPanel;

        [Tooltip("当前掩体名称")]
        [SerializeField] private TextMeshProUGUI coverNameText;

        [Tooltip("掩体效果文本")]
        [SerializeField] private TextMeshProUGUI coverEffectsText;

        [Header("Game Info UI")]
        [Tooltip("游戏时间文本")]
        [SerializeField] private TextMeshProUGUI timeText;

        [Tooltip("被发现次数文本")]
        [SerializeField] private TextMeshProUGUI detectionCountText;

        [Tooltip("逃脱距离文本")]
        [SerializeField] private TextMeshProUGUI escapeDistanceText;

        [Header("Warning UI")]
        [Tooltip("警告面板（被发现时显示）")]
        [SerializeField] private GameObject warningPanel;

        [Tooltip("警告文本")]
        [SerializeField] private TextMeshProUGUI warningText;

        [Header("Game Over UI")]
        [Tooltip("游戏结束面板")]
        [SerializeField] private GameObject gameOverPanel;

        [Tooltip("游戏结束文本")]
        [SerializeField] private TextMeshProUGUI gameOverText;

        [Tooltip("生存时间文本")]
        [SerializeField] private TextMeshProUGUI survivalTimeText;

        [Header("Escape Success UI")]
        [Tooltip("逃脱成功面板")]
        [SerializeField] private GameObject escapeSuccessPanel;

        [Tooltip("逃脱成功文本")]
        [SerializeField] private TextMeshProUGUI escapeSuccessText;

        private SoldierController player;
        private float warningDisplayTime = 0f;

        private void Start()
        {
            player = FindFirstObjectByType<SoldierController>();
            InitializeUI();
        }

        private void Update()
        {
            UpdateUI();
        }

        /// <summary>
        /// 初始化UI
        /// </summary>
        private void InitializeUI()
        {
            if (warningPanel != null)
            {
                warningPanel.SetActive(false);
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }

            if (escapeSuccessPanel != null)
            {
                escapeSuccessPanel.SetActive(false);
            }

            if (coverInfoPanel != null)
            {
                coverInfoPanel.SetActive(false);
            }
        }

        /// <summary>
        /// 更新UI
        /// </summary>
        private void UpdateUI()
        {
            if (EscapeManager.Instance == null || EscapeManager.Instance.GameData == null) return;

            var gameData = EscapeManager.Instance.GameData;
            var soldierData = EscapeManager.Instance.SoldierData;

            // 更新生命值
            if (healthText != null)
            {
                healthText.text = $"生命值: {gameData.currentHealth:F0}/{soldierData.maxHealth:F0}";
            }

            if (healthBar != null)
            {
                healthBar.value = gameData.currentHealth / soldierData.maxHealth;
            }

            // 更新体力
            if (staminaText != null)
            {
                staminaText.text = $"体力: {gameData.currentStamina:F0}/100";
            }

            if (staminaBar != null)
            {
                staminaBar.value = gameData.currentStamina / 100f;
            }

            // 更新隐蔽值
            if (player != null)
            {
                float stealth = player.GetCurrentStealth();
                if (stealthText != null)
                {
                    stealthText.text = $"隐蔽值: {stealth:F0}/100";
                }

                if (stealthBar != null)
                {
                    stealthBar.value = stealth / 100f;
                }
            }

            // 更新游戏信息
            if (timeText != null)
            {
                timeText.text = $"时间: {gameData.totalGameTime:F1}s";
            }

            if (detectionCountText != null)
            {
                detectionCountText.text = $"被发现: {gameData.detectionCount}次";
            }

            // 更新逃脱距离
            if (escapeDistanceText != null && player != null)
            {
                float distance = Vector3.Distance(player.transform.position, gameData.escapePoint);
                escapeDistanceText.text = $"距离逃脱点: {distance:F1}m";
            }

            // 更新掩体信息
            UpdateCoverInfo();

            // 更新警告显示
            if (gameData.isDetected && warningPanel != null)
            {
                warningPanel.SetActive(true);
                if (warningText != null)
                {
                    warningText.text = "⚠️ 已被发现！";
                }
            }
            else if (warningPanel != null)
            {
                warningPanel.SetActive(false);
            }

            // 更新游戏状态UI
            UpdateGameStateUI(gameData);
        }

        /// <summary>
        /// 更新掩体信息
        /// </summary>
        private void UpdateCoverInfo()
        {
            if (player == null || coverInfoPanel == null) return;

            bool isInCover = player.IsInCover;
            coverInfoPanel.SetActive(isInCover);

            if (isInCover && player.CurrentCover != null && player.CurrentCover.CoverData != null)
            {
                var cover = player.CurrentCover.CoverData;
                if (coverNameText != null)
                {
                    coverNameText.text = $"掩体: {cover.coverName}";
                }

                if (coverEffectsText != null)
                {
                    // 显示掩体的所有效果
                    System.Text.StringBuilder effects = new System.Text.StringBuilder();
                    
                    // 发现概率
                    if (cover.isFullCover)
                    {
                        effects.AppendLine("完全隐藏（无法被发现）");
                    }
                    else
                    {
                        float detectionChance = cover.detectionChanceMultiplier * 100f;
                        effects.AppendLine($"发现概率: {detectionChance:F0}%");
                    }
                    
                    // 移动速度
                    float speedPercent = cover.movementSpeedMultiplier * 100f;
                    effects.AppendLine($"移动速度: {speedPercent:F0}%");
                    
                    // 生命值恢复
                    if (cover.healthRegenBonus > 0f)
                    {
                        effects.AppendLine($"生命恢复: +{cover.healthRegenBonus:F1}/s");
                    }
                    
                    // 体力恢复
                    if (cover.staminaRegenBonus > 0f)
                    {
                        effects.AppendLine($"体力恢复: +{cover.staminaRegenBonus:F1}/s");
                    }
                    
                    // 丢失追踪
                    if (cover.canLoseTracking)
                    {
                        effects.AppendLine($"可丢失追踪 ({cover.loseTrackingDelay:F1}s)");
                    }
                    
                    coverEffectsText.text = effects.ToString();
                }
            }
        }

        /// <summary>
        /// 更新游戏状态UI
        /// </summary>
        private void UpdateGameStateUI(EscapeGameData gameData)
        {
            switch (gameData.currentState)
            {
                case GameState.GameOver:
                    if (gameOverPanel != null && !gameOverPanel.activeSelf)
                    {
                        gameOverPanel.SetActive(true);
                        if (gameOverText != null)
                        {
                            gameOverText.text = "游戏结束";
                        }

                        if (survivalTimeText != null)
                        {
                            survivalTimeText.text = $"生存时间: {gameData.totalGameTime:F1}秒\n被发现次数: {gameData.detectionCount}次";
                        }
                    }
                    break;

                case GameState.Escaped:
                    if (escapeSuccessPanel != null && !escapeSuccessPanel.activeSelf)
                    {
                        escapeSuccessPanel.SetActive(true);
                        if (escapeSuccessText != null)
                        {
                            escapeSuccessText.text = $"逃脱成功！\n时间: {gameData.escapeTime:F1}秒";
                        }
                    }
                    break;
            }
        }
    }
}

