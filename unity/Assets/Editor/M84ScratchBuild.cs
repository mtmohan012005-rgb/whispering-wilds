using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// M8.4 verification-only scratch build. Writes to an unprotected, newly created
/// folder and never mutates EditorBuildSettings or any protected M8 build.
/// </summary>
public static class M84ScratchBuild
{
    private static readonly string[] GameplayScenes =
    {
        "Assets/_Project/Scenes/00_Boot.unity",
        "Assets/_Project/Scenes/01_StateMap_TamilNadu.unity",
        "Assets/_Project/Scenes/02_Chennai_GeorgeTown.unity",
        "Assets/_Project/Scenes/03_Pichavaram_Wetlands.unity",
        "Assets/_Project/Scenes/04_Thanjavur_Delta.unity",
        "Assets/_Project/Scenes/05_Chettinad_Mansion.unity",
        "Assets/_Project/Scenes/06_Mamallapuram_Shore.unity",
        "Assets/_Project/Scenes/07_Nilgiris_Sanctuary.unity",
        "Assets/_Project/Scenes/08_Ancient_Temple_Ruins.unity",
        "Assets/_Project/Scenes/09_Madurai_Meenakshi.unity",
        "Assets/_Project/Scenes/10_Kanyakumari_Cape.unity",
        "Assets/_Project/Scenes/11_Agasthyamalai_Wilds.unity"
    };

    [MenuItem("Tools/Whispering Wilds/Build M8.4 Verification Scratch (Windows x64)")]
    public static void BuildFromCommandLine()
    {
        string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
        string overrideRoot = System.Environment.GetEnvironmentVariable("WW_M84_SCRATCH_BUILD_ROOT");
        string buildDir = string.IsNullOrEmpty(overrideRoot)
            ? Path.Combine(repoRoot, "Builds", "M8.4-Verification-Scratch")
            : Path.GetFullPath(overrideRoot);
        Directory.CreateDirectory(buildDir);
        string exePath = Path.Combine(buildDir, "TheWhisperingWilds_M84Scratch.exe");

        var options = new BuildPlayerOptions
        {
            scenes = GameplayScenes,
            locationPathName = exePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development | BuildOptions.AllowDebugging
        };

        Debug.Log("[M84ScratchBuild] Building verification scratch player to " + exePath);
        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        bool success = summary.result == BuildResult.Succeeded;
        if (success)
        {
            Debug.Log("[M84ScratchBuild] SUCCEEDED " + exePath + " size=" + summary.totalSize + " time=" + summary.totalTime.TotalSeconds.ToString("F1"));
        }
        else
        {
            Debug.LogError("[M84ScratchBuild] FAILED " + summary.result + " errors=" + summary.totalErrors);
        }

        if (Application.isBatchMode) EditorApplication.Exit(success ? 0 : 1);
    }
}
