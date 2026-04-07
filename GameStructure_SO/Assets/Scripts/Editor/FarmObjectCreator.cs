using UnityEngine;
using UnityEditor;
using GameStructureSO.Game.Farm.Data;
using GameStructureSO.Game.Farm.Events;

namespace GameStructureSO.Editor
{
    /// <summary>
    /// 农场对象创建工具
    /// 提供快速创建农场相关ScriptableObject的菜单选项
    /// </summary>
    public static class FarmObjectCreator
    {
        private const string BASE_PATH = "Assets/ScriptableObjects/Farm";

        [MenuItem("Game Structure SO/Create/Farm/Plant Data", false, 30)]
        public static void CreatePlantData()
        {
            CreateAsset<PlantData>("PlantData");
        }

        [MenuItem("Game Structure SO/Create/Farm/Seed Data", false, 31)]
        public static void CreateSeedData()
        {
            CreateAsset<SeedData>("SeedData");
        }

        [MenuItem("Game Structure SO/Create/Farm/Plot Data", false, 32)]
        public static void CreatePlotData()
        {
            CreateAsset<PlotData>("PlotData");
        }

        [MenuItem("Game Structure SO/Create/Farm/Farm Data", false, 33)]
        public static void CreateFarmData()
        {
            CreateAsset<FarmData>("FarmData");
        }

        [MenuItem("Game Structure SO/Create/Farm/Events/Plant Event", false, 40)]
        public static void CreatePlantEvent()
        {
            CreateAsset<PlantEvent>("PlantEvent");
        }

        [MenuItem("Game Structure SO/Create/Farm/Events/Harvest Event", false, 41)]
        public static void CreateHarvestEvent()
        {
            CreateAsset<HarvestEvent>("HarvestEvent");
        }

        [MenuItem("Game Structure SO/Create/Farm/Events/Water Event", false, 42)]
        public static void CreateWaterEvent()
        {
            CreateAsset<WaterEvent>("WaterEvent");
        }

        [MenuItem("Game Structure SO/Create/Farm/Events/Coin Event", false, 43)]
        public static void CreateCoinEvent()
        {
            CreateAsset<CoinEvent>("CoinEvent");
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

            Debug.Log($"[FarmObjectCreator] Created {typeof(T).Name} at {path}");
        }
    }
}





