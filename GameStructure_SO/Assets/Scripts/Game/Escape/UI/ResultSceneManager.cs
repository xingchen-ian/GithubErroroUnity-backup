using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameStructureSO.Game.Escape.Data;
using GameStructureSO.Game.Escape.Managers;
using GameStructureSO.Utilities;

namespace GameStructureSO.Game.Escape.UI
{
    /// <summary>
    /// 结果场景管理器
    /// 用于显示游戏成功或失败的场景
    /// </summary>
    public class ResultSceneManager : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("标题文本")]
        [SerializeField] private TextMeshProUGUI titleText;

        [Tooltip("描述文本")]
        [SerializeField] private TextMeshProUGUI descriptionText;

        [Tooltip("生存时间文本")]
        [SerializeField] private TextMeshProUGUI survivalTimeText;

        [Tooltip("被发现次数文本")]
        [SerializeField] private TextMeshProUGUI detectionCountText;

        [Tooltip("返回主菜单按钮")]
        [SerializeField] private Button returnToMenuButton;

        [Tooltip("重新开始按钮")]
        [SerializeField] private Button restartButton;

        [Header("Settings")]
        [Tooltip("场景类型：Success=成功, GameOver=失败")]
        [SerializeField] private ResultSceneType sceneType = ResultSceneType.Success;

        private EscapeGameData gameData;

        private void Start()
        {
            InitializeScene();
            SetupButtons();
        }

        /// <summary>
        /// 初始化场景
        /// </summary>
        private void InitializeScene()
        {
            // 尝试从EscapeManager获取游戏数据
            if (EscapeManager.Instance != null)
            {
                gameData = EscapeManager.Instance.GameData;
            }

            // 如果没有找到数据，尝试从静态存储中获取（需要实现数据持久化）
            // 这里简化处理，直接显示默认信息

            UpdateUI();
        }

        /// <summary>
        /// 更新UI
        /// </summary>
        private void UpdateUI()
        {
            if (sceneType == ResultSceneType.Success)
            {
                // 成功场景
                if (titleText != null)
                {
                    titleText.text = "逃脱成功！";
                }

                if (descriptionText != null)
                {
                    descriptionText.text = "恭喜你成功逃出战场！";
                }
            }
            else
            {
                // 失败场景
                if (titleText != null)
                {
                    titleText.text = "任务失败";
                }

                if (descriptionText != null)
                {
                    descriptionText.text = "你被无人机击倒了...";
                }
            }

            // 显示统计数据
            if (gameData != null)
            {
                if (survivalTimeText != null)
                {
                    survivalTimeText.text = $"生存时间: {gameData.totalGameTime:F1} 秒";
                }

                if (detectionCountText != null)
                {
                    detectionCountText.text = $"被发现次数: {gameData.detectionCount} 次";
                }
            }
            else
            {
                // 如果没有数据，显示默认值
                if (survivalTimeText != null)
                {
                    survivalTimeText.text = "生存时间: --";
                }

                if (detectionCountText != null)
                {
                    detectionCountText.text = "被发现次数: --";
                }
            }
        }

        /// <summary>
        /// 设置按钮
        /// </summary>
        private void SetupButtons()
        {
            if (returnToMenuButton != null)
            {
                returnToMenuButton.onClick.AddListener(ReturnToMainMenu);
            }

            if (restartButton != null)
            {
                restartButton.onClick.AddListener(RestartGame);
            }
        }

        /// <summary>
        /// 返回主菜单
        /// </summary>
        private void ReturnToMainMenu()
        {
            if (gameData != null && !string.IsNullOrEmpty(gameData.mainMenuSceneName))
            {
                SceneLoader.LoadScene(gameData.mainMenuSceneName);
            }
            else
            {
                // 如果没有设置主菜单场景，尝试加载第一个场景
                SceneLoader.LoadScene(0);
            }
        }

        /// <summary>
        /// 重新开始游戏
        /// </summary>
        private void RestartGame()
        {
            // 重新加载游戏场景
            if (gameData != null && !string.IsNullOrEmpty(gameData.gameSceneName))
            {
                SceneLoader.LoadScene(gameData.gameSceneName);
            }
            else
            {
                // 如果没有设置，尝试重新加载当前场景
                SceneLoader.ReloadCurrentScene();
            }
        }
    }

    /// <summary>
    /// 结果场景类型
    /// </summary>
    public enum ResultSceneType
    {
        Success,   // 成功场景
        GameOver   // 失败场景
    }
}

