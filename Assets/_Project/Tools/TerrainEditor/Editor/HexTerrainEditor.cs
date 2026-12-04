using BitCraft.Tools;
using UnityEditor;
using UnityEngine;

namespace BitCraft.HexTerrainTools
{
    [CustomEditor(typeof(HexTerrain))]
    [InitializeOnLoad]
    public class HexTerrainEditor : Editor
    {
        private SerializedProperty DataProperty { get; set; }
        private SerializedProperty RadiusProperty { get; set; }
        private Editor _editor;

        private HexTerrain HexTerrain => target as HexTerrain;

        private bool Foldout { get; set; }

        static HexTerrainEditor()
        {
            EditorApplication.update += Zilean.ProcessFrame;
        }

        private void OnEnable()
        {
            DataProperty = serializedObject.FindProperty("_hexTerrainData");
            RadiusProperty = serializedObject.FindProperty("_radius");
        }

        private void OnDisable()
        {
            DestroyImmediate(_editor);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var data = DataProperty.objectReferenceValue;
            var radius = RadiusProperty.intValue;
            var nullData = data == null;
            if (!nullData)
            {
                Foldout = EditorGUILayout.Foldout(Foldout, data.name);
            }
            if (Foldout || nullData)
            {
                EditorGUI.BeginChangeCheck();
                data = EditorGUILayout.ObjectField(DataProperty.displayName, DataProperty.objectReferenceValue, typeof(HexTerrainData), false);
                if (EditorGUI.EndChangeCheck())
                {
                    HexTerrain.ChangeData(data as HexTerrainData);
                }

                EditorGUI.BeginChangeCheck();
                if (!nullData)
                {
                    radius = EditorGUILayout.IntSlider(RadiusProperty.displayName, RadiusProperty.intValue, 1, 128);
                }
                if (EditorGUI.EndChangeCheck())
                {
                    HexTerrain.ChangeRadius(radius);
                }
            }
            serializedObject.ApplyModifiedProperties();

            CreateCachedEditor(DataProperty.objectReferenceValue, typeof(HexTerrainDataCustomEditor), ref _editor);
            EditorGUILayout.Separator();
            if (_editor != null)
            {
                _editor.OnInspectorGUI();
            }

            if (!nullData)
            {
                var hasHexTileTerrainBeenBuilt = HexTerrain.HasHexTileTerrainBeenBuilt();
                if (GUILayout.Button(hasHexTileTerrainBeenBuilt ? "Destroy HexTiles" : "Build HexTiles"))
                {
                    if (hasHexTileTerrainBeenBuilt)
                    {
                        HexTerrain.DestroyHexTileTerrain();
                        return;
                    }

                    HexTerrain.BuildHexTileTerrain();
                }
            }
        }

        private void OnSceneGUI()
        {
            if (_editor is HexTerrainDataCustomEditor editor)
            {
                editor.OnSceneGUI(HexTerrain.transform.position);
            }
        }

        [MenuItem("CONTEXT/HexTerrain/Convert To Mesh Object...")]
        public static void SaveMeshNewInstanceItem(MenuCommand menuCommand)
        {
            var hexTerrain = menuCommand.context as HexTerrain;
            if (hexTerrain == null)
            {
                return;
            }
            var data = hexTerrain.Data;
            if (data == null)
            {
                return;
            }

            var meshBuilder = new HexTerrainMeshBuilder();
            meshBuilder.CreateMesh((mesh) =>
            {
                var gameObject = new GameObject("Hex Terrain Mesh");
                gameObject.AddComponent<MeshFilter>();
                gameObject.AddComponent<MeshRenderer>();
                gameObject.GetComponent<MeshFilter>().mesh = mesh;
                gameObject.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            }, hexTerrain.Radius, data);
        }
    }
}