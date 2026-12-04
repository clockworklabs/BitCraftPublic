using BitCraft._Project.Tools.WorldGenDOTS.WorldEditing;
using UnityEditor;
using UnityEngine;
using static BitCraft.WorldGeneration_4_0.WorldPreview;

namespace BitCraft.WorldGeneration_4_0.Biomes
{
    public class BiomesMapCustomSpawnEditor : BiomesMapCustomEditor, IStepEditor
    {
        private int Tool { get; set; } = -1;

        private void OnDisable()
        {
            Painting = false;
        }

        bool IStepEditor.OnInspectorGUI()
        {
            var dirty = false;
            if (GUILayout.Button("Clear"))
            {
                Undo.RecordObject(target, "Clear spawn area");
                Definition.ClearSpawn();
                if (UseDOTS)
                {
                    X_BiomeEditorHelper.ClearSpawn();
                }
                dirty = true;
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(Tool == 0, $"{(Tool == 0 ? "Stop" : "Start")} Painting", GUI.skin.button))
            {
                if (Tool != 0)
                {
                    Painting = true;
                    Tool = 0;
                }
            }
            else if (Tool == 0)
            {
                Painting = false;
                Tool = -1;
            }

            if (GUILayout.Toggle(Tool == 1, $"{(Tool == 1 ? "Stop" : "Start")} Erasing", GUI.skin.button))
            {
                if (Tool != 1)
                {
                    Painting = true;
                    Tool = 1;
                }
            }
            else if (Tool == 1)
            {
                Painting = false;
                Tool = -1;
            }
            GUILayout.EndHorizontal();

            if (Painting)
            {
                BrushSize = EditorGUILayout.Slider("Brush Size", BrushSize, 2, 8000);
            }

            return dirty;
        }

        bool IStepEditor.OnSceneGUI()
        {
            if (!Painting)
            {
                return false;
            }

            return OnSceneGUIInternal();
        }

        protected override string PaintActionName => "Paint spawn area";

        protected override void Paint(Vector3 worldPosition)
        {
            Definition.PaintSpawn(Tool == 0, worldPosition, BrushSize);
            if (UseDOTS)
            {
                X_BiomeEditorHelper.PaintSpawn(Tool == 0, worldPosition, BrushSize);
            }
        }
    }
}