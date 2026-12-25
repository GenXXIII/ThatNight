using System;
using System.IO;
using ThatNight.ChapterOne.Cinematic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Processes Tools/editor-request.txt commands inside the open Unity Editor (supporting Tools/Build.ps1,
    /// batch rebuilds, and automated Play-Mode Wedding Cinematic visual review frame captures).
    /// </summary>
    [InitializeOnLoad]
    public static class EditorAutomationBridge
    {
        static readonly string ProjectRoot = Path.GetDirectoryName(Application.dataPath);
        static readonly string RequestPath = Path.Combine(ProjectRoot, "Tools", "editor-request.txt");
        static readonly string ResultPath  = Path.Combine(ProjectRoot, "Logs", "editor-result.txt");

        const string PrefActiveCmd = "ThatNight.AutoBridge.ActiveCmd";
        const string PrefCaptureStarted = "ThatNight.AutoBridge.CaptureStarted";

        static double lastPollTime;

        static EditorAutomationBridge()
        {
            EditorApplication.update += OnEditorUpdate;
            Application.logMessageReceived += OnLogMessage;
        }

        static void OnLogMessage(string condition, string stackTrace, LogType type)
        {
            string active = SessionState.GetString(PrefActiveCmd, "");
            if (!active.StartsWith("capture", StringComparison.OrdinalIgnoreCase) && !active.StartsWith("remake_capture", StringComparison.OrdinalIgnoreCase))
                return;

            if (condition != null && (condition.Contains("WEDDING_CINEMATIC_CAPTURE_COMPLETE") || condition.Contains("REMAKE_OPENING_CAPTURE_COMPLETE")))
            {
                SessionState.SetString(PrefActiveCmd, "capture_stopping");
                EditorApplication.isPlaying = false;
            }
            else if (type == LogType.Exception)
            {
                WriteResult("ERROR exception: " + condition);
                SessionState.SetString(PrefActiveCmd, "");
                if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            }
        }

        static void OnEditorUpdate()
        {
            string active = SessionState.GetString(PrefActiveCmd, "");
            if (active == "capture_stopping")
            {
                if (!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    SessionState.SetString(PrefActiveCmd, "");
                    SessionState.SetBool(PrefCaptureStarted, false);
                    WriteResult("OK capture");
                }
                return;
            }

            if (active.StartsWith("capture", StringComparison.OrdinalIgnoreCase))
            {
                if (EditorApplication.isPlaying && !SessionState.GetBool(PrefCaptureStarted, false))
                {
                    var dir = UnityEngine.Object.FindFirstObjectByType<ChapterOneDirector>();
                    if (dir != null)
                    {
                        SessionState.SetBool(PrefCaptureStarted, true);
                        OpeningStartAct startAct = OpeningStartAct.AllActs;
                        string[] parts = active.Split(':');
                        if (parts.Length > 1 && Enum.TryParse(parts[1], true, out OpeningStartAct parsed))
                            startAct = parsed;
                        dir.RunWeddingCinematicVisualReviewCapture(null, startAct);
                    }
                }
                return;
            }

            if (EditorApplication.timeSinceStartup - lastPollTime < 0.5)
                return;
            lastPollTime = EditorApplication.timeSinceStartup;

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;
            if (!File.Exists(RequestPath))
                return;

            string cmd;
            try
            {
                cmd = File.ReadAllText(RequestPath).Trim();
                File.Delete(RequestPath);
            }
            catch (Exception)
            {
                return;
            }

            try
            {
                if (string.Equals(cmd, "build", StringComparison.OrdinalIgnoreCase))
                {
                    EnvironmentBuild.Build();
                    WriteResult("OK build");
                }
                else if (string.Equals(cmd, "rebuild_batches", StringComparison.OrdinalIgnoreCase))
                {
                    string summary = SpatialRenderBatcher.Rebuild();
                    SpatialRenderBatcher.CleanUpUnusedBatchAssets();
                    var scene = SceneManager.GetActiveScene();
                    if (scene.IsValid() && scene.isLoaded)
                    {
                        EditorSceneManager.MarkSceneDirty(scene);
                        EditorSceneManager.SaveScene(scene);
                    }
                    WriteResult("OK rebuild_batches " + summary);
                }
                else if (cmd.StartsWith("capture", StringComparison.OrdinalIgnoreCase) || cmd.StartsWith("remake_capture", StringComparison.OrdinalIgnoreCase))
                {
                    SessionState.SetString(PrefActiveCmd, cmd);
                    SessionState.SetBool(PrefCaptureStarted, false);
                    if (!EditorApplication.isPlaying)
                        EditorApplication.isPlaying = true;
                }
                else if (string.Equals(cmd, "refresh", StringComparison.OrdinalIgnoreCase))
                {
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                    WriteResult("OK refresh");
                }
                else if (string.Equals(cmd, "sync_ch2_scene", StringComparison.OrdinalIgnoreCase))
                {
                    bool ok = EditorApplication.ExecuteMenuItem("THAT NIGHT/Chapter 2/Sync Scene To Match Game");
                    WriteResult(ok ? "OK sync_ch2_scene" : "ERROR sync_ch2_scene menu failed");
                }
                else if (string.Equals(cmd, "capture_env_verify", StringComparison.OrdinalIgnoreCase))
                {
                    bool ok = EditorApplication.ExecuteMenuItem("THAT NIGHT/Chapter 2/Capture Environment Verification Shots");
                    WriteResult(ok ? "OK capture_env_verify" : "ERROR capture_env_verify menu failed");
                }
                else
                {
                    WriteResult("ERROR unknown command: " + cmd);
                }
            }
            catch (Exception ex)
            {
                SessionState.SetString(PrefActiveCmd, "");
                WriteResult("ERROR " + ex.Message);
            }
        }

        static void WriteResult(string text)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
                File.WriteAllText(ResultPath, text);
            }
            catch (Exception) { }
        }
    }
}
