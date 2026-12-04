using BitCraft.WorldGeneration_4_0.Biomes;
using BitCraft.WorldGeneration_4_0.Shapes;
using lisandroct.Core.Utils;
using UnityEditor;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0
{
    [CustomEditor(typeof(WorldDefinition))]
    public class WorldDefinitionEditor : Editor
    {
        private SerializedProperty SizeProperty { get; set; }
        private SerializedProperty WorldMapProperty { get; set; }
        private SerializedProperty BiomesMapProperty { get; set; }

        private WorldPreview _preview;
        private WorldPreview Preview => _preview ?? (_preview = new WorldPreview(target as WorldDefinition, 32));

        private void OnEnable()
        {
            SizeProperty = serializedObject.FindProperty("_size");
            WorldMapProperty = serializedObject.FindProperty("_worldMap");
            BiomesMapProperty = serializedObject.FindProperty("_biomesMap");
        }

        private void OnDisable()
        {
            Preview.Destroy();
        }

        public override void OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();
            base.OnInspectorGUI();
            if (EditorGUI.EndChangeCheck())
            {
                Preview.Update();
            }
        }

        public override bool HasPreviewGUI() => true;

        public override void OnPreviewGUI(Rect r, GUIStyle background)
        {
            GUI.DrawTexture(r, Preview.Texture, ScaleMode.ScaleToFit, true);
        }
    }
}