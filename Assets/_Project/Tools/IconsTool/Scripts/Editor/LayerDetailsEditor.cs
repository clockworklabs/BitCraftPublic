using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BitCraft.IconsTool
{
    public class LayerDetailsEditor : Editor
    {
        private Template[] _templates;
        private Template[] Templates => _templates ??= FindObjectsByType<Template>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);

        private SerializedProperty FolderProperty { get; set; }
        private SerializedProperty TemplateProperty { get; set; }

        private void OnEnable()
        {
            FolderProperty = serializedObject.FindProperty("_folder");
            TemplateProperty = serializedObject.FindProperty("_template");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(FolderProperty);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Template");
            foreach (var template in Templates)
            {
                if (GUILayout.Toggle(TemplateProperty.objectReferenceValue == template, template.name, "Button"))
                {
                    TemplateProperty.objectReferenceValue = template;
                }
            }
            GUILayout.EndHorizontal();
            serializedObject.ApplyModifiedProperties();
        }
    }
}