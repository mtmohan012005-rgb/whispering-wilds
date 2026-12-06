using UnityEditor;
using UnityEditor.Build.Reporting;

public static class BuildScript
{
    public static void BuildWindows64()
    {
        string[] scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
        string outputPath = "C:/Users/mohan/.gemini/antigravity/scratch/whispering-wilds/Builds/WhisperingWilds.exe";

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            UnityEngine.Debug.Log($"Build succeeded: {outputPath}");
        }
        else
        {
            UnityEngine.Debug.LogError($"Build failed: {summary.result}");
            foreach (var step in report.steps)
            {
                foreach (var msg in step.messages)
                {
                    if (msg.type == UnityEngine.LogType.Error)
                        UnityEngine.Debug.LogError(msg.content);
                }
            }
        }
    }
}