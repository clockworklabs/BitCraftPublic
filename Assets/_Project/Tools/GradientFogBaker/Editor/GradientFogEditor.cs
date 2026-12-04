using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GradientFogBaker))]
public class GradientFogEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GradientFogBaker myScript = (GradientFogBaker)target;
        if (GUILayout.Button("Bake Gradient"))
        {
            myScript.BakeGradient();
        }
    }
}