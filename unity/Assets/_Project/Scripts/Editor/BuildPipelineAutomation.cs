using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using WhisperingWilds.Editor;

namespace WhisperingWilds.Editor
{
    /// <summary>
    /// Authoritative production and QA build automation for The Whispering Wilds.
    /// Strictly separates production retail builds (gameplay scenes only) from QA benchmark builds.
    /// Generates verified build reports conforming to production acceptance criteria.
    /// </summary>
    public static class BuildPipelineAutomation
    {
        public static readonly string[] ProductionGameplayScenes = new string[]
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

        public static readonly string[] BenchmarkScenes = new string[]
        {
            "Assets/_Project/Scenes/WW_Benchmark_Chennai.unity",
            "Assets/_Project/Scenes/WW_Benchmark_Pichavaram.unity",
            "Assets/_Project/Scenes/WW_Benchmark_Delta.unity",
            "Assets/_Project/Scenes/WW_Benchmark_Nilgiris.unity"
        };

        // QA override: allows a local test run to emit build artifacts outside the repository.
        // Returns null when the environment variable is absent, preserving default behaviour.
        private static string ResolveBuildRoot()
        {
            string overrideDir = Environment.GetEnvironmentVariable("WW_QA_BUILD_ROOT");
            return string.IsNullOrEmpty(overrideDir) ? "Build/Windows" : overrideDir;
        }

        [MenuItem("Tools/Whispering Wilds/Build Production Windows x64 (Retail)")]
        public static bool BuildProductionWindows()
        {
            string buildDir = ResolveBuildRoot();
            string exePath = Path.Combine(buildDir, "TheWhisperingWilds.exe");
            if (!Directory.Exists(buildDir)) Directory.CreateDirectory(buildDir);

            bool skipRegen = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WW_SKIP_SCENE_REGEN")) ||
                             !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WW_PRESERVE_EXISTING_SCENES"));

            if (!skipRegen)
            {
                // Re-generate authoritative 00_Boot.unity and regional scenes with living ecology
            BuildBootScene.CreateBootScene();
            AssembleWhisperingWilds.BuildPlayableChennaiScene();

            // The scene assembler only places the two prototype NPCs (Murugan and Velu). The district
            // population -- four main characters plus ten scheduled residents -- has to be rebuilt
            // every time the scene is regenerated, otherwise a build silently ships an empty street
            // with only the prototypes in it.
            BuildChennaiPopulation.Build();

            AssembleAllRegions.BuildAllScenes();
            GenerateTempleScene.Generate();



                // Wire Carnatic swaras, wildlife calls, and NPC voice hooks
                ProductionAssetPatchTools.WireSwarasWildlifeAndNpcVoice();

    
    
                EcologyNavMeshBaker.BakeAllRegions();

            }

            // Register only gameplay scenes in build settings
            EditorBuildSettingsScene[] buildScenes = new EditorBuildSettingsScene[ProductionGameplayScenes.Length];
            for (int i = 0; i < ProductionGameplayScenes.Length; i++)
            {
                buildScenes[i] = new EditorBuildSettingsScene(ProductionGameplayScenes[i], true);
            }
            EditorBuildSettings.scenes = buildScenes;

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = ProductionGameplayScenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.CompressWithLz4HC | BuildOptions.DetailedBuildReport
            };

            Debug.Log($"<color=#00D2FF><b>[BuildPipeline]</b></color> Starting PRODUCTION Windows x64 build with {ProductionGameplayScenes.Length} gameplay scenes...");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            bool success = summary.result == BuildResult.Succeeded;
            if (success)
            {
                Debug.Log($"<color=#00FF88><b>[BuildPipeline]</b></color> PRODUCTION BUILD SUCCEEDED! Path: {exePath} Size: {summary.totalSize / (1024 * 1024)} MB in {summary.totalTime.TotalSeconds:F1}s.");
                WriteBuildReportJson("PRODUCTION_BUILD", summary, exePath, ProductionGameplayScenes);
            }
            else
            {
                Debug.LogError($"<color=#FF3333><b>[BuildPipeline]</b></color> PRODUCTION BUILD FAILED with {summary.totalErrors} errors!");
            }
            return success;
        }

        /// <summary>
        /// Batch-mode entry point for CI and shell chains:
        ///   Unity.exe -batchmode -quit -nographics -projectPath unity ^
        ///            -executeMethod WhisperingWilds.Editor.BuildPipelineAutomation.BuildProductionWindowsFromCommandLine
        ///
        /// BuildProductionWindows is a bool-returning method intended for the menu, which is exactly
        /// the problem: -executeMethod ignores the return value, so a failed build would look
        /// successful to the caller and the step would pass on a player that was never produced.
        /// Exiting non-zero here is what makes the failure visible to the shell.
        /// </summary>
        public static void BuildProductionWindowsFromCommandLine()
        {
            bool success = BuildProductionWindows();
            if (Application.isBatchMode) EditorApplication.Exit(success ? 0 : 1);
        }

        /// <summary>
        /// Batch-mode entry point that regenerates every gameplay scene with the current authored
        /// characters (boot, playable Chennai + district population, all regional + benchmark scenes)
        /// and bakes static NavMesh — the exact production pipeline pre-step, without building a
        /// player. QA benchmark builds consume scene files from disk and do not regenerate them, so
        /// this must run before a character-integration QA build.
        /// </summary>
        public static void RegenerateAllScenesFromCommandLine()
        {
            BuildBootScene.CreateBootScene();
            AssembleWhisperingWilds.BuildPlayableChennaiScene();
            BuildChennaiPopulation.Build();
            AssembleAllRegions.BuildAllScenes();
            GenerateTempleScene.Generate();
                // Wire Carnatic swaras, wildlife calls, and NPC voice hooks
                ProductionAssetPatchTools.WireSwarasWildlifeAndNpcVoice();

    
    
                EcologyNavMeshBaker.BakeAllRegions();
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        /// <summary>
        /// Batch-mode entry point for CI and shell chains around the QA Development build
        /// (includes the four WW_Benchmark_* scenes). Exits non-zero on failure.
        /// </summary>
        public static void BuildQABenchmarkWindowsFromCommandLine()
        {
            bool success = BuildQABenchmarkWindows();
            if (Application.isBatchMode) EditorApplication.Exit(success ? 0 : 1);
        }

        [MenuItem("Tools/Whispering Wilds/Build QA Benchmark Windows x64")]
        public static bool BuildQABenchmarkWindows()
        {
            string buildDir = "Build/Windows_QA";
            string exePath = Path.Combine(buildDir, "TheWhisperingWilds_QA.exe");
            if (!Directory.Exists(buildDir)) Directory.CreateDirectory(buildDir);

            string[] allScenes = new string[ProductionGameplayScenes.Length + BenchmarkScenes.Length];
            ProductionGameplayScenes.CopyTo(allScenes, 0);
            BenchmarkScenes.CopyTo(allScenes, ProductionGameplayScenes.Length);

            EditorBuildSettingsScene[] buildScenes = new EditorBuildSettingsScene[allScenes.Length];
            for (int i = 0; i < allScenes.Length; i++)
            {
                buildScenes[i] = new EditorBuildSettingsScene(allScenes[i], true);
            }
            EditorBuildSettings.scenes = buildScenes;

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = allScenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development | BuildOptions.AllowDebugging
            };

            Debug.Log($"<color=#00D2FF><b>[BuildPipeline]</b></color> Starting QA BENCHMARK Windows x64 build with {allScenes.Length} scenes...");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            bool success = summary.result == BuildResult.Succeeded;
            if (success)
            {
                Debug.Log($"<color=#00FF88><b>[BuildPipeline]</b></color> QA BENCHMARK BUILD SUCCEEDED! Path: {exePath} Size: {summary.totalSize / (1024 * 1024)} MB in {summary.totalTime.TotalSeconds:F1}s.");
                WriteBuildReportJson("QA_BENCHMARK_BUILD", summary, exePath, allScenes);
            }
            else
            {
                Debug.LogError($"<color=#FF3333><b>[BuildPipeline]</b></color> QA BENCHMARK BUILD FAILED with {summary.totalErrors} errors!");
            }
            return success;
        }

        private static void WriteBuildReportJson(string buildType, BuildSummary summary, string exePath, string[] scenes)
        {
            try
            {
                string headSha = WhisperingWilds.Editor.QA.GitShaResolver.ResolveGitSha();
                string json = "{\n" +
                    $"  \"buildType\": \"{buildType}\",\n" +
                    $"  \"result\": \"{summary.result}\",\n" +
                    $"  \"executablePath\": \"{exePath.Replace('\\', '/')}\",\n" +
                    $"  \"totalSizeBytes\": {summary.totalSize},\n" +
                    $"  \"totalSizeMB\": {summary.totalSize / (1024 * 1024)},\n" +
                    $"  \"durationSeconds\": {summary.totalTime.TotalSeconds:F2},\n" +
                    $"  \"unityVersion\": \"{Application.unityVersion}\",\n" +
                    $"  \"builtCommit\": \"{headSha}\",\n" +
                    $"  \"targetPlatform\": \"StandaloneWindows64\",\n" +
                    $"  \"sceneCount\": {scenes.Length},\n" +
                    $"  \"timestamp\": \"{DateTime.UtcNow:o}\"\n" +
                    "}";

                File.WriteAllText(Path.Combine(Path.GetDirectoryName(exePath) ?? ".", "BUILD_REPORT.json"), json);

                if (!string.IsNullOrEmpty(headSha))
                {
                    string repoRoot = WhisperingWilds.Editor.QA.GitShaResolver.ResolveRepositoryRoot();
                    string qaReportsDir = Path.Combine(repoRoot, "artifacts", "unity-visual-qa", headSha, "reports");
                    if (Directory.Exists(qaReportsDir))
                    {
                        File.WriteAllText(Path.Combine(qaReportsDir, "BUILD_REPORT.json"), json);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[BuildPipeline] Could not write BUILD_REPORT.json: {ex.Message}");
            }
        }

    }
}
