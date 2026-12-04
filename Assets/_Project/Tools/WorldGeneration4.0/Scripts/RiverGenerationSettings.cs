using lisandroct.Core.Utils;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0.Biomes
{
    [CreateAssetMenu(fileName = "NewRiverGenerationSettings", menuName = "BitCraft/World Generation 4.0/River Generation Settings")]
    public class RiverGenerationSettings : ScriptableObject
    {
        public int Radius => _radius;
        public AnimationCurve DepthCurve => _depthCurve;
        public float Erosion => _erosion;
        public int MinLakeCircumference => _minLakeCircumference;
        public int PathfindingNodeLimit => _pathfindingNodeLimit;
        public PathfindingCostByElevationDifferenceRange[] PathfindingCosts => _pathfindingCost;

        #region SerializeFields

        [SerializeField, Range(0, 10)] private int _radius;
        [SerializeField] private AnimationCurve _depthCurve = AnimationCurve.EaseInOut(0f, -3f, 1f, -9f);
        [SerializeField, Range(0f, 1f)] private float _erosion;
        [SerializeField, Range(1, 10000)] private int _minLakeCircumference = 100;
        [SerializeField, Min(1)] private int _pathfindingNodeLimit = 10000;
        [SerializeField] private PathfindingCostByElevationDifferenceRange[] _pathfindingCost = CreateDefaultPathfindingCosts();

        #endregion

        #region Private Methods

        private static PathfindingCostByElevationDifferenceRange[] CreateDefaultPathfindingCosts()
        {
            return new[]
            {
                new PathfindingCostByElevationDifferenceRange
                {
                    ElevationDifferenceRange = new Vector2Int(short.MinValue, -1),
                    PathfindingCosts = -10
                },
                new PathfindingCostByElevationDifferenceRange
                {
                    ElevationDifferenceRange = new Vector2Int(0, 0),
                    PathfindingCosts = 10
                },
                new PathfindingCostByElevationDifferenceRange
                {
                    ElevationDifferenceRange = new Vector2Int(1, short.MaxValue),
                    PathfindingCosts = 20
                }
            };
        }

        #endregion

        #region Public Methods

        public float GetPathFindingCosts(int elevationDifference)
        {
            foreach (var pathfindingCost in _pathfindingCost)
            {
                if (elevationDifference >= pathfindingCost.ElevationDifferenceRange.x && elevationDifference <= pathfindingCost.ElevationDifferenceRange.y)
                {
                    return pathfindingCost.PathfindingCosts;
                }
            }

            Debug.LogError($"{nameof(RiverGenerationSettings)} doesn't have have a pathfinding-cost for an elevation difference of {elevationDifference}", this);
            return 0f;
        }

        #endregion

        #region Inner Classes

        [System.Serializable]
        public class PathfindingCostByElevationDifferenceRange
        {
            [MinMax(short.MinValue, short.MaxValue)]
            public Vector2Int ElevationDifferenceRange;
            public float PathfindingCosts;
        }

        #endregion
    }
}