using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WhisperingWilds.Editor
{
    /// <summary>
    /// Editor utility to normalize Settings UI row layout in 00_Boot.
    /// Safe and repeatable: locates the actual SettingsMenuUI/SettingsPanel (including inactive objects),
    /// applies layout fixes only to rows that exist, and reports diagnostics instead of failing silently.
    /// </summary>
    public static class FixSettingsUILayout
    {
        private const string BootScenePath = "Assets/_Project/Scenes/00_Boot.unity";
        private const string MenuPath = "WhisperingWilds/Fix Settings UI Layout";

        [MenuItem(MenuPath)]
        public static void FixBootSettingsLayout()
        {
            bool sceneWasLoaded = IsSceneLoaded(BootScenePath);
            Scene scene = default;
            bool openedByUtility = false;

            try
            {
                scene = GetLoadedScene(BootScenePath);
                if (!scene.IsValid() || !scene.isLoaded)
                {
                    if (!System.IO.File.Exists(BootScenePath))
                    {
                        Debug.LogError($"[FixSettingsUILayout] Boot scene not found at '{BootScenePath}'. Open the correct boot scene or regenerate it via Tools/Whispering Wilds/Build Boot Scene.");
                        return;
                    }

                    scene = EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Single);
                    openedByUtility = !sceneWasLoaded;
                }

                if (!scene.IsValid() || !scene.isLoaded)
                {
                    Debug.LogError($"[FixSettingsUILayout] Failed to open/load boot scene '{BootScenePath}'.");
                    return;
                }

                GameObject panel = FindSettingsPanel(scene, out string findDiagnostics);
                if (panel == null)
                {
                    Debug.LogError(
                        "[FixSettingsUILayout] Settings panel not found. " +
                        "Expected a GameObject with WhisperingWilds.UI.SettingsMenuUI (preferred) or named 'SettingsPanel' in the boot scene hierarchy. " +
                        "This can happen if 00_Boot has not been generated yet, is out of sync, or uses a different hierarchy. " +
                        "Open/regenerate 00_Boot with Tools/Whispering Wilds/Build Boot Scene and re-run. " +
                        findDiagnostics);
                    return;
                }

                Debug.Log($"[FixSettingsUILayout] Found settings panel '{GetHierarchyPath(panel.transform)}' (activeSelf={panel.activeSelf}, activeInHierarchy={panel.activeInHierarchy}) in scene '{scene.path}'. Applying layout fixes to existing rows only.");

                int fixedRows = 0;
                int missingRows = 0;

                // Display page rows
                fixedRows += FixStepperRow(panel.transform, "Page_Display/Row_UiScale", "UI Scale") ? 1 : 0;
                missingRows += RowExists(panel.transform, "Page_Display/Row_UiScale") ? 0 : 1;
                fixedRows += FixToggleRow(panel.transform, "Page_Display/Row_Fullscreen", "Window Mode") ? 1 : 0;
                fixedRows += FixStepperRow(panel.transform, "Page_Display/Row_Resolution", "Resolution") ? 1 : 0;
                fixedRows += FixToggleRow(panel.transform, "Page_Display/Row_VSync", "VSync") ? 1 : 0;
                fixedRows += FixStepperRow(panel.transform, "Page_Display/Row_FrameLimit", "Frame Rate Limit") ? 1 : 0;

                // Graphics page: the quality value ("Low", "Medium", ...) must never clip.
                fixedRows += FixStepperRow(panel.transform, "Page_Quality/Row_Quality", "Graphics Quality") ? 1 : 0;

                // Audio (Row_MasterVol may be absent by design in newer layouts; handled as optional/missing-safe)
                fixedRows += FixStepperRow(panel.transform, "Page_Audio/Row_MasterVol", "Master Volume") ? 1 : 0;
                fixedRows += FixStepperRow(panel.transform, "Page_Audio/Row_MusicVol", "Background Music") ? 1 : 0;
                fixedRows += FixStepperRow(panel.transform, "Page_Audio/Row_AmbienceVol", "Environment & Nature Sounds") ? 1 : 0;
                fixedRows += FixStepperRow(panel.transform, "Page_Audio/Row_SfxVol", "Sound Effects") ? 1 : 0;
                fixedRows += FixStepperRow(panel.transform, "Page_Audio/Row_DialogueVol", "Character Dialogue & Voice") ? 1 : 0;
                fixedRows += FixStepperRow(panel.transform, "Page_Audio/Row_CinematicVol", "Cinematic & Intro Audio") ? 1 : 0;
                fixedRows += FixStepperRow(panel.transform, "Page_Audio/Row_UiVol", "UI Sounds") ? 1 : 0;

                // Controls
                fixedRows += FixStepperRow(panel.transform, "Page_Controls/Row_MouseSens", "Mouse Sensitivity") ? 1 : 0;
                fixedRows += FixToggleRow(panel.transform, "Page_Controls/Row_InvertY", "Invert Y") ? 1 : 0;
                fixedRows += FixToggleRow(panel.transform, "Page_Controls/Row_InvertX", "Invert X") ? 1 : 0;
                fixedRows += FixValueOnlyRow(panel.transform, "Page_Controls/Row_CameraSmooth", "Camera Smoothing") ? 1 : 0;
                fixedRows += FixToggleRow(panel.transform, "Page_Controls/Row_SprintMode", "Sprint Mode") ? 1 : 0;
                fixedRows += FixToggleRow(panel.transform, "Page_Controls/Row_CrouchMode", "Crouch Mode") ? 1 : 0;

                // Accessibility
                fixedRows += FixToggleRow(panel.transform, "Page_Accessibility/Row_Subtitles", "Subtitles") ? 1 : 0;
                fixedRows += FixToggleRow(panel.transform, "Page_Accessibility/Row_SubtitleBg", "Subtitle Background") ? 1 : 0;
                fixedRows += FixToggleRow(panel.transform, "Page_Accessibility/Row_SubtitleSize", "Subtitle Size", "Cycle") ? 1 : 0;
                fixedRows += FixToggleRow(panel.transform, "Page_Accessibility/Row_ScreenShake", "Screen Shake") ? 1 : 0;
                fixedRows += FixToggleRow(panel.transform, "Page_Accessibility/Row_MotionBlur", "Motion Blur") ? 1 : 0;
                fixedRows += FixToggleRow(panel.transform, "Page_Accessibility/Row_Colorblind", "Colorblind Mode", "Cycle") ? 1 : 0;

                // Ensure pages/titles are reasonably placed
                NudgeTitle(panel.transform, "Page_Display/Title", 0.84f);
                NudgeTitle(panel.transform, "Page_Audio/Title", 0.84f);
                NudgeTitle(panel.transform, "Page_Controls/Title", 0.84f);
                NudgeTitle(panel.transform, "Page_Accessibility/Title", 0.84f);
                NudgeTitle(panel.transform, "Page_Language/Title", 0.84f);
                NudgeTitle(panel.transform, "Page_Quality/Title", 0.84f);

                if (scene.isLoaded)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    bool saved = EditorSceneManager.SaveScene(scene);
                    if (!saved)
                    {
                        Debug.LogWarning($"[FixSettingsUILayout] Layout fixes applied but scene save returned false for '{scene.path}'.");
                    }
                }

                Debug.Log($"[FixSettingsUILayout] Completed. Panel='{panel.name}', fixedRows={fixedRows}, scene='{scene.path}'. Missing/optional rows are skipped with warnings only.");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[FixSettingsUILayout] Failed safely: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private static void NudgeTitle(Transform root, string path, float y)
        {
            var t = root.Find(path) as RectTransform;
            if (t == null) return;
            t.anchorMin = new Vector2(0.5f, y);
            t.anchorMax = new Vector2(0.5f, y);
            t.anchoredPosition = Vector2.zero;
        }

        private static float GetRowY(string path)
        {
            switch (path)
            {
                // Display
                case "Page_Display/Row_UiScale": return 0.66f;
                case "Page_Display/Row_Fullscreen": return 0.58f;
                case "Page_Display/Row_Resolution": return 0.50f;
                case "Page_Display/Row_VSync": return 0.42f;
                case "Page_Display/Row_FrameLimit": return 0.34f;
                // Graphics
                case "Page_Quality/Row_Quality": return 0.55f;
                // Audio
                case "Page_Audio/Row_MasterVol": return 0.76f;
                case "Page_Audio/Row_MusicVol": return 0.72f;
                case "Page_Audio/Row_AmbienceVol": return 0.62f;
                case "Page_Audio/Row_SfxVol": return 0.52f;
                case "Page_Audio/Row_DialogueVol": return 0.42f;
                case "Page_Audio/Row_CinematicVol": return 0.32f;
                case "Page_Audio/Row_UiVol": return 0.22f;
                // Controls
                case "Page_Controls/Row_MouseSens": return 0.72f;
                case "Page_Controls/Row_InvertY": return 0.62f;
                case "Page_Controls/Row_InvertX": return 0.52f;
                case "Page_Controls/Row_CameraSmooth": return 0.42f;
                case "Page_Controls/Row_SprintMode": return 0.32f;
                case "Page_Controls/Row_CrouchMode": return 0.22f;
                // Accessibility
                case "Page_Accessibility/Row_Subtitles": return 0.72f;
                case "Page_Accessibility/Row_SubtitleBg": return 0.62f;
                case "Page_Accessibility/Row_SubtitleSize": return 0.52f;
                case "Page_Accessibility/Row_ScreenShake": return 0.42f;
                case "Page_Accessibility/Row_MotionBlur": return 0.32f;
                case "Page_Accessibility/Row_Colorblind": return 0.22f;
                default: return 0.5f;
            }
        }

        private static RectTransform ConfigureRow(Transform rowT, string path)
        {
            if (rowT == null) return null;
            var rect = rowT as RectTransform;
            float y = GetRowY(path);
            rect.anchorMin = new Vector2(0.06f, y);
            rect.anchorMax = new Vector2(0.94f, y);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, 46f);
            return rect;
        }

        private static void EnsureLabel(Transform row, string text)
        {
            if (row == null) return;
            var labelT = row.Find("Label") as RectTransform;
            if (labelT == null)
            {
                // create a label if missing (fallback font from any existing text in row/page)
                Font font = null;
                var anyText = row.GetComponentInChildren<Text>();
                if (anyText != null) font = anyText.font;
                var go = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                go.transform.SetParent(row, false);
                go.transform.SetAsFirstSibling();
                labelT = go.GetComponent<RectTransform>();
                var txt = go.GetComponent<Text>();
                txt.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                txt.fontSize = 20;
                txt.color = new Color(0.85f, 0.88f, 0.92f);
                txt.alignment = TextAnchor.MiddleLeft;
                txt.text = text;
            }
            else
            {
                var t = labelT.GetComponent<Text>();
                if (t != null && (string.IsNullOrEmpty(t.text) || t.text == "Label" || t.text.StartsWith("Row_")))
                    t.text = text;
            }

            labelT.anchorMin = new Vector2(0f, 0f);
            labelT.anchorMax = new Vector2(0.45f, 1f);
            labelT.offsetMin = new Vector2(8f, 2f);
            labelT.offsetMax = new Vector2(-8f, -2f);
            labelT.anchoredPosition = Vector2.zero;
            labelT.sizeDelta = Vector2.zero;
            var lt = labelT.GetComponent<Text>();
            if (lt != null)
            {
                lt.alignment = TextAnchor.MiddleLeft;
                lt.horizontalOverflow = HorizontalWrapMode.Wrap;
                lt.verticalOverflow = VerticalWrapMode.Truncate;
            }
        }

        private static void LayoutValue(RectTransform value)
        {
            if (value == null) return;
            // Slightly wider than before and with real horizontal padding, so
            // short words like "Low" are never clipped by the stepper buttons.
            value.anchorMin = new Vector2(0.56f, 0f);
            value.anchorMax = new Vector2(0.84f, 1f);
            value.offsetMin = new Vector2(10f, 3f);
            value.offsetMax = new Vector2(-10f, -3f);
            value.anchoredPosition = Vector2.zero;
            value.sizeDelta = Vector2.zero;
            var txt = value.GetComponent<Text>();
            if (txt != null)
            {
                txt.alignment = TextAnchor.MiddleCenter;
                txt.horizontalOverflow = HorizontalWrapMode.Overflow;
                txt.verticalOverflow = VerticalWrapMode.Overflow;
                txt.resizeTextForBestFit = true;
                txt.resizeTextMinSize = 11;
                txt.resizeTextMaxSize = 20;
                txt.raycastTarget = false;
            }
        }

        private static void LayoutButton(RectTransform btn, bool left, bool action)
        {
            if (btn == null) return;
            btn.pivot = new Vector2(0.5f, 0.5f);
            if (left)
            {
                btn.anchorMin = new Vector2(0.50f, 0.5f);
                btn.anchorMax = new Vector2(0.50f, 0.5f);
                btn.sizeDelta = new Vector2(44f, 36f);
            }
            else if (!action)
            {
                btn.anchorMin = new Vector2(0.90f, 0.5f);
                btn.anchorMax = new Vector2(0.90f, 0.5f);
                btn.sizeDelta = new Vector2(44f, 36f);
            }
            else
            {
                btn.anchorMin = new Vector2(0.90f, 0.5f);
                btn.anchorMax = new Vector2(0.90f, 0.5f);
                btn.sizeDelta = new Vector2(110f, 36f);
            }
            btn.anchoredPosition = Vector2.zero;
            var txt = btn.GetComponentInChildren<Text>();
            if (txt != null)
            {
                txt.alignment = TextAnchor.MiddleCenter;
                txt.resizeTextForBestFit = true;
                txt.resizeTextMinSize = 12;
                txt.resizeTextMaxSize = 18;
            }
        }

        private static Transform FindRow(Transform panel, string path)
        {
            var t = panel.Find(path);
            if (t == null) Debug.LogWarning($"[FixSettingsUILayout] Missing row: {path}");
            return t;
        }

        private static bool FixStepperRow(Transform panel, string path, string labelText)
        {
            var row = FindRow(panel, path);
            if (row == null) return false;
            ConfigureRow(row, path);
            EnsureLabel(row, labelText);

            var value = row.Find("Value") as RectTransform;
            LayoutValue(value);

            // Identify left/right buttons by child name or label text
            RectTransform left = null, right = null;
            foreach (Transform child in row)
            {
                if (child.name == "Label" || child.name == "Value") continue;
                var btn = child.GetComponent<Button>();
                if (btn == null) continue;
                var txt = child.GetComponentInChildren<Text>();
                string s = txt != null ? txt.text.Trim() : child.name;
                if (s == "<" || child.name.Contains("Left")) left = child as RectTransform;
                else if (s == ">" || child.name.Contains("Right")) right = child as RectTransform;
            }
            // Fallback: if not identified (e.g. duplicate names "Toggle"), assign by order
            if (left == null || right == null)
            {
                var buttons = new List<RectTransform>();
                foreach (Transform child in row)
                {
                    if (child.GetComponent<Button>() != null) buttons.Add(child as RectTransform);
                }
                if (buttons.Count >= 2)
                {
                    if (left == null) left = buttons[0];
                    if (right == null) right = buttons[1];
                }
            }
            if (left != null) { left.name = "Btn_Left"; LayoutButton(left, true, false); }
            if (right != null) { right.name = "Btn_Right"; LayoutButton(right, false, false); }
            return true;
        }

        private static bool FixToggleRow(Transform panel, string path, string labelText, string actionLabel = null)
        {
            var row = FindRow(panel, path);
            if (row == null) return false;
            ConfigureRow(row, path);
            EnsureLabel(row, labelText);

            var value = row.Find("Value") as RectTransform;
            LayoutValue(value);

            foreach (Transform child in row)
            {
                if (child.name == "Label" || child.name == "Value") continue;
                if (child.GetComponent<Button>() == null) continue;
                child.name = "Btn_Action";
                LayoutButton(child as RectTransform, false, true);
                if (!string.IsNullOrEmpty(actionLabel))
                {
                    var txt = child.GetComponentInChildren<Text>();
                    if (txt != null) txt.text = actionLabel;
                }
            }
            return true;
        }

        private static bool FixValueOnlyRow(Transform panel, string path, string labelText)
        {
            var row = FindRow(panel, path);
            if (row == null) return false;
            ConfigureRow(row, path);
            EnsureLabel(row, labelText);
            var value = row.Find("Value") as RectTransform;
            LayoutValue(value);
            return true;
        }

        private static bool RowExists(Transform panel, string path)
        {
            return panel != null && panel.Find(path) != null;
        }

        private static bool IsSceneLoaded(string scenePath)
        {
            var s = GetLoadedScene(scenePath);
            return s.IsValid() && s.isLoaded;
        }

        private static Scene GetLoadedScene(string scenePath)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (string.Equals(s.path, scenePath, System.StringComparison.OrdinalIgnoreCase))
                    return s;
            }
            return default;
        }

        private static GameObject FindSettingsPanel(Scene scene, out string diagnostics)
        {
            var sb = new StringBuilder();
            sb.Append("Diagnostics: ");

            // 1) Prefer SettingsMenuUI component in the target scene (including inactive)
            var ui = FindComponentInScene<WhisperingWilds.UI.SettingsMenuUI>(scene);
            if (ui != null)
            {
                diagnostics = sb.ToString() + $"found SettingsMenuUI component on '{GetHierarchyPath(ui.transform)}'.";
                return ui.gameObject;
            }

            // 2) Search by common names in target scene hierarchy (including inactive)
            GameObject byName = FindGameObjectInSceneByName(scene, "SettingsPanel");
            if (byName == null) byName = FindGameObjectInSceneByName(scene, "Settings Panel");
            if (byName != null)
            {
                diagnostics = sb.ToString() + $"found GameObject by name '{byName.name}' at '{GetHierarchyPath(byName.transform)}' (no SettingsMenuUI component lookup required).";
                return byName;
            }

            // 3) Fallback: any SettingsMenuUI anywhere in loaded objects (in case scene reference mismatch)
            var anyUi = Object.FindAnyObjectByType<WhisperingWilds.UI.SettingsMenuUI>(FindObjectsInactive.Include);
            if (anyUi != null)
            {
                diagnostics = sb.ToString() + $"found SettingsMenuUI outside target-scene lookup at '{GetHierarchyPath(anyUi.transform)}' (scene='{anyUi.gameObject.scene.path}').";
                return anyUi.gameObject;
            }

            // 4) Fallback: search all loaded scenes for named panel
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (!s.isLoaded) continue;
                byName = FindGameObjectInSceneByName(s, "SettingsPanel");
                if (byName == null) byName = FindGameObjectInSceneByName(s, "Settings Panel");
                if (byName != null)
                {
                    diagnostics = sb.ToString() + $"found named panel in loaded scene '{s.path}' at '{GetHierarchyPath(byName.transform)}'.";
                    return byName;
                }
            }

            sb.Append($"searched scene='{scene.path}', loadedScenes={SceneManager.sceneCount}, ");
            var candidates = new List<string>();
            CollectNamedCandidates(scene, candidates, "Settings");
            if (candidates.Count == 0) sb.Append("no '*Settings*' candidates found.");
            else
            {
                sb.Append("candidates=");
                sb.Append(string.Join("; ", candidates.ToArray(), 0, Mathf.Min(candidates.Count, 10)));
                if (candidates.Count > 10) sb.Append($" (+{candidates.Count - 10} more)");
            }

            diagnostics = sb.ToString();
            return null;
        }

        private static T FindComponentInScene<T>(Scene scene) where T : Component
        {
            if (!scene.IsValid() || !scene.isLoaded) return null;
            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                var found = roots[i].GetComponentInChildren<T>(true);
                if (found != null) return found;
            }
            return null;
        }

        private static GameObject FindGameObjectInSceneByName(Scene scene, string name)
        {
            if (!scene.IsValid() || !scene.isLoaded) return null;
            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                var found = FindInChildrenByName(roots[i].transform, name);
                if (found != null) return found.gameObject;
            }
            return null;
        }

        private static Transform FindInChildrenByName(Transform root, string name)
        {
            if (root == null) return null;
            if (string.Equals(root.name, name, System.StringComparison.OrdinalIgnoreCase))
                return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindInChildrenByName(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private static void CollectNamedCandidates(Scene scene, List<string> results, string contains)
        {
            if (!scene.IsValid() || !scene.isLoaded || results == null) return;
            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                CollectNamedCandidatesRecursive(roots[i].transform, results, contains);
            }
        }

        private static void CollectNamedCandidatesRecursive(Transform t, List<string> results, string contains)
        {
            if (t == null || results == null) return;
            if (!string.IsNullOrEmpty(t.name) && t.name.IndexOf(contains, System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                results.Add(GetHierarchyPath(t));
            }
            for (int i = 0; i < t.childCount; i++)
            {
                CollectNamedCandidatesRecursive(t.GetChild(i), results, contains);
            }
        }

        private static string GetHierarchyPath(Transform t)
        {
            if (t == null) return "<null>";
            string path = t.name;
            while (t.parent != null)
            {
                t = t.parent;
                path = t.name + "/" + path;
            }
            return path;
        }
    }
}
