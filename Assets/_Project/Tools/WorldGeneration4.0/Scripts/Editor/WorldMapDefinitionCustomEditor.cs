using System.Collections.Generic;
using BitCraft.Tools;
using UnityEditor;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0.Shapes
{
    public class WorldMapDefinitionCustomEditor : Editor, IStepEditor
    {
        private SerializedProperty DebugStepProperty { get; set; }
        private SerializedProperty ShapesProperty { get; set; }
        private ListInspectorEditor ShapesInspector { get; set; }

        private Editor _selectedEditor;

        private List<Object> AssetsToDestroy { get; } = new List<Object>();

        private void OnEnable()
        {
            DebugStepProperty = serializedObject.FindProperty("_debugStep");
            ShapesProperty = serializedObject.FindProperty("_shapes");
            ShapesInspector = new ListInspectorEditor(ShapesProperty);
            ShapesInspector.OnNewElement += OnNewElement;
            ShapesInspector.OnRemoveElement += OnRemoveElement;
        }

        private void OnDisable()
        {
            ShapesInspector.OnNewElement -= OnNewElement;
            ShapesInspector.OnRemoveElement -= OnRemoveElement;

            DestroyImmediate(_selectedEditor);
            _selectedEditor = null;
        }

        bool IStepEditor.OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(DebugStepProperty);
            serializedObject.ApplyModifiedProperties();

            ShapesInspector.OnInspectorGUI();
            if (AssetsToDestroy.Count > 0)
            {
                for (int i = 0, n = AssetsToDestroy.Count; i < n; i++)
                {
                    var asset = AssetsToDestroy[i];
                    DestroyImmediate(asset, true);
                }
                AssetsToDestroy.Clear();
                AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(target));
            }

            if (ShapesInspector.SelectedIndex >= 0)
            {
                CreateCachedEditor(ShapesInspector.Selected.objectReferenceValue, typeof(LandShapeDefinitionCustomEditor), ref _selectedEditor);
                if (_selectedEditor != null)
                {
                    _selectedEditor.OnInspectorGUI();
                }
            }
            else
            {
                DestroyImmediate(_selectedEditor);
                _selectedEditor = null;
            }

            return EditorGUI.EndChangeCheck();
        }

        bool IStepEditor.OnSceneGUI()
        {
            if (_selectedEditor is IStepEditor editor)
            {
                return editor.OnSceneGUI();
            }

            return false;
        }

        private void OnNewElement(SerializedProperty property)
        {
            var shape = CreateInstance<LandShapeDefinition>();

            AssetDatabase.AddObjectToAsset(shape, target);
            var id = 0;
            for (int i = 0, n = ShapesProperty.arraySize; i < n; i++)
            {
                var other = ShapesProperty.GetArrayElementAtIndex(i).objectReferenceValue;
                if (other == null || other.name != $"Shape {id}")
                {
                    continue;
                }

                id++;
                i = -1;
            }
            shape.name = $"Shape {id}";
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(shape));

            serializedObject.Update();
            property.objectReferenceValue = shape;
            serializedObject.ApplyModifiedProperties();
        }

        private void OnRemoveElement(SerializedProperty property)
        {
            var shape = property.objectReferenceValue;
            if (shape == null || !AssetDatabase.IsSubAsset(shape) || AssetDatabase.GetAssetPath(shape) != AssetDatabase.GetAssetPath(target))
            {
                return;
            }

            AssetsToDestroy.Add(shape);
        }
    }
}