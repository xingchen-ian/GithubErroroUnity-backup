using UnityEngine;
using UnityEditor;
using GameStructureSO.Game.Escape.Data;
using GameStructureSO.Game.Escape.Events;

namespace GameStructureSO.Editor
{
    /// <summary>
    /// 逃脱游戏对象创建工具
    /// 提供快速创建逃脱游戏相关ScriptableObject的菜单选项
    /// </summary>
    public static class EscapeObjectCreator
    {
        private const string BASE_PATH = "Assets/ScriptableObjects/Escape";

        [MenuItem("Game Structure SO/Create/Escape/Soldier Data", false, 50)]
        public static void CreateSoldierData()
        {
            CreateAsset<SoldierData>("SoldierData");
        }

        [MenuItem("Game Structure SO/Create/Escape/Drone Data", false, 51)]
        public static void CreateDroneData()
        {
            CreateAsset<DroneData>("DroneData");
        }

        [MenuItem("Game Structure SO/Create/Escape/Cover Data", false, 52)]
        public static void CreateCoverData()
        {
            CreateAsset<CoverData>("CoverData");
        }

        [MenuItem("Game Structure SO/Create/Escape/Escape Game Data", false, 53)]
        public static void CreateEscapeGameData()
        {
            CreateAsset<EscapeGameData>("EscapeGameData");
        }

        [MenuItem("Game Structure SO/Create/Escape/Events/Detection Event", false, 60)]
        public static void CreateDetectionEvent()
        {
            CreateAsset<DetectionEvent>("DetectionEvent");
        }

        [MenuItem("Game Structure SO/Create/Escape/Events/Attack Event", false, 61)]
        public static void CreateAttackEvent()
        {
            CreateAsset<AttackEvent>("AttackEvent");
        }

        [MenuItem("Game Structure SO/Create/Escape/Events/Damage Event", false, 62)]
        public static void CreateDamageEvent()
        {
            CreateAsset<DamageEvent>("DamageEvent");
        }

        [MenuItem("Game Structure SO/Create/Escape/Events/Enter Cover Event", false, 63)]
        public static void CreateEnterCoverEvent()
        {
            CreateAsset<EnterCoverEvent>("EnterCoverEvent");
        }

        [MenuItem("Game Structure SO/Create/Escape/Events/Exit Cover Event", false, 64)]
        public static void CreateExitCoverEvent()
        {
            CreateAsset<ExitCoverEvent>("ExitCoverEvent");
        }

        [MenuItem("Game Structure SO/Create/Escape/Events/Escape Success Event", false, 65)]
        public static void CreateEscapeSuccessEvent()
        {
            CreateAsset<EscapeSuccessEvent>("EscapeSuccessEvent");
        }

        [MenuItem("Game Structure SO/Create/Escape/Events/Game Over Event", false, 66)]
        public static void CreateGameOverEvent()
        {
            CreateAsset<GameOverEvent>("GameOverEvent");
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

            Debug.Log($"[EscapeObjectCreator] Created {typeof(T).Name} at {path}");
        }
    }
}





