using UnityEngine;
using GameStructureSO.Core.Data;
using GameStructureSO.Core.Config;
using GameStructureSO.Core.Events;

namespace GameStructureSO.Core.Managers
{
    /// <summary>
    /// 游戏管理器
    /// 管理游戏的核心逻辑和状态
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("Data References")]
        [Tooltip("游戏数据引用")]
        [SerializeField] private GameData gameData;

        [Tooltip("游戏配置引用")]
        [SerializeField] private GameConfig gameConfig;

        [Tooltip("当前关卡数据")]
        [SerializeField] private LevelData currentLevelData;

        [Header("Events")]
        [Tooltip("游戏开始事件")]
        [SerializeField] private GameEvent onGameStart;

        [Tooltip("游戏结束事件")]
        [SerializeField] private GameEvent onGameEnd;

        [Tooltip("关卡完成事件")]
        [SerializeField] private GameEvent onLevelComplete;

        private static GameManager instance;
        public static GameManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindObjectOfType<GameManager>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("GameManager");
                        instance = go.AddComponent<GameManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
        }

        public GameData GameData => gameData;
        public GameConfig GameConfig => gameConfig;
        public LevelData CurrentLevelData => currentLevelData;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            InitializeGame();
        }

        /// <summary>
        /// 初始化游戏
        /// </summary>
        private void InitializeGame()
        {
            if (gameData != null)
            {
                gameData.Initialize();
            }

            if (gameConfig != null)
            {
                gameConfig.ApplySettings();
            }

            onGameStart?.Raise();
        }

        /// <summary>
        /// 设置当前关卡
        /// </summary>
        public void SetCurrentLevel(LevelData levelData)
        {
            currentLevelData = levelData;
        }

        /// <summary>
        /// 完成关卡
        /// </summary>
        public void CompleteLevel(int score)
        {
            if (currentLevelData != null)
            {
                if (currentLevelData.CheckCompletion(score))
                {
                    onLevelComplete?.Raise();
                    Debug.Log($"[GameManager] Level {currentLevelData.levelName} completed!");
                }
            }
        }

        /// <summary>
        /// 结束游戏
        /// </summary>
        public void EndGame()
        {
            onGameEnd?.Raise();
            Debug.Log("[GameManager] Game ended");
        }

        /// <summary>
        /// 暂停游戏
        /// </summary>
        public void PauseGame()
        {
            Time.timeScale = 0f;
        }

        /// <summary>
        /// 恢复游戏
        /// </summary>
        public void ResumeGame()
        {
            Time.timeScale = 1f;
        }
    }
}





