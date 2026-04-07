using UnityEngine;

namespace GameStructureSO.Core.Data
{
    /// <summary>
    /// 游戏核心数据
    /// 存储游戏的基本状态和配置
    /// </summary>
    [CreateAssetMenu(fileName = "New Game Data", menuName = "Game Structure SO/Data/Game Data")]
    public class GameData : ScriptableObject
    {
        [Header("Game Info")]
        [Tooltip("游戏名称")]
        public string gameName = "New Game";

        [Tooltip("游戏版本")]
        public string version = "1.0.0";

        [Header("Game Settings")]
        [Tooltip("是否启用调试模式")]
        public bool debugMode = false;

        [Tooltip("目标帧率")]
        [Range(30, 144)]
        public int targetFrameRate = 60;

        [Header("Scene Settings")]
        [Tooltip("主菜单场景名称")]
        public string mainMenuSceneName = "MainMenu";

        [Tooltip("游戏场景名称")]
        public string gameSceneName = "GameScene";

        /// <summary>
        /// 初始化游戏数据
        /// </summary>
        public virtual void Initialize()
        {
            Application.targetFrameRate = targetFrameRate;
            Debug.Log($"[GameData] Initialized: {gameName} v{version}");
        }
    }
}





