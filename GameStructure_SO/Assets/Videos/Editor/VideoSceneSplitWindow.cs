using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace GameStructureSO.Editor.Escape
{
  /// <summary>
  /// Split compilation videos into pending segments and manage manifest tagging.
  /// Python tools live under Assets/Videos/Tools.
  /// </summary>
  public class VideoSceneSplitWindow : EditorWindow
  {
    private const string DefaultSource = "Assets/Videos/_Source/Bilibili_DroneWar_72_UnityReady";
    private const string DefaultPending = "Assets/Videos/_Cuts/Pending";
    private const string DefaultOutput = "Assets/Videos/Clips";
    private const string DefaultManifest = "Assets/Videos/_Cuts/manifest.csv";
    private const string SplitScript = "Assets/Videos/Tools/split_drone_videos.py";
    private const string ApplyScript = "Assets/Videos/Tools/apply_video_manifest.py";
    private const string RebuildScript = "Assets/Videos/Tools/rebuild_manifest_from_pending.py";

    private string sourceFolder = DefaultSource;
    private string pendingFolder = DefaultPending;
    private string outputFolder = DefaultOutput;
    private string manifestPath = DefaultManifest;
    private float sceneThreshold = 0.30f;
    private float minGap = 2.0f;
    private float minSegment = 2.5f;
    private float maxSegment = 75.0f;
    private int limitVideos;
    private Vector2 scroll;
    private string log = string.Empty;

    [MenuItem("Game Structure SO/Escape/Video Scene Split && Tag...", false, 82)]
    public static void ShowWindow()
    {
      var window = GetWindow<VideoSceneSplitWindow>("Video Scene Split");
      window.minSize = new Vector2(560f, 520f);
    }

    private void OnGUI()
    {
      EditorGUILayout.LabelField("Drone Video Split && Tag", EditorStyles.boldLabel);
      EditorGUILayout.HelpBox(
        "Step 1: Auto-split compilations at scene cuts into PENDING_*.mp4\n" +
        "Step 2: Edit manifest.csv (attack_type, angle_bucket, perspective)\n" +
        "Step 3: Apply manifest to rename clips into Clips/\n" +
        "Step 4: Sync Video Library (ClipData + VideoLibrary.asset)\n\n" +
        "AttackType: Bomb | Suicide\n" +
        "AngleBucket: Low | Mid | High | TopDown\n" +
        "Perspective: Outside | Inside (optional)\n\n" +
        "Angle/perspective cannot be inferred reliably from pixels — please review in manifest.",
        MessageType.Info);

      sourceFolder = EditorGUILayout.TextField("Source Folder", sourceFolder);
      pendingFolder = EditorGUILayout.TextField("Pending Folder", pendingFolder);
      outputFolder = EditorGUILayout.TextField("Final Output Folder", outputFolder);
      manifestPath = EditorGUILayout.TextField("Manifest CSV", manifestPath);

      EditorGUILayout.Space();
      EditorGUILayout.LabelField("Split Settings", EditorStyles.boldLabel);
      sceneThreshold = EditorGUILayout.Slider("Scene Threshold", sceneThreshold, 0.15f, 0.45f);
      minGap = EditorGUILayout.Slider("Min Gap (sec)", minGap, 0.5f, 5f);
      minSegment = EditorGUILayout.Slider("Min Segment (sec)", minSegment, 1f, 10f);
      maxSegment = EditorGUILayout.Slider("Max Segment (sec)", maxSegment, 20f, 120f);
      limitVideos = EditorGUILayout.IntField("Limit Source Videos (0=all)", limitVideos);

      EditorGUILayout.Space();
      using (new EditorGUILayout.HorizontalScope())
      {
        if (GUILayout.Button("1. Split Source Videos", GUILayout.Height(30f)))
        {
          RunSplit();
        }

        if (GUILayout.Button("Open Manifest", GUILayout.Height(30f)))
        {
          OpenManifest();
        }

        if (GUILayout.Button("2. Apply Manifest Rename", GUILayout.Height(30f)))
        {
          RunApplyManifest(dryRun: false);
        }
      }

      if (GUILayout.Button("Dry Run Apply (preview only)"))
      {
        RunApplyManifest(dryRun: true);
      }

      if (GUILayout.Button("Rebuild Manifest From Pending"))
      {
        RunRebuildManifest();
      }

      if (GUILayout.Button("3. Sync Video Library"))
      {
        VideoLibrarySyncWindow.ShowWindow();
      }

      if (GUILayout.Button("Open Manual Cut Annotator (browser)"))
      {
        VideoManualCutWindow.ShowWindow();
      }

      EditorGUILayout.Space();
      EditorGUILayout.LabelField("Log", EditorStyles.boldLabel);
      scroll = EditorGUILayout.BeginScrollView(scroll);
      EditorGUILayout.TextArea(log, GUILayout.ExpandHeight(true));
      EditorGUILayout.EndScrollView();
    }

    private void RunSplit()
    {
      string projectRoot = Directory.GetParent(Application.dataPath).FullName;
      string scriptPath = Path.Combine(projectRoot, SplitScript);
      string inputPath = Path.Combine(projectRoot, sourceFolder);
      string outputPath = Path.Combine(projectRoot, pendingFolder);
      string manifestFull = Path.Combine(projectRoot, manifestPath);

      if (!File.Exists(scriptPath))
      {
        AppendLog($"Script not found: {scriptPath}");
        return;
      }

      if (!Directory.Exists(inputPath))
      {
        AppendLog($"Source folder not found: {inputPath}");
        return;
      }

      var args = new StringBuilder();
      args.Append($"\"{scriptPath}\" ");
      args.Append($"--input \"{inputPath}\" ");
      args.Append($"--output \"{outputPath}\" ");
      args.Append($"--manifest \"{manifestFull}\" ");
      args.Append($"--threshold {sceneThreshold.ToString(System.Globalization.CultureInfo.InvariantCulture)} ");
      args.Append($"--min-gap {minGap.ToString(System.Globalization.CultureInfo.InvariantCulture)} ");
      args.Append($"--min-segment {minSegment.ToString(System.Globalization.CultureInfo.InvariantCulture)} ");
      args.Append($"--max-segment {maxSegment.ToString(System.Globalization.CultureInfo.InvariantCulture)} ");
      if (limitVideos > 0)
      {
        args.Append($"--limit {limitVideos} ");
      }

      RunPython(args.ToString(), "Split");
      AssetDatabase.Refresh();
    }

    private void RunApplyManifest(bool dryRun)
    {
      string projectRoot = Directory.GetParent(Application.dataPath).FullName;
      string scriptPath = Path.Combine(projectRoot, ApplyScript);
      string manifestFull = Path.Combine(projectRoot, manifestPath);
      string pendingFull = Path.Combine(projectRoot, pendingFolder);
      string outputFull = Path.Combine(projectRoot, outputFolder);

      if (!File.Exists(scriptPath))
      {
        AppendLog($"Script not found: {scriptPath}");
        return;
      }

      var args = new StringBuilder();
      args.Append($"\"{scriptPath}\" ");
      args.Append($"--manifest \"{manifestFull}\" ");
      args.Append($"--pending \"{pendingFull}\" ");
      args.Append($"--output \"{outputFull}\" ");
      if (dryRun) args.Append("--dry-run ");

      RunPython(args.ToString(), dryRun ? "Apply (dry run)" : "Apply");
      AssetDatabase.Refresh();
    }

    private void OpenManifest()
    {
      string projectRoot = Directory.GetParent(Application.dataPath).FullName;
      string manifestFull = Path.Combine(projectRoot, manifestPath);
      if (!File.Exists(manifestFull))
      {
        AppendLog($"Manifest not found yet: {manifestFull}");
        return;
      }

      EditorUtility.RevealInFinder(manifestFull);
    }

    private void RunRebuildManifest()
    {
      string projectRoot = Directory.GetParent(Application.dataPath).FullName;
      string scriptPath = Path.Combine(projectRoot, RebuildScript);
      string pendingFull = Path.Combine(projectRoot, pendingFolder);
      string manifestFull = Path.Combine(projectRoot, manifestPath);

      if (!File.Exists(scriptPath))
      {
        AppendLog($"Script not found: {scriptPath}");
        return;
      }

      var args = $"\"{scriptPath}\" --pending \"{pendingFull}\" --manifest \"{manifestFull}\"";
      RunPython(args, "Rebuild manifest");
    }

    private void RunPython(string arguments, string label)
    {
      AppendLog($"--- {label} ---");

      var startInfo = new ProcessStartInfo
      {
        FileName = "/usr/bin/python3",
        Arguments = arguments,
        WorkingDirectory = Directory.GetParent(Application.dataPath).FullName,
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        CreateNoWindow = true,
      };

      try
      {
        using var process = Process.Start(startInfo);
        if (process == null)
        {
          AppendLog("Failed to start python3.");
          return;
        }

        string stdout = process.StandardOutput.ReadToEnd();
        string stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        if (!string.IsNullOrWhiteSpace(stdout)) AppendLog(stdout.TrimEnd());
        if (!string.IsNullOrWhiteSpace(stderr)) AppendLog(stderr.TrimEnd());
        AppendLog($"Exit code: {process.ExitCode}");
      }
      catch (Exception ex)
      {
        AppendLog(ex.Message);
      }
    }

    private void AppendLog(string message)
    {
      log += message + "\n";
      Repaint();
      UnityEngine.Debug.Log($"[VideoSceneSplit] {message}");
    }
  }
}
