using System.Collections.Generic;
using UnityEngine;
using GameStructureSO.Game.Escape.Data;
using GameStructureSO.Game.Escape.Events;

namespace GameStructureSO.Game.Escape.Services
{
    /// <summary>
    /// 根据攻击类型与角度分桶匹配视频素材。
    /// </summary>
    public static class VideoMatchService
    {
        public static VideoClipData Match(
            VideoLibraryData library,
            AttackType attackType,
            AttackAngleBucket angleBucket,
            out string matchLevel)
        {
            matchLevel = "none";
            if (library == null)
            {
                return null;
            }

            var level1 = Collect(library.clips, clip => clip.attackType == attackType && clip.angleBucket == angleBucket);
            if (level1.Count > 0)
            {
                matchLevel = "L1:type+bucket";
                return WeightedPick(level1);
            }

            var level2 = Collect(library.clips, clip => clip.attackType == attackType && IsAdjacentBucket(clip.angleBucket, angleBucket));
            if (level2.Count > 0)
            {
                matchLevel = "L2:type+adjacentBucket";
                return WeightedPick(level2);
            }

            var level3 = Collect(library.clips, clip => clip.angleBucket == angleBucket);
            if (level3.Count > 0)
            {
                matchLevel = "L3:anyType+bucket";
                return WeightedPick(level3);
            }

            if (library.fallbackClip != null && library.fallbackClip.clip != null)
            {
                matchLevel = "L4:fallback";
                return library.fallbackClip;
            }

            return null;
        }

        public static AttackAngleBucket ComputeAngleBucket(Vector3 dronePosition, Vector3 targetPosition, out float pitchDownAngle)
        {
            Vector3 direction = (targetPosition - dronePosition).normalized;
            if (direction.sqrMagnitude <= 0.0001f)
            {
                pitchDownAngle = 0f;
                return AttackAngleBucket.Low;
            }

            Vector3 horizontalDirection = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            if (horizontalDirection.sqrMagnitude <= 0.0001f)
            {
                pitchDownAngle = 90f;
                return AttackAngleBucket.TopDown;
            }

            pitchDownAngle = Vector3.Angle(horizontalDirection, direction);

            if (pitchDownAngle >= 75f) return AttackAngleBucket.TopDown;
            if (pitchDownAngle >= 45f) return AttackAngleBucket.High;
            if (pitchDownAngle >= 20f) return AttackAngleBucket.Mid;
            return AttackAngleBucket.Low;
        }

        private static List<VideoClipData> Collect(List<VideoClipData> source, System.Func<VideoClipData, bool> predicate)
        {
            var result = new List<VideoClipData>();
            if (source == null) return result;

            for (int i = 0; i < source.Count; i++)
            {
                var clip = source[i];
                if (clip == null || clip.clip == null) continue;
                if (predicate(clip))
                {
                    result.Add(clip);
                }
            }
            return result;
        }

        private static VideoClipData WeightedPick(List<VideoClipData> candidates)
        {
            int totalWeight = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                totalWeight += Mathf.Max(1, candidates[i].weight);
            }

            int roll = Random.Range(0, totalWeight);
            int cursor = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                cursor += Mathf.Max(1, candidates[i].weight);
                if (roll < cursor)
                {
                    return candidates[i];
                }
            }

            return candidates[candidates.Count - 1];
        }

        private static bool IsAdjacentBucket(AttackAngleBucket a, AttackAngleBucket b)
        {
            int distance = Mathf.Abs((int)a - (int)b);
            return distance <= 1;
        }
    }
}

