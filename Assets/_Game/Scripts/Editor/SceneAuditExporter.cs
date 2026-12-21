
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;
using System.Text;
using System;

public class SceneAuditExporter : EditorWindow
{
    [MenuItem("Tools/FAULTLINE/Export Scene Audit")]
    public static void ExportScene()
    {
        Scene scene = EditorSceneManager.GetActiveScene();

        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("No valid loaded scene!");
            return;
        }

        string path = EditorUtility.SaveFilePanel(
            "Export FAULTLINE Scene Audit",
            Application.dataPath,
            "FAULTLINE_Scene_Audit",
            "txt"
        );

        if (string.IsNullOrEmpty(path))
            return;

        StringBuilder report = new StringBuilder();

        report.AppendLine("========================================");
        report.AppendLine("       FAULTLINE UNITY SCENE AUDIT");
        report.AppendLine("========================================");
        report.AppendLine("Date: " + DateTime.Now);
        report.AppendLine("Unity: " + Application.unityVersion);
        report.AppendLine("Scene: " + scene.name);
        report.AppendLine("Scene Path: " + scene.path);
        report.AppendLine("========================================");

        report.AppendLine("\n--- SCENE SETTINGS ---");
        report.AppendLine("Ambient Light: " + RenderSettings.ambientLight);
        report.AppendLine("Ambient Mode: " + RenderSettings.ambientMode);
        report.AppendLine("Fog Enabled: " + RenderSettings.fog);
        report.AppendLine("Fog Color: " + RenderSettings.fogColor);
        report.AppendLine("Fog Density: " + RenderSettings.fogDensity);
        report.AppendLine("Skybox: " + GetObjectName(RenderSettings.skybox));

        GameObject[] roots = scene.GetRootGameObjects();

        report.AppendLine("\n--- HIERARCHY ---");
        report.AppendLine("Root Objects: " + roots.Length);

        foreach (GameObject root in roots)
        {
            ExportObject(root.transform, report, 0);
        }

        report.AppendLine("\n========================================");
        report.AppendLine("          END OF SCENE AUDIT");
        report.AppendLine("========================================");

        File.WriteAllText(path, report.ToString(), Encoding.UTF8);

        AssetDatabase.Refresh();

        Debug.Log("FAULTLINE Scene Audit exported: " + path);

        EditorUtility.RevealInFinder(path);
    }

    static void ExportObject(
        Transform transform,
        StringBuilder report,
        int depth)
    {
        GameObject go = transform.gameObject;
        string indent = new string(' ', depth * 3);

        report.AppendLine("\n" + indent + "================================");
        report.AppendLine(indent + "OBJECT: " + go.name);
        report.AppendLine(indent + "Active Self: " + go.activeSelf);
        report.AppendLine(indent + "Active In Hierarchy: " + go.activeInHierarchy);
        report.AppendLine(indent + "Tag: " + go.tag);
        report.AppendLine(indent + "Layer: " + LayerMask.LayerToName(go.layer));
        report.AppendLine(indent + "Static: " + go.isStatic);

        report.AppendLine(indent + "--- TRANSFORM ---");
        report.AppendLine(indent + "Position: " + transform.localPosition);
        report.AppendLine(indent + "Rotation: " + transform.localEulerAngles);
        report.AppendLine(indent + "Scale: " + transform.localScale);

        RectTransform rect = go.GetComponent<RectTransform>();

        if (rect != null)
        {
            report.AppendLine(indent + "--- RECT TRANSFORM ---");
            report.AppendLine(indent + "Anchor Min: " + rect.anchorMin);
            report.AppendLine(indent + "Anchor Max: " + rect.anchorMax);
            report.AppendLine(indent + "Pivot: " + rect.pivot);
            report.AppendLine(indent + "Anchored Position: " + rect.anchoredPosition);
            report.AppendLine(indent + "Size Delta: " + rect.sizeDelta);
            report.AppendLine(indent + "Offset Min: " + rect.offsetMin);
            report.AppendLine(indent + "Offset Max: " + rect.offsetMax);
        }

        Component[] components = go.GetComponents<Component>();

        report.AppendLine(indent + "\n--- COMPONENTS (" +
                         components.Length + ") ---");

        foreach (Component component in components)
        {
            if (component == null)
            {
                report.AppendLine(indent + "[MISSING SCRIPT]");
                continue;
            }

            Type type = component.GetType();

            report.AppendLine("\n" + indent + "COMPONENT: " + type.FullName);

            if (component is Behaviour behaviour)
                report.AppendLine(indent + "Enabled: " + behaviour.enabled);

            if (component is Renderer renderer)
            {
                report.AppendLine(indent + "Materials:");

                foreach (Material material in renderer.sharedMaterials)
                    report.AppendLine(indent + "  " + GetObjectName(material));
            }

            ExportSerializedProperties(component, report, depth);
        }

        for (int i = 0; i < transform.childCount; i++)
        {
            ExportObject(transform.GetChild(i), report, depth + 1);
        }
    }

    static void ExportSerializedProperties(
        Component component,
        StringBuilder report,
        int depth)
    {
        try
        {
            SerializedObject serialized = new SerializedObject(component);
            SerializedProperty property = serialized.GetIterator();

            while (property.NextVisible(true))
            {
                if (property.propertyPath == "m_Script")
                    continue;

                string indent = new string(' ', depth * 3 + 3);

                report.AppendLine(
                    indent + property.propertyPath +
                    " = " + GetPropertyValue(property)
                );
            }
        }
        catch (Exception e)
        {
            report.AppendLine("Could not read properties: " + e.Message);
        }
    }

    static string GetPropertyValue(SerializedProperty p)
    {
        switch (p.propertyType)
        {
            case SerializedPropertyType.Integer:
                return p.intValue.ToString();

            case SerializedPropertyType.Boolean:
                return p.boolValue.ToString();

            case SerializedPropertyType.Float:
                return p.floatValue.ToString();

            case SerializedPropertyType.String:
                return "\"" + p.stringValue + "\"";

            case SerializedPropertyType.Color:
                return p.colorValue.ToString();

            case SerializedPropertyType.ObjectReference:
                return GetObjectName(p.objectReferenceValue);

            case SerializedPropertyType.LayerMask:
                return p.intValue.ToString();

            case SerializedPropertyType.Enum:
                return p.enumDisplayNames.Length > p.enumValueIndex &&
                       p.enumValueIndex >= 0
                    ? p.enumDisplayNames[p.enumValueIndex]
                    : p.enumValueIndex.ToString();

            case SerializedPropertyType.Vector2:
                return p.vector2Value.ToString();

            case SerializedPropertyType.Vector3:
                return p.vector3Value.ToString();

            case SerializedPropertyType.Vector4:
                return p.vector4Value.ToString();

            case SerializedPropertyType.Rect:
                return p.rectValue.ToString();

            case SerializedPropertyType.AnimationCurve:
                return "AnimationCurve (keys: " +
                       p.animationCurveValue.length + ")";

            case SerializedPropertyType.Bounds:
                return p.boundsValue.ToString();

            case SerializedPropertyType.Quaternion:
                return p.quaternionValue.eulerAngles.ToString();

            case SerializedPropertyType.Vector2Int:
                return p.vector2IntValue.ToString();

            case SerializedPropertyType.Vector3Int:
                return p.vector3IntValue.ToString();

            case SerializedPropertyType.RectInt:
                return p.rectIntValue.ToString();

            case SerializedPropertyType.BoundsInt:
                return p.boundsIntValue.ToString();

            case SerializedPropertyType.ExposedReference:
                return GetObjectName(p.exposedReferenceValue);

            case SerializedPropertyType.ManagedReference:
                return p.managedReferenceFullTypename;

            default:
                return p.propertyType.ToString();
        }
    }

    static string GetObjectName(UnityEngine.Object obj)
    {
        if (obj == null)
            return "NULL";

        string assetPath = AssetDatabase.GetAssetPath(obj);

        if (!string.IsNullOrEmpty(assetPath))
            return obj.name + " [" + assetPath + "]";

        return obj.name + " [" + obj.GetType().Name + "]";
    }
}
