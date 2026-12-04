using UnityEditor;
using UnityEngine;

namespace BitCraft.Multiplatform
{
    public abstract class PlatformProviderEditor : Editor
    {
        private SerializedProperty TargetsProperty { get; set; }

        private void OnEnable()
        {
            TargetsProperty = serializedObject.FindProperty("targets");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(TargetsProperty);
            var changed = EditorGUI.EndChangeCheck();

            if (!changed)
            {
                return;
            }

            for (var i = TargetsProperty.arraySize - 1; i >= 0; i--)
            {
                var element = TargetsProperty.GetArrayElementAtIndex(i).objectReferenceValue as MonoBehaviour;

                if (element == null || element.gameObject.GetComponent<PlatformSpecific>() == null)
                {
                    TargetsProperty.DeleteArrayElementAtIndex(i);
                    TargetsProperty.arraySize = i;
                }
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}