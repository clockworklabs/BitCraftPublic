using UnityEditor;
using UnityEngine;
using BitCraft.Spacetime;

namespace BitCraft.HexTerrainTools
{
    public class TerrainElevationEditor : StepEditor
    {
        private string[] BrushesNames { get; } = { "Raise & Lower", "Flatten", "Terrace", "Smooth", "Smudge", "Set Height" };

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

        private float? _brushSmoothness;
        private float BrushSmoothness
        {
            get
            {
                if (!_brushSmoothness.HasValue)
                {
                    _brushSmoothness = EditorPrefs.GetFloat($"{GetType().Name}BrushSmoothness", 0.3f);
                }

                return _brushSmoothness.Value;
            }
            set
            {
                value = Mathf.Clamp01(value);
                if (_brushSmoothness.HasValue && Mathf.Approximately(value, _brushSmoothness.Value))
                {
                    return;
                }

                _brushSmoothness = value;
                EditorPrefs.SetFloat($"{GetType().Name}BrushSmoothness", value);
            }
        }

        private int? _elevationDelta;
        private int ElevationDelta
        {
            get
            {
                if (!_elevationDelta.HasValue)
                {
                    _elevationDelta = EditorPrefs.GetInt($"{GetType().Name}ElevationDelta", 0);
                }

                return _elevationDelta.Value;
            }
            set
            {
                if (value == _elevationDelta)
                {
                    return;
                }

                value = Mathf.Clamp(value, -16, 16);
                _elevationDelta = value;
                EditorPrefs.SetInt($"{GetType().Name}ElevationDelta", value);
            }
        }

        private int? _terraceHeight;
        private int TerraceHeight
        {
            get
            {
                if (!_terraceHeight.HasValue)
                {
                    _terraceHeight = EditorPrefs.GetInt($"{GetType().Name}TerraceHeight", 0);
                }

                return _terraceHeight.Value;
            }
            set
            {
                if (value == _terraceHeight)
                {
                    return;
                }

                value = Mathf.Clamp(value, 1, 32);
                _terraceHeight = value;
                EditorPrefs.SetInt($"{GetType().Name}TerraceHeight", value);
            }
        }

        private float? _smoothAlpha;
        private float SmoothAlpha
        {
            get
            {
                if (!_smoothAlpha.HasValue)
                {
                    _smoothAlpha = EditorPrefs.GetFloat($"{GetType().Name}SmoothAlpha", 1);
                }

                return _smoothAlpha.Value;
            }
            set
            {
                if (Mathf.Approximately(value, SmoothAlpha))
                {
                    return;
                }

                value = Mathf.Clamp(value, 0, 1);
                _smoothAlpha = value;
                EditorPrefs.SetFloat($"{GetType().Name}SmoothAlpha", value);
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
            BrushSmoothness = EditorGUILayout.Slider("Brush Smoothness", BrushSmoothness, 0, 1);

            EditorGUILayout.Space();
            EditorGUILayout.Space();

            switch (Brush)
            {
                case 0:
                    ElevationDelta = EditorGUILayout.IntSlider("Delta", ElevationDelta, -16, 16);
                    break;
                case 2:
                    TerraceHeight = EditorGUILayout.IntSlider("Height", TerraceHeight, 1, 32);
                    break;
                case 3:
                    SmoothAlpha = EditorGUILayout.Slider("Alpha", SmoothAlpha, 0, 1);
                    break;
                case 4:
                    break;
                case 5:
                    Elevation = EditorGUILayout.IntField("Elevation", Elevation);
                    break;
            }

            return false;
        }

        protected override bool Paint(HexCoordinates center, EventModifiers modifiers)
        {
            var list = ListPool<(HexCoordinates, float)>.Get();
            BrushUtils.WeightedCoordinatesInRadius(list, center, BrushSize, BrushSmoothness);
            switch (Brush)
            {
                case 0:
                    Data.ChangeElevation(list, (modifiers & EventModifiers.Shift) == 0 ? ElevationDelta : -ElevationDelta);
                    break;
                case 1:
                    Data.FlattenElevation(center, list);
                    break;
                case 2:
                    Data.ChangeElevation(list, 0, TerraceHeight);
                    break;
                case 3:
                    Data.SmoothElevation(list, SmoothAlpha);
                    break;
                case 4:
                    Data.SmudgeElevation(list);
                    break;
                case 5:
                    Data.ChangeElevation(list, Elevation, set: true);
                    break;
            }
            ListPool<(HexCoordinates, float)>.Add(list);

            return true;
        }
    }
}