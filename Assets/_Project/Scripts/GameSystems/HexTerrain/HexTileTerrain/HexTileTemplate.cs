using System;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

namespace BitCraft.Tools
{
    [CreateAssetMenu(fileName = "NewHexTileTemplate", menuName = "BitCraft/HexTile Template")]
    public class HexTileTemplate : ScriptableObject
    {
        public SideDecoration[] SideDecorations => _sideDecorations;

        [NonSerialized]
        private int _topDecorationsTotalSpawnProbability;

        #region SerializeFields

        [SerializeField, ListDrawerSettings(ListElementLabelName = "GetName")]
        private StackingColumn[] _stackingColumns;

        [SerializeField, ListDrawerSettings(ListElementLabelName = "GetName")]
        private ScalingColumn[] _scalingColumns;

        [SerializeField, ListDrawerSettings(ListElementLabelName = "GetName")]
        private TopDecoration[] _topDecorations;

        [SerializeField, FormerlySerializedAs("_decorations"), ListDrawerSettings(ListElementLabelName = "GetName")]
        private SideDecoration[] _sideDecorations;

        #endregion

        #region Public Methods

        public StackingColumn GetStackingColumn(int maxHeight)
        {
            if (_stackingColumns == null || _stackingColumns.Length == 0)
            {
                return null;
            }

            StackingColumn result = null;

            foreach (var stackingColumn in _stackingColumns)
            {
                if (stackingColumn.Height <= maxHeight && (result == null || stackingColumn.Height > result.Height))
                {
                    result = stackingColumn;
                }
            }

            return result;
        }


        public ScalingColumn GetScalingColumn(int maxHeight)
        {
            if (_scalingColumns == null || _scalingColumns.Length == 0)
            {
                return null;
            }

            ScalingColumn result = null;

            foreach (var scalingColumn in _scalingColumns)
            {
                if (scalingColumn.HeightRange.x <= maxHeight && (result == null || scalingColumn.HeightRange.y > result.HeightRange.y))
                {
                    result = scalingColumn;
                }
            }

            return result;
        }

        public bool TryGetWeightedRandomTopDecoration(out TopDecoration topDecoration)
        {
            if (_topDecorations == null || _topDecorations.Length == 0)
            {
                topDecoration = null;
                return false;
            }

            if (_topDecorationsTotalSpawnProbability == 0)
            {
                _topDecorationsTotalSpawnProbability = _topDecorations.Sum(x => x.SpawnProbability);
            }

            var randomValue = Random.Range(1, _topDecorationsTotalSpawnProbability + 1);

            foreach (var item in _topDecorations)
            {
                if (randomValue <= item.SpawnProbability)
                {
                    topDecoration = item;
                    return true;
                }

                randomValue -= item.SpawnProbability;
            }

            topDecoration = null;
            return false;
        }

        #endregion

        #region Inner Classes

        [System.Serializable]
        public class StackingColumn
        {
            public GameObject Prefab => _prefab;
            public int Height => _height;
            public ClimbableSides ClimbableSides => _climbableSides;

            #region SerializeFields

            [SerializeField, TabGroup("General"), PreviewField, AssetsOnly]
            private GameObject _prefab;

            [SerializeField, TabGroup("General"), Range(1f, short.MaxValue)]
            private int _height = 1;

            [Title("Climbable sides")]
            [SerializeField, TabGroup("Climbing"), HideLabel, EnumToggleButtons]
            private ClimbableSides _climbableSides = ClimbableSides.All;

            #endregion

            #region Private Methods

            private string GetName()
            {
                if (Prefab != null)
                {
                    return Prefab.name;
                }

                return "Empty";
            }

            #endregion
        }

        [System.Serializable]
        public class ScalingColumn
        {
            public GameObject Prefab => _prefab;
            public Vector2Int HeightRange => _heightRange;
            public ClimbableSides ClimbableSides => _climbableSides;

            #region SerializeFields

            [SerializeField, TabGroup("General"), PreviewField, AssetsOnly]
            private GameObject _prefab;

            [SerializeField, TabGroup("General"), MinMaxSlider(1, short.MaxValue, true)]
            private Vector2Int _heightRange = new(1, 1);

            [Title("Climbable sides")]
            [SerializeField, TabGroup("Climbing"), HideLabel, EnumToggleButtons]
            private ClimbableSides _climbableSides = ClimbableSides.All;

            #endregion

            #region Private Methods

            private string GetName()
            {
                if (Prefab != null)
                {
                    return Prefab.name;
                }

                return "Empty";
            }

            #endregion
        }

        [System.Serializable]
        public class TopDecoration
        {
            public int SpawnProbability => _spawnProbability;
            public Vector2 YScalingRange => _yScalingRange;
            public GameObject CenterPrefab => _center;
            public GameObject NorthEastPrefab => _northEast;
            public GameObject EastPrefab => _east;
            public GameObject SouthEastPrefab => _southEast;
            public GameObject SouthWestPrefab => _southWest;
            public GameObject WestPrefab => _west;
            public GameObject NorthWestPrefab => _northWest;

            #region SerializeFields

            [SerializeField, Range(1, 100)] private int _spawnProbability = 100;
            [SerializeField, MinMaxSlider(0.1f, 10f, true)] private Vector2 _yScalingRange = Vector2.one;
            [SerializeField] private GameObject _center;
            [SerializeField] private GameObject _northEast;
            [SerializeField] private GameObject _east;
            [SerializeField] private GameObject _southEast;
            [SerializeField] private GameObject _southWest;
            [SerializeField] private GameObject _west;
            [SerializeField] private GameObject _northWest;

            #endregion

            #region Private Methods

            private string GetName()
            {
                if (CenterPrefab != null)
                {
                    return CenterPrefab.name;
                }

                return "Empty";
            }

            #endregion
        }

        [System.Serializable]
        public class SideDecoration
        {
            public GameObject Prefab => _prefab;
            public int Height => _height;
            public Vector2 SpawnRange => _spawnRange;
            public bool ShouldAttemptSpawningOnce => _shouldAttemptSpawningOnce;
            public float SpawnProbability => _spawnProbability;
            public float SpawnDensity => _spawnDensity;
            public Vector2 XOffsetRange => _xOffsetRange;
            public ScaleAxis ScaleAxis => _scaleAxis;
            public Vector2 ScaleRange => _scaleRange;

            #region SerializeFields

            [SerializeField, TabGroup("General"), PreviewField, AssetsOnly]
            private GameObject _prefab;

            [SerializeField, TabGroup("General"), Range(1, short.MaxValue)]
            private int _height = 1;

            [SerializeField, TabGroup("Spawning"), LabelText("Range"), MinMaxSlider(0f, 100f, true)]
            private Vector2 _spawnRange = new(0f, 100f);

            [SerializeField, TabGroup("Spawning"), LabelText("Attempt only once"), LabelWidth(105)]
            private bool _shouldAttemptSpawningOnce;

            [SerializeField, TabGroup("Spawning"), LabelText("Probability"), Range(0f, 100f), SuffixLabel("%", true), ShowIf(nameof(ShouldAttemptSpawningOnce))]
            private float _spawnProbability = 1f;

            [SerializeField, TabGroup("Spawning"), LabelText("Density"), Range(0f, 10f), HideIf(nameof(ShouldAttemptSpawningOnce))]
            private float _spawnDensity = 1f;

            [Title("Random x-offset")]
            [SerializeField, TabGroup("Variation"), LabelText("Range"), MinMaxSlider(-10f, 10f, true)]
            private Vector2 _xOffsetRange = Vector2.zero;

            [Title("Random scale")]
            [SerializeField, TabGroup("Variation"), LabelText("Axis"), EnumToggleButtons]
            private ScaleAxis _scaleAxis = 0;

            [SerializeField, TabGroup("Variation"), LabelText("Range"), MinMaxSlider(1f, 10f, true), HideIf("@((int)this._scaleAxis) == 0")]
            private Vector2 _scaleRange = Vector2.one;

            #endregion

            #region Private Methods

            private string GetName()
            {
                if (Prefab != null)
                {
                    return Prefab.name;
                }

                return "Empty";
            }

            #endregion
        }

        [System.Flags]
        public enum ClimbableSides
        {
            NE = 1,
            E = 2,
            SE = 4,
            SW = 8,
            W = 16,
            NW = 32,
            None = 0,
            All = NE | E | SE | SW | W | NW
        }

        [System.Flags]
        public enum ScaleAxis
        {
            X = 1,
            Y = 2
        }

        #endregion
    }
}