using System.Collections.Generic;
using UnityEngine;

namespace GameStructureSO.Game.Escape.Data
{
    /// <summary>
    /// 视频素材库定义。
    /// </summary>
    [CreateAssetMenu(fileName = "New Video Library Data", menuName = "Game Structure SO/Escape/Video Library Data")]
    public class VideoLibraryData : ScriptableObject
    {
        [Header("Library")]
        [Tooltip("全局回退素材，当匹配失败时播放")]
        public VideoClipData fallbackClip;

        [Tooltip("所有可匹配素材")]
        public List<VideoClipData> clips = new List<VideoClipData>();
    }
}

