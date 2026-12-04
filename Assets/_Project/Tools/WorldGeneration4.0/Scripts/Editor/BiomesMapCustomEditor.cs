using System.Collections.Generic;
using lisandroct.Core.Utils;
using UnityEditor;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0.Biomes
{
    public abstract class BiomesMapCustomEditor : Editor
    {
        public WorldDefinition WorldDefinition { get; set; }
        public Vector2Int WorldSize { set => Definition.WorldSize = value; }
        public HashSet<int> PaintedChunkIndices => Definition.PaintedChunkIndices;
        protected BiomesMapDefinition Definition => target as BiomesMapDefinition;

        private Tool _previousTool;
        private Tool PreviousTool => _previousTool;
        private Tool CurrentTool
        {
            get => UnityEditor.Tools.current;
            set
            {
                _previousTool = UnityEditor.Tools.current;
                UnityEditor.Tools.current = value;
            }
        }
        protected bool Painting
        {
            get => CurrentTool == Tool.None;
            set
            {
                if (value == Painting)
                {
                    return;
                }

                CurrentTool = value ? Tool.None : PreviousTool;
            }
        }

        private float? _brushSize;
        protected float BrushSize
        {
            get
            {
                if (!_brushSize.HasValue)
                {
                    _brushSize = EditorPrefs.GetFloat($"{GetType().Name}BrushSize", 256);
                }

                return _brushSize.Value;
            }
            set
            {
                value = Mathf.Clamp(value, 16, 8000);
                _brushSize = value;
                EditorPrefs.SetFloat($"{GetType().Name}BrushSize", value);
            }
        }

        protected abstract string PaintActionName { get; }

        protected bool OnSceneGUIInternal()
        {
            var controlID = GUIUtility.GetControlID(FocusType.Passive);
            HandleUtility.AddDefaultControl(controlID);
            RepaintSceneView();

            if (!TryGetMouseWorldPosition(out var mouseWorldPosition))
            {
                return false;
            }

            ExtraHandles.DrawCircle(mouseWorldPosition, BrushSize);

            if (Event.current.button != 0)
            {
                return false;
            }

            if (Event.current.type == EventType.MouseDown)
            {
                Undo.RegisterCompleteObjectUndo(target, PaintActionName);
                EditorUtility.SetDirty(target);
            }

            if (Event.current.type == EventType.MouseDown ||
                Event.current.type == EventType.MouseDrag)
            {
                Paint(mouseWorldPosition.sXZ());
                return true;
            }

            return false;
        }

        private bool TryGetMouseWorldPosition(out Vector3 mouseWorldPosition)
        {
            var xzPlane = new Plane(Vector3.up, Vector3.zero);
            var ray = HandleUtility.GUIPointToWorldRay(Event.current.mousePosition);

            if (xzPlane.Raycast(ray, out var intersectionPoint))
            {
                mouseWorldPosition = ray.GetPoint(intersectionPoint);
                return true;
            }

            mouseWorldPosition = Vector3.zero;
            return false;
        }

        protected abstract void Paint(Vector3 worldPosition);

        private static void RepaintSceneView() => SceneView.RepaintAll();
    }
}