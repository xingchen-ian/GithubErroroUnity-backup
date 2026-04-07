using UnityEngine;
using UnityEditor;
using GameStructureSO.Core.Data;
using GameStructureSO.Core.Config;
using GameStructureSO.Core.Events;

namespace GameStructureSO.Editor
{
    /// <summary>
    /// ScriptableObject创建工具
    /// 提供快速创建各种ScriptableObject的菜单选项
    /// </summary>
    public static class ScriptableObjectCreator
    {
        private const string BASE_PATH = "Assets/ScriptableObjects";

        [MenuItem("Game Structure SO/Create/Data/Game Data", false, 1)]
        public static void CreateGameData()
        {
            CreateAsset<GameData>("GameData");
        }

        [MenuItem("Game Structure SO/Create/Data/Player Data", false, 2)]
        public static void CreatePlayerData()
        {
            CreateAsset<PlayerData>("PlayerData");
        }

        [MenuItem("Game Structure SO/Create/Data/Level Data", false, 3)]
        public static void CreateLevelData()
        {
            CreateAsset<LevelData>("LevelData");
        }

        [MenuItem("Game Structure SO/Create/Config/Game Config", false, 10)]
        public static void CreateGameConfig()
        {
            CreateAsset<GameConfig>("GameConfig");
        }

        [MenuItem("Game Structure SO/Create/Events/Game Event", false, 20)]
        public static void CreateGameEvent()
        {
            CreateAsset<GameEvent>("GameEvent");
        }

        /// <summary>
        /// 创建ScriptableObject资源的通用方法
        /// </summary>
        private static void CreateAsset<T>(string defaultName) where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();

            string path = AssetDatabase.GenerateUniqueAssetPath($"{BASE_PATH}/{defaultName}.asset");

            // 确保目录存在
            string directory = System.IO.Path.GetDirectoryName(path);
            if (!System.IO.Directory.Exists(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }

            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();

            EditorUtility.FocusProjectWindow();
            Selection.activeObject = asset;

            Debug.Log($"[ScriptableObjectCreator] Created {typeof(T).Name} at {path}");
        }
    }
}





