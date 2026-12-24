#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ArcaneRushBuild
{
    public static void BuildWindows()
    {
        const string versionFile = "Assets/Resources/BuildVersion.txt";
        if (File.Exists(versionFile))
        {
            string buildVersion = File.ReadAllText(versionFile).Trim();
            if (buildVersion.StartsWith("prototype-"))
                PlayerSettings.bundleVersion = buildVersion;
        }

        Debug.Log("Building ARCANE RUSH version: " + PlayerSettings.bundleVersion);
        const string packagePath = "FireTornado.unitypackage";
        if (!File.Exists(packagePath)) throw new FileNotFoundException("FireTornado.unitypackage is missing.", packagePath);
        Debug.Log("Importing FireTornado.unitypackage...");
        AssetDatabase.ImportPackage(packagePath, false);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        PrototypeArenaBuilder.CreateArenaForBuild();
        MainMenuBuilder.CreateMenuForBuild();

        const string outputDirectory = "Build/Windows";
        Directory.CreateDirectory(outputDirectory);

        string[] scenes = { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/PrototypeArena.unity" };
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
