using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameStructureSO.Utilities
{
    /// <summary>
    /// 场景加载工具
    /// 提供场景加载的便捷方法
    /// </summary>
    public static class SceneLoader
    {
        /// <summary>
        /// 加载场景（通过场景名称）
        /// </summary>
        public static void LoadScene(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                SceneManager.LoadScene(sceneName);
            }
            else
            {
                Debug.LogError($"[SceneLoader] Scene '{sceneName}' not found in build settings!");
            }
        }

        /// <summary>
        /// 加载场景（通过场景索引）
        /// </summary>
        public static void LoadScene(int sceneIndex)
        {
            if (sceneIndex >= 0 && sceneIndex < SceneManager.sceneCountInBuildSettings)
            {
                SceneManager.LoadScene(sceneIndex);
            }
            else
            {
                Debug.LogError($"[SceneLoader] Scene index '{sceneIndex}' is out of range! (0-{SceneManager.sceneCountInBuildSettings - 1})");
            }
        }

        /// <summary>
        /// 异步加载场景
        /// </summary>
        public static AsyncOperation LoadSceneAsync(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                return SceneManager.LoadSceneAsync(sceneName);
            }
            else
            {
                Debug.LogError($"[SceneLoader] Scene '{sceneName}' not found in build settings!");
                return null;
            }
        }

        /// <summary>
        /// 重新加载当前场景
        /// </summary>
        public static void ReloadCurrentScene()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}

