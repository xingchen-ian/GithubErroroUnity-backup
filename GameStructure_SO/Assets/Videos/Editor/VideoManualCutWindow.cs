using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Threading;
using UnityEditor;
using UnityEngine;

namespace GameStructureSO.Editor.Escape
{
  /// <summary>
  /// Launches the browser-based manual cut annotator (mark in/out, export via ffmpeg).
  /// </summary>
  public class VideoManualCutWindow : EditorWindow
  {
    private const string ServerScript = "Assets/Videos/Tools/manual_cut/manual_cut_server.py";
    private const string DefaultPort = "8765";

    private string port = DefaultPort;
    private string log = string.Empty;

    [MenuItem("Game Structure SO/Escape/Manual Video Cut Annotator...", false, 83)]
    public static void ShowWindow()
    {
      var window = GetWindow<VideoManualCutWindow>("Manual Video Cut");
      window.minSize = new Vector2(420f, 220f);
    }

    private void OnGUI()
    {
      EditorGUILayout.LabelField("Manual Video Cut Annotator", EditorStyles.boldLabel);
      EditorGUILayout.HelpBox(
        "在浏览器里标注入点/出点，保存后一键导出到 Assets/Videos/Clips（含攻击类型/角度/视角命名）。\n" +
        "标注文件：Assets/Videos/_Cuts/manual/*.json\n" +
        "Manifest：manifest_manual.csv（与自动切割分开）\n\n" +
        "快捷键：I/O 入出点 · Enter 添加 · S 保存 · E 导出",
        MessageType.Info);

      port = EditorGUILayout.TextField("Port", port);

      using (new EditorGUILayout.HorizontalScope())
      {
        if (GUILayout.Button("Start Server && Open Browser", GUILayout.Height(32f)))
        {
          StartServer(openBrowser: true);
        }

        if (GUILayout.Button("Open Browser Only", GUILayout.Height(32f)))
        {
          Application.OpenURL($"http://127.0.0.1:{port}/");
        }
      }

      if (GUILayout.Button("Export All Saved Annotations (CLI)"))
      {
        RunCutScript("--all");
      }

      EditorGUILayout.Space();
      EditorGUILayout.LabelField("Log", EditorStyles.boldLabel);
      EditorGUILayout.TextArea(log, GUILayout.ExpandHeight(true));
    }

    private void StartServer(bool openBrowser)
    {
      string projectRoot = Directory.GetParent(Application.dataPath).FullName;
      string scriptPath = Path.Combine(projectRoot, ServerScript);
      if (!File.Exists(scriptPath))
      {
        AppendLog($"Script not found: {scriptPath}");
        return;
      }

      if (IsServerRunning(port))
      {
        AppendLog($"Stopping existing server on port {port} (reload latest export scripts)...");
        StopServerOnPort(port);
        Thread.Sleep(400);
      }

      var startInfo = new ProcessStartInfo
      {
        FileName = "/usr/bin/python3",
        Arguments = $"\"{scriptPath}\" --project-root \"{projectRoot}\" --port {port} --no-browser",
        WorkingDirectory = projectRoot,
        UseShellExecute = false,
        CreateNoWindow = true,
      };
      startInfo.Environment["PATH"] = "/opt/homebrew/bin:/usr/local/bin:/usr/bin:/bin:" +
        (Environment.GetEnvironmentVariable("PATH") ?? string.Empty);

      try
      {
        if (Process.Start(startInfo) == null)
        {
          AppendLog("Failed to start python3.");
          return;
        }

        if (WaitForServer(port, timeoutMs: 5000))
        {
          AppendLog($"Server ready: http://127.0.0.1:{port}/");
          if (openBrowser)
          {
            Application.OpenURL($"http://127.0.0.1:{port}/");
          }
        }
        else
        {
          AppendLog($"Server did not respond on port {port} within 5s.");
          AppendLog("Try running in Terminal:");
          AppendLog($"  cd \"{projectRoot}\"");
          AppendLog($"  python3 \"{scriptPath}\" --project-root . --port {port}");
        }
      }
      catch (Exception ex)
      {
        AppendLog(ex.Message);
      }
    }

    private static void StopServerOnPort(string portText)
    {
      if (!int.TryParse(portText, out _))
      {
        return;
      }

      try
      {
        var startInfo = new ProcessStartInfo
        {
          FileName = "/bin/sh",
          Arguments = $"-c \"lsof -ti :{portText} | xargs kill -9 2>/dev/null || true\"",
          UseShellExecute = false,
          CreateNoWindow = true,
        };
        using var process = Process.Start(startInfo);
        process?.WaitForExit(3000);
      }
      catch (Exception ex)
      {
        UnityEngine.Debug.LogWarning($"[VideoManualCut] Failed to stop server on port {portText}: {ex.Message}");
      }
    }

    private static bool IsServerRunning(string portText)
    {
      return WaitForServer(portText, timeoutMs: 300, intervalMs: 100);
    }

    private static bool WaitForServer(string portText, int timeoutMs, int intervalMs = 200)
    {
      if (!int.TryParse(portText, out int port)) return false;
      string url = $"http://127.0.0.1:{port}/";
      var deadline = Environment.TickCount + timeoutMs;
      while (Environment.TickCount < deadline)
      {
        try
        {
          var request = (HttpWebRequest)WebRequest.Create(url);
          request.Method = "GET";
          request.Timeout = 500;
          using var response = (HttpWebResponse)request.GetResponse();
          if ((int)response.StatusCode >= 200 && (int)response.StatusCode < 500)
          {
            return true;
          }
        }
        catch
        {
          Thread.Sleep(intervalMs);
        }
      }

      return false;
    }

    private void RunCutScript(string extraArgs)
    {
      string projectRoot = Directory.GetParent(Application.dataPath).FullName;
      string scriptPath = Path.Combine(projectRoot, "Assets/Videos/Tools/manual_cut/cut_from_markers.py");
      if (!File.Exists(scriptPath))
      {
        AppendLog($"Script not found: {scriptPath}");
        return;
      }

      var startInfo = new ProcessStartInfo
      {
        FileName = "/usr/bin/python3",
        Arguments = $"\"{scriptPath}\" --project-root \"{projectRoot}\" {extraArgs}",
        WorkingDirectory = projectRoot,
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
        AssetDatabase.Refresh();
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
      UnityEngine.Debug.Log($"[VideoManualCut] {message}");
    }
  }
}
