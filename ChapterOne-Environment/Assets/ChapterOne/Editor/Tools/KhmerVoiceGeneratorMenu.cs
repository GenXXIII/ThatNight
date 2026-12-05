using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// One-click Unity Editor menu to synthesize authentic 48 kHz Khmer character voices
    /// using the project's local open-source VoxCPM2 Khmer TTS kit (voxcpm2-khmer-tts-).
    /// Generated WAVs are saved into Assets/ChapterOne/Resources/Audio/Voices/ and auto-played in-game.
    /// </summary>
    public static class KhmerVoiceGeneratorMenu
    {
        static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        static string ScriptPath => Path.Combine(ProjectRoot, "Tools", "GenerateKhmerVoices.py");
        static string ManifestPath => Path.Combine(ProjectRoot, "Tools", "KhmerVoiceDialogue.json");

        [MenuItem("Tools/THAT NIGHT/Khmer Voices (VoxCPM2)/Generate Act V & VI Cinematic Voices", priority = 10)]
        public static void GenerateCinematicVoices() => LaunchGenerator("--scene Cinematic");

        [MenuItem("Tools/THAT NIGHT/Khmer Voices (VoxCPM2)/Generate Wake-Up & Morning Voices", priority = 11)]
        public static void GenerateMorningVoices() => LaunchGenerator("--scene WakeUp,PhoneCall,LivingRoom,DressingTable");

        [MenuItem("Tools/THAT NIGHT/Khmer Voices (VoxCPM2)/Generate ALL Opening Khmer Voices", priority = 12)]
        public static void GenerateAllVoices() => LaunchGenerator("--scene all");

        [MenuItem("Tools/THAT NIGHT/Khmer Voices (VoxCPM2)/Open Khmer Voice Script (JSON)", priority = 30)]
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
            UnityEngine.Debug.Log($"[KhmerVoices] Launched VoxCPM2 Khmer voice generator ({args}). Once finished, return to Unity so new WAVs import automatically.");
        }
    }
}
