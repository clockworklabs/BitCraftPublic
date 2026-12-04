using BitCraft._Project.Tools.WorldGenDOTS.System;
using BitCraft.Tools;
using lisandroct.Core.Utils;
using UnityEditor;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0.Shapes
{
    public class LandShapeDefinitionCustomEditor : Editor, IStepEditor
    {
        private SerializedProperty BoundsProperty { get; set; }

        private void OnEnable()
        {
            BoundsProperty = serializedObject.FindProperty("_bounds");
        }

        bool IStepEditor.OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();
            base.OnInspectorGUI();
            return EditorGUI.EndChangeCheck();
        }

        bool IStepEditor.OnSceneGUI()
        {
            var bounds = BoundsProperty.rectIntValue;

            var a = bounds.min.sX0Y();
            var c = bounds.max.sX0Y();
            var b = new Vector3(c.x, 0f, a.z);
            var d = new Vector3(a.x, 0f, c.z);

            Handles.DrawDottedLine(a, b, 2);
            Handles.DrawDottedLine(b, c, 2);
            Handles.DrawDottedLine(c, d, 2);
            Handles.DrawDottedLine(d, a, 2);

            var left = new Vector3(a.x, 0f, a.z + (d.z - a.z) * 0.5f);
            var right = left.With(x: b.x);
            var bottom = new Vector3(a.x + (b.x - a.x) * 0.5f, 0f, b.z);
            var top = bottom.With(z: d.z);

            var xMin = Mathf.RoundToInt(Handles.Slider(left, Vector3.left).x);
            var xMax = Mathf.RoundToInt(Handles.Slider(right, Vector3.right).x);
            var yMin = Mathf.RoundToInt(Handles.Slider(bottom, Vector3.back).z);
            var yMax = Mathf.RoundToInt(Handles.Slider(top, Vector3.forward).z);

            var newBounds = new RectInt(xMin, yMin, xMax - xMin, yMax - yMin);

            if (bounds.Equals(newBounds))
            {
                return false;
            }

            serializedObject.Update();
            BoundsProperty.rectIntValue = newBounds;
            serializedObject.ApplyModifiedProperties();

            return true;
        }
    }
}