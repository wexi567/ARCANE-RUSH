#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ArcaneRushBuild
{
    public static void BuildWindows()
    {
        PrototypeArenaBuilder.CreateArenaForBuild();

        const string outputDirectory = "Build/Windows";
        Directory.CreateDirectory(outputDirectory);

        string[] scenes = { "Assets/Scenes/PrototypeArena.unity" };
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(outputDirectory, "ARCANE RUSH.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("ARCANE RUSH Windows build failed: " + report.summary.result);
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("ARCANE RUSH Windows build succeeded. Size: " + report.summary.totalSize + " bytes.");
    }
}
#endif
