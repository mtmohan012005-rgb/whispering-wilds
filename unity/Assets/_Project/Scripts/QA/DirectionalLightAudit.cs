using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WhisperingWilds.QA
{
    /// <summary>
    /// QA-only diagnostic (activated by the -wwLightAudit command-line flag): periodically
    /// logs every enabled directional Light with its owning scene, shadow mode and
    /// intensity, so multi-sun shadow-atlasing failures can be traced to real objects.
    /// Never changes lighting state.
    /// </summary>
    public sealed class DirectionalLightAudit : MonoBehaviour
    {
        private const string Flag = "-wwLightAudit";
        private float nextLog;
        private static readonly Dictionary<Light, string> LastSeen = new Dictionary<Light, string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            foreach (string arg in System.Environment.GetCommandLineArgs())
            {
                if (!string.Equals(arg, Flag, System.StringComparison.OrdinalIgnoreCase)) continue;
                var host = new GameObject("~DirectionalLightAudit");
                DontDestroyOnLoad(host);
                host.hideFlags = HideFlags.DontSave;
                host.AddComponent<DirectionalLightAudit>();
                return;
            }
        }

        private void Update()
        {
            if (Time.unscaledTime < nextLog) return;
            nextLog = Time.unscaledTime + 5f;

            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            var sb = new StringBuilder();
            int casting = 0;
            int enabledDirectional = 0;
            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                Scene loaded = SceneManager.GetSceneAt(s);
                sb.Append(" [scene ").Append(s).Append("=").Append(loaded.name).Append(loaded.isLoaded ? "" : "(not loaded)").Append("]");
            }
            foreach (Light light in lights)
            {
                if (light == null || light.type != LightType.Directional || !light.enabled) continue;
                enabledDirectional++;
                if (light.shadows != LightShadows.None) casting++;
                string scene = light.gameObject.scene.IsValid() ? light.gameObject.scene.name : "<no-scene>";
                var scriptNames = new StringBuilder();
                foreach (MonoBehaviour mb in light.GetComponents<MonoBehaviour>())
                {
                    if (mb != null) scriptNames.Append(mb.GetType().Name).Append(',');
                }
                sb.Append(" | ").Append(light.name)
                  .Append(" scene=").Append(scene)
                  .Append(" parent=").Append(light.transform.parent != null ? light.transform.parent.name : "<root>")
                  .Append(" scripts=").Append(scriptNames.Length > 0 ? scriptNames.ToString() : "none")
                  .Append(" shadows=").Append(light.shadows)
                  .Append(" intensity=").Append(light.intensity.ToString("R"))
                  .Append(" activeInHierarchy=").Append(light.gameObject.activeInHierarchy);
            }
            if (enabledDirectional >= 1)
            {
                Debug.Log("[LightAudit] t=" + Time.unscaledTime.ToString("F0") + " directional=" + enabledDirectional +
                          " shadowCasting=" + casting + sb);
            }
        }
    }
}
