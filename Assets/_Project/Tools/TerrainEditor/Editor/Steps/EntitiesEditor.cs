using UnityEditor;
using UnityEngine;
using BitCraft.Spacetime;

namespace BitCraft.HexTerrainTools
{
    public class EntitiesEditor : StepEditor
    {
        protected override PaintCoordinates PaintCoordinates => PaintCoordinates.Entity;

        private SerializedProperty EntityDataProperty { get; set; }

        private bool GlobalParameters { get; set; }

        private int SelectedBrushSize { get; set; }
        protected override int BrushSize
        {
            get => GlobalParameters ? base.BrushSize : SelectedBrushSize;
            set
            {
                if (GlobalParameters)
                {
                    base.BrushSize = value;
                }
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

        private float? _brushDensity;
        private float BrushDensity
        {
            get
            {
                if (!_brushDensity.HasValue)
                {
                    _brushDensity = EditorPrefs.GetFloat($"{GetType().Name}BrushDensity", 0.3f);
                }

                return _brushDensity.Value;
            }
            set
            {
                if (_brushDensity.HasValue && Mathf.Approximately(value, _brushDensity.Value))
                {
                    return;
                }

                value = Mathf.Clamp(value, 0, 1);
                _brushDensity = value;
                EditorPrefs.SetFloat($"{GetType().Name}BrushDensity", value);
            }
        }

        private bool? _centerOnly;
        private bool CenterOnly
        {
            get
            {
                if (!_centerOnly.HasValue)
                {
                    _centerOnly = EditorPrefs.GetBool($"{GetType().Name}CenterOnly", false);
                }

                return _centerOnly.Value;
            }
            set
            {
                if (value == _centerOnly)
                {
                    return;
                }
                _centerOnly = value;
                EditorPrefs.SetBool($"{GetType().Name}CenterOnly", value);
            }
        }

        private bool? _randomRotation;
        private bool RandomRotation
        {
            get
            {
                if (!_randomRotation.HasValue)
                {
                    _randomRotation = EditorPrefs.GetBool($"{GetType().Name}RandomRotation", true);
                }

                return _randomRotation.Value;
            }
            set
            {
                if (value == _randomRotation)
                {
                    return;
                }
                _randomRotation = value;
                EditorPrefs.SetBool($"{GetType().Name}RandomRotation", value);
            }
        }

        private bool? _randomScale;
        private bool RandomScale
        {
            get
            {
                if (!_randomScale.HasValue)
                {
                    _randomScale = EditorPrefs.GetBool($"{GetType().Name}RandomScale", true);
                }

                return _randomScale.Value;
            }
            set
            {
                if (value == _randomScale)
                {
                    return;
                }
                _randomScale = value;
                EditorPrefs.SetBool($"{GetType().Name}RandomScale", value);
            }
        }

        private float? _minXZScale;
        private float MinXZScale
        {
            get
            {
                if (!RandomScale)
                {
                    return 1f;
                }

                if (!_minXZScale.HasValue)
                {
                    _minXZScale = EditorPrefs.GetFloat($"{GetType().Name}MinXZScale", 1f);
                }

                return _minXZScale.Value;
            }
            set
            {
                if (_minXZScale.HasValue && Mathf.Approximately(value, _minXZScale.Value))
                {
                    return;
                }
                _minXZScale = Mathf.Clamp(value, 0, MaxXZScale);
                EditorPrefs.SetFloat($"{GetType().Name}MinXZScale", value);
            }
        }

        private float? _maxXZScale;
        private float MaxXZScale
        {
            get
            {
                if (!RandomScale)
                {
                    return 1f;
                }

                if (!_maxXZScale.HasValue)
                {
                    _maxXZScale = EditorPrefs.GetFloat($"{GetType().Name}MaxXZScale", 1f);
                }

                return _maxXZScale.Value;
            }
            set
            {
                if (_maxXZScale.HasValue && Mathf.Approximately(value, _maxXZScale.Value))
                {
                    return;
                }
                _maxXZScale = Mathf.Clamp(value, MinXZScale, 10);
                EditorPrefs.SetFloat($"{GetType().Name}MaxXZScale", value);
            }
        }

        private float? _minYScale;
        private float MinYScale
        {
            get
            {
                if (!RandomScale)
                {
                    return 1f;
                }

                if (!_minYScale.HasValue)
                {
                    _minYScale = EditorPrefs.GetFloat($"{GetType().Name}MinYScale", 1f);
                }

                return _minYScale.Value;
            }
            set
            {
                if (_minYScale.HasValue && Mathf.Approximately(value, _minYScale.Value))
                {
                    return;
                }
                _minYScale = Mathf.Clamp(value, 0, MaxYScale);
                EditorPrefs.SetFloat($"{GetType().Name}MinYScale", value);
            }
        }

        private float? _maxYScale;
        private float MaxYScale
        {
            get
            {
                if (!RandomScale)
                {
                    return 1f;
                }

                if (!_maxYScale.HasValue)
                {
                    _maxYScale = EditorPrefs.GetFloat($"{GetType().Name}MaxYScale", 1f);
                }

                return _maxYScale.Value;
            }
            set
            {
                if (_maxYScale.HasValue && Mathf.Approximately(value, _maxYScale.Value))
                {
                    return;
                }
                _maxYScale = Mathf.Clamp(value, MinYScale, 10);
                EditorPrefs.SetFloat($"{GetType().Name}MaxYScale", value);
            }
        }

        private Editor _editor;

        private void OnEnable()
        {
            EntityDataProperty = serializedObject.FindProperty("_entityData");
        }

        private void OnDisable()
        {
            DestroyImmediate(_editor);
        }

        public override bool OnInspectorGUI()
        {
            var dirty = false;

            GlobalParameters = EditorGUILayout.Toggle("Global Parameters", GlobalParameters);
            if (GlobalParameters)
            {
                BrushSize = EditorGUILayout.IntSlider("Brush Size", BrushSize, 1, 64);
                BrushSmoothness = EditorGUILayout.Slider("Brush Smoothness", BrushSmoothness, 0, 1);
                BrushDensity = EditorGUILayout.Slider("Brush Density", BrushDensity, 0f, 1f);
                CenterOnly = EditorGUILayout.Toggle("CenterOnly", CenterOnly);
                RandomRotation = EditorGUILayout.Toggle("Randomize Rotation", RandomRotation);
                RandomScale = EditorGUILayout.Toggle("Randomize Scale", RandomScale);
                if (RandomScale)
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.PrefixLabel("Random XZ Value");
                    MinXZScale = EditorGUILayout.FloatField(MinXZScale);
                    var minXZ = MinXZScale;
                    var maxXZ = MaxXZScale;
                    EditorGUILayout.MinMaxSlider(ref minXZ, ref maxXZ, 0, 10);
                    MinXZScale = minXZ;
                    MaxXZScale = maxXZ;
                    MaxXZScale = EditorGUILayout.FloatField(MaxXZScale);
                    EditorGUILayout.EndHorizontal();

                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.PrefixLabel("Random Y Value");
                    MinYScale = EditorGUILayout.FloatField(MinYScale);
                    var minY = MinYScale;
                    var maxY = MaxYScale;
                    EditorGUILayout.MinMaxSlider(ref minY, ref maxY, 0, 10);
                    MinYScale = minY;
                    MaxYScale = maxY;
                    MaxYScale = EditorGUILayout.FloatField(MaxYScale);
                    EditorGUILayout.EndHorizontal();
                }
            }

            serializedObject.Update();

            CreateCachedEditor(EntityDataProperty.objectReferenceValue, null, ref _editor);
            if (_editor is HexTerrainEntityDataEditor editor)
            {
                dirty = editor.OnInspectorGUI(!GlobalParameters, out var brushSize);
                SelectedBrushSize = brushSize;
            }

            serializedObject.ApplyModifiedProperties();

            return dirty;
        }

        protected override bool Paint(HexCoordinates center, EventModifiers modifiers)
        {
            if (!(_editor is HexTerrainEntityDataEditor editor))
            {
                return false;
            }

            if ((modifiers & EventModifiers.Shift) == 0)
            {
                if (GlobalParameters)
                {
                    editor.Paint(Data, center, BrushSize, BrushSmoothness, BrushDensity, CenterOnly, RandomRotation,
                                 MinXZScale, MaxXZScale, MinYScale, MaxYScale);
                }
                else
                {
                    editor.Paint(Data, center);
                }
            }
            else
            {
                var all = (modifiers & EventModifiers.Control) != 0;
                if (GlobalParameters)
                {
                    editor.Erase(center, BrushSize, BrushSmoothness, all);
                }
                else
                {
                    editor.Erase(center, all);
                }
            }

            return true;
        }
    }
}