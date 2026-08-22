using System;
using System.Collections.Generic;
using System.IO;
using GameStructureSO.Game.Escape.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Video;

namespace GameStructureSO.Editor.Escape
{
    /// <summary>
    /// Scans Assets/Videos for named clips and generates VideoClipData + VideoLibraryData.
    /// All video scripts and tools live under Assets/Videos for migration to DroneEscape.
    /// </summary>
    public class VideoLibrarySyncWindow : EditorWindow
    {
        private const string DefaultVideosFolder = "Assets/Videos";
        private const string DefaultClipDataFolder = "Assets/Videos/ClipData";
        private const string DefaultLibraryPath = "Assets/Videos/ClipData/VideoLibrary.asset";

        private static readonly string[] VideoExtensions = { ".mp4", ".mov", ".webm", ".avi", ".m4v" };

        private static readonly HashSet<string> SkippedScanFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ClipData", "Editor", "Runtime", "Tools"
        };

        [SerializeField] private string videosFolder = DefaultVideosFolder;
        [SerializeField] private string clipDataFolder = DefaultClipDataFolder;
        [SerializeField] private string libraryAssetPath = DefaultLibraryPath;
        [SerializeField] private bool includeFallbackFolder = true;
        [SerializeField] private bool pruneMissingClips = true;

        private Vector2 scroll;
        private readonly List<string> logLines = new List<string>();

        [MenuItem("Game Structure SO/Escape/Sync Video Library...", false, 80)]
        public static void ShowWindow()
        {
            var window = GetWindow<VideoLibrarySyncWindow>("Video Library Sync");
            window.minSize = new Vector2(520f, 420f);
        }

        [MenuItem("Game Structure SO/Escape/Sync Video Library Now", false, 81)]
        public static void SyncNowFromMenu()
        {
            var window = CreateInstance<VideoLibrarySyncWindow>();
            window.videosFolder = DefaultVideosFolder;
            window.clipDataFolder = DefaultClipDataFolder;
            window.libraryAssetPath = DefaultLibraryPath;
            window.RunSync();
            DestroyImmediate(window);
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Video Library Sync", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Filename format:\n" +
                "  Bomb_TopDown_01.mp4\n" +
                "  Bomb_TopDown_Outside_01.mp4\n" +
                "  Suicide_Mid_Front_Outside_01.mp4\n" +
                "  Suicide_Mid_Inside_02_w3_srcBV1gt.mp4\n\n" +
                "Scans Clips/ and skips Editor, Runtime, Tools, ClipData, and '_' folders except _Fallback.",
                MessageType.Info);

            videosFolder = EditorGUILayout.TextField("Videos Folder", videosFolder);
            clipDataFolder = EditorGUILayout.TextField("ClipData Folder", clipDataFolder);
            libraryAssetPath = EditorGUILayout.TextField("Library Asset", libraryAssetPath);
            includeFallbackFolder = EditorGUILayout.Toggle("Use _Fallback Folder", includeFallbackFolder);
            pruneMissingClips = EditorGUILayout.Toggle("Remove Missing From Library", pruneMissingClips);

            EditorGUILayout.Space();
            if (GUILayout.Button("Scan && Generate", GUILayout.Height(32f)))
            {
                RunSync();
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Log", EditorStyles.boldLabel);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            for (int i = 0; i < logLines.Count; i++)
            {
                EditorGUILayout.LabelField(logLines[i], EditorStyles.wordWrappedLabel);
            }
            EditorGUILayout.EndScrollView();
        }

        private void RunSync()
        {
            logLines.Clear();
            string videosPath = NormalizeAssetPath(videosFolder);
            string clipDataPath = NormalizeAssetPath(clipDataFolder);
            string libraryPath = NormalizeAssetPath(libraryAssetPath);

            if (!AssetDatabase.IsValidFolder(videosPath))
            {
                LogError($"Videos folder not found: {videosPath}");
                return;
            }

            EnsureFolder(clipDataPath);
            EnsureFolder(Path.GetDirectoryName(libraryPath)?.Replace("\\", "/"));

            var videoPaths = CollectVideoPaths(videosPath, includeFallbackFolder);
            Log($"Found {videoPaths.Count} video file(s) under {videosPath}.");

            var generatedClips = new List<VideoClipData>();
            VideoClipData fallbackClip = null;
            int created = 0;
            int updated = 0;
            int skipped = 0;

            AssetDatabase.StartAssetEditing();
            try
            {
                for (int i = 0; i < videoPaths.Count; i++)
                {
                    string videoAssetPath = videoPaths[i];
                    string fileName = Path.GetFileNameWithoutExtension(videoAssetPath);
                    bool isFallbackCandidate = IsFallbackPath(videoAssetPath, videosPath);

                    var parse = VideoClipNameParser.TryParse(fileName);
                    if (!parse.success)
                    {
                        skipped++;
                        LogWarning($"Skip '{fileName}': {parse.error}");
                        continue;
                    }

                    var videoClip = AssetDatabase.LoadAssetAtPath<VideoClip>(videoAssetPath);
                    if (videoClip == null)
                    {
                        skipped++;
                        LogWarning($"Skip '{fileName}': VideoClip import not ready.");
                        continue;
                    }

                    string clipAssetPath = $"{clipDataPath}/{fileName}.asset";
                    var clipData = AssetDatabase.LoadAssetAtPath<VideoClipData>(clipAssetPath);
                    bool isNew = clipData == null;
                    if (isNew)
                    {
                        clipData = ScriptableObject.CreateInstance<VideoClipData>();
                        AssetDatabase.CreateAsset(clipData, clipAssetPath);
                        created++;
                    }
                    else
                    {
                        updated++;
                    }

                    clipData.clip = videoClip;
                    clipData.attackType = parse.attackType;
                    clipData.angleBucket = parse.angleBucket;
                    clipData.approachDirection = parse.approachDirection;
                    clipData.weight = parse.weight;
                    clipData.tags = parse.tags.ToArray();
                    clipData.name = fileName;
                    EditorUtility.SetDirty(clipData);
                    generatedClips.Add(clipData);

                    if (includeFallbackFolder && isFallbackCandidate)
                    {
                        fallbackClip = clipData;
                    }

                    Log($"OK  {fileName} -> {parse.attackType}/{parse.angleBucket}/{parse.approachDirection}, weight={parse.weight}");
                }

                if (fallbackClip == null && generatedClips.Count > 0)
                {
                    fallbackClip = FindDefaultFallback(generatedClips);
                    if (fallbackClip != null)
                    {
                        Log($"Fallback auto-picked: {fallbackClip.name}");
                    }
                }

                var library = AssetDatabase.LoadAssetAtPath<VideoLibraryData>(libraryPath);
                if (library == null)
                {
                    library = ScriptableObject.CreateInstance<VideoLibraryData>();
                    AssetDatabase.CreateAsset(library, libraryPath);
                    Log($"Created library at {libraryPath}");
                }

                library.clips = new List<VideoClipData>(generatedClips);
                library.fallbackClip = fallbackClip;
                EditorUtility.SetDirty(library);

                if (pruneMissingClips)
                {
                    CleanupOrphanClipData(clipDataPath, generatedClips);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            Log($"Done. created={created}, updated={updated}, skipped={skipped}, library clips={generatedClips.Count}.");
            if (skipped > 0)
            {
                Log("Rename cut clips to Bomb_/Suicide_ format, then sync again.");
            }
        }

        private static List<string> CollectVideoPaths(string videosPath, bool includeFallbackFolder)
        {
            var results = new List<string>();
            CollectVideoPathsRecursive(videosPath, videosPath, results, includeFallbackFolder);
            results.Sort(StringComparer.OrdinalIgnoreCase);
            return results;
        }

        private static void CollectVideoPathsRecursive(string root, string current, List<string> results, bool includeFallbackFolder)
        {
            string[] files = Directory.GetFiles(current);
            for (int i = 0; i < files.Length; i++)
            {
                string assetPath = ToAssetPath(files[i]);
                if (assetPath == null) continue;
                if (IsVideoAsset(assetPath))
                {
                    results.Add(assetPath);
                }
            }

            string[] dirs = Directory.GetDirectories(current);
            for (int i = 0; i < dirs.Length; i++)
            {
                string dirName = Path.GetFileName(dirs[i]);
                if (SkippedScanFolders.Contains(dirName)) continue;
                if (dirName.Equals("_Fallback", StringComparison.OrdinalIgnoreCase) && !includeFallbackFolder) continue;
                if (dirName.StartsWith("_", StringComparison.Ordinal))
                {
                    if (!dirName.Equals("_Fallback", StringComparison.OrdinalIgnoreCase)) continue;
                }

                CollectVideoPathsRecursive(root, dirs[i], results, includeFallbackFolder);
            }
        }

        private static bool IsFallbackPath(string videoAssetPath, string videosRoot)
        {
            string relative = videoAssetPath.Substring(videosRoot.Length).TrimStart('/');
            return relative.StartsWith("_Fallback/", StringComparison.OrdinalIgnoreCase);
        }

        private static VideoClipData FindDefaultFallback(List<VideoClipData> clips)
        {
            for (int i = 0; i < clips.Count; i++)
            {
                if (clips[i] != null && clips[i].name.Contains("Bomb_Mid", StringComparison.OrdinalIgnoreCase))
                {
                    return clips[i];
                }
            }

            return clips.Count > 0 ? clips[0] : null;
        }

        private static void CleanupOrphanClipData(string clipDataPath, List<VideoClipData> activeClips)
        {
            if (!AssetDatabase.IsValidFolder(clipDataPath)) return;

            var activePaths = new HashSet<string>();
            for (int i = 0; i < activeClips.Count; i++)
            {
                if (activeClips[i] == null) continue;
                string path = AssetDatabase.GetAssetPath(activeClips[i]);
                if (!string.IsNullOrEmpty(path))
                {
                    activePaths.Add(path);
                }
            }

            string[] clipAssets = Directory.GetFiles(clipDataPath, "*.asset", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < clipAssets.Length; i++)
            {
                string assetPath = ToAssetPath(clipAssets[i]);
                if (assetPath == null || activePaths.Contains(assetPath)) continue;
                AssetDatabase.DeleteAsset(assetPath);
            }
        }

        private static bool IsVideoAsset(string assetPath)
        {
            string ext = Path.GetExtension(assetPath);
            for (int i = 0; i < VideoExtensions.Length; i++)
            {
                if (ext.Equals(VideoExtensions[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string ToAssetPath(string absolutePath)
        {
            absolutePath = absolutePath.Replace("\\", "/");
            string dataPath = Application.dataPath.Replace("\\", "/");
            if (!absolutePath.StartsWith(dataPath, StringComparison.OrdinalIgnoreCase)) return null;
            return "Assets" + absolutePath.Substring(dataPath.Length);
        }

        private static string NormalizeAssetPath(string path)
        {
            return path.Replace("\\", "/").TrimEnd('/');
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            assetFolderPath = NormalizeAssetPath(assetFolderPath);
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;

            string parent = Path.GetDirectoryName(assetFolderPath)?.Replace("\\", "/");
            string folderName = Path.GetFileName(assetFolderPath);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(folderName)) return;
            if (!AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, folderName);
        }

        private void Log(string message)
        {
            logLines.Add(message);
            Debug.Log($"[VideoLibrarySync] {message}");
        }

        private void LogWarning(string message)
        {
            logLines.Add(message);
            Debug.LogWarning($"[VideoLibrarySync] {message}");
        }

        private void LogError(string message)
        {
            logLines.Add(message);
            Debug.LogError($"[VideoLibrarySync] {message}");
        }
    }
}
