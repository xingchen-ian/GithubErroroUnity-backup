using UnityEngine;
using UnityEngine.Video;
using GameStructureSO.Game.Escape.Events;

namespace GameStructureSO.Game.Escape.Data
{
    public enum AttackAngleBucket
    {
        Low,
        Mid,
        High,
        TopDown
    }

    public enum AttackApproachDirection
    {
        Unknown,
        Front,
        Left,
        Right,
        Rear
    }

    /// <summary>
    /// 单条视频素材的数据定义。
    /// </summary>
    [CreateAssetMenu(fileName = "New Video Clip Data", menuName = "Game Structure SO/Escape/Video Clip Data")]
    public class VideoClipData : ScriptableObject
    {
        [Header("Clip")]
        [Tooltip("要播放的视频素材")]
        public VideoClip clip;

        [Header("Matching")]
        [Tooltip("该素材主要对应的攻击类型")]
        public AttackType attackType = AttackType.Bomb;

        [Tooltip("该素材主要对应的攻击俯角分桶")]
        public AttackAngleBucket angleBucket = AttackAngleBucket.Mid;

        [Tooltip("自杀攻击相对士兵朝向的来向；投弹或无法判断时使用 Unknown")]
        public AttackApproachDirection approachDirection = AttackApproachDirection.Unknown;

        [Tooltip("同类素材中的随机权重，越大越容易被选中")]
        [Min(1)]
        public int weight = 1;

        [Tooltip("可选标签（天气、昼夜、地形等），用于后续扩展")]
        public string[] tags;
    }
}
