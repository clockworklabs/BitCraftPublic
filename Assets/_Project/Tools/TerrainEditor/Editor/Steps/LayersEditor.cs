using System.Collections.Generic;
using System.IO;
using BitCraft.Tools;
using Malee.List;
using UnityEditor;
using UnityEngine;
using BitCraft.Spacetime;

namespace BitCraft.HexTerrainTools
{
    public class LayersEditor : StepEditor
    {
        private ReorderableList LayersList { get; set; }

        private bool Reordered { get; set; }

        private List<HexTerrainLayer> previouslyUsedTextures;

        private void OnEnable()
        {
            var layersProperty = serializedObject.FindProperty("_layersData");
            LayersList = new ReorderableList(layersProperty);

            LayersList.onReorderCallback += ReportChange;
        }

        public override bool OnInspectorGUI()
        {
            var dirty = Reordered;
            Reordered = false;

            BrushSize = EditorGUILayout.IntSlider("Brush Size", BrushSize, 1, 64);

            serializedObject.Update();
            EditorGUI.BeginChangeCheck();
            LayersList.DoLayoutList();
            if (EditorGUI.EndChangeCheck())
            {
                dirty = true;
            }
            if (LayersList.Index >= 0)
            {
                var layerProp = LayersList.GetItem(LayersList.Index);
                var layer = layerProp?.objectReferenceValue;
                if (layer != null)
                {
                    var layerObject = new SerializedObject(layer);
                    var diffuseProperty = layerObject.FindProperty("diffuse");
                    var diffuse2Property = layerObject.FindProperty("diffuse2");
                    var normalMapProperty = layerObject.FindProperty("normalMap");
                    var normalMap2Property = layerObject.FindProperty("normalMap2");
                    var normalStrengthProperty = layerObject.FindProperty("normalStrength");
                    var normalStrength2Property = layerObject.FindProperty("normalStrength2");
                    var noiseStrengthProperty = layerObject.FindProperty("noiseStrength");
                    var noiseScaleProperty = layerObject.FindProperty("noiseScale");

                    var scaleProperty = layerObject.FindProperty("scale");
                    var scale2Property = layerObject.FindProperty("scale2");

                    layerObject.Update();
                    EditorGUI.BeginChangeCheck();
                    EditorGUILayout.LabelField("Diffuse");
                    diffuseProperty.objectReferenceValue = EditorGUILayout.ObjectField(diffuseProperty.objectReferenceValue, typeof(Texture2D), false, GUILayout.Width(70), GUILayout.Height(70));

                    EditorGUILayout.LabelField("Normal Map");
                    normalMapProperty.objectReferenceValue = EditorGUILayout.ObjectField(normalMapProperty.objectReferenceValue, typeof(Texture2D), false, GUILayout.Width(70), GUILayout.Height(70));

                    EditorGUILayout.PropertyField(normalStrengthProperty);

                    EditorGUILayout.PropertyField(scaleProperty);

                    EditorGUILayout.Space(50);

                    EditorGUILayout.LabelField("Diffuse 2");
                    diffuse2Property.objectReferenceValue = EditorGUILayout.ObjectField(diffuse2Property.objectReferenceValue, typeof(Texture2D), false, GUILayout.Width(70), GUILayout.Height(70));

                    EditorGUILayout.LabelField("Normal Map 2");
                    normalMap2Property.objectReferenceValue = EditorGUILayout.ObjectField(normalMap2Property.objectReferenceValue, typeof(Texture2D), false, GUILayout.Width(70), GUILayout.Height(70));

                    EditorGUILayout.PropertyField(normalStrength2Property);

                    EditorGUILayout.PropertyField(scale2Property);

                    EditorGUILayout.Space(50);

                    EditorGUILayout.PropertyField(noiseStrengthProperty);
                    EditorGUILayout.PropertyField(noiseScaleProperty);

                    if (EditorGUI.EndChangeCheck())
                    {
                        dirty = true;
                    }

                    layerObject.ApplyModifiedProperties();
                }
            }

            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();
            EditorGUILayout.Separator();
            EditorGUILayout.Space();

            if (GUILayout.Button("Save Parameter Texture"))
            {
                var path = EditorUtility.SaveFilePanelInProject("Save Parameter Texture", "Parameter Texture", "png", "Save Parameter Texture");
                if (path.Length > 0)
                {
                    var bytes = HexTerrainLayer.TextureParameters(Data.LayersData).EncodeToPNG();
                    File.WriteAllBytes(path, bytes);
                }
            }

            return dirty;
        }

        protected override bool Paint(HexCoordinates center, EventModifiers modifiers)
        {
            var list = ListPool<HexCoordinates>.Get();
            BrushUtils.CoordinatesInRadius(list, center, BrushSize);
            if (LayersList.Index >= 0)
            {
                Data.SetLayerWeights(list, LayersList.Index);
            }

            ListPool<HexCoordinates>.Add(list);

            return true;
        }

        private void ReportChange(ReorderableList list)
        {
            Reordered = true;
        }
    }
}