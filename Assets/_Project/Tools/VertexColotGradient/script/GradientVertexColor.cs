using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine;
using UnityEditor;

namespace BitCraft
{


    [ExecuteInEditMode]
    [RequireComponent(typeof(MeshFilter))]
    public class GradientVertexColor : MonoBehaviour
    {
        public enum Axis { X, Y, Z }

        [SerializeField] private Gradient gradient;
        [SerializeField] private Axis axis = Axis.Y;

        public void ApplyGradientToAsset()
        {
            MeshFilter mf = GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null)
            {
                Debug.LogWarning("No mesh found to apply gradient.");
                return;
            }

            Mesh mesh = mf.sharedMesh; // this references the *asset* itself
            Vector3[] vertices = mesh.vertices;
            Color[] colors = new Color[vertices.Length];

            // Get bounds
            Bounds bounds = mesh.bounds;
            float min = 0f, max = 0f;

            switch (axis)
            {
                case Axis.X:
                    min = bounds.min.x;
                    max = bounds.max.x;
                    break;
                case Axis.Y:
                    min = bounds.min.y;
                    max = bounds.max.y;
                    break;
                case Axis.Z:
                    min = bounds.min.z;
                    max = bounds.max.z;
                    break;
            }

            float range = Mathf.Max(max - min, 0.0001f);

            for (int i = 0; i < vertices.Length; i++)
            {
                float value = 0f;
                switch (axis)
                {
                    case Axis.X: value = vertices[i].x; break;
                    case Axis.Y: value = vertices[i].y; break;
                    case Axis.Z: value = vertices[i].z; break;
                }

                float t = Mathf.InverseLerp(min, max, value);
                colors[i] = gradient.Evaluate(t);
            }

            mesh.colors = colors;

            // Mark the mesh asset dirty so Unity saves it
#if UNITY_EDITOR
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();
#endif

            Debug.Log("Gradient applied directly to asset: " + mesh.name);
        }
    }
}