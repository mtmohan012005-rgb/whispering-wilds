using UnityEditor;
using UnityEngine;
using WhisperingWilds.Editor;

namespace WhisperingWilds.Editor.QA
{
    /// <summary>
    /// Batch entry point that rebakes ONLY the production regions whose scenes lack a
    /// correct NavMeshData reference (08-11). Uses the project's own
    /// EcologyNavMeshBaker.BakeScene workflow; scenes 02-07 are never touched.
    /// </summary>
    public static class ProductionNavMeshRebake
    {
        private static readonly string[] ScenePaths =
        {
            "Assets/_Project/Scenes/08_Ancient_Temple_Ruins.unity",
            "Assets/_Project/Scenes/09_Madurai_Meenakshi.unity",
            "Assets/_Project/Scenes/10_Kanyakumari_Cape.unity",
            "Assets/_Project/Scenes/11_Agasthyamalai_Wilds.unity"
        };

        public static void RebakeMissingRegionNavMeshes()
        {
            bool allOk = true;
            foreach (string scenePath in ScenePaths)
            {
                bool ok = EcologyNavMeshBaker.BakeScene(scenePath);
                Debug.Log($"[NavRebake] {scenePath} => {(ok ? "OK" : "FAILED")}");
                allOk &= ok;
            }
            if (Application.isBatchMode) EditorApplication.Exit(allOk ? 0 : 1);
        }
    }
}
