using UnityEditor;
using UnityEngine;
using BitCraft.Spacetime;

namespace BitCraft.HexTerrainTools
{
    public class WaterElevationEditor : StepEditor
    {
        private string[] BrushesNames { get; } = { "Set Height", "Fill", "Drain" };

        private int? _brush;
        private int Brush
        {
            get
            {
                if (!_brush.HasValue)
                {
                    _brush = EditorPrefs.GetInt($"{GetType().Name}Brush", 0);
                }

                return _brush.Value;
            }
            set
            {
                if (value == _brush)
                {
                    return;
                }

                value = Mathf.Clamp(value, 0, BrushesNames.Length - 1);
                _brush = value;
                EditorPrefs.SetInt($"{GetType().Name}Brush", value);
            }
        }

        private int? _elevation;
        private int Elevation
        {
            get
            {
                if (!_elevation.HasValue)
                {
                    _elevation = EditorPrefs.GetInt($"{GetType().Name}Elevation", 1);
                }

                return _elevation.Value;
            }
            set
            {
                if (value == _elevation)
                {
                    return;
                }

                _elevation = value;
                EditorPrefs.SetInt($"{GetType().Name}Elevation", value);
            }
        }

        public override bool OnInspectorGUI()
        {
            Brush = EditorGUILayout.Popup("Brush Type", Brush, BrushesNames);
            BrushSize = EditorGUILayout.IntSlider("Brush Size", BrushSize, 1, 64);

            EditorGUILayout.Space();
            EditorGUILayout.Space();

            switch (Brush)
            {
                case 0:
                    Elevation = EditorGUILayout.IntField("Elevation", Elevation);
                    break;
            }

            return false;
        }

        protected override bool Paint(HexCoordinates center, EventModifiers modifiers)
        {
            switch (Brush)
            {
                case 0:
                    var list = ListPool<(HexCoordinates, float)>.Get();
                    BrushUtils.WeightedCoordinatesInRadius(list, center, BrushSize);
                    Data.ChangeElevation(list, Elevation, water: true, set: true);
                    ListPool<(HexCoordinates, float)>.Add(list);
                    break;
                case 1:
                    Data.FillWater(center);
                    break;
                case 2:
                    // TODO: This should probably be implemented more intelligently
                    Data.FillWater(center, depth: 0);
                    break;
            }

            return true;
        }
    }
}