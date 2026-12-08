using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// POLISH helper (editor only, read-only): writes the UI objects of both scenes and their settings into
/// Temp/PolishUiReport.txt, to plan the UI redesign. It changes nothing.
/// </summary>
public static class PolishUiInspector
{
    [MenuItem("Tools/Polish/Write UI Report")]
    public static void Write()
    {
        var sb = new StringBuilder();
        foreach (string path in new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Gameplay.unity" })
        {
            Scene s = SceneManager.GetSceneByPath(path);
            bool wasOpen = s.IsValid() && s.isLoaded;
            if (!wasOpen) s = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            sb.AppendLine("##### SCENE " + path);
            foreach (GameObject root in s.GetRootGameObjects())
            {
                bool ui = root.GetComponentsInChildren<Component>(true).Any(c => c != null && (c is RectTransform || c.GetType().Namespace == "Nova" || c.GetType().Name.Contains("Menu") || c is Camera || c.GetType().Name == "GameManager"));
                if (ui) Dump(root.transform, "", sb, 0);
                else sb.AppendLine("(root, no UI) " + root.name);
            }
            if (!wasOpen) EditorSceneManager.CloseScene(s, true);
        }
        Directory.CreateDirectory("Temp");
        File.WriteAllText("Temp/PolishUiReport.txt", sb.ToString());
        Debug.Log("[Polish] UI report written to Temp/PolishUiReport.txt (" + sb.Length + " characters).");
    }

    private static void Dump(Transform t, string ind, StringBuilder sb, int depth)
    {
        sb.AppendLine(ind + "* " + t.name + (t.gameObject.activeSelf ? "" : " (inactive)") + "  layer=" + LayerMask.LayerToName(t.gameObject.layer));
        foreach (Component c in t.GetComponents<Component>())
        {
            if (c == null) { sb.AppendLine(ind + "   - (missing script)"); continue; }
            sb.Append(ind + "   - " + c.GetType().Name + ":");
            var so = new SerializedObject(c);
            var it = so.GetIterator();
            bool enter = true;
            int n = 0;
            while (it.NextVisible(enter) && n < 60)
            {
                enter = false;
                if (it.name == "m_Script") continue;
                string v = Value(it);
                if (v == null) continue;
                sb.Append(" " + it.name + "=" + v + ";");
                n++;
            }
            sb.AppendLine();
        }
        if (depth < 8) foreach (Transform ch in t) Dump(ch, ind + "  ", sb, depth + 1);
    }

    private static string Value(SerializedProperty p)
    {
        switch (p.propertyType)
        {
            case SerializedPropertyType.Integer: return p.intValue.ToString();
            case SerializedPropertyType.Boolean: return p.boolValue ? "1" : "0";
            case SerializedPropertyType.Float: return p.floatValue.ToString("0.###");
            case SerializedPropertyType.String: return "\"" + (p.stringValue.Length > 80 ? p.stringValue.Substring(0, 80) + "..." : p.stringValue).Replace("\n", "\\n") + "\"";
            case SerializedPropertyType.Color: return p.colorValue.ToString();
            case SerializedPropertyType.ObjectReference:
                if (p.objectReferenceValue == null) return "null";
                string ap = AssetDatabase.GetAssetPath(p.objectReferenceValue);
                return p.objectReferenceValue.name + (string.IsNullOrEmpty(ap) ? "" : "(" + ap + ")");
            case SerializedPropertyType.Enum: return p.enumDisplayNames.Length > p.enumValueIndex && p.enumValueIndex >= 0 ? p.enumDisplayNames[p.enumValueIndex] : p.intValue.ToString();
            case SerializedPropertyType.Vector2: return p.vector2Value.ToString();
            case SerializedPropertyType.Vector3: return p.vector3Value.ToString();
            case SerializedPropertyType.Generic:
                if (p.isArray) return "[" + p.arraySize + "]";
                // one level into small structs (Nova lengths, sizes, colors ...)
                var sb = new StringBuilder("{");
                var end = p.GetEndProperty();
                var q = p.Copy();
                int n = 0;
                if (q.NextVisible(true))
                {
                    do
                    {
                        if (SerializedProperty.EqualContents(q, end)) break;
                        if (q.depth != p.depth + 1) continue;
                        string v = q.propertyType == SerializedPropertyType.Generic ? (q.isArray ? "[" + q.arraySize + "]" : "{..}") : Value(q);
                        sb.Append(q.name + ":" + v + " ");
                        if (++n > 12) break;
                    } while (q.NextVisible(true));
                }
                return sb.Append("}").ToString();
            default: return null;
        }
    }
}
