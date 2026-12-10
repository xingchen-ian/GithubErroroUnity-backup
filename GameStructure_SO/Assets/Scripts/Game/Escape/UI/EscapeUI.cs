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

        [Header("Visibility UI（无人机被可见率）")]
        [Tooltip("被可见率文本（与无人机发现概率同一套计算）")]
        [SerializeField] private TextMeshProUGUI visibilityText;

        [Tooltip("被可见率进度条（0~1）")]
        [SerializeField] private Slider visibilityBar;

        [Tooltip("进度条填充图（可选，用于按危险程度变色）")]
        [SerializeField] private Image visibilityBarFill;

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
        private DroneController[] cachedDrones;
        private float nextDroneCacheTime;
        private const float DroneCacheInterval = 0.5f;

        private static readonly Color VisibilitySafe = new Color(0.25f, 0.85f, 0.35f);
        private static readonly Color VisibilityWarn = new Color(0.95f, 0.75f, 0.15f);
        private static readonly Color VisibilityDanger = new Color(0.95f, 0.25f, 0.2f);

        private void Start()
        {
            player = FindFirstObjectByType<SoldierController>();
            RefreshDroneCache();
            InitializeUI();
        }

        private void Update()
        {
            UpdateUI();
        }

        private void RefreshDroneCache()
        {
            cachedDrones = FindObjectsByType<DroneController>(FindObjectsSortMode.None);
            nextDroneCacheTime = Time.time + DroneCacheInterval;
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
                healthText.text = $"HP: {gameData.currentHealth:F0}/{soldierData.maxHealth:F0}";
            }

            if (healthBar != null)
            {
                healthBar.value = gameData.currentHealth / soldierData.maxHealth;
            }

            // 更新体力
            if (staminaText != null)
            {
                staminaText.text = $"Stamina: {gameData.currentStamina:F0}/100";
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
                    stealthText.text = $"Stealth: {stealth:F0}/100";
                }

                if (stealthBar != null)
                {
                    stealthBar.value = stealth / 100f;
                }
            }

            // 更新无人机被可见率（与检测逻辑同一套公式）
            UpdateVisibilityUI();

            // 更新游戏信息
            if (timeText != null)
            {
                timeText.text = $"Time: {gameData.totalGameTime:F1}s";
            }

            if (detectionCountText != null)
            {
                detectionCountText.text = $"Detected: {gameData.detectionCount}";
            }

            // 更新逃脱距离
            if (escapeDistanceText != null && player != null)
            {
                float distance = Vector3.Distance(player.transform.position, gameData.escapePoint);
                escapeDistanceText.text = $"Escape: {distance:F1}m";
            }

            // 更新掩体信息
            UpdateCoverInfo();

            // 更新警告显示
            if (gameData.isDetected && warningPanel != null)
            {
                warningPanel.SetActive(true);
                if (warningText != null)
                {
                    warningText.text = "DETECTED!";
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
        /// 动态显示对无人机的被可见率（发现概率 0~100%）
        /// </summary>
        private void UpdateVisibilityUI()
        {
            if (visibilityText == null && visibilityBar == null) return;
            if (player == null)
            {
                SetVisibilityDisplay(0f, false);
                return;
            }

            if (Time.time >= nextDroneCacheTime || cachedDrones == null)
                RefreshDroneCache();

            float maxChance = 0f;
            bool inAnyScan = false;

            if (cachedDrones != null)
            {
                for (int i = 0; i < cachedDrones.Length; i++)
                {
                    var drone = cachedDrones[i];
                    if (drone == null || !drone.isActiveAndEnabled) continue;

                    float chance = drone.GetDetectionChanceIfScanned(player);
                    if (chance > maxChance)
                        maxChance = chance;

                    if (drone.IsPlayerInDetectionCone(player))
                        inAnyScan = true;
                }
            }

            // 已被锁定时仍显示公式算出的被可见率，文案标记已锁定
            bool isLocked = EscapeManager.Instance != null && EscapeManager.Instance.GameData != null
                && EscapeManager.Instance.GameData.isDetected;
            if (isLocked)
                inAnyScan = true;

            SetVisibilityDisplay(maxChance, inAnyScan, isLocked);
        }

        private void SetVisibilityDisplay(float chancePercent, bool inScan, bool isLocked = false)
        {
            if (visibilityText != null)
            {
                string scanHint = isLocked ? " · Locked"
                    : (inScan ? " · Scanning" : " · Out of scan");
                visibilityText.text = $"Visibility: {chancePercent:F0}%{scanHint}";
            }

            if (visibilityBar != null)
                visibilityBar.value = Mathf.Clamp01(chancePercent / 100f);

            if (visibilityBarFill != null)
            {
                float t = Mathf.Clamp01(chancePercent / 100f);
                Color c = t < 0.4f
                    ? Color.Lerp(VisibilitySafe, VisibilityWarn, t / 0.4f)
                    : Color.Lerp(VisibilityWarn, VisibilityDanger, (t - 0.4f) / 0.6f);
                visibilityBarFill.color = c;
            }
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
                    coverNameText.text = $"Cover: {cover.coverName}";
                }

                if (coverEffectsText != null)
                {
                    System.Text.StringBuilder effects = new System.Text.StringBuilder();

                    if (cover.isFullCover)
                    {
                        effects.AppendLine("Full cover (hidden)");
                    }
                    else
                    {
                        float detectionChance = cover.detectionChanceMultiplier * 100f;
                        effects.AppendLine($"Detect chance: {detectionChance:F0}%");
                    }

                    float speedPercent = cover.movementSpeedMultiplier * 100f;
                    effects.AppendLine($"Move speed: {speedPercent:F0}%");

                    if (cover.healthRegenBonus > 0f)
                    {
                        effects.AppendLine($"HP regen: +{cover.healthRegenBonus:F1}/s");
                    }

                    if (cover.staminaRegenBonus > 0f)
                    {
                        effects.AppendLine($"Stamina regen: +{cover.staminaRegenBonus:F1}/s");
                    }

                    if (cover.canLoseTracking)
                    {
                        effects.AppendLine($"Can lose track ({cover.loseTrackingDelay:F1}s)");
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
                            gameOverText.text = "Game Over";
                        }

                        if (survivalTimeText != null)
                        {
                            survivalTimeText.text = $"Survived: {gameData.totalGameTime:F1}s\nDetected: {gameData.detectionCount}";
                        }
                    }
                    break;

                case GameState.Escaped:
                    if (escapeSuccessPanel != null && !escapeSuccessPanel.activeSelf)
                    {
                        escapeSuccessPanel.SetActive(true);
                        if (escapeSuccessText != null)
                        {
                            escapeSuccessText.text = $"Escaped!\nTime: {gameData.escapeTime:F1}s";
                        }
                    }
                    break;
            }
        }
    }
}

