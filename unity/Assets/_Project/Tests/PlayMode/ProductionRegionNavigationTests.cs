using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WhisperingWilds.Tests.PlayMode
{
    /// <summary>
    /// Runtime NavMesh verification for production region scenes. Loads each scene
    /// additively in play mode (so NavMeshSceneLink.Awake registers whatever data the
    /// scene actually references), then proves navigation works: triangulated NavMesh
    /// exists, a point near authored content can be sampled onto it, and a real path
    /// between two sampled points completes. A static asset scan cannot prove this.
    /// </summary>
    public sealed class ProductionRegionNavigationTests
    {
        private static readonly string[] RegionsUnderTest =
        {
            "02_Chennai_GeorgeTown",        // control: known-good baked NavMesh
            "08_Ancient_Temple_Ruins",
            "09_Madurai_Meenakshi",
            "10_Kanyakumari_Cape",
            "11_Agasthyamalai_Wilds"
        };

        [UnityTest]
        public IEnumerator ProductionRegions_HaveUsableRuntimeNavMesh()
        {
            var failures = new List<string>();
            foreach (string sceneName in RegionsUnderTest)
            {
                AsyncOperation load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
                Assert.IsNotNull(load, "[NavVerify] Could not start additive load for " + sceneName);
                while (!load.isDone) yield return null;
                // Let Awake/Start run so any NavMeshData registration happens first.
                yield return null;
                yield return null;

                NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
                int vertices = triangulation.vertices != null ? triangulation.vertices.Length : 0;

                Scene scene = SceneManager.GetSceneByName(sceneName);
                bool sampled = TrySampleNearSceneContent(scene, out Vector3 source);
                bool pathComplete = false;
                string pathDetail = "n/a";
                if (sampled && TryFindDestination(source, out Vector3 destination))
                {
                    var path = new NavMeshPath();
                    bool calculated = NavMesh.CalculatePath(source, destination, NavMesh.AllAreas, path);
                    pathComplete = calculated && path.status == NavMeshPathStatus.PathComplete;
                    pathDetail = "dst=" + destination.ToString("F1") + " status=" + path.status + " corners=" + (path.corners != null ? path.corners.Length : 0);
                }
                else if (sampled)
                {
                    pathDetail = "no reachable second point";
                }

                Debug.Log($"[NavVerify] scene={sceneName} loaded={scene.isLoaded} navMeshVertices={vertices} sampled={sampled} source={source.ToString("F1")} pathComplete={pathComplete} {pathDetail}");

                if (vertices == 0 || !sampled || !pathComplete)
                {
                    failures.Add($"{sceneName}: vertices={vertices} sampled={sampled} pathComplete={pathComplete} {pathDetail}");
                }

                AsyncOperation unload = SceneManager.UnloadSceneAsync(sceneName);
                while (unload != null && !unload.isDone) yield return null;
                yield return null;
            }

            Assert.IsEmpty(failures, "[NavVerify] Runtime NavMesh verification failed for: " + string.Join(" | ", failures));
        }

        private static bool TrySampleNearSceneContent(Scene scene, out Vector3 point)
        {
            point = default;
            if (!scene.IsValid() || !scene.isLoaded) return false;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root == null) continue;
                if (NavMesh.SamplePosition(root.transform.position, out NavMeshHit hit, 8f, NavMesh.AllAreas))
                {
                    point = hit.position;
                    return true;
                }
            }
            return false;
        }

        private static bool TryFindDestination(Vector3 source, out Vector3 destination)
        {
            destination = default;
            Vector3[] offsets =
            {
                new Vector3(8f, 0f, 0f), new Vector3(-8f, 0f, 0f),
                new Vector3(0f, 0f, 8f), new Vector3(0f, 0f, -8f),
                new Vector3(6f, 0f, 6f), new Vector3(-6f, 0f, 6f),
                new Vector3(6f, 0f, -6f), new Vector3(-6f, 0f, -6f)
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                if (!NavMesh.SamplePosition(source + offsets[i], out NavMeshHit hit, 6f, NavMesh.AllAreas)) continue;
                if ((hit.position - source).sqrMagnitude < 4f) continue;
                destination = hit.position;
                return true;
            }
            return false;
        }
    }
}
