using BitCraft.Tools;
using lisandroct.Core.Utils;
using UnityEditor;
using UnityEngine;
using BitCraft.Spacetime;

namespace BitCraft.HexTerrainTools
{
    public enum PaintCoordinates { Terrain, Entity }

    public abstract class StepEditor : Editor
    {
        protected virtual PaintCoordinates PaintCoordinates => PaintCoordinates.Terrain;

        private int? _internalBrushSize;
        private int InternalBrushSize
        {
            get
            {
                if (!_internalBrushSize.HasValue)
                {
                    _internalBrushSize = EditorPrefs.GetInt($"{GetType().Name}BrushSize", 16);
                }

                return _internalBrushSize.Value;
            }
            set
            {
                if (value == _internalBrushSize)
                {
                    return;
                }

                value = Mathf.Clamp(value, 1, 64);
                _internalBrushSize = value;
                EditorPrefs.SetInt($"{GetType().Name}BrushSize", value);
            }
        }

        protected virtual int BrushSize
        {
            get => InternalBrushSize;
            set => InternalBrushSize = value;
        }

        protected HexTerrainData Data => target as HexTerrainData;

        new public abstract bool OnInspectorGUI();

        public bool OnSceneGUI(Vector3 worldPosition)
        {
            var inputCaptured = Paint(worldPosition);

            var controlID = GUIUtility.GetControlID(FocusType.Passive);
            HandleUtility.AddDefaultControl(controlID);

            RepaintSceneView();

            return inputCaptured;
        }

        private bool Paint(Vector3 worldPosition)
        {
            var ray = HandleUtility.GUIPointToWorldRay(UnityEngine.Event.current.mousePosition);
            if (!Raycast(ray, worldPosition, out var intersectionPoint))
            {
                return false;
            }

            var hitPoint = ray.GetPoint(intersectionPoint);

            var radius = HexCoordinates.FromOffsetCoordinates(BrushSize, BrushSize, 0).ToCenterPosition(PaintCoordinates == PaintCoordinates.Terrain).x;
            radius = (radius / BrushSize) * (BrushSize - 0.5f);

            DrawCircle(hitPoint, radius, worldPosition);

            var currentEvent = UnityEngine.Event.current;
            var leftClick = (currentEvent.type == EventType.MouseDown || currentEvent.type == EventType.MouseDrag) && currentEvent.button == 0;

            if (!leftClick)
            {
                return false;
            }

            if (Data == null)
            {
                return false;
            }

            var center = HexCoordinates.FromPosition(hitPoint, 0, PaintCoordinates == PaintCoordinates.Terrain);

            return Paint(center, currentEvent.modifiers);
        }

        private void DrawCircle(Vector3 position, float radius, Vector3 worldPosition)
        {
            const float corners = 40;
            var offset = Vector3.forward * radius;
            for (var i = 0; i < corners; i++)
            {
                var q0 = Quaternion.AngleAxis(360 * (i / corners), Vector3.up);
                var q1 = Quaternion.AngleAxis(360 * ((i + 1) / corners), Vector3.up);

                var a = position + q0 * offset;
                var aCoords = HexCoordinates.FromPosition(a - worldPosition.sX0Z(), 0, true);
                var aOffset = aCoords.ToOffsetCoordinates();
                aCoords = HexCoordinates.FromOffsetCoordinates(aOffset.X + Data.Width / 2, aOffset.Z + Data.Height / 2, 0);
                a.y = Mathf.Max(Data.GetElevation(aCoords), Data.GetWaterLevel(aCoords));

                var b = position + q1 * offset;
                var bCoords = HexCoordinates.FromPosition(b - worldPosition.sX0Z(), 0, true);
                var bOffset = bCoords.ToOffsetCoordinates();
                bCoords = HexCoordinates.FromOffsetCoordinates(bOffset.X + Data.Width / 2, bOffset.Z + Data.Height / 2, 0);
                b.y = Mathf.Max(Data.GetElevation(bCoords), Data.GetWaterLevel(bCoords));

                Handles.DrawLine(a, b);
            }
        }

        protected abstract bool Paint(HexCoordinates center, EventModifiers modifiers);

        private bool Raycast(Ray ray, Vector3 worldPosition, out float enter, int maxSteps = 1000)
        {
            var basePlane = new Plane(Vector3.up, worldPosition);
            if (!basePlane.Raycast(ray, out var planeEnter))
            {
                enter = -1;
                return false;
            }

            var hMaxSteps = maxSteps / 2;

            var step = planeEnter / hMaxSteps;
            var refineStep = step / hMaxSteps;
            for (var i = 0; i <= hMaxSteps + 1; i++)
            {
                var sample = ray.GetPoint(step * i);
                var coord = HexCoordinates.FromPosition(sample - worldPosition, 0, true);
                var offset = coord.ToOffsetCoordinates();
                coord = HexCoordinates.FromOffsetCoordinates(offset.X + Data.Width / 2, offset.Z + Data.Height / 2, 0);
                var height = Mathf.Max(Data.GetElevation(coord), Data.GetWaterLevel(coord));
                if (height > sample.y)
                {
                    // we hit something, refining collision
                    for (var j = 1; j < hMaxSteps; j++)
                    {
                        sample = ray.GetPoint(step * (i - 1) + refineStep * j);
                        coord = HexCoordinates.FromPosition(sample - worldPosition, 0, true);
                        offset = coord.ToOffsetCoordinates();
                        coord = HexCoordinates.FromOffsetCoordinates(offset.X + Data.Width / 2, offset.Z + Data.Height / 2, 0);
                        height = Mathf.Max(Data.GetElevation(coord), Data.GetWaterLevel(coord));
                        if (height > sample.y)
                        {
                            enter = step * i + refineStep * (j - 1);
                            return true;
                        }
                    }
                }
            }

            // No collision until we reached sea level, we must have hit water
            enter = planeEnter;
            return true;
        }

        private static void RepaintSceneView() => SceneView.RepaintAll();
    }
}