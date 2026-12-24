using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WhisperingWilds.Editor.QA
{
    /// <summary>
    /// Ensures at most one shadow-casting directional light per production scene.
    /// HDRP fails cascade shadow atlasing when more than one directional light casts
    /// shadows at the same time. Keeps the strongest directional light as authored and
    /// demotes every additional directional to shadowless. Scenes with no change are
    /// not re-saved.
    /// </summary>
    public static class ProductionLightingFix
    {
        public static void FixDirectionalShadowCasting()
        {
            bool ok = true;
            try
            {
                foreach (var sceneAsset in EditorBuildSettings.scenes)
                {
                    if (!sceneAsset.enabled) continue;

                    Scene scene = EditorSceneManager.OpenScene(sceneAsset.path, OpenSceneMode.Single);
                    var directionals = scene.GetRootGameObjects()
                        .SelectMany(root => root.GetComponentsInChildren<Light>(true))
                        .Where(light => light.type == LightType.Directional)
                        .OrderByDescending(light => light.intensity)
                        .ToList();

                    bool changed = false;
                    for (int i = 1; i < directionals.Count; i++)
                    {
                        if (directionals[i].shadows != LightShadows.None)
                        {
                            directionals[i].shadows = LightShadows.None;
                            changed = true;
                        }
                    }

                    int kept = directionals.Count > 0 && directionals[0].shadows != LightShadows.None ? 1 : 0;
                    Debug.Log($"[ProdLightFix] {sceneAsset.path}: directional={directionals.Count} shadowCastingKept={kept} changed={changed}");

                    if (changed && !EditorSceneManager.SaveScene(scene))
                    {
                        Debug.LogError($"[ProdLightFix] Failed to save scene {sceneAsset.path}");
                        ok = false;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ProdLightFix] Fatal: {ex}");
                ok = false;
            }
            finally
            {
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(ok ? 0 : 1);
                }
            }
        }
    }
}
