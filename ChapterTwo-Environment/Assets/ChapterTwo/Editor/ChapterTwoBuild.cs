using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ThatNight.ChapterTwo.Editor
{
    public static class ChapterTwoBuild
    {
        public const string OutputPath = "Builds/ChapterTwo/THAT NIGHT - Chapter 2.exe";

        [MenuItem("THAT NIGHT/Chapter 2/Build Chapter 2 Preview")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play mode before building Chapter 2.");

            if (!File.Exists(InvestigationSet.Path))
                throw new FileNotFoundException(InvestigationSet.Path);

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { InvestigationSet.Path },
                target = BuildTarget.StandaloneWindows64,
                locationPathName = OutputPath,
                options = BuildOptions.None
            });
            Debug.Log($"CHAPTER_TWO_BUILD {report.summary.result} scene={InvestigationSet.Path} bytes={report.summary.totalSize}");
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Chapter 2 build failed. See log for details.");
        }

    }
}
