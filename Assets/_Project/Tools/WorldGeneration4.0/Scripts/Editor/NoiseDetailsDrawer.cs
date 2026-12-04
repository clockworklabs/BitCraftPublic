using UnityEditor;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0
{
    public class NoiseDetailsInspector
    {
        private SerializedProperty Property { get; }

        private SerializedProperty SeedProperty { get; }
        private SerializedProperty ScaleProperty { get; }
        private SerializedProperty OctavesProperty { get; }
        private SerializedProperty PersistanceProperty { get; }
        private SerializedProperty LacunarityProperty { get; }

        private NoisePreview NoisePreview { get; }

        private bool Open { get; set; }

        public NoiseDetailsInspector(SerializedProperty property, Vector2Int previewSize)
        {
            Property = property;

            SeedProperty = property.FindPropertyRelative("_seed");
            ScaleProperty = property.FindPropertyRelative("_scale");
            OctavesProperty = property.FindPropertyRelative("_octaves");
            PersistanceProperty = property.FindPropertyRelative("_persistance");
            LacunarityProperty = property.FindPropertyRelative("_lacunarity");

            NoisePreview = new NoisePreview(previewSize.x, previewSize.y, Mathf.RoundToInt(previewSize.x / 400f));
        }

        public void Destroy()
        {
            NoisePreview.Destroy();
        }

        public void OnGUI()
        {
            Open = EditorGUILayout.Foldout(Open, Property.displayName);
            if (!Open)
            {
                return;
            }

            EditorGUI.indentLevel++;

            EditorGUILayout.PropertyField(SeedProperty);
            EditorGUILayout.PropertyField(ScaleProperty);
            EditorGUILayout.PropertyField(OctavesProperty);
            EditorGUILayout.PropertyField(PersistanceProperty);
            EditorGUILayout.PropertyField(LacunarityProperty);

            NoisePreview.Update(SeedProperty.intValue, ScaleProperty.floatValue, OctavesProperty.intValue, PersistanceProperty.floatValue, LacunarityProperty.floatValue);

            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            GUILayout.Label(NoisePreview.Texture);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            EditorGUI.indentLevel--;
        }
    }
}