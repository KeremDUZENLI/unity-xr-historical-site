using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace KeremDuzenli.XrHistoricalSite.Editor
{
    public static class ExportPropertyTool
    {
        [MenuItem("Tools/XR Historical Site/Export/Property", false, 3002)]
        public static void ExportSelection()
        {
            GameObject selectedObject = Selection.activeGameObject;
            if (selectedObject == null)
            {
                Debug.LogError("[ExportProperty] Select a GameObject in the Hierarchy first.");
                return;
            }

            string report = BuildHierarchyReport(selectedObject.transform);
            string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string safeName = BuildEnvironmentConfigurator.SanitizeFileName(selectedObject.name);
            string fullPath = Path.Combine(desktopPath, $"{safeName}.txt");

            File.WriteAllText(fullPath, report);
            Debug.Log($"[ExportProperty] Exported: {fullPath}");
            EditorUtility.RevealInFinder(fullPath);
        }

        public static string BuildHierarchyReport(Transform root)
        {
            StringBuilder output = new StringBuilder();
            output.AppendLine("==================================================");
            output.AppendLine("         TOTAL GAMEOBJECT HIERARCHY EXPORT       ");
            output.AppendLine("==================================================");

            if (root != null)
            {
                AppendTransformHierarchy(root, output, 0);
            }

            return output.ToString();
        }

        private static void AppendTransformHierarchy(Transform transform, StringBuilder output, int depth)
        {
            string indent = new string(' ', depth * 4);
            GameObject gameObject = transform.gameObject;
            string activeState = gameObject.activeSelf ? "[ACTIVE]" : "[DISABLED]";

            output.AppendLine($"\nHierarchy Layer {depth} -> GameObject: {gameObject.name} {activeState}");
            output.AppendLine($"{indent}Tag: {gameObject.tag} | Layer: {LayerMask.LayerToName(gameObject.layer)}");
            output.AppendLine($"{indent}{new string('-', 40)}");

            Component[] components = gameObject.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                Component component = components[i];
                if (component == null) continue;

                string componentStatus = component is Behaviour behaviour
                    ? (behaviour.enabled ? " [ENABLED]" : " [DISABLED]")
                    : string.Empty;

                output.AppendLine($"{indent}  [Component: {component.GetType().Name}{componentStatus}]");

                SerializedObject serializedObject = new SerializedObject(component);
                SerializedProperty property = serializedObject.GetIterator();

                if (property.NextVisible(true))
                {
                    do
                    {
                        if (property.name == "m_Script") continue;

                        string formattedValue = FormatPropertyValue(property);
                        if (!string.IsNullOrEmpty(formattedValue))
                        {
                            output.AppendLine($"{indent}    - {property.displayName}: {formattedValue}");
                        }
                    }
                    while (property.NextVisible(false));
                }
            }

            for (int i = 0; i < transform.childCount; i++)
            {
                AppendTransformHierarchy(transform.GetChild(i), output, depth + 1);
            }
        }

        private static string FormatPropertyValue(SerializedProperty property) => property.propertyType switch
        {
            SerializedPropertyType.Integer => property.intValue.ToString(),
            SerializedPropertyType.Boolean => property.boolValue.ToString(),
            SerializedPropertyType.Float => property.floatValue.ToString("F5"),
            SerializedPropertyType.String => $"\"{property.stringValue}\"",
            SerializedPropertyType.Vector2 => property.vector2Value.ToString(),
            SerializedPropertyType.Vector3 => property.vector3Value.ToString(),
            SerializedPropertyType.Color => property.colorValue.ToString(),
            SerializedPropertyType.Enum => property.enumDisplayNames.Length > 0 && property.enumValueIndex >= 0 && property.enumValueIndex < property.enumDisplayNames.Length
                ? property.enumDisplayNames[property.enumValueIndex]
                : property.enumValueIndex.ToString(),
            SerializedPropertyType.ObjectReference => property.objectReferenceValue != null ? property.objectReferenceValue.name : "None / Unassigned",
            _ => property.hasChildren && property.isArray ? $"Array/List (Size: {property.arraySize})" : null
        };
    }
}
