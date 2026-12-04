using BitCraft.Tools;
using BitCraft.WorldGeneration_4_0;
using lisandroct.Core.Utils;
using UnityEditor;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0.Shapes
{
    public class MountainsMapDefinitionCustomEditor : Editor, IStepEditor
    {
        private SerializedProperty MountainsProperty { get; set; }
        private ListInspectorEditor MountainsInspector { get; set; }

        private void OnEnable()
        {
            MountainsProperty = serializedObject.FindProperty("_mountains");
            MountainsInspector = new ListInspectorEditor(MountainsProperty);
        }

        public void Deselect() => MountainsInspector.Deselect();

        bool IStepEditor.OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();

            MountainsInspector.OnInspectorGUI();

            return EditorGUI.EndChangeCheck();
        }

        bool IStepEditor.OnSceneGUI()
        {
            var modified = false;
            for (int i = 0, n = MountainsProperty.arraySize; i < n; i++)
            {
                var peakProperty = MountainsProperty.GetArrayElementAtIndex(i);

                var centerProperty = peakProperty.FindPropertyRelative("center");
                var radiusProperty = peakProperty.FindPropertyRelative("radius");
                var heightProperty = peakProperty.FindPropertyRelative("height");
                var offsetProperty = peakProperty.FindPropertyRelative("peakOffset");

                if (MountainsInspector.SelectedIndex == i)
                {
                    var center = centerProperty.vector2Value.sX0Y();
                    var radius = radiusProperty.floatValue;
                    center = Handles.Slider2D(center, Vector3.up, Vector3.right, Vector3.forward, radius, Handles.CircleHandleCap, 0.1f);

                    radius = Handles.Slider(center + Vector3.right * radius, Vector3.right).x - center.x;
                    radius = Mathf.Max(radius, 0);

                    var peakPosition = center + offsetProperty.vector2Value.sX0Y();
                    peakPosition = Handles.Slider2D(peakPosition, Vector3.up, Vector3.right, Vector3.forward, 0.05f * HandleUtility.GetHandleSize(peakPosition), Handles.CircleHandleCap, 0.1f);

                    Handles.Label(peakPosition, heightProperty.intValue.ToString());

                    var peakOffset = Vector3.ClampMagnitude(peakPosition - center, radius);

                    peakProperty.serializedObject.Update();
                    centerProperty.vector2Value = center.sXZ();
                    radiusProperty.floatValue = radius;
                    offsetProperty.vector2Value = peakOffset.sXZ();
                    if (peakProperty.serializedObject.ApplyModifiedProperties())
                    {
                        modified = true;
                    }
                }
                else
                {
                    var center = centerProperty.vector2Value.sX0Y();
                    var radius = radiusProperty.floatValue;
                    var peakPosition = center + offsetProperty.vector2Value.sX0Y();

                    ExtraHandles.DrawDottedCircle(center, radius, 3f);
                    ExtraHandles.DrawDottedCircle(peakPosition, 0.05f * HandleUtility.GetHandleSize(peakPosition), 3f);
                }
            }

            return modified;
        }
    }
}