using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine;
using UnityEditor;

namespace BitCraft
{


    [CustomEditor(typeof(GradientVertexColor))]
    public class GradientVertexColorEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            GradientVertexColor script = (GradientVertexColor)target;
            if (GUILayout.Button("Apply Gradient To Asset"))
            {
                script.ApplyGradientToAsset();
            }
        }
    }
}