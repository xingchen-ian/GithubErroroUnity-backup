using System;
using System.Collections.Generic;
using GameStructureSO.Game.Escape.Data;
using GameStructureSO.Game.Escape.Events;

namespace GameStructureSO.Editor.Escape
{
    /// <summary>
    /// Parses video filenames into VideoClipData fields.
    /// Supported patterns:
    ///   Bomb_TopDown_01.mp4
    ///   Bomb_TopDown_Outside_01.mp4
    ///   Suicide_Mid_Front_Outside_01.mp4
    ///   Suicide_Mid_Inside_02_w3_srcBV1gt.mp4
    /// </summary>
    public static class VideoClipNameParser
    {
        private static readonly HashSet<string> Perspectives = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Outside", "Inside", "Open", "Cover"
        };

        private static readonly HashSet<string> ApproachDirections = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Unknown", "Front", "Left", "Right", "Rear"
        };

        public sealed class ParseResult
        {
            public bool success;
            public string error;
            public AttackType attackType;
            public AttackAngleBucket angleBucket;
            public AttackApproachDirection approachDirection = AttackApproachDirection.Unknown;
            public string perspective;
            public int index;
            public int weight = 1;
            public string sourceId;
            public List<string> tags = new List<string>();
        }

        public static ParseResult TryParse(string fileNameWithoutExtension)
        {
            var result = new ParseResult();
            if (string.IsNullOrWhiteSpace(fileNameWithoutExtension))
            {
                result.error = "Empty filename.";
                return result;
            }

            var tokens = fileNameWithoutExtension.Split('_');
            if (tokens.Length < 3)
            {
                result.error = "Expected at least AttackType_AngleBucket_Index.";
                return result;
            }

            if (!Enum.TryParse(tokens[0], true, out AttackType attackType))
            {
                result.error = $"Unknown attack type '{tokens[0]}'. Use Bomb or Suicide.";
                return result;
            }

            if (!Enum.TryParse(tokens[1], true, out AttackAngleBucket angleBucket))
            {
                result.error = $"Unknown angle bucket '{tokens[1]}'. Use Low, Mid, High, or TopDown.";
                return result;
            }

            result.attackType = attackType;
            result.angleBucket = angleBucket;

            int cursor = 2;
            if (cursor < tokens.Length && IsApproachDirection(tokens[cursor]))
            {
                result.approachDirection = NormalizeApproachDirection(tokens[cursor]);
                result.tags.Add($"approach:{result.approachDirection}");
                cursor++;
            }

            if (cursor < tokens.Length && IsPerspective(tokens[cursor]))
            {
                result.perspective = NormalizePerspective(tokens[cursor]);
                result.tags.Add(result.perspective);
                cursor++;
            }

            if (cursor >= tokens.Length || !TryParseIndex(tokens[cursor], out int index))
            {
                result.error = "Missing numeric index (e.g. 01).";
                return result;
            }

            result.index = index;
            cursor++;

            for (int i = cursor; i < tokens.Length; i++)
            {
                string token = tokens[i];
                if (TryParseWeight(token, out int weight))
                {
                    result.weight = weight;
                    continue;
                }

                if (TryParseSourceId(token, out string sourceId))
                {
                    result.sourceId = sourceId;
                    result.tags.Add($"src:{sourceId}");
                    continue;
                }

                result.error = $"Unexpected token '{token}'.";
                return result;
            }

            result.success = true;
            return result;
        }

        private static bool IsPerspective(string token)
        {
            return Perspectives.Contains(token);
        }

        private static bool IsApproachDirection(string token)
        {
            return ApproachDirections.Contains(token);
        }

        private static AttackApproachDirection NormalizeApproachDirection(string token)
        {
            return Enum.TryParse(token, true, out AttackApproachDirection direction)
                ? direction
                : AttackApproachDirection.Unknown;
        }

        private static string NormalizePerspective(string token)
        {
            if (string.Equals(token, "Outside", StringComparison.OrdinalIgnoreCase)) return "Outside";
            if (string.Equals(token, "Inside", StringComparison.OrdinalIgnoreCase)) return "Inside";
            if (string.Equals(token, "Open", StringComparison.OrdinalIgnoreCase)) return "Open";
            if (string.Equals(token, "Cover", StringComparison.OrdinalIgnoreCase)) return "Cover";
            return token;
        }

        private static bool TryParseIndex(string token, out int index)
        {
            index = 0;
            if (string.IsNullOrEmpty(token)) return false;
            if (!int.TryParse(token, out index)) return false;
            return index > 0;
        }

        private static bool TryParseWeight(string token, out int weight)
        {
            weight = 1;
            if (string.IsNullOrEmpty(token) || token.Length < 2) return false;
            if (!token.StartsWith("w", StringComparison.OrdinalIgnoreCase)) return false;
            return int.TryParse(token.Substring(1), out weight) && weight > 0;
        }

        private static bool TryParseSourceId(string token, out string sourceId)
        {
            sourceId = null;
            if (string.IsNullOrEmpty(token) || token.Length < 4) return false;
            if (!token.StartsWith("src", StringComparison.OrdinalIgnoreCase)) return false;
            sourceId = token.Substring(3);
            return !string.IsNullOrEmpty(sourceId);
        }
    }
}
