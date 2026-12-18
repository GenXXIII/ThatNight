using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Unity Editor menu for the expressive Khmer voice model and basic synthetic previews.
    /// Generated WAVs are saved into Assets/ChapterOne/Resources/Audio/Voices/ and auto-played in-game.
    /// </summary>
    public static class KhmerVoiceGeneratorMenu
    {
        static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        static string ScriptPath => Path.Combine(ProjectRoot, "Tools", "GenerateKhmerVoices.py");
        static string ManifestPath => Path.Combine(ProjectRoot, "Tools", "KhmerVoiceDialogue.json");

        [MenuItem("Tools/THAT NIGHT/Khmer Voices/Generate Expressive Opening Voices (VoxCPM2)", priority = 10)]
        public static void GenerateCinematicVoices() => LaunchGenerator("--scene Cinematic --engine voxcpm2 --overwrite");

        [MenuItem("Tools/THAT NIGHT/Khmer Voices/Generate All Expressive Chapter 1 Voices (VoxCPM2)", priority = 11)]
        public static void GenerateAllVoices() => LaunchGenerator("--scene all --engine voxcpm2 --overwrite");

        [MenuItem("Tools/THAT NIGHT/Khmer Voices/Open Khmer Voice Script (JSON)", priority = 30)]
        public static void OpenVoiceManifest()
        {
            if (File.Exists(ManifestPath))
                Process.Start(new ProcessStartInfo { FileName = ManifestPath, UseShellExecute = true });
            else
                UnityEngine.Debug.LogError($"[KhmerVoices] Manifest not found: {ManifestPath}");
        }

        static void LaunchGenerator(string args)
        {
            if (!File.Exists(ScriptPath))
            {
                UnityEngine.Debug.LogError($"[KhmerVoices] Missing generator script: {ScriptPath}");
                return;
            }
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoExit -ExecutionPolicy Bypass -Command \"python '{ScriptPath}' {args}\"",
                WorkingDirectory = ProjectRoot,
                UseShellExecute = true
            };
            Process.Start(psi);
            UnityEngine.Debug.Log($"[KhmerVoices] Launched Khmer voice generator ({args}). Once finished, return to Unity so new WAVs import automatically.");
        }
    }
}
