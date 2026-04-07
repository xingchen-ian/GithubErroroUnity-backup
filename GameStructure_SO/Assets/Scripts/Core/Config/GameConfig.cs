using UnityEngine;

namespace GameStructureSO.Core.Config
{
    /// <summary>
    /// 游戏配置
    /// 存储游戏的全局配置设置
    /// </summary>
    [CreateAssetMenu(fileName = "New Game Config", menuName = "Game Structure SO/Config/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Header("Audio Settings")]
        [Tooltip("主音量")]
        [Range(0f, 1f)]
        public float masterVolume = 1f;

        [Tooltip("音乐音量")]
        [Range(0f, 1f)]
        public float musicVolume = 0.7f;

        [Tooltip("音效音量")]
        [Range(0f, 1f)]
        public float sfxVolume = 0.8f;

        [Header("Graphics Settings")]
        [Tooltip("目标分辨率宽度")]
        public int resolutionWidth = 1920;

        [Tooltip("目标分辨率高度")]
        public int resolutionHeight = 1080;

        [Tooltip("是否全屏")]
        public bool fullscreen = true;

        [Tooltip("垂直同步")]
        public bool vSync = true;

        [Header("Quality Settings")]
        [Tooltip("质量等级 (0=Low, 1=Medium, 2=High)")]
        [Range(0, 2)]
        public int qualityLevel = 2;

        /// <summary>
        /// 应用配置设置
        /// </summary>
        public virtual void ApplySettings()
        {
            // 应用音频设置
            AudioListener.volume = masterVolume;

            // 应用图形设置
            Screen.SetResolution(resolutionWidth, resolutionHeight, fullscreen);
            QualitySettings.SetQualityLevel(qualityLevel);
            QualitySettings.vSyncCount = vSync ? 1 : 0;

            Debug.Log($"[GameConfig] Settings applied: {resolutionWidth}x{resolutionHeight}, Fullscreen: {fullscreen}");
        }
    }
}





