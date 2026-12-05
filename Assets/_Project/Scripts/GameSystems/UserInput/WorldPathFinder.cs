//#define DEBUG_PATHFINDING

using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft;
using System.Xml;


#if MOB_MONITOR
using BitCraft.MobMonitor;
#else
using UnityEngine;
#endif

//Pathfinding pipeline stages: 
//  1) Find on-grid path (A*) - this is where most SmallHexTile and LargeHexTile data is checked (see Note). Paving is prioritised here
//  2) Make that path off-grid (Theta*) - this has some extra logic to make sure we still prioritize paving and don't introduce undesired transitions
//  3) Find transitions and alter path to accomodate them - they are animated with root motion and must start and end a certain distance from cliffs
//  4) Cut corners - smooth out sharp turns
//  5) Slice path for pavement - splits move segments when stepping on/off paved tiles. Allows us to instantly apply/remove pavement buffs
//  6) Slice path - replace long move segments with several short ones (useful for animation, perf, move validation). Ensures no move segment is ever larger than a LargeHexTile
//Pathfinding output is a list of (position + MoveType) nodes
//  - First node is always origin of the move, MoveType == None
//  - Last node is always MoveType == FinishMove, may not be destination (see Note)
//Paths are fed into `LocalPlayerAction.FollowPathX` and "executed" by MobileEntityBehavior.
//`MobileEntityBehavior` also takes an optional callback to be triggered when move finishes (ex. opening building UI, boarding deployable, etc).
//
//Note: A* does not operate on SmallHexTiles - it operates on FloatHexTiles (sort of). Most Small tiles convert to a single Float tile, but
//        corner tiles are treated as 3 Floats - one on each Large tile that creates the corner.
//Note: A failed pathfind may still return a path. By default it tries to get as close to the target as possible. Check `result.FoundPathToTarget` to know if target will be reached.
//Note: "Normal" and nautical pathfinding are mostly the same and only differ in how they handle certain terrain. They could theoretically be merged into one
//Note: A* is "bound" to a certain area around player (rectangle-ish, centered ahead of player, scale determined by origin-destination distance)
public static partial class WorldPathFinder
{
    public const float WALK_SWIM_TRANSITION_PUNISHMENT = 0f;
    private const float DEFAULT_SPEED = 13f; //This is used to avoid precision errors, so it doesn't matter if it differs from static data

    private const int MAX_NODE_HEURISTIC_FLAT = 30; //Base node count regardless of pathfinding distance
    private const int MAX_NODE_HEURISTIC_PER_SMALL_TILE = 5; //Number of additional nodes to process per SmallHexTile (start to target distance)
    private const int MAX_NODE_WATER_TRANSITION_BONUS = 10; //Pathfinding punishes walk <--> swim transitions, so this value is added we HAVE to have a transition
    private const int MAX_NODE_LIMIT = 2000;

    private const float MAX_DISTANCE_MULTIPLIER_REVERSE = 0.3f; //How far pathfinding is allowed to go in the opposide side of start->target vector
    private const float MAX_DISTANCE_MULTIPLIER_SIDE = 0.5f; //How far pathfinding is allowed to go to a side of start->target vector
    private const float MAX_DISTANCE_MULTIPLIER_FORWARD = 0.3f; //How far pathfinding is allowed to go beyond start->target vector
    private const float MIN_TARGET_DISTANCE = 10 * 2 * HexMetrics.OuterRadius; //Minimum area to consider for short paths

    #region Misc stuff that shouldn't be here
    public static float TravelTime(FloatHexTile start, FloatHexTile end, MoveType moveType, float speed, float runningFactor)
    {
        switch (moveType)
        {
            case MoveType.StepUp:
                return MoveAnimator.STEP_UP_DURATION;
            case MoveType.Hoist1:
            case MoveType.Down1:
                return MoveAnimator.HOIST_DROP_DURATION;
            case MoveType.WalkSwimTransition:
            case MoveType.SwimHoist:
                return MoveAnimator.SWIM_HOIST_DURATION;
            case MoveType.Down1Swim:
                return MoveAnimator.DOWN1_SWIM_DURATION;
            default:
                var distance = (start.ToCenterPosition() - end.ToCenterPosition()).magnitude;
                return distance / (speed * runningFactor);
        }
    }

    public static (float, float)? TravelDistanceOnEachCell(SmallHexTile start, SmallHexTile end, int startElevation, int endElevation)
    {
        var directionNullable = start.DirectionOfNeighbor(end);
        if (!directionNullable.HasValue)
        {
            return null;
        }

        var direction = directionNullable.Value;
        var heightDiff = Mathf.Abs(startElevation - endElevation);
        static float adjustForHeight(float distance, int _heightDiff)
        {
            if (_heightDiff > 0)
            {
                return Mathf.Sqrt(Mathf.Pow(distance, 2) + Mathf.Pow(_heightDiff / 2f, 2));
            }

            return distance;
        }

        (float, float) horizontalDistances;
        if (!direction.IsPointy())
        {
            horizontalDistances = (HexMetrics.InnerRadius, HexMetrics.InnerRadius);
        }
        else if (start.IsCenter())
        {
            horizontalDistances = (3f * HexMetrics.OuterRadius, 0f);
        }
        else
        {
            var dNullable = start.DirectionOfNeighbor(start.ToLargeTileCenter());
            if (!dNullable.HasValue)
            {
                return null;
            }

            var d = dNullable.Value.Opposite();
            if (direction == d.Previous() || direction == d.Next())
            {
                horizontalDistances = (HexMetrics.OuterRadius, 2f * HexMetrics.OuterRadius);
            }
            else
            {
                horizontalDistances = (2f * HexMetrics.OuterRadius, HexMetrics.OuterRadius);
            }
        }

        return (adjustForHeight(horizontalDistances.Item1, heightDiff), adjustForHeight(horizontalDistances.Item2, heightDiff));
    }

    public static (float, float)? SpeedOnEachCoordinates(SmallHexTile start, SmallHexTile end, float totalTime)
    {
        var start13 = start.ParentLargeTile;
        var end13 = end.ParentLargeTile;
        TerrainChunks.TryGetElevation(start13, out int startElevation);
        TerrainChunks.TryGetElevation(end13, out int endElevation);

        var travelDistance = TravelDistanceOnEachCell(start, end, startElevation, endElevation);
        if (!travelDistance.HasValue)
        {
            return null;
        }

        var d1 = travelDistance.Value.Item1;
        var d2 = travelDistance.Value.Item2;
        var m1 = TerrainCell.TerrainSpeedMultiplier(TerrainChunks.IsCellSubmerged(start13));
        var m2 = TerrainCell.TerrainSpeedMultiplier(TerrainChunks.IsCellSubmerged(end13));
        return ((d1 + d2 * (m1 / m2)) / totalTime, (d2 + d1 * (m2 / m1)) / totalTime);
    }
    #endregion



    public static int GetMaxPathfindingNodes() => MAX_NODE_LIMIT;

    public struct PathfindingResult
    {
        public bool FoundPathToTarget;
        public List<PathNode> Path;
        public FloatHexTile ClosestTile;
        public PathfindingDesc Settings;

        public struct PathNode
        {
            public FloatHexTile Position;
            public MoveType MoveType;

            public PathNode(FloatHexTile position, MoveType moveType)
            {
                Position = position;
                MoveType = moveType;
            }

            public override string ToString()
            {
                return Position.ToString() + " - " + MoveType;
            }
        }
    }

    #region Pathfinding 4.0
    //Pathfinding is now a 2-step process
    //First we do reverse pathfinding on LargeHexTiles. This is fairly cheap and allows us to find an approximate path fairly quickly
    //Second we pathfind on tiles and use output of previous step as heuristic, which limits the amount of tiles we need to check

    public static List<FloatHexTile> LastPath;
    public static bool AllowStoppingOnCliffEdges;

    //private static PathFinder<LargeHexTile>.PathFinderState LargeTilePathfindingState = new PathFinder<LargeHexTile>.PathFinderState();
    private static PathFinder<FloatHexTile>.PathFinderState FloatTilePathfindingState = new PathFinder<FloatHexTile>.PathFinderState();

    private static Vector2 StartPosition;
    private static Vector2 TargetPosition;
    private static Vector2 TargetVector;
    private static float TargetDistance;
    private static bool IsInteriorStartTileWalkable;

    private static PathfindingDesc CurrentSettings;
    private static List<MovementSpeed> CurrentSpeedSettings;

    private static WorldRegionState CachedRegion;
    private static void UpdateCachedValues()
    {
        CachedRegion = WorldRegionState.Region;
        CurrentSpeedSettings = LocalPlayerSpeedSettings();
    }

    private static void InitLocalValues(FloatHexTile startTile, FloatHexTile targetTile)
    {
        StartPosition = startTile.ToCenterPositionVector2();
        TargetPosition = targetTile.ToCenterPositionVector2();
        TargetVector = TargetPosition - StartPosition;
        TargetDistance = Mathf.Max(MIN_TARGET_DISTANCE, TargetVector.magnitude);
        IsInteriorStartTileWalkable = IsInteriorTileWalkable(startTile.ParentSmallTile);
    }

    private static void ResetValues()
    {
        AllowStoppingOnCliffEdges = false;
    }

    private static PathfindingResult PathfindInternal(
        FloatHexTile startTile,
        FloatHexTile targetTile,
        PathfindingDesc settings,
        bool checkLightCache,
        float maxCliffHeight = 1,
        int maxNodes = -1,
        float distanceFromTarget = 1,
        HashSet<SmallHexTile> allTargetTiles = null,
        Func<FloatHexTile, SmallHexTile, bool> shouldContinue = null
    )
    {
        UpdateCachedValues();
        //Leaving this here for now as it's helpful for reproducing issues
        // DAB Note: need a better way to do that... but that's way too much traces coming from all the mobs
        if (!settings.IsPet())
        {
            Log.Verbose($"Pathfind new {startTile}, new {targetTile} (cliff height: {maxCliffHeight}, world {CachedRegion.RegionWidthChunks}x{CachedRegion.RegionHeightChunks}[{CachedRegion.RegionIndex}], {allTargetTiles?.Count ?? 0} target tile(s): {allTargetTiles?.Aggregate("", (a, b) => a + ", " + b) ?? null})");
        }

        //System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
        //sw.Start();

#if DEBUG_PATHFINDING
        LastInput = new PathfindingInput()
        {
            StartTile = startTile,
            TargetTile = targetTile,
            Settings = settings,
            CheckLightCache = checkLightCache,
            MaxCliffHeight = maxCliffHeight,
            MaxNodes = maxNodes,
            DistanceFromTarget = distanceFromTarget,
            AllTargetTiles = allTargetTiles,
        };
        LastOutput = new PathfindingOutput();
#endif

        try
        {
            if (startTile == targetTile)
            {
                ResetValues();
                return new PathfindingResult()
                {
                    FoundPathToTarget = true,
                    Path = new List<PathfindingResult.PathNode>(1) { new PathfindingResult.PathNode(targetTile, MoveType.None) },
                    ClosestTile = targetTile,
                    Settings = settings
                };
            }

            CurrentSettings = settings;
            InitLocalValues(startTile, targetTile);

            if (!IsInteriorStartTileWalkable && !IsInteriorTileWalkable(targetTile.ParentSmallTile)) //Only allow moving out of an unwalkable tile if target is walkable
            {
                ResetValues();
                return new PathfindingResult()
                {
                    FoundPathToTarget = false,
                    Path = new List<PathfindingResult.PathNode>(1) { new PathfindingResult.PathNode(startTile, MoveType.None) },
                    Settings = settings
                };
            }

            if (maxNodes <= 0)
            {
                maxNodes = GetMaxPathfindingNodes();
            }
            shouldContinue ??= (_, _) => false;

            //LargeTilePathfindingState.Reset();
            FloatTilePathfindingState.Reset();

            var startCell = startTile.ParentLargeTile;
            var targetCell = targetTile.ParentLargeTile;
            var targetSmallTile = targetTile.ParentSmallTile;
            var pathfindingTarget = targetSmallTile.IsCorner ? FloatTileForCornerSmallTilePolygon(targetSmallTile, targetTile.PolygonOnCornerPieces()) : new FloatHexTile(targetSmallTile);

            var startCellShouldSwim = ShouldSwim(startCell);
            var targetCellShouldSwim = ShouldSwim(targetCell);

            ////Pathfinding runs in reverse so that distance can be used as heuristic for next step
            //var chunkCells = PathFinder<LargeHexTile>.Walk(targetCell,
            //    cell => HScoreLargeTile(cell, startCell, startCellShouldSwim),
            //    cell => EdgesForLargeTile(cell, settings),
            //    cell => cell != startCell,
            //    maxNodes, /*max nodes*/
            //    LargeTilePathfindingState
            //);

            #region Debug
            //Leaving this here as it's useful for debugging
            //var pathLarge = PathFinder<LargeHexTile>.PathToNode(targetCell, chunkCells[startCell], LargeTilePathfindingState);
            //Dbg.DrawPath(pathLarge, Color.yellow);
            #endregion

            FloatHexTile? closestTileNullable = null;
            float closestTileDistance = float.MaxValue;
            int closestElevationDiff = 0;
            var startTileOwnerEntityId = FootprintTileState.GetOwnerEntityId(startTile.ParentSmallTile);
            TerrainChunks.TryGetElevation(targetTile.ParentLargeTile, out int targetElevation);
            var dimension = Dimensions.CurrentDimension;
            var nodes = PathFinder<FloatHexTile>.Walk(
                startTile,
                cell => HScoreSmallTile(cell, targetTile, targetCellShouldSwim),
                cell => EdgesForSmallTile(cell, dimension, settings, checkLightCache),
                cell =>
                {
                    var cellSmall = cell.ParentSmallTile;
                    if (HasHitboxFootprint(cellSmall) && FootprintTileState.GetOwnerEntityId(cellSmall) != startTileOwnerEntityId)
                    {
                        return true;
                    }
                    if (shouldContinue(cell, cellSmall))
                    {
                        return true;
                    }

                    TerrainChunks.TryGetElevation(cell.ParentLargeTile, out int cellElevation);
                    if (allTargetTiles == null)
                    {
                        var elevationDiff = Mathf.Abs(cellElevation - targetElevation);
                        var distance = cell.DistanceTo(pathfindingTarget);
                        if ((distance < closestTileDistance) ||
                            (distance == closestTileDistance && elevationDiff < closestElevationDiff && closestElevationDiff > maxCliffHeight))
                        {
                            closestTileNullable = cell;
                            closestTileDistance = distance;
                            closestElevationDiff = elevationDiff;
                        }
                    }
                    else
                    {
                        foreach (var target in allTargetTiles)
                        {
                            TerrainChunks.TryGetElevation(target.ParentLargeTile, out int curTargetElevation);
                            var elevationDiff = Mathf.Abs(cellElevation - curTargetElevation);
                            var distance = cell.DistanceTo(target);
                            if ((distance < closestTileDistance) ||
                                (distance == closestTileDistance && elevationDiff < closestElevationDiff && closestElevationDiff > maxCliffHeight))
                            {
                                closestTileNullable = cell;
                                closestTileDistance = distance;
                                closestElevationDiff = elevationDiff;
                            }
                        }
                    }

                    return closestTileDistance > distanceFromTarget | closestElevationDiff > maxCliffHeight;
                },
                maxNodes, /*max nodes*/
                FloatTilePathfindingState
            );

#if DEBUG_PATHFINDING
            LastOutput.AStarNodes = nodes;
            LastOutput.FloatTileState = FloatTilePathfindingState;
#endif

            if (!closestTileNullable.HasValue)
            {
                ResetValues();
                return new PathfindingResult()
                {
                    FoundPathToTarget = false,
                    Path = new List<PathfindingResult.PathNode>() { new PathfindingResult.PathNode(startTile, MoveType.None) },
                    ClosestTile = startTile,
                    Settings = settings
                };
            }

            var closestTile = closestTileNullable.Value;
            var targetNode = nodes[closestTile];
            var pathGrid = PathFinder<FloatHexTile>.PathToNode(startTile, targetNode, FloatTilePathfindingState);
            AssertPathValidity(pathGrid, a => a, "Grid");
#if DEBUG_PATHFINDING
            LastOutput.PathOnGrid = pathGrid;
#endif

            float playerRadius = HexMetrics.InnerRadius / 2;
            var ogmTarget = CalculateOgmTargetTile(targetTile, closestTile, playerRadius, distanceFromTarget, allTargetTiles, false);
            var ogmPath = GetOffGridPath(startTile, ogmTarget, pathGrid, playerRadius, distanceFromTarget, settings, IsTileWalkable, false);
            LastPath = ogmPath;
            AssertPathValidity(ogmPath, a => a, "Off-grid");
#if DEBUG_PATHFINDING
            LastOutput.PathThetaStar = ogmPath;
#endif

            var path = PostProcessPath(ogmPath, playerRadius, settings, IsTileWalkable, false);

            //sw.Stop();
            //Debug.Log(sw.ElapsedMilliseconds);

            //BitCraft.MapToolsRenderer.Instance.GeneratePathfindingChunkCellOutputMesh(LargeTilePathfindingState.ClosedDict);
            //BitCraft.MapToolsRenderer.Instance.GeneratePathfindingChunkCellOutputMesh(SmallTilePathfindingState.ClosedDict);
            //BitCraft.MapToolsRenderer.Instance.GeneratePathfindingTileOutputMesh();

            ResetValues();
            return new PathfindingResult()
            {
                FoundPathToTarget = path.Count > 0 && FinalDistanceToTarget(path[^1].Position, targetTile, allTargetTiles) <= distanceFromTarget + 0.001f && closestElevationDiff <= maxCliffHeight,
                Path = path,
                ClosestTile = closestTile,
                Settings = settings
            };
        }
        catch (Exception e)
        {
            throw new Exception($"Failed to find path from {startTile} to {targetTile}: {e.Message}\r\n{e.StackTrace}", e);
        }
        finally
        {
#if DEBUG_PATHFINDING
            PdbgDraw();
#endif
        }
    }

    public static PathfindingResult ShortestPath(FloatHexTile startTile, FloatHexTile targetTile, PathfindingDesc pathfindingSettings = null)
    {
        if (pathfindingSettings == null)
        {
            pathfindingSettings = LocalPlayerSettings();
        }

        var result = PathfindInternal(startTile, targetTile, pathfindingSettings, false, distanceFromTarget: 0);
        return result;
    }

    public static PathfindingResult ShortestPathToNeighbor(
        FloatHexTile startTile,
        SmallHexTile targetTile,
        float maxCliffHeight = 1,
        int maxNodes = -1,
        HashSet<SmallHexTile> offLimits = null,
        float distanceFromTarget = 1
    )
    {
        var result = PathfindInternal(startTile, (FloatHexTile)targetTile, LocalPlayerSettings(), false, maxCliffHeight, maxNodes, distanceFromTarget, null, (_, cell) =>
        {
            return offLimits != null && offLimits.Contains(cell);
        });
        return result;
    }

    public static PathfindingResult ShortestPathToOneOfNeighbors(
        FloatHexTile startTile,
        SmallHexTile targetTile,
        HashSet<SmallHexTile> allTargetTiles,
        float maxCliffHeight = 1,
        HashSet<SmallHexTile> offLimits = null,
        float distanceFromTarget = 1,
        Func<FloatHexTile, bool> isInvalidDestination = null
    )
    {
        var result = PathfindInternal(startTile, (FloatHexTile)targetTile, LocalPlayerSettings(), false, maxCliffHeight, distanceFromTarget: distanceFromTarget, allTargetTiles: allTargetTiles, shouldContinue: (floatTile, cell) =>
        {
            return (offLimits != null && offLimits.Contains(cell)) || (isInvalidDestination != null && isInvalidDestination(floatTile));
        });
        return result;
    }



    #region Nautical pathfinding
    private static PathfindingResult PathfindNauticalInternal(
        FloatHexTile startTile,
        FloatHexTile targetTile,
        PathfindingDesc settings,
        int maxNodes = 10000,
        float distanceFromTarget = 1,
        HashSet<SmallHexTile> allTargetTiles = null,
        Func<FloatHexTile, SmallHexTile, bool> shouldContinue = null
    )
    {
        UpdateCachedValues();
        //Leaving this here for now as it's helpful for reproducing issues
        if (!settings.IsPet())
        {
            Log.Verbose($"Pathfind new {startTile}, new {targetTile} (world {CachedRegion.RegionWidthChunks}x{CachedRegion.RegionHeightChunks}[{CachedRegion.RegionIndex}], {allTargetTiles?.Count ?? 0} target tile(s): {allTargetTiles?.Aggregate("", (a, b) => a + ", " + b) ?? null})");
        }

        //System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
        //sw.Start();

#if DEBUG_PATHFINDING
        LastInput = new PathfindingInput()
        {
            StartTile = startTile,
            TargetTile = targetTile,
            Settings = settings,
            MaxNodes = maxNodes,
            DistanceFromTarget = distanceFromTarget,
            AllTargetTiles = allTargetTiles,
        };
        LastOutput = new PathfindingOutput();
#endif

        try
        {
            if (startTile == targetTile)
            {
                ResetValues();
                return new PathfindingResult()
                {
                    FoundPathToTarget = true,
                    Path = new List<PathfindingResult.PathNode>(1) { new PathfindingResult.PathNode(targetTile, MoveType.None) },
                    ClosestTile = targetTile,
                    Settings = settings
                };
            }

            CurrentSettings = settings;
            InitLocalValues(startTile, targetTile);

            if (maxNodes <= 0)
            {
                maxNodes = GetMaxPathfindingNodes();
            }
            shouldContinue ??= (_, _) => false;

            //LargeTilePathfindingState.Reset();
            FloatTilePathfindingState.Reset();

            var startCell = startTile.ParentLargeTile;
            var targetCell = targetTile.ParentLargeTile;
            var targetSmallTile = targetTile.ParentSmallTile;
            var pathfindingTarget = targetSmallTile.IsCorner ? FloatTileForCornerSmallTilePolygon(targetSmallTile, targetTile.PolygonOnCornerPieces()) : new FloatHexTile(targetSmallTile);

            ////Pathfinding runs in reverse so that distance can be used as heuristic for next step
            //var chunkCells = PathFinder<LargeHexTile>.Walk(targetCell,
            //    cell => HScoreLargeTile(cell, startCell, true),
            //    cell => EdgesForLargeTile(cell, settings),
            //    cell => cell != startCell,
            //    maxNodes, /*max nodes*/
            //    LargeTilePathfindingState
            //);

            FloatHexTile? closestTileNullable = null;
            float closestTileDistance = float.MaxValue;
            TerrainChunks.TryGetElevation(targetTile.ParentLargeTile, out int targetElevation);

            var nodes = PathFinder<FloatHexTile>.Walk(
                startTile,
                cell => HScoreSmallTile(cell, targetTile, true),
                cell => EdgesForWaterTile(cell, settings),
                cell =>
                {
                    var cellSmall = cell.ParentSmallTile;
                    if (HasHitboxFootprint(cellSmall) || shouldContinue(cell, cellSmall))
                    {
                        return true;
                    }

                    if (allTargetTiles == null)
                    {
                        var distance = cell.DistanceTo(pathfindingTarget);
                        if (distance < closestTileDistance)
                        {
                            closestTileNullable = cell;
                            closestTileDistance = distance;
                        }
                    }
                    else
                    {
                        foreach (var target in allTargetTiles)
                        {
                            var distance = cell.DistanceTo(target);
                            if (distance < closestTileDistance)
                            {
                                closestTileNullable = cell;
                                closestTileDistance = distance;
                            }
                        }
                    }

                    return closestTileDistance > distanceFromTarget;
                },
                maxNodes, /*max nodes*/
                FloatTilePathfindingState
            );

#if DEBUG_PATHFINDING
            LastOutput.AStarNodes = nodes;
            LastOutput.FloatTileState = FloatTilePathfindingState;
#endif

            if (!closestTileNullable.HasValue)
            {
                ResetValues();
                return new PathfindingResult()
                {
                    FoundPathToTarget = false,
                    Path = new List<PathfindingResult.PathNode>() { new PathfindingResult.PathNode(startTile, MoveType.None) },
                    ClosestTile = startTile,
                    Settings = settings
                };
            }

            var closestTile = closestTileNullable.Value;
            var targetNode = nodes[closestTile];
            var pathGrid = PathFinder<FloatHexTile>.PathToNode(startTile, targetNode, FloatTilePathfindingState);
            AssertPathValidity(pathGrid, a => a, "Grid");
#if DEBUG_PATHFINDING
            LastOutput.PathOnGrid = pathGrid;
#endif

            float playerRadius = HexMetrics.InnerRadius;
            var ogmTarget = CalculateOgmTargetTile(targetTile, closestTile, playerRadius, distanceFromTarget, allTargetTiles, true);
            var ogmPath = GetOffGridPath(startTile, ogmTarget, pathGrid, playerRadius, distanceFromTarget, settings, IsTileWalkableNautical, true);
            LastPath = ogmPath;
            AssertPathValidity(ogmPath, a => a, "Off-grid");
#if DEBUG_PATHFINDING
            LastOutput.PathThetaStar = ogmPath;
#endif

            var path = PostProcessPath(ogmPath, playerRadius, settings, IsTileWalkableNautical, true);

            //sw.Stop();
            //Debug.Log(sw.ElapsedMilliseconds);

            //BitCraft.MapToolsRenderer.Instance.GeneratePathfindingChunkCellOutputMesh(LargeTilePathfindingState.ClosedDict);
            //BitCraft.MapToolsRenderer.Instance.GeneratePathfindingChunkCellOutputMesh(SmallTilePathfindingState.ClosedDict);
            //BitCraft.MapToolsRenderer.Instance.GeneratePathfindingTileOutputMesh();

            ResetValues();
            return new PathfindingResult()
            {
                FoundPathToTarget = path.Count > 0 && FinalDistanceToTarget(path[^1].Position, targetTile, allTargetTiles) <= distanceFromTarget + 0.001f,
                Path = path,
                ClosestTile = closestTile,
                Settings = settings
            };
        }
        catch (Exception e)
        {
            throw new Exception($"Failed to find path from {startTile} to {targetTile}: {e.Message}\r\n{e.StackTrace}", e);
        }
        finally
        {
#if DEBUG_PATHFINDING
            PdbgDraw();
#endif
        }
    }

    public static PathfindingResult ShortestNauticalPath(FloatHexTile startTile, FloatHexTile targetTile)
    {
        var result = PathfindNauticalInternal(startTile, targetTile, DeployableSettings, distanceFromTarget: 0);
        return result;
    }

    public static PathfindingResult ShortestNauticalPathToNeighbor(FloatHexTile startTile, SmallHexTile targetTile)
    {
        var result = PathfindNauticalInternal(startTile, (FloatHexTile)targetTile, DeployableSettings);
        return result;
    }

    public static PathfindingResult ShortestNauticalPathToRange(FloatHexTile startTile, SmallHexTile targetTile, HashSet<SmallHexTile> allTargetTiles, float distanceFromTarget)
    {
        var result = PathfindNauticalInternal(startTile, (FloatHexTile)targetTile, DeployableSettings, 10000, distanceFromTarget);
        return result;
    }

    private static IEnumerable<PathFinder<FloatHexTile>.Edge> EdgesForWaterTile(FloatHexTile tile, PathfindingDesc settings)
    {
        var largeTile = tile.ParentLargeTile;
        var cellWaterLevel = TerrainChunks.GetWaterLevelInt(largeTile);

        foreach (var neighbor in NeighborsForTile(tile, tile.ParentSmallTile))
        {
            var (neighborSmallTile, neighborLargeTile) = neighbor.ParentSmallAndLargeTiles();

            if (!Dimensions.IsInBounds(neighborSmallTile) | !IsTileInRange(neighborSmallTile))
            {
                continue;
            }

            if (!IsInteriorTileWalkable(neighborSmallTile)) //NEVER go outside interiors. This also works as edge-of-world check
            {
                continue;
            }

            var neighborTerrainChunk = TerrainChunks.GetTerrainChunk(neighborLargeTile);
            if (neighborTerrainChunk == null)
            {
                continue; // Edge going out of current chunks
            }
            int neighborIndex = neighborTerrainChunk.GetIndex(neighborLargeTile);
            int neighborElevation = neighborTerrainChunk.GetElevation(neighborIndex);
            int neighborWaterLevel = neighborTerrainChunk.GetWaterLevelInt(neighborIndex);
            bool neighborIsSubmerged = neighborWaterLevel > neighborElevation;

            if (!neighborIsSubmerged || HasHitboxFootprint(neighborSmallTile) || IsImpassableWaterCliff(cellWaterLevel, neighborWaterLevel, settings) ||
                !CanWalkInWater(WaterDepth(neighborElevation, neighborWaterLevel), settings))
            {
                continue;
            }

            PathFinder<FloatHexTile>.Edge x;
            x.Distance = TravelDistanceNeighborTile(tile, neighbor, neighborSmallTile, neighborTerrainChunk.GetWaterBodyType(neighborIndex), WaterDepth(neighborElevation, neighborWaterLevel));
            x.Value = neighbor;
            yield return x;
        }
    }

    private static bool IsTileWalkableNautical(SmallHexTile tile)
    {
        return !HasHitboxFootprint(tile);
    }

    private static FloatHexTile CalculateOgmTargetTile(FloatHexTile originalTarget, FloatHexTile lastTile, float playerRadius, float distanceFromTarget, HashSet<SmallHexTile> allTargetTiles, bool isNautical)
    {
        var lastSmall = lastTile.ParentSmallTile;
        if (allTargetTiles == null || allTargetTiles.Count == 0)
        {
            var targetSmall = originalTarget.ParentSmallTile;
            if (targetSmall == lastSmall)
            {
                if (!targetSmall.IsCorner || //If we're not on a corner we just need to be on the same small tile
                    originalTarget.IsCenterOfSmallTile || //Edge case - we don't care which side of corner we're on if we need to reach its center
                    originalTarget.PolygonOnCornerPieces() == lastTile.PolygonOnCornerPieces()) //If we end on a corner we need to make sure we're on the correct sub-tile
                {
                    return originalTarget;
                }
            }
        }
        else
        {
            foreach (var targetSmall in allTargetTiles)
            {
                if (targetSmall == lastSmall)
                {
                    return new FloatHexTile(targetSmall);
                }
            }
        }
        //When pathfinder can't find path to target it returns closest node to target.
        //This method returns a point WITHIN that tile that's closest to target but not too close so player doesn't clip into objects
        if (lastSmall.IsCorner && IsUnwalkableCorner(lastSmall, isNautical))
        {
            return lastTile; //Don't mess with unwalkable corners
        }
        if (lastTile.DistanceTo(originalTarget) <= distanceFromTarget)
        {
            return lastTile; //We're close enough
        }

        var centerPos = lastTile.ToCenterPositionVector2();
        var targetPos = originalTarget.ToCenterPositionVector2();
        var dir = (targetPos - centerPos).normalized;
        if (!BitCraft.HexTerrain.TryTileRayIntersection(centerPos, dir, out var tileEdge))
        {
            //Target center is on top of (or within 1e-5 of) the tile center, so there is no direction to
            //push the target along. The tile itself is already the best answer we have.
            return lastTile;
        }
        var distanceToEdge = (tileEdge - centerPos).magnitude;
        if (distanceToEdge < playerRadius) //Shouldn't be possible, but neither was phasing through walls
        {
            return lastTile;
        }
        var newTarget = centerPos + dir * (distanceToEdge - playerRadius - 0.01f);
        return FloatHexTile.FromPosition(newTarget, originalTarget.Dimension);
    }

    private static float FinalDistanceToTarget(FloatHexTile tile, FloatHexTile targetTile, HashSet<SmallHexTile> allTargetTiles)
    {
        if (allTargetTiles == null || allTargetTiles.Count == 0)
        {
            return tile.DistanceTo(targetTile);
        }
        else
        {
            float min = float.MaxValue;
            foreach (var t in allTargetTiles)
            {
                min = Mathf.Min(min, tile.DistanceTo(t));
            }
            return min;
        }
    }
    #endregion



    #region Theta*
    private static List<FloatHexTile> GetOffGridPath(FloatHexTile startTile, FloatHexTile targetTile, List<FloatHexTile> pathGrid, float playerRadius, float distanceFromTarget,
        PathfindingDesc settings, Func<SmallHexTile, bool> isTileWalkable, bool isNautical)
    {
        if (pathGrid == null)
        {
            return new List<FloatHexTile>(0);
        }

        // Reset per-search terrain data even when the entire path is in one small tile.
        ThetaStarProcessedTiles.Clear();
        ThetaStarTerrain.Clear();
        ThetaStarPavedTiles.Clear();
        ThetaStarTileShouldSwim.Clear();

        List<FloatHexTile> pathOffGrid;
        if (pathGrid.Count > 1)
        {
            pathOffGrid = MakePathOffGrid(targetTile, pathGrid, playerRadius, settings, isTileWalkable, isNautical);
        }
        else //Player walking within small tile
        {
            if (startTile == targetTile)
            {
                pathOffGrid = new List<FloatHexTile>(1) { startTile };
            }
            else
            {
                if (!CircleCast(startTile, targetTile, playerRadius,
                    (s, e) => CanTransitionSmallTile(s, e, isTileWalkable),
                    (s, e, p1, p2) => CanTransitionLargeTile(s, e, isNautical, settings)))
                {
                    return new List<FloatHexTile>(0);
                }
                pathOffGrid = new List<FloatHexTile>(2) { startTile, targetTile };
            }
        }

        //Ensure we stop far enough from target
        float curDistanceFromTarget = pathOffGrid[pathOffGrid.Count - 1].DistanceTo(targetTile);
        if (curDistanceFromTarget > distanceFromTarget + 0.001f)
        {
            Vector2 p1 = pathOffGrid[pathOffGrid.Count - 2].ToCenterPositionVector2();
            Vector2 p2 = pathOffGrid[pathOffGrid.Count - 1].ToCenterPositionVector2();
            float diff = curDistanceFromTarget - distanceFromTarget;
            float len = pathOffGrid[pathOffGrid.Count - 2].DistanceTo(pathOffGrid[pathOffGrid.Count - 1]);
            Vector2 r = Vector2.Lerp(p1, p2, 1f - diff / len);
            pathOffGrid[pathOffGrid.Count - 1] = FloatHexTile.FromPosition(r, startTile.Dimension);
        }

        return pathOffGrid;
    }

    private static Dictionary<long, bool> ThetaStarProcessedTiles = new Dictionary<long, bool>(1000);
    private static Dictionary<long, bool> ThetaStarPavedTiles = new Dictionary<long, bool>(1000);
    private static Dictionary<LargeHexTile, (int elevation, int waterLevel, int playerElevation, bool isSubmerged)> ThetaStarTerrain = new Dictionary<LargeHexTile, (int, int, int, bool)>(1000);
    private static Dictionary<long, bool> ThetaStarTileShouldSwim = new Dictionary<long, bool>(1000);
    private static List<FloatHexTile> MakePathOffGrid(FloatHexTile target, List<FloatHexTile> path, float playerRadius, PathfindingDesc settings,
        Func<SmallHexTile, bool> isTileWalkable, bool isNautical)
    {
        //Theta* with a few custom bells and whistles

        //'target' is added to the path. 'start' is already part of the path
        var r = new List<FloatHexTile>(path.Count / 2);
        var start = path[0];
        r.Add(start);
        int lastAddedIndex = 0;
        var lastAddedTile = start; //start and path[0] are the same tile, so you're guaranteed a circle cast
        var lastTile = path[1];
        int expectedWaterTransitions = 0; //We should make sure not to add any extra walk<->swim transitions. This counter keeps track of A* transitions and uses it when simplifying path

        #region Helper methods
        Func<SmallHexTile, SmallHexTile, bool> canTransitionSmallTile = (start, next) => CanTransitionSmallTile(start, next, isTileWalkable);
        HexTerrain.RaycastOnGridDelegate<LargeHexTile> canTransitionLargeTile = (start, next, p1, p2) => CanTransitionLargeTile(start, next, isNautical, settings);
        Func<SmallHexTile, SmallHexTile, bool> areAllTilesPaved = (start, next) =>
        {
            var hashNext = next.GetLongHashCode();
            if (!ThetaStarPavedTiles.TryGetValue(hashNext, out var isPaved))
            {
                var pavement = PavedTileState.GetComponentAtLocation(next);
                isPaved = pavement != null;
                ThetaStarPavedTiles.Add(hashNext, isPaved);
            }

            return isPaved;
        };
        int countWaterTransitions(FloatHexTile start, FloatHexTile end, bool isNautical)
        {
            int curWaterTransitions = 0;
            HexTerrain.RaycastOnLargeGrid(start.ToCenterPositionVector2(), end.ToCenterPositionVector2(), start.Dimension, (a, b, p1, p2) =>
            {
                if (!isNautical)
                {
                    if (ThetaStarGetShouldSwim(a) != ThetaStarGetShouldSwim(b))
                    {
                        curWaterTransitions++;
                    }
                }
                else
                {
                    if (ThetaStarGetIsSubmerged(a) != ThetaStarGetIsSubmerged(b))
                    {
                        curWaterTransitions++;
                    }
                }
                return true;
            });
            return curWaterTransitions;
        }
        void addPathNode(FloatHexTile tile)
        {
            r.Add(tile);
            lastAddedTile = tile;
            expectedWaterTransitions = 0;
        }
        void processNextTile(FloatHexTile prevTile, FloatHexTile nextTile, bool isNautical)
        {
            //Keep track of how many water transitions there are as a result of A* pathfinding to make sure we don't exceed that number
            if (!isNautical && ThetaStarGetShouldSwim(prevTile) != ThetaStarGetShouldSwim(nextTile))
            {
                expectedWaterTransitions++;
            }
        }
        bool doesSegmentHaveOverlappingTransitions(FloatHexTile start, FloatHexTile end)
        {
            //We want Theta* to avoid making paths that have overlapping transitions as those look buggy.
            //This method is used to determine when one transition starts before another one ends and prevents that from happening

            Vector2 prevTransitionEnd = Vector2.zero;
            return !BitCraft.HexTerrain.RaycastOnLargeGrid(start.ToCenterPositionVector2(), end.ToCenterPositionVector2(), start.Dimension,
                (startTile, endTile, startPos, endPos) =>
                {
                    if (DoTilesRequirePathTransition(startTile, endTile, settings, out var startOffset, out var endOffset, out var transitionType))
                    {
                        if (!BitCraft.HexTerrain.LargeTileRayIntersection(startPos, endPos, endTile, out var point))
                        {
                            // Once in a blue moon startPos ends up exactly on the edge of next tile.
                            // Retry from slightly farther back to make the intersection unambiguous.
                            startPos += startPos - endPos;
                            if (!BitCraft.HexTerrain.LargeTileRayIntersection(startPos, endPos, endTile, out point))
                            {
                                // An uncertain transition boundary cannot be used for a Theta* shortcut.
                                return false;
                            }
                        }

                        if (startOffset > (prevTransitionEnd - point).magnitude + 0.1f) //This transition starts befor another one ends or too close to it
                        {
                            return false;
                        }

                        prevTransitionEnd = point + (endPos - startPos).normalized * endOffset;
                    }
                    return true;
                });
        }
        bool checkSegmentCircleCast(FloatHexTile start, FloatHexTile end, bool isNautical)
        {
            if (!CircleCast(start, end, playerRadius, canTransitionSmallTile, canTransitionLargeTile)) //Obstacle in the way
            {
                return false;
            }
            else if (countWaterTransitions(start, end, isNautical) > expectedWaterTransitions) //Discourage water transitions
            {
                return false;
            }
            else if (doesSegmentHaveOverlappingTransitions(start, end)) //Avoid overlapping transitions
            {
                return false;
            }
            return true;
        }
        #endregion

        processNextTile(start, lastTile, isNautical);
        bool hasPavedTiles = PavedTileState.GetComponentAtLocation(lastAddedTile.ParentSmallTile) != null;
        int lastValidIndex = 0;
        //bool wasNodeAdded = false;
        while (lastAddedIndex < path.Count - 1)
        {
            lastValidIndex = lastAddedIndex + 1; //We can always go to the next node
            //Find the furthest point we can raycast to
            for (int i = lastValidIndex + 1; i < path.Count; i++)
            {
                var curTile = path[i];

                //Used to prevent unnecessary water transitions
                processNextTile(lastTile, curTile, isNautical);

                if (!checkSegmentCircleCast(lastAddedTile, curTile, isNautical)) //Obstacle or unnecessary water transition in the way
                {
                    continue;
                }
                else if (hasPavedTiles &&  //We're on paved path. Ensure we prioritize staying on it
                    RayCast(lastAddedTile, curTile, areAllTilesPaved)) //Check if all tiles are paved (otherwise we're either transitioning onto unpaved tiles or there are unpaved tiles as a result of path optimization)
                {
                    lastValidIndex = i;
                }
                else
                {
                    lastValidIndex = i;
                    if (PavedTileState.GetComponentAtLocation(curTile.ParentSmallTile) != null)  //Transitioning onto a paved tile. Ensure node is added
                    {
                        hasPavedTiles = true;
                    }
                }
            }

            lastTile = lastAddedTile = path[lastValidIndex];
            addPathNode(lastTile);
            lastAddedIndex = lastValidIndex;
            if (lastValidIndex < path.Count - 1) //Make sure we don't miss any water transitions
            {
                processNextTile(lastTile, path[lastValidIndex + 1], isNautical);
            }
        }

        processNextTile(lastTile, target, isNautical);
        if (checkSegmentCircleCast(r[^2], target, isNautical))
        {
            r[^1] = target;
        }
        else
        {
            r.Add(target);
        }

        #region Debug
        //const float elevation = 23;
        //foreach (var kvp in ThetaStarProcessedTiles)
        //{
        //    SmallHexTile tile = SmallHexTile.FromHashCode(kvp.Key);
        //    var p = tile.ToCenterPosition() + Vector3.up * elevation;
        //    const float size = 2;
        //    var off1 = new Vector3(size, 0, size);
        //    var off2 = new Vector3(-size, 0, size);
        //    Color col = kvp.Value ? Color.green : Color.red;
        //    Debug.DrawLine(p + off1, p - off1, col, 5f);
        //    Debug.DrawLine(p + off2, p - off2, col, 5f);
        //}

        //for (int i = 1; i < path.Count; i++)
        //{
        //    var p1 = path[i - 1].ToCenterPosition() + Vector3.up * elevation;
        //    var p2 = path[i].ToCenterPosition() + Vector3.up * elevation;
        //    Debug.DrawLine(p1, p2, Color.red, 5f);
        //}
        //for (int i = 1; i < path.Count; i++)
        //{
        //    var p1 = ((FloatHexTile)path[i - 1]).ToCenterPosition() + Vector3.up * elevation;
        //    var p2 = ((FloatHexTile)path[i]).ToCenterPosition() + Vector3.up * elevation;
        //    Debug.DrawLine(p1, p2, Color.yellow, 5f);
        //}

        //for (int i = 1; i < r.Count; i++)
        //{
        //    var p1 = r[i - 1].ToCenterPosition() + Vector3.up * elevation;
        //    var p2 = r[i].ToCenterPosition() + Vector3.up * elevation;
        //    Debug.DrawLine(p1, p2, Color.blue, 5f);
        //}
        #endregion

        return r;
    }

    private static bool CanTransitionSmallTile(SmallHexTile start, SmallHexTile next, Func<SmallHexTile, bool> isTileWalkable)
    {
        var chunk = next.ChunkCoordinates;
        if (chunk.Dimension != Dimensions.OVERWORLD)
        {
            if (chunk.X != 0 | chunk.Z != 0)
            {
                return false;
            }
        }
        else if (chunk.X < CachedRegion.RegionMinChunkX | chunk.Z < CachedRegion.RegionMinChunkZ | chunk.X > CachedRegion.RegionMaxChunkX | chunk.Z > CachedRegion.RegionMaxChunkZ)
        {
            return false;
        }

        //Walkable
        var hashNext = next.GetLongHashCode();
        if (!ThetaStarProcessedTiles.TryGetValue(hashNext, out var walkable))
        {
            walkable = isTileWalkable(next);
            ThetaStarProcessedTiles.Add(hashNext, walkable);
        }

        return walkable;
    }

    private static bool CanTransitionLargeTile(LargeHexTile start, LargeHexTile next, bool isNautical, PathfindingDesc settings)
    {
        var chunk = next.ChunkCoordinates;
        if (chunk.Dimension != Dimensions.OVERWORLD)
        {
            return chunk.X == 0 & chunk.Z == 0;
        }
        if (chunk.X < CachedRegion.RegionMinChunkX | chunk.Z < CachedRegion.RegionMinChunkZ | chunk.X > CachedRegion.RegionMaxChunkX | chunk.Z > CachedRegion.RegionMaxChunkZ)
        {
            return false;
        }

        //Cliffs
        (var startElevation, var startWaterLevel, var startPlayerElevation, var startIsSubmerged) = ThetaStarGetTerrainData(start);
        (var nextElevation, var nextWaterLevel, var nextPlayerElevation, var nextIsSubmerged) = ThetaStarGetTerrainData(next);

        if (isNautical)
        {
            return nextIsSubmerged && !IsImpassableWaterCliff(startWaterLevel, nextWaterLevel, settings) &&
                CanWalkInWater(WaterDepth(nextElevation, nextWaterLevel), settings);
        }

        if (IsImpassableCliff(startPlayerElevation, nextPlayerElevation, startIsSubmerged, nextIsSubmerged, startWaterLevel, nextWaterLevel, settings) |
            !CanWalkInWater(WaterDepth(nextPlayerElevation, nextWaterLevel), settings))
        {
            return false;
        }

        return true;
    }

    private static (int elevation, int waterLevel, int playerElevation, bool isSubmerged) ThetaStarGetTerrainData(LargeHexTile tile)
    {
        if (!ThetaStarTerrain.TryGetValue(tile, out var terrainData))
        {
            TerrainChunks.ElevationAndWaterLevelInt(tile, out terrainData.elevation, out terrainData.waterLevel);
            terrainData.playerElevation = TerrainChunks.PlayerSurfaceElevationInt(terrainData.elevation, terrainData.waterLevel);
            terrainData.isSubmerged = terrainData.waterLevel > terrainData.elevation;
            ThetaStarTerrain.Add(tile, terrainData);
        }
        return terrainData;
    }

    private static bool ThetaStarGetShouldSwim(FloatHexTile tile)
    {
        var largeTile = tile.ParentLargeTile;
        return ThetaStarGetShouldSwim(largeTile);
    }

    private static bool ThetaStarGetShouldSwim(LargeHexTile largeTile)
    {
        var hash = largeTile.GetHashCode();
        if (!ThetaStarTileShouldSwim.TryGetValue(hash, out var nextShouldSwim))
        {
            nextShouldSwim = ShouldSwim(largeTile);
            ThetaStarTileShouldSwim.Add(hash, nextShouldSwim);
        }
        return nextShouldSwim;
    }

    private static bool ThetaStarGetIsSubmerged(LargeHexTile largeTile)
    {
        return ThetaStarGetTerrainData(largeTile).isSubmerged;
    }

    private static bool CircleCast(FloatHexTile start, FloatHexTile end, float radius, Func<SmallHexTile, SmallHexTile, bool> canTransitionOnSmallTiles,
        HexTerrain.RaycastOnGridDelegate<LargeHexTile> canTransitionOnLargeTiles)
    {
        var coordStart = start.ToCenterPositionVector2();
        var coordEnd = end.ToCenterPositionVector2();
        return HexTerrain.CircleCastOnLargeGrid(coordStart, coordEnd, start.Dimension, radius, canTransitionOnLargeTiles) &&
            HexTerrain.CircleCastOnGrid(coordStart, coordEnd, start.Dimension, radius, canTransitionOnSmallTiles);
    }

    private static bool RayCast(FloatHexTile start, FloatHexTile end, Func<SmallHexTile, SmallHexTile, bool> canTransitionOnTiles)
    {
        var coordStart = start.ToCenterPositionVector2();
        var coordEnd = end.ToCenterPositionVector2();
        return HexTerrain.RaycastOnGrid(coordStart, coordEnd, start.Dimension, canTransitionOnTiles);
    }

    private static List<PathfindingResult.PathNode> CutCorners(List<PathfindingResult.PathNode> path, float playerRadius,
        Func<SmallHexTile, bool> isTileWalkable, bool isNautical, PathfindingDesc settings)
    {
        //Detects when there's a sharp corner in path and "smoothes" it by cutting it

        const float MIN_CORNER_ANGLE_TO_CUT = 10f; //Only check/cut nodes that create significant angles in path
        const float MIN_CUT_DISTANCE = 0.5f; //Don't create segments less than this distance
        const float MAX_CUT_DISTANCE = 20f; //Cuts that are too long wouldn't make path look much better, but will take a lot of iterations to process
        const float MIN_SEGMENT_DISTANCE = 0.1f; //Discard nodes that create short segments
        const float MIN_SEGMENT_DISTANCE_SQR = MIN_SEGMENT_DISTANCE * MIN_SEGMENT_DISTANCE;
        const float STEPS_PER_SEGMENT = 5; //How many points along the segment to check

        float playerRadiusSqr = playerRadius * playerRadius;
        uint dimension = path[0].Position.Dimension;

        #region Helper methods
        Func<SmallHexTile, SmallHexTile, bool> canTransitionSmallTile = (start, next) => CanTransitionSmallTile(start, next, isTileWalkable);
        HexTerrain.RaycastOnGridDelegate<LargeHexTile> canTransitionLargeTile = (start, next, p1, p2) =>
        {
            if (!CanTransitionLargeTile(start, next, isNautical, settings))
            {
                return false;
            }

            if (!HexTerrain.LargeTileRayIntersection(p1, p2, next, out var point))
            {
                // Once in a blue moon p1 ends up exactly on the edge of the next tile.
                // Retry from slightly farther back to make the intersection unambiguous.
                p1 += p1 - p2;
                if (!HexTerrain.LargeTileRayIntersection(p1, p2, next, out point))
                {
                    // Corner cutting is an optional smoothing pass. If the raycast and intersection
                    // calculations disagree at a tile edge, retain the original valid path instead.
                    return false;
                }
            }
            var nextCenter = next.ToCenterPosition2();
            var pointRelative = point - nextCenter;
            for (int i = 0; i < 6; i++)
            {
                var vert = HexMetrics.LargeHexTileCorners2D[i];
                if ((pointRelative - vert).sqrMagnitude < playerRadiusSqr && IsUnwalkableCorner(SmallHexTile.FromPosition(nextCenter + vert, next.Dimension)))
                {
                    //Player is too close to a cliff
                    return false;
                }
            }

            //Make sure we don't introduce transitions
            if (DoTilesRequirePathTransition(start, next, settings, out var _, out var _, out var _))
            {
                return false;
            }

            return true;
        };
        bool canCutPath(Vector2 start, Vector2 end)
        {
            if (!BitCraft.HexTerrain.CircleCastOnGrid(start, end, dimension, playerRadius, canTransitionSmallTile))
            {
                return false;
            }
            if (!BitCraft.HexTerrain.RaycastOnLargeGrid(start, end, dimension, canTransitionLargeTile))
            {
                //Since we can make some assumptions about the path, we don't need to circlecast on large grid.
                //Instead we raycast and check how close player is to cliffs at intersection points
                return false;
            }
            return true;
        }
        #endregion

        List<PathfindingResult.PathNode> r = new List<PathfindingResult.PathNode>(path.Count * 2);
        r.Add(path[0]);
        Vector2 lastAdded = path[0].Position.ToCenterPositionVector2();
        int i = 1;

        if (path.Count > 2 && path[1].Position.ParentSmallTile == path[0].Position.ParentSmallTile &&
            path[1].MoveType == MoveType.Walk && path[2].MoveType == MoveType.Walk && //Don't "optimize" transitions
            (path.Count > 3 || path[0].Position.ParentSmallTile != path[^1].Position.ParentSmallTile)) //Don't "optimize" paths within the same small tile
        {
            //Pathfinding is taking us to tile center. This most often happens with hold-to-move around corners so to avoid weird paths we replace tile center with tile edge
            var pathDirection = (path[2].Position.ToCenterPositionVector2() - path[1].Position.ToCenterPositionVector2()).normalized;
            //When path[1] and path[2] sit on the same position the direction normalizes to zero and there is
            //no edge to move to - leave path[1] as-is and let the generic loop below handle it.
            if (BitCraft.HexTerrain.TryTileRayIntersection(path[1].Position.ToCenterPositionVector2(), pathDirection, out var ip))
            {
                var ipTile = FloatHexTile.FromPosition(ip, dimension);
                r.Add(new PathfindingResult.PathNode(ipTile, MoveType.Walk));
                lastAdded = ipTile.ToCenterPositionVector2();
                i = 2; //Skip first point since it's already processed
            }
        }

        for (; i < path.Count - 1; i++)
        {
            var v1 = lastAdded;
            var v2 = path[i].Position.ToCenterPositionVector2();
            var v3 = path[i + 1].Position.ToCenterPositionVector2();
            var d1 = v1 - v2;
            var d2 = v3 - v2;

            bool didCut = false;
            bool isNodePartOfTransition = path[i].MoveType != MoveType.Walk || path[i + 1].MoveType != MoveType.Walk;
            float cornerAngle = Vector2.Angle(-d1, d2);
            if (!isNodePartOfTransition && //Don't cut transitions
                cornerAngle > MIN_CORNER_ANGLE_TO_CUT) //Noticeable turn in path. Cut the corner
            {
                float maxDistance1 = d1.magnitude; //Use all available distance for segments whose other node was already inserted
                bool canUseFullLengthOfSecondSegment = i == path.Count - 2 || //We can assume next segment won't be cut either if this is the end of the path...
                    (i < path.Count - 2 && path[i + 2].MoveType != MoveType.Walk); //... or if the next segment is a transition
                float maxDistance2 = d2.magnitude / (canUseFullLengthOfSecondSegment ? 1f : 2f); //Otherwise cut at most half of next segment to leave subsequent corner enough segment to work with

                d1.Normalize();
                d2.Normalize();
                maxDistance1 = Mathf.Min(maxDistance1, MAX_CUT_DISTANCE);
                maxDistance2 = Mathf.Min(maxDistance2, MAX_CUT_DISTANCE);
                float maxCutDistance = ((v2 + d1 * maxDistance1) - (v2 + d2 * maxDistance2)).magnitude;

                //Discard nodes that create very short segments
                if (maxDistance1 < MIN_SEGMENT_DISTANCE || maxDistance2 < MIN_SEGMENT_DISTANCE || maxCutDistance < MIN_CUT_DISTANCE)
                {
                    continue;
                }

                int bestj1 = 0;
                int bestj2 = 0;
                float bestScore = -1f;

                //Find best cut possible by picking a few points on each segment and evaluating resulting cuts
                for (int j1 = 1; j1 <= STEPS_PER_SEGMENT; j1++)
                {
                    var ip1 = v2 + d1 * (j1 * maxDistance1 / STEPS_PER_SEGMENT);
                    for (int j2 = 1; j2 <= STEPS_PER_SEGMENT; j2++)
                    {
                        var ip2 = v2 + d2 * (j2 * maxDistance2 / STEPS_PER_SEGMENT);
                        if (canCutPath(ip1, ip2))
                        {
                            //An "ideal" cut would create an isoscelese triangle (cut one corner into two half-corners).
                            //However, in some cases there can be significantly longer cuts that create "irregular" triangles, but make overall path look better.
                            //To handle the second case while prioritizing the first one, we determine "value" (score) of the cut using both distance and angles it creates.
                            //Distance is normalized over the longest possible cut to bring it into a predictable range (from 0 to 1).
                            //For angles, we calculate the two new angles created by this cut and diff them. The greater the difference, the lower the "value" of the cut.

                            float distance = (ip1 - ip2).magnitude;
                            float distanceScore = distance / maxCutDistance;

                            if (distance < MIN_CUT_DISTANCE)
                            {
                                continue;
                            }

                            var av1 = ip2 - ip1;
                            var av2 = v2 - ip1;
                            var bv1 = ip1 - ip2;
                            var bv2 = v2 - ip2;
                            float angle1 = Vector2.Angle(av1, av2);
                            float angle2 = Vector2.Angle(bv1, bv2);
                            float angleDiff = Mathf.Abs(angle1 - angle2);
                            float angleScore = 1f - angleDiff / 30f;

                            float score = distanceScore + angleScore / 4f; //Encourage cuts that have the biggest distance and disourage cuts that are too sharp
                            if (score > bestScore)
                            {
                                bestScore = score;
                                bestj1 = j1;
                                bestj2 = j2;
                            }
                        }
                        else
                        {
                            break; //If a check to current point fails, we can assume that so will all subsequent checks, so we can break out of the loop
                        }
                    }
                }

                //Cut corner
                if (bestScore > 0)
                {
                    var ip1 = v2 + d1 * (bestj1 * maxDistance1 / STEPS_PER_SEGMENT);
                    var ip2 = v2 + d2 * (bestj2 * maxDistance2 / STEPS_PER_SEGMENT);

                    if ((lastAdded - ip1).sqrMagnitude > 0.1f) //Otherwise zigzaggy paths add same point twice
                    {
                        FloatHexTile f1 = FloatHexTile.FromPosition(ip1, dimension);
                        r.Add(new PathfindingResult.PathNode(f1, MoveType.Walk));
                        lastAdded = ip1;
                    }

                    if (i != path.Count - 2 || path[i].Position.ParentSmallTile != path[i + 1].Position.ParentSmallTile) //Otherwise we'd end up going across a tile and have to come back to reach destination
                    {
                        FloatHexTile f2 = FloatHexTile.FromPosition(ip2, dimension);
                        r.Add(new PathfindingResult.PathNode(f2, MoveType.Walk));
                        lastAdded = ip2;
                    }

                    didCut = true;
                }
            }

            if (!didCut && (v2 - lastAdded).sqrMagnitude > MIN_SEGMENT_DISTANCE_SQR) //Either path can't be cut, or the turn isn't sharp enough to require a cut
            {
                r.Add(path[i]);
                lastAdded = v2;
            }
        }

        //Add final node
        var lastPath = path[path.Count - 1];
        if (lastPath.MoveType != MoveType.Walk ||
            (r[^1].Position.ToCenterPositionVector2() - lastPath.Position.ToCenterPositionVector2()).sqrMagnitude > 0.2f || //Otherwise we end up with a short slice
            r.Count == 1)
        {
            r.Add(lastPath);
        }
        else if (r[^1].MoveType == MoveType.Walk) //Only merge last slice if previous one wasn't a transition - otherwise we'd end removing the transition
        {
            r[^1] = lastPath;
        }
        else { } //Otherwise we have a tiny move segment after a transition. We can ignore it

        #region Debug
        //const float elevation = 23;
        //for (int i = 1; i < r.Count; i++)
        //{
        //    var p1 = r[i - 1].ToCenterPosition() + Vector3.up * elevation;
        //    var p2 = r[i].ToCenterPosition() + Vector3.up * elevation;
        //    Debug.DrawLine(p1, p2, i % 2 == 0 ? Color.yellow : Color.green, 5f);
        //}
        #endregion

        return r;
    }
    #endregion



    #region Post processing
    private static List<PathfindingResult.PathNode> PostProcessPath(List<FloatHexTile> path, float playerRadius,
        PathfindingDesc settings, Func<SmallHexTile, bool> isTileWalkable, bool isNautical)
    {
        if (path.Count == 0)
        {
            return new List<PathfindingResult.PathNode>(0);
        }
        if (path.Count == 2 && path[0] == path[1])
        {
            path.RemoveAt(1);
        }
        if (path.Count == 1)
        {
            return new List<PathfindingResult.PathNode>(1) { new PathfindingResult.PathNode(path[0], MoveType.None) };
        }

        EnsureMinDistanceFromImpassableCliffs(ref path, settings, isNautical);
        if (path.Count == 0)
        {
            return new List<PathfindingResult.PathNode>(0);
        }

        List<PathfindingResult.PathNode> climbPath = DetectTransitions(path, playerRadius, settings);
        AssertPathValidity(climbPath, a => a.Position, "Transition");
#if DEBUG_PATHFINDING
        LastOutput.ClimbPath = climbPath;
#endif
        List<PathfindingResult.PathNode> smoothPath = CutCorners(climbPath, playerRadius, isTileWalkable, isNautical, settings);
        AssertPathValidity(smoothPath, a => a.Position, "Smooth");
#if DEBUG_PATHFINDING
        LastOutput.SmoothPath = smoothPath;
#endif
#if !MOB_MONITOR
        smoothPath = SlicePathForPavement(smoothPath);
        AssertPathValidity(smoothPath, a => a.Position, "Pavement Sliced");
#if DEBUG_PATHFINDING
        LastOutput.PavementPath = smoothPath;
#endif
#endif
        List<PathfindingResult.PathNode> slicedPath = SlicePath(smoothPath);
        AssertPathValidity(slicedPath, a => a.Position, "Sliced");
#if DEBUG_PATHFINDING
        LastOutput.SlicedPath = slicedPath;
#endif
        if (UseDeployableCliffTransitions(settings))
        {
            //Climb labels protect the path during processing; deployables still execute normal walks.
            for (int i = 1; i < slicedPath.Count; i++)
            {
                var node = slicedPath[i];
                if (node.MoveType == MoveType.StepUp || node.MoveType == MoveType.Hoist1 || node.MoveType == MoveType.Down1)
                {
                    node.MoveType = MoveType.Walk;
                    slicedPath[i] = node;
                }
            }
        }
        return slicedPath;
    }

    private static bool UseDeployableCliffTransitions(PathfindingDesc settings)
    {
#if MOB_MONITOR
        return false;
#else
        var deployable = DeployableEntity.Local?.Description;
        return deployable != null && (deployable.MovementType is MovementType.Ground or MovementType.Amphibious) &&
            settings.Id == deployable.PathfindingId && !settings.IsPet();
#endif
    }

    private static void EnsureMinDistanceFromImpassableCliffs(ref List<FloatHexTile> path, PathfindingDesc settings, bool isNautical)
    {
        const float MIN_DISTANCE_FROM_IMPASSABLE_CLIFF = 0.5f;

        //This is a loop because the entire last segment might be too close to an impassable cliff
        int loopCounter = 100; //Infinite loop precaution
        while (path.Count > 1 & loopCounter-- > 0)
        {
            var lastTile = path[^1];
            var lastPos = lastTile.ToCenterPositionVector2();
            var dimension = lastTile.Dimension;
            var lastLargeTile = LargeHexTile.FromPosition(lastPos, dimension);
            var (p, d) = HexTerrain.NearestPointToLargeHexTileEdge(lastPos, lastLargeTile);

            if (d >= MIN_DISTANCE_FROM_IMPASSABLE_CLIFF - 0.01f)
            {
                break; //We're far enough from tile edges
            }

            var smallTile = SmallHexTile.FromPosition(p, dimension);
            if (smallTile.IsCorner)
            {
                if (!IsUnwalkableCorner(smallTile, isNautical))
                {
                    break; //We can stop on this corner
                }
            }
            else
            {
                var dirFromCenter = p - lastLargeTile.ToCenterPosition2();
                var otherLargeTile = LargeHexTile.FromPosition(p + dirFromCenter, dimension);
                if (isNautical
                    ? CanTransitionLargeTile(lastLargeTile, otherLargeTile, true, settings)
                    : !IsImpassableCliff(lastLargeTile, otherLargeTile, settings))
                {
                    break; // We can stop on this edge
                }
            }

            //We're too close to an impassable corner / edge.
            var prevTile = path[^2];
            var prevPos = prevTile.ToCenterPositionVector2();
            var dirToPrevTile = prevPos - lastPos;
            var segmentMag = dirToPrevTile.magnitude;
            dirToPrevTile /= segmentMag;
            float distanceToSubtract;
            var intersectionVec = lastPos - p;
            var intersectionVecMag = intersectionVec.magnitude;
            if (intersectionVecMag < 0.05f) //Last point is right on the edge
            {
                distanceToSubtract = MIN_DISTANCE_FROM_IMPASSABLE_CLIFF + 0.01f;
            }
            else
            {
                intersectionVec /= intersectionVecMag;
                var angleMultiplier = Mathf.Abs(Vector2.Dot(intersectionVec, dirToPrevTile));
                distanceToSubtract = (MIN_DISTANCE_FROM_IMPASSABLE_CLIFF - d + 0.01f) / angleMultiplier;
            }
            if (distanceToSubtract > segmentMag)
            {
                //There is no point on this segment that's far enough from impassable corner / edge.
                //Remove this node and run again
                path.RemoveAt(path.Count - 1);
            }
            else
            {
                //Update last node to be further from cliff. Note that loop will run again in case we're now close to another impassable cliff
                var newPos = lastPos + dirToPrevTile * distanceToSubtract;
                var newTile = FloatHexTile.FromPosition(newPos, dimension);
                path[^1] = newTile;
            }
        }

        if (path.Count == 1)
        {
            //There is no point along path that's far enough from impassable corners / edges. Can happen with very small paths
            path.Clear();
        }
    }

    private static List<PathfindingResult.PathNode> CurPathfindingTransitionsList;
    private static List<PathfindingResult.PathNode> DetectTransitions(List<FloatHexTile> path, float playerRadius, PathfindingDesc settings)
    {
        //In this context "transition" == climb that's part of pathfinding (hop, drop1) OR changing between walking and swimming
        //In terms of animation it's all the states that have root motion and lock player's movement for the duration of that state

        //Looks through "flat" path, detects climbs and other transitions and creates a new path that includes move types
        if (settings.IsNautical)
        {
            return path.Select((a) => new PathfindingResult.PathNode(a, MoveType.Walk)).ToList();
        }

        //Raycasts each path segment and figures out when player should switch from walking to climbing / swimming
        var start = path[0];
        uint dimension = start.Dimension;
        var startLarge = start.ParentLargeTile;
        List<PathfindingResult.PathNode> r = new List<PathfindingResult.PathNode>(path.Count * 3 / 2);
        CurPathfindingTransitionsList = r;
        r.Add(new PathfindingResult.PathNode(start, MoveType.None));
        for (int i = 1; i < path.Count; i++)
        {
            bool wasSegmentSplit = false;
            Vector2 splitPoint = default;

            var end = path[i];
            var coordEnd = end.ToCenterPositionVector2();
            var prevPathNode = r[^1];
            var prevTilePosition = prevPathNode.Position.ToCenterPositionVector2();
            if ((prevTilePosition - coordEnd).sqrMagnitude < 0.2f && i != path.Count - 1)
            {
                //This path segment is very small (probably due to transitions). We should skip it and potentially adjust previous node
                if (prevPathNode.MoveType == MoveType.Walk) //Don't adjust transitions
                {
                    r[^1] = new PathfindingResult.PathNode(end, prevPathNode.MoveType);
                }
                continue;
            }

            var endLarge = end.ParentLargeTile;
            if (startLarge != endLarge || i == path.Count - 1) //Last segment should check ahead a bit to avoid player moving up/down without playing transition animation
            {
                var coordStart = start.ToCenterPositionVector2();
                var dir = (coordEnd - coordStart).normalized;

                void splitPath(Vector2 tileIntersectionPoint, uint dimension, float startOffset, float endOffset, MoveType moveType)
                {
                    var r = CurPathfindingTransitionsList;
                    var climbStartPoint = tileIntersectionPoint - dir * startOffset;
                    var climbEndPoint = tileIntersectionPoint + dir * endOffset;

                    float transitionDistance = startOffset + endOffset;
                    float transitionDistanceSqr = transitionDistance * transitionDistance;

                    #region Transition start point
                    if (startOffset * startOffset > (tileIntersectionPoint - prevTilePosition).sqrMagnitude + 0.00001f)
                    {
                        //`climbStartPoint` is outside of current segment (further than previous path node). We need to either move previous node or adjust `climbEndPoint`
                        if (prevPathNode.MoveType != MoveType.Walk)
                        {
                            //Can't move transitions or start point
                            endOffset += startOffset - (tileIntersectionPoint - prevTilePosition).magnitude;
                        }
                        else
                        {
                            //Adjust previous path point to accomodate this transition. Things to keep in mind:
                            //- We can't move start point
                            //- Previous path segment may be another transition, in which case we can't move it either
                            //- We'd like to maintain `endOffset` whenever possible, so we should try to find a point along existing segment that's `startOffset` distance away
                            //- `startOffset + endOffset` should remain unchanged

                            var prevPrevTile = r[^2].Position; //`if` branch above ensures there's 2 or more elements in `r` (starting element is always MoveType.None)
                            var prevPrevTilePos = prevPrevTile.ToCenterPositionVector2();
                            if ((prevPrevTilePos - climbEndPoint).sqrMagnitude < transitionDistanceSqr)
                            {
                                var l1 = prevPrevTile.ParentLargeTile;
                                var l2 = LargeHexTile.FromPosition(climbEndPoint, dimension);
                                if (l1 == l2 || (DoTilesRequirePathTransition(l1, l2, CurrentSettings, out var _, out var _, out var moveType2) && moveType2 == moveType))
                                {
                                    //Previous segment completely falls inside the circle that's centered on `climbEndPoint` and has a radius of `transitionDistance`.
                                    //That means there's no point along previous segment that would allow for `startOffset`.
                                    //We COULD try to keep further "reverting" the path, but each extra node adds complexity and, frankly, this is a pretty rare edge case
                                    //So instead we just remove previous node to take up as much `startOffset` as possible and move the rest to `endOffset`
                                    r.RemoveAt(r.Count - 1);
                                    endOffset += startOffset - (tileIntersectionPoint - prevPrevTilePos).magnitude;
                                    climbEndPoint = tileIntersectionPoint + dir * endOffset;
                                }
                                else
                                {
                                    //Removing previous node would result in illegal transition (elevation diff greater than current transition can allow).
                                    //In this case it's easier and safer to leave path unchanged.
                                    //Sure, transition may look a bit off, but it's usually hard to notice and at least player won't rubber-band
                                }
                            }
                            else
                            {
                                //There exists a point along previous segment that would allow `startOffset` for this transition. We need to calculate it
                                Vector2 existingSegmentVec = prevPrevTilePos - prevTilePosition;
                                climbStartPoint = MathUtil.CircleRayIntersection(climbEndPoint, transitionDistanceSqr, prevTilePosition, existingSegmentVec.normalized);

                                var l1 = LargeHexTile.FromPosition(climbStartPoint, dimension);
                                var l2 = LargeHexTile.FromPosition(climbEndPoint, dimension);
                                if (l1 == l2 || (DoTilesRequirePathTransition(l1, l2, CurrentSettings, out var _, out var _, out var moveType2) && moveType2 == moveType))
                                {
                                    //Adjust previous path node to end at that point
                                    var climbStartTile = FloatHexTile.FromPosition(climbStartPoint, dimension);
                                    r[^1] = new PathfindingResult.PathNode(climbStartTile, prevPathNode.MoveType);
                                }
                                else
                                {
                                    //Removing previous node would result in illegal transition (elevation diff greater than current transition can allow).
                                    //In this case it's easier and safer to leave path unchanged.
                                    //Sure, transition may look a bit off, but it's usually hard to notice and at least player won't rubber-band
                                }
                            }
                        }
                    }
                    else
                    {
                        //`climbStartPoint` is on current segment. Nothing special about it, we just need to split the segment
                        var climbStartTile = FloatHexTile.FromPosition(climbStartPoint, dimension);
                        r.Add(new PathfindingResult.PathNode(climbStartTile, MoveType.Walk));
                    }
                    #endregion

                    #region Transition end point
                    //Leaving this as it may become relevant later
                    //if (endOffset * endOffset > (coordEnd - tileIntersectionPoint).sqrMagnitude + 0.00001f && i < path.Count - 1)
                    //{
                    //    //This segment ends too soon - we don't have room to do full transition. Pick next segment and find an end point on it
                    //    Vector2 nextSegmentVec = path[i + 1].ToCenterPositionVector2() - tileIntersectionPoint;
                    //    climbEndPoint = MathUtil.CircleRayIntersection(climbStartPoint, transitionDistanceSqr, tileIntersectionPoint, nextSegmentVec.normalized);
                    //}
                    var climbEndTile = FloatHexTile.FromPosition(climbEndPoint, dimension);
                    r.Add(new PathfindingResult.PathNode(climbEndTile, moveType));
                    #endregion

                    wasSegmentSplit = true;
                    splitPoint = tileIntersectionPoint;

                    prevPathNode = r[^1];
                    prevTilePosition = prevPathNode.Position.ToCenterPositionVector2();
                }

                var raycastEnd = coordEnd;
                if (i == path.Count - 1 && !AllowStoppingOnCliffEdges)
                {
                    //Last node should check ahead to make sure player isn't stopping too close to a transition-able cliff
                    //If that happens there's no harm in player transitioning and stopping slightly ahead of where they clicked
                    raycastEnd += dir * (playerRadius / 2f);
                }

                HexTerrain.RaycastOnLargeGrid(coordStart, raycastEnd, start.Dimension, (startTile, endTile, startPos, endPos) =>
                {
                    if (DoTilesRequirePathTransition(startTile, endTile, CurrentSettings, out float startOffset, out float endOffset, out MoveType moveType))
                    {
                        if (!BitCraft.HexTerrain.LargeTileRayIntersection(startPos, endPos, endTile, out var point))
                        {
                            // Once in a blue moon startPos ends up exactly on the edge of next tile.
                            // Retry from slightly farther back to make the intersection unambiguous.
                            startPos += startPos - endPos;
                            if (!BitCraft.HexTerrain.LargeTileRayIntersection(startPos, endPos, endTile, out point))
                            {
                                throw new Exception("Intersection expected");
                            }
                        }

                        splitPath(point, startTile.Dimension, startOffset, endOffset, moveType);
                    }

                    return true;
                });
            }

            if (!wasSegmentSplit)
            {
                r.Add(new PathfindingResult.PathNode(end, MoveType.Walk));
            }
            else
            {
                //If this segment was split there's a chance new "end" point is further than the original one
                //In that case original end should be ignored to avoid character briefly "looping back" before stopping / continuing walking in the right direction
                var lastPoint = r[^1].Position.ToCenterPositionVector2();
                if ((splitPoint - lastPoint).sqrMagnitude < (splitPoint - end.ToCenterPositionVector2()).sqrMagnitude - 0.5f) //Sub 0.5 to avoid small segments
                {
                    r.Add(new PathfindingResult.PathNode(end, MoveType.Walk));
                }
            }

            start = end;
            startLarge = endLarge;
        }

        CurPathfindingTransitionsList = null;
        return r;
    }

    public static bool DoTilesRequireTransition(LargeHexTile startTile, LargeHexTile endTile, PathfindingDesc settings,
        out float startOffset, out float endOffset, out MoveType transitionType)
    {
        return DoTilesRequireTransition(startTile, endTile, settings, false, out startOffset, out endOffset, out transitionType);
    }

    private static bool DoTilesRequirePathTransition(LargeHexTile startTile, LargeHexTile endTile, PathfindingDesc settings,
        out float startOffset, out float endOffset, out MoveType transitionType)
    {
        //These temporary labels are only for path processing, not direct hold-to-move execution.
        return DoTilesRequireTransition(startTile, endTile, settings, UseDeployableCliffTransitions(settings), out startOffset, out endOffset, out transitionType);
    }

    private static bool DoTilesRequireTransition(LargeHexTile startTile, LargeHexTile endTile, PathfindingDesc settings, bool deployableCliffs,
        out float startOffset, out float endOffset, out MoveType transitionType)
    {
        if (!settings.RequiresTransitions && !deployableCliffs)
        {
            startOffset = 0f;
            endOffset = 0f;
            transitionType = MoveType.None;
            return false;
        }

        const float STEP_UP_TRANSITION_DISTANCE = 3.85f / 2f;
        const float CLIMB_DISTANCE_FROM_CLIFF = 7.5f / 2f; //Half-amount of hoist animation forward move (from Blender) * character scale
        const float WALK_TO_SWIM_TRANSITION_DISTANCE = 11.4f / 2f; //Half-amount of shortest transition animation's (swim_to_walk) forward move (from Blender) * character scale
        const float SWIM_TO_WALK_TRANSITION_DISTANCE = 9.7f / 2f; //Half-amount of shortest transition animation's (swim_to_walk) forward move (from Blender) * character scale
        const float DOWN1_SWIM_TRANSITION_DISTANCE = 9.4f / 2f; //Half-amount of shortest transition animation's (swim_to_walk) forward move (from Blender) * character scale
        const float SWIM_HOIST_TRANSITION_DISTANCE = 4.5f / 2f; //Half-amount of HOISTSWIM_START + HOISTSWIM_END forward move (from Blender) * character scale

        var startChunk = TerrainChunks.GetTerrainChunk(startTile.ChunkCoordinates);
        var endChunk = TerrainChunks.GetTerrainChunk(endTile.ChunkCoordinates);
        if (startChunk == null || endChunk == null)
        {
            startOffset = 0f;
            endOffset = 0f;
            transitionType = MoveType.None;
            return false;
        }

        var startIndex = startChunk.GetIndex(startTile);
        var endIndex = startChunk.GetIndex(endTile);
        var startElevation = startChunk.GetElevation(startIndex);
        var startWaterLevel = startChunk.GetWaterLevelInt(startIndex);
        var endElevation = endChunk.GetElevation(endIndex);
        var endWaterLevel = endChunk.GetWaterLevelInt(endIndex);

        var elevationDiff = endElevation - startElevation;
        var startDepth = WaterDepth(startElevation, startWaterLevel);
        var endDepth = WaterDepth(endElevation, endWaterLevel);
        var shouldSwimOnStartTile = ShouldSwim(startDepth);
        var shouldSwimOnEndTile = ShouldSwim(endDepth);

        if (!shouldSwimOnStartTile && !shouldSwimOnEndTile)
        {
            bool requiresClimb = deployableCliffs
                ? (elevationDiff > PlayerSettings.MaxWalkElevation || elevationDiff < PlayerSettings.MinWalkElevation) &&
                    elevationDiff <= settings.MaxClimbUpElevation && elevationDiff >= settings.MaxClimbDownElevation
                : ShouldTransitionOnCliff(elevationDiff, settings);
            if (requiresClimb)
            {
                //Climb / hoist / hop / drop
                var climbSettings = deployableCliffs ? PlayerSettings : settings;
                //Mounts may climb higher than players; reuse the largest player climb's geometry in that case.
                int climbElevation = Mathf.Clamp(Mathf.RoundToInt(elevationDiff), climbSettings.MaxClimbDownElevation, climbSettings.MaxClimbUpElevation);
                transitionType = climbSettings.GetMoveType(climbElevation);
                if (transitionType == MoveType.StepUp)
                {
                    startOffset = STEP_UP_TRANSITION_DISTANCE;
                    endOffset = STEP_UP_TRANSITION_DISTANCE;
                }
                else
                {
                    startOffset = CLIMB_DISTANCE_FROM_CLIFF;
                    endOffset = CLIMB_DISTANCE_FROM_CLIFF;
                }
                return true;
            }
        }
        else if (settings.RequiresTransitions && shouldSwimOnStartTile != shouldSwimOnEndTile)
        {
            if (shouldSwimOnStartTile) //Transition from swim to walk
            {
                if (endElevation >= endWaterLevel) //Only climb if we'll end up on land, don't climb if we'll be walking in water
                {
                    startOffset = SWIM_HOIST_TRANSITION_DISTANCE + 1f;
                    endOffset = SWIM_HOIST_TRANSITION_DISTANCE - 1f;
                    transitionType = MoveType.SwimHoist;
                    return true;
                }
                else //TODO this is a hack to force player to update swim state at the end of swim->walk transition
                {
                    startOffset = 0f;
                    endOffset = SWIM_TO_WALK_TRANSITION_DISTANCE * 2f;
                    transitionType = MoveType.Walk;
                    return true;
                }
            }
            else //Transition from walk to swim
            {
                if (endWaterLevel - startElevation <= -3f)
                {
                    startOffset = 0f;
                    endOffset = DOWN1_SWIM_TRANSITION_DISTANCE * 2f;
                    transitionType = MoveType.Down1Swim;
                }
                else
                {
                    startOffset = WALK_TO_SWIM_TRANSITION_DISTANCE - 4f;
                    endOffset = WALK_TO_SWIM_TRANSITION_DISTANCE + 4f;
                    transitionType = MoveType.WalkSwimTransition;
                }
                return true;
            }
        }

        startOffset = 0f;
        endOffset = 0f;
        transitionType = MoveType.None;
        return false;
    }

    private static List<PathfindingResult.PathNode> SlicePathForPavement(List<PathfindingResult.PathNode> path)
    {
        //Ensures that entering or exiting paved tiles starts a new path segment. That way pavement only needs to give player start on segment start

        const float MIN_SLICE_LENGTH = 0.05f; //Slices less than this would be spammy, and ignoring them won't be that noticeable
        const float MIN_SLICE_LENGTH_SQR = MIN_SLICE_LENGTH * MIN_SLICE_LENGTH;

        var start = path[0];
        var dimension = start.Position.Dimension;

        int pavementTypeOnTile(SmallHexTile tile) => PavedTileState.GetComponentAtLocation(tile)?.TileTypeId ?? 0;

        var r = new List<PathfindingResult.PathNode>(path.Count * 2);
        r.Add(path[0]);
        var startCoord = start.Position.ToCenterPositionVector2();
        int prevPavement = pavementTypeOnTile(start.Position.ParentSmallTile);
        for (int i = 1; i < path.Count; i++)
        {
            var end = path[i];
            var endCoord = end.Position.ToCenterPositionVector2();
            if (end.MoveType == MoveType.Walk || end.MoveType == MoveType.FinishMove)
            {
                HexTerrain.RaycastOnGrid(startCoord, endCoord, dimension, (startTile, nextTile, startPoint, nextPoint) =>
                {
                    if (!HexTerrain.TileRayIntersection(startPoint, nextPoint, startTile, out var point))
                    {
                        // A raycast transition can begin exactly on the next tile's edge. Move the
                        // start point back to make the intersection calculation unambiguous.
                        var retryStartPoint = startPoint + startPoint - nextPoint;
                        if (!HexTerrain.TileRayIntersection(retryStartPoint, nextPoint, startTile, out point))
                        {
                            // Pavement slicing is optional. Keep the valid path when geometry
                            // calculations disagree at a tile boundary.
                            return true;
                        }
                    }

                    int nextPavement = pavementTypeOnTile(nextTile);
                    if (nextPavement != prevPavement)
                    {
                        var dir = (nextPoint - startPoint).normalized * (HexMetrics.OuterRadius / FloatHexTile.FLOAT_COORD_PRECISION_MUL_HALF);
                        var newPoint = point + dir * 2f; //Offset intersection point so resulting FloatHexTile is definitely inside next tile
                        var newTile = FloatHexTile.FromPosition(newPoint, dimension);
                        if (newTile.ParentSmallTile == nextTile) //Otherwise we're just grazing a tile
                        {
                            var n = r[^1];
                            if (n.MoveType == MoveType.Walk && (n.Position.ToCenterPositionVector2() - newPoint).sqrMagnitude < MIN_SLICE_LENGTH_SQR)
                            {
                                //Avoid adding short slice by updating previous point
                                n.Position = newTile;
                                r[^1] = n;
                            }
                            else
                            {
                                r.Add(new PathfindingResult.PathNode(newTile, end.MoveType));
                            }
                            prevPavement = nextPavement;
                        }
                    }
                    return true;
                });
            }
            else //Don't change transitions
            {
                prevPavement = pavementTypeOnTile(end.Position.ParentSmallTile);
            }
            r.Add(end);
            start = end;
            startCoord = endCoord;
        }

        return r;
    }


    //Slicing based on distance
    private static List<PathfindingResult.PathNode> SlicePath(List<PathfindingResult.PathNode> path)
    {
        //Slice path into server-friendly lengths. Otherwise we can have a long slice crossing chunks that will never trigger MovePlayer and so server won't send ChunkAppeared

        //These are different to prevent slices that are too short
        const float DESIRED_SLICE_LENGTH = 5f * HexMetrics.OuterRadius;
        const float MAX_SLICE_LENGTH = DESIRED_SLICE_LENGTH * 1.3f;
        const float MAX_SLICE_LENGTH_SQR = MAX_SLICE_LENGTH * MAX_SLICE_LENGTH;

        var r = new List<PathfindingResult.PathNode>(path.Count * 4);
        r.Add(path[0]);
        var start = path[0];
        var dimension = start.Position.Dimension;
        var startCoord = start.Position.ToCenterPositionVector2();
        for (int i = 1; i < path.Count; i++)
        {
            var end = path[i];
            var endCoord = end.Position.ToCenterPositionVector2();
            if ((endCoord - startCoord).sqrMagnitude > MAX_SLICE_LENGTH_SQR)
            {
                System.Diagnostics.Debug.Assert(end.MoveType == MoveType.Walk, "Climb is too long");
                var dir = (endCoord - startCoord).normalized * DESIRED_SLICE_LENGTH;
                do
                {
                    startCoord += dir;
                    start = new PathfindingResult.PathNode(FloatHexTile.FromPosition(startCoord, dimension), end.MoveType);
                    r.Add(start);
                }
                while ((endCoord - startCoord).sqrMagnitude > MAX_SLICE_LENGTH_SQR);
            }
            r.Add(end);
            start = end;
            startCoord = endCoord;
        }

        return r;
    }

    //    //Slicing based on LargeHexTiles
    //    private static List<PathfindingResult.PathNode> SlicePath(List<PathfindingResult.PathNode> path)
    //    {
    //        //Slice path so there's exactly one move segment per LargeHexTile.
    //        //Doing so creates more move requests, but those requests are easier to validate on server since we don't have to raycase
    //
    //        var r = new List<PathfindingResult.PathNode>(path.Count * 4);
    //        r.Add(path[0]);
    //        var start = path[0];
    //        var dimension = start.Position.Dimension;
    //        var startCoord = start.Position.ToCenterPositionVector2();
    //        var startLarge = LargeHexTile.FromPosition(startCoord, dimension);
    //        for (int i = 1; i < path.Count; i++)
    //        {
    //            var end = path[i];
    //            var endCoord = end.Position.ToCenterPositionVector2();
    //            var endLarge = LargeHexTile.FromPosition(endCoord, dimension);
    //            if (startLarge.DistanceTo(endLarge) > 1)
    //            {
    //                if (end.MoveType != MoveType.Walk && end.MoveType != MoveType.WalkSwimTransition) //WalkSwimTransition has a long animation
    //                {
    //                    throw new Exception("Climb is too long");
    //                }
    //
    //                if (end.MoveType == MoveType.Walk)
    //                {
    //                    var dir = endCoord - startCoord;
    //                    var sqrMag = dir.sqrMagnitude;
    //                    var dirNormalized = dir.normalized;
    //                    var ipOffset = dirNormalized * 0.5f;
    //                    HexTerrain.LargeTileRayIntersection(startCoord, endCoord, startLarge, out var ip1);
    //                    while (true)
    //                    {
    //                        var ip1o = ip1 + ipOffset;
    //                        var nextLarge = LargeHexTile.FromPosition(ip1o, dimension);
    //                        if (nextLarge == endLarge)
    //                        {
    //                            break;
    //                        }
    //                        HexTerrain.LargeTileRayIntersection(ip1o, endCoord, nextLarge, out var ip2);
    //                        if ((ip2 - startCoord).sqrMagnitude - sqrMag >= -0.001f) //Shouldn't need this, but better safe than sorry
    //                        {
    //                            break;
    //                        }
    //                        //Slice segment at the center of LargeHexTile
    //                        var slicePoint = (ip1 + ip2) / 2;
    //                        r.Add(new PathfindingResult.PathNode(FloatHexTile.FromPosition(slicePoint, dimension), end.MoveType));
    //                        ip1 = ip2;
    //
    //#if !BITCRAFT_PRODUCTION
    //                        if (r.Count > 2000)
    //                        {
    //                            throw new Exception("Path slicing stuck in an infinite loop. Please send log to Steve (include previous info message)");
    //                        }
    //#endif
    //                    }
    //                }
    //            }
    //            r.Add(end);
    //            //start = end;
    //            startCoord = endCoord;
    //            startLarge = endLarge;
    //        }
    //
    //        return r;
    //    }
    #endregion



    #region LargeHexTile Heuristic
    private static IEnumerable<PathFinder<LargeHexTile>.Edge> EdgesForLargeTile(LargeHexTile cell, PathfindingDesc settings)
    {
        var cellTerrainChunk = TerrainChunks.GetTerrainChunk(cell);
        if (cellTerrainChunk == null)
        {
            yield break; // Cell outside of current chunks o_O
        }
        int cellIndex = cellTerrainChunk.GetIndex(cell);
        int cellElevation = cellTerrainChunk.GetElevation(cellIndex);
        int cellWaterLevel = cellTerrainChunk.GetWaterLevelInt(cellIndex);
        int cellPlayerElevation = TerrainChunks.PlayerSurfaceElevationInt(cellElevation, cellWaterLevel);
        int cellWaterDepth = WaterDepth(cellElevation, cellWaterLevel);
        bool cellIsSubmerged = cellWaterLevel > cellElevation;

        var directions = HexDirectionExtensions.Flat;
        foreach (var direction in directions)
        {
            var neighbor = cell.Neighbor(direction);

            var neighborTerrainChunk = TerrainChunks.GetTerrainChunk(neighbor);
            if (neighborTerrainChunk == null | !IsTileInRange(neighbor))
            {
                continue; // Edge going out of current chunks
            }
            int neighborIndex = neighborTerrainChunk.GetIndex(neighbor);
            int neighborElevation = neighborTerrainChunk.GetElevation(neighborIndex);
            int neighborWaterLevel = neighborTerrainChunk.GetWaterLevelInt(neighborIndex);
            int neighborPlayerElevation = TerrainChunks.PlayerSurfaceElevationInt(neighborElevation, neighborWaterLevel);
            int neighborWaterDepth = WaterDepth(neighborElevation, neighborWaterLevel);
            bool neighborIsSubmerged = neighborWaterLevel > neighborElevation;

            var impassable = IsImpassableCliff(cellPlayerElevation, neighborPlayerElevation, cellIsSubmerged, neighborIsSubmerged, cellWaterLevel, neighborWaterLevel, settings) ||
                !CanWalkInWater(neighborWaterDepth, settings);
            if (impassable)
            {
                continue;
            }

            PathFinder<LargeHexTile>.Edge x;
            x.Value = neighbor;
            x.Distance = HexMetrics.TerrainInnerRadius * 2;
            //!!! If you change distance here you may also need to make a similar change to how HScore is calculated !!!
            if (!settings.IsNautical)
            {
                if (ShouldSwim(cellWaterDepth) != ShouldSwim(neighborWaterDepth))
                {
                    x.Distance += WALK_SWIM_TRANSITION_PUNISHMENT; //Punish going in and out of water
                }
            }

            #region Debug
            //Leaving this here as it's useful for debugging
            //dbgDrawLine(cell.ToCenterPosition(cellPlayerElevation), neighbor.ToCenterPosition(cellPlayerElevation + x.Distance / HexMetrics.TerrainInnerRadius / 2), Color.red);
            #endregion

            yield return x;
        }
    }

    private static float HScoreLargeTile(LargeHexTile source, LargeHexTile target, bool targetTileShouldSwim)
    {
        var score = source.DistanceTo(target) * HexMetrics.TerrainInnerRadius * 2 * 2; //Multiply value to make A* prioritise HScore over GScore (distance to target over distance traveled)
        if (ShouldSwim(source) != targetTileShouldSwim)
        {
            score += WALK_SWIM_TRANSITION_PUNISHMENT; //Account for punishment of swim transitions
        }
        return score;
    }
    #endregion



    #region SmallHexTile pathfinding
    //private static float HScoreSmallTile(FloatHexTile tile, LargeHexTile startCell, LargeHexTile targetCell, bool targetTileShouldSwim, PathfindingTraversalSettings settings)
    private static float HScoreSmallTile(FloatHexTile tile, FloatHexTile targetTile, bool targetTileShouldSwim)
    {
        //float score = -1f;
        //var chunkCell = tile.ParentLargeTile;
        //if (LargeTilePathfindingState.ClosedDict.TryGetValue(chunkCell, out var node))
        //{
        //    score = node.GScore * 0.5f; //!THIS IS A HACK! Multiply by 0.5 to punish switching LargeHexTiles and encourage finding the BEST path
        //}
        //else
        //{
        //    //ChunkCell is not in closed dictionary. Most optimal path may be blocked. Resume ChunkCell pathfinding until this cell is processed
        //    EnsureLargeTileProcessed(startCell, targetCell, chunkCell, settings);
        //
        //    if (LargeTilePathfindingState.ClosedDict.TryGetValue(chunkCell, out node))
        //    {
        //        score = node.GScore * 0.5f; //!THIS IS A HACK! Multiply by 0.5 to punish switching LargeHexTiles and encourage finding the BEST path
        //    }
        //}

        float score = tile.DistanceTo(targetTile);
        if (score > 0 && ShouldSwim(tile) != targetTileShouldSwim)
        {
            score += WALK_SWIM_TRANSITION_PUNISHMENT; //Account for punishment of swim transitions
        }

        return score;
    }

    //private static void EnsureLargeTileProcessed(LargeHexTile startCell, LargeHexTile targetCell, LargeHexTile chunkCell, PathfindingTraversalSettings settings)
    //{
    //    //Moving this out of HScoreTile reduces garbage allocation
    //    var startCellShouldSwim = ShouldSwim(startCell);
    //    PathFinder<LargeHexTile>.Walk(targetCell,
    //        cell => HScoreLargeTile(cell, startCell, startCellShouldSwim),
    //        cell => EdgesForLargeTile(cell, settings),
    //        cell => cell != chunkCell,
    //        10000, /*max nodes*/
    //        LargeTilePathfindingState
    //    );
    //}


    private static IEnumerable<PathFinder<FloatHexTile>.Edge> EdgesForSmallTile(FloatHexTile tile, DimensionDescriptionState dimensionDesc, PathfindingDesc settings, bool checkLightCache)
    {
        var smallTile = tile.ParentSmallTile;
        var largeTile = tile.ParentLargeTile;

        var cellTerrainChunk = TerrainChunks.GetTerrainChunk(largeTile);
        if (cellTerrainChunk == null)
        {
            yield break; // Cell outside of current chunks o_O
        }
        int cellIndex = cellTerrainChunk.GetIndex(largeTile);
        int cellElevation = cellTerrainChunk.GetElevation(cellIndex);
        int cellWaterLevel = cellTerrainChunk.GetWaterLevelInt(cellIndex);
        int cellPlayerElevation = TerrainChunks.PlayerSurfaceElevationInt(cellElevation, cellWaterLevel);
        bool cellIsSubmerged = cellWaterLevel > cellElevation;

#if MOB_MONITOR
        bool cellIsLit = checkLightCache ? LightCache.IsTileIlluminated(smallTile) : false;
#endif

        foreach (var neighbor in NeighborsForTile(tile, smallTile))
        {
            var (neighborSmallTile, neighborLargeTile) = neighbor.ParentSmallAndLargeTiles();

            if (!Dimensions.IsInBounds(dimensionDesc, neighborSmallTile) | !IsTileInRange(neighborSmallTile))
            {
                continue;
            }

            var neighborTerrainChunk = TerrainChunks.GetTerrainChunk(neighborLargeTile);
            if (neighborTerrainChunk == null)
            {
                continue; // Edge going out of current chunks
            }
            int neighborIndex = neighborTerrainChunk.GetIndex(neighborLargeTile);
            int neighborElevation = neighborTerrainChunk.GetElevation(neighborIndex);
            int neighborWaterLevel = neighborTerrainChunk.GetWaterLevelInt(neighborIndex);
            int neighborPlayerElevation = TerrainChunks.PlayerSurfaceElevationInt(neighborElevation, neighborWaterLevel);
            bool neighborIsSubmerged = neighborWaterLevel > neighborElevation;

#if MOB_MONITOR
            if (!cellIsLit && checkLightCache && settings.AvoidLight && LightCache.IsTileIlluminated(neighborSmallTile))
            {
                // Allow a lit enemy to move through light to escape its predicament.
                // In theory, a lit enemy should be nudged towards escape by its AI
                continue;
            }
#endif

            if (!IsInteriorTileWalkable(neighborSmallTile)) //NEVER go outside interiors
            {
                continue;
            }
            var impassable = HasHitboxFootprint(neighborSmallTile);
            if (impassable && HasHitboxFootprint(smallTile))
            {
                //Player may be starting inside a building or resource. They should be able to escape it, but shouldn't be able to phase through other entities
                impassable = FootprintTileState.GetOwnerEntityId(neighborSmallTile) != FootprintTileState.GetOwnerEntityId(smallTile);
            }
            if (!impassable && largeTile != neighborLargeTile)
            {
                impassable = IsImpassableCliff(cellPlayerElevation, neighborPlayerElevation, cellIsSubmerged, neighborIsSubmerged, cellWaterLevel, neighborWaterLevel, settings) |
                    !CanWalkInWater(WaterDepth(neighborElevation, neighborWaterLevel), settings);
            }
            if (impassable)
            {
                continue;
            }

            PathFinder<FloatHexTile>.Edge x = default;
            x.Distance = TravelDistanceNeighborTile(tile, neighbor, neighborSmallTile, neighborTerrainChunk.GetWaterBodyType(neighborIndex), WaterDepth(neighborElevation, neighborWaterLevel));
            x.Value = neighbor;
            //!!! If you change distance here you may also need to make a similar change to how HScore is calculated !!!
            if (largeTile != neighborLargeTile)
            {
                bool neighborShouldSwim = ShouldSwim(neighborElevation, neighborWaterLevel);
                if (ShouldSwim(cellElevation, cellWaterLevel) != neighborShouldSwim)
                {
                    x.Distance += WALK_SWIM_TRANSITION_PUNISHMENT;
                }
            }

            #region Debug
            //Leaving this here as it's useful for debugging
            //dbgDrawLine(tile.ToCenterPosition(cellPlayerElevation), neighbor.ToCenterPosition(cellPlayerElevation + x.Distance / HexMetrics.InnerRadius / 2), Color.red);
            #endregion

            yield return x;
        }
    }

    //Running A* on small grid creates a lot of issues with corner tiles, so we run it on float grid instead.
    //Regular tiles are treated the same way as before, however corner tiles are split into three sub-tiles - one for each large tile.
    //This way we can use FloatHexTiles in all TerrainChunk checks to make sure we get the correct values on corner tiles
    private static IEnumerable<FloatHexTile> NeighborsForTile(FloatHexTile tile, SmallHexTile smallTile)
    {
        if (smallTile.IsCorner) //We're on one of corner tile sub-tiles
        {
            //Figure out which large tile we're on and return two neighboring SmallHexTiles as well as the other two sub-tiles
            var d = tile.PolygonOnCornerPieces();
            switch (d)
            {
                //South-facing corners
                case HexDirection.Ne:
                    yield return (FloatHexTile)smallTile.Neighbor(HexDirection.Ne);
                    yield return (FloatHexTile)smallTile.Neighbor(HexDirection.E);
                    yield return FloatTileForCornerSmallTilePolygon(smallTile, HexDirection.Nw);
                    yield return FloatTileForCornerSmallTilePolygon(smallTile, HexDirection.S);
                    break;
                case HexDirection.Nw:
                    yield return (FloatHexTile)smallTile.Neighbor(HexDirection.W);
                    yield return (FloatHexTile)smallTile.Neighbor(HexDirection.Nw);
                    yield return FloatTileForCornerSmallTilePolygon(smallTile, HexDirection.Ne);
                    yield return FloatTileForCornerSmallTilePolygon(smallTile, HexDirection.S);
                    break;
                case HexDirection.S:
                    yield return (FloatHexTile)smallTile.Neighbor(HexDirection.Se);
                    yield return (FloatHexTile)smallTile.Neighbor(HexDirection.Sw);
                    yield return FloatTileForCornerSmallTilePolygon(smallTile, HexDirection.Ne);
                    yield return FloatTileForCornerSmallTilePolygon(smallTile, HexDirection.Nw);
                    break;

                //North-facing corners
                case HexDirection.Se:
                    yield return (FloatHexTile)smallTile.Neighbor(HexDirection.Se);
                    yield return (FloatHexTile)smallTile.Neighbor(HexDirection.E);
                    yield return FloatTileForCornerSmallTilePolygon(smallTile, HexDirection.Sw);
                    yield return FloatTileForCornerSmallTilePolygon(smallTile, HexDirection.N);
                    break;
                case HexDirection.Sw:
                    yield return (FloatHexTile)smallTile.Neighbor(HexDirection.W);
                    yield return (FloatHexTile)smallTile.Neighbor(HexDirection.Sw);
                    yield return FloatTileForCornerSmallTilePolygon(smallTile, HexDirection.Se);
                    yield return FloatTileForCornerSmallTilePolygon(smallTile, HexDirection.N);
                    break;
                case HexDirection.N:
                    yield return (FloatHexTile)smallTile.Neighbor(HexDirection.Ne);
                    yield return (FloatHexTile)smallTile.Neighbor(HexDirection.Nw);
                    yield return FloatTileForCornerSmallTilePolygon(smallTile, HexDirection.Se);
                    yield return FloatTileForCornerSmallTilePolygon(smallTile, HexDirection.Sw);
                    break;
            }
        }
        else //We're on a regular tile. Business as usual, except...
        {
            foreach (var n in smallTile.ImmediateNeighborsWithDirection)
            {
                if (!n.Neighbor.IsCorner) //... if we transition TO a corner tile, in which case we return a sub-tile instead of it scenter
                {
                    yield return (FloatHexTile)n.Neighbor;
                }
                else
                {
                    if (n.Neighbor.Coordinates.IsCornerNorthFacing())
                    {
                        switch (n.Direction)
                        {
                            //Going into S polygon
                            case HexDirection.Se:
                            case HexDirection.Sw:
                                yield return FloatTileForCornerSmallTilePolygon(n.Neighbor, HexDirection.N);
                                break;

                            //Going into NE polygon
                            case HexDirection.Nw:
                            case HexDirection.W:
                                yield return FloatTileForCornerSmallTilePolygon(n.Neighbor, HexDirection.Se);
                                break;

                            //Going into NW polygon
                            case HexDirection.Ne:
                            case HexDirection.E:
                                yield return FloatTileForCornerSmallTilePolygon(n.Neighbor, HexDirection.Sw);
                                break;

                            default:
                                throw new Exception("Flat direction expected");
                        }
                    }
                    else
                    {
                        switch (n.Direction)
                        {
                            //Going into S polygon
                            case HexDirection.Ne:
                            case HexDirection.Nw:
                                yield return FloatTileForCornerSmallTilePolygon(n.Neighbor, HexDirection.S);
                                break;

                            //Going into NE polygon
                            case HexDirection.Sw:
                            case HexDirection.W:
                                yield return FloatTileForCornerSmallTilePolygon(n.Neighbor, HexDirection.Ne);
                                break;

                            //Going into NW polygon
                            case HexDirection.Se:
                            case HexDirection.E:
                                yield return FloatTileForCornerSmallTilePolygon(n.Neighbor, HexDirection.Nw);
                                break;

                            default:
                                throw new Exception("Flat direction expected");
                        }
                    }
                }
            }
        }
    }

    //Corner SmallHexTiles are split into three sub-tiles - one for each LargeHexTile
    private static readonly Vector2[] CornerSmallHexTile_SubTilePoints =
    {
        //Points are not sub-tile centers - they're further removed from SmallHexTile center to minimize clipping with a potential cliff corner
        HexMetrics.SmallHexTileCorners[0].xz() * 0.8f, //N
        HexMetrics.SmallHexTileCorners[1].xz() * 0.8f, //NE
        HexMetrics.SmallHexTileCorners[2].xz() * 0.8f, //SE
        HexMetrics.SmallHexTileCorners[3].xz() * 0.8f, //S
        HexMetrics.SmallHexTileCorners[4].xz() * 0.8f, //SW
        HexMetrics.SmallHexTileCorners[5].xz() * 0.8f, //NW
    };
    private static FloatHexTile FloatTileForCornerSmallTilePolygon(SmallHexTile tile, HexDirection polygonDirection)
    {
        //TODO Use pointy directions and replace this switch with a formula
        switch (polygonDirection)
        {
            //South-facing corner
            case HexDirection.Ne:
                return FloatHexTile.FromPosition(tile.ToCenterPositionVector2() + CornerSmallHexTile_SubTilePoints[1], tile.Dimension);
            case HexDirection.S:
                return FloatHexTile.FromPosition(tile.ToCenterPositionVector2() + CornerSmallHexTile_SubTilePoints[3], tile.Dimension);
            case HexDirection.Nw:
                return FloatHexTile.FromPosition(tile.ToCenterPositionVector2() + CornerSmallHexTile_SubTilePoints[5], tile.Dimension);

            //North-facing corner
            case HexDirection.N:
                return FloatHexTile.FromPosition(tile.ToCenterPositionVector2() + CornerSmallHexTile_SubTilePoints[0], tile.Dimension);
            case HexDirection.Se:
                return FloatHexTile.FromPosition(tile.ToCenterPositionVector2() + CornerSmallHexTile_SubTilePoints[2], tile.Dimension);
            case HexDirection.Sw:
                return FloatHexTile.FromPosition(tile.ToCenterPositionVector2() + CornerSmallHexTile_SubTilePoints[4], tile.Dimension);

            default:
                throw new Exception("Expected NE, NW, S, SE, SW or N");
        }
    }

    public static bool CanWalkInWater(LargeHexTile tile, PathfindingDesc settings)
    {
        var depth = TerrainChunks.GetWaterDepthInt(tile);
        return CanWalkInWater(depth, settings);
    }

    private static bool CanWalkInWater(int waterDepth, PathfindingDesc settings)
    {
        return waterDepth >= settings.MinWaterDepth & waterDepth <= settings.MaxWaterDepth;
    }

    private static bool ShouldSwim(int elevation, int waterLevel)
    {
        return ShouldSwim(WaterDepth(elevation, waterLevel));
    }

    private static bool ShouldSwim(int waterDepth)
    {
#if !MOB_MONITOR
        return waterDepth >= Player.MIN_SWIM_DEPTH;
#else
        return false;
#endif
    }

    private static bool ShouldSwim(FloatHexTile tile)
    {
        return ShouldSwim(tile.ParentLargeTile);
    }

    private static bool ShouldSwim(LargeHexTile tile)
    {
        return TerrainChunks.ShouldSwimOnTile(tile);
    }

    private static bool ShouldTransitionOnCliff(int elevationDiff, PathfindingDesc settings)
    {
        return (elevationDiff > settings.MaxWalkElevation | elevationDiff < settings.MinWalkElevation) &
            elevationDiff <= settings.MaxClimbUpElevation & elevationDiff >= settings.MaxClimbDownElevation;
    }

    private static bool IsTileWalkable(SmallHexTile tile)
    {
        if (HasHitboxFootprint(tile) || !IsInteriorTileWalkable(tile))
        {
            return false;
        }

        return true;
    }

    private static bool IsUnwalkableCorner(SmallHexTile tile)
    {
        //Corners are weird. 3 different large tiles with different elevations meet on the same small tile.
        //To avoid players getting inside of cliffs we just ignore corners with significant elevation difference
        if (tile.Coordinates.IsCorner())
        {
            var terrainCoordinates = tile.TerrainCoordinates();

            if (!TerrainChunks.ElevationAndWaterLevelInt(terrainCoordinates.Item1, out var elevation1, out var waterLevel1) |
                !TerrainChunks.ElevationAndWaterLevelInt(terrainCoordinates.Item2, out var elevation2, out var waterLevel2) |
                !TerrainChunks.ElevationAndWaterLevelInt(terrainCoordinates.Item3, out var elevation3, out var waterLevel3))
            {
                return true; //Out of world bounds
            }

            var settings = CurrentSettings;
            var depth1 = WaterDepth(elevation1, waterLevel1);
            var depth2 = WaterDepth(elevation2, waterLevel2);
            var depth3 = WaterDepth(elevation3, waterLevel3);
            var canWalkInWater1 = CanWalkInWater(depth1, settings);
            var canWalkInWater2 = CanWalkInWater(depth2, settings);
            var canWalkInWater3 = CanWalkInWater(depth3, settings);
            if (!canWalkInWater1 | !canWalkInWater2 | !canWalkInWater3)
            {
                return true; //Corner transitions into an unwalkable depth
            }

            bool isSubmerged1 = depth1 != 0;
            bool isSubmerged2 = depth2 != 0;
            bool isSubmerged3 = depth3 != 0;
            if (isSubmerged1 & isSubmerged2 & isSubmerged3)
            {
                return false; //Submerged corners are always walkable / swimmable
            }

            var playerElevation1 = TerrainChunks.PlayerSurfaceElevationInt(elevation1, waterLevel1);
            var playerElevation2 = TerrainChunks.PlayerSurfaceElevationInt(elevation2, waterLevel2);
            var playerElevation3 = TerrainChunks.PlayerSurfaceElevationInt(elevation3, waterLevel3);

            return IsImpassableCliff(playerElevation1, playerElevation2, isSubmerged1, isSubmerged2, waterLevel1, waterLevel2, settings) ||
                   IsImpassableCliff(playerElevation2, playerElevation3, isSubmerged2, isSubmerged3, waterLevel2, waterLevel3, settings) ||
                   IsImpassableCliff(playerElevation1, playerElevation3, isSubmerged1, isSubmerged3, waterLevel3, waterLevel1, settings);
        }

        return false;
    }

    private static bool IsUnwalkableNauticalCorner(SmallHexTile tile)
    {
        //Corners are weird. 3 different large tiles with different elevations meet on the same small tile.
        //To avoid players getting inside of cliffs we just ignore corners with significant elevation difference
        if (tile.Coordinates.IsCorner())
        {
            var terrainCoordinates = tile.TerrainCoordinates();

            if (!TerrainChunks.ElevationAndWaterLevelInt(terrainCoordinates.Item1, out var elevation1, out var waterLevel1) |
                !TerrainChunks.ElevationAndWaterLevelInt(terrainCoordinates.Item2, out var elevation2, out var waterLevel2) |
                !TerrainChunks.ElevationAndWaterLevelInt(terrainCoordinates.Item3, out var elevation3, out var waterLevel3))
            {
                return true; //Out of world bounds
            }

            var settings = CurrentSettings;
            if (elevation1 >= waterLevel1 | elevation2 >= waterLevel2 | elevation3 >= waterLevel3)
            {
                return true; // At least one tile is not submerged.
            }

            if (!CanWalkInWater(WaterDepth(elevation1, waterLevel1), settings) ||
                !CanWalkInWater(WaterDepth(elevation2, waterLevel2), settings) ||
                !CanWalkInWater(WaterDepth(elevation3, waterLevel3), settings))
            {
                return true; // The corner touches water outside the vessel's depth limits.
            }

            return IsImpassableWaterCliff(waterLevel1, waterLevel2, settings) ||
                   IsImpassableWaterCliff(waterLevel2, waterLevel3, settings) ||
                   IsImpassableWaterCliff(waterLevel3, waterLevel1, settings);
        }

        return false;
    }

    private static bool IsUnwalkableCorner(SmallHexTile tile, bool isNautical)
    {
        //Corners are weird. 3 different large tiles with different elevations meet on the same small tile.
        //To avoid players getting inside of cliffs we just ignore corners with significant elevation difference
        if (isNautical)
        {
            return IsUnwalkableNauticalCorner(tile);
        }
        else
        {
            return IsUnwalkableCorner(tile);
        }
    }

    public static float TravelDistanceNeighborTile(FloatHexTile startTile, FloatHexTile neighborTile, SmallHexTile neighborSmallTile, SurfaceType neighborSurfaceType, int neighborWaterDepth)
    {
        float distance = startTile.DistanceTo(neighborTile);

        if (neighborWaterDepth <= 0)
        {
            var pavement = PavedTileState.GetComponentAtLocation(neighborSmallTile);
            if (pavement != null)
            {
                distance *= 0.75f; //Any paved tile is treated as 75% as far //PavingTile.Get(pavement.EntityComponent.TileTypeId).Tier + 2;
            }
        }
        distance /= Mathf.Max(0.01f, MovementSpeed.GetSpeedForSurfaceType(CurrentSpeedSettings, neighborSurfaceType, neighborWaterDepth) / DEFAULT_SPEED);

        return distance;
    }

    public static bool IsImpassableCliff(LargeHexTile current, LargeHexTile neighbor, PathfindingDesc settings)
    {
        if (!TerrainChunks.ElevationAndWaterLevelInt(neighbor, out int neighborElevation, out int neighborWaterLevel) ||
            !TerrainChunks.ElevationAndWaterLevelInt(current, out int curElevation, out int curWaterLevel))
        {
            return false;
        }

        var currentPlayerElevation = TerrainChunks.PlayerSurfaceElevationInt(curElevation, curWaterLevel);
        var neighborPlayerElevation = TerrainChunks.PlayerSurfaceElevationInt(neighborElevation, neighborWaterLevel);
        var curSubmerged = curWaterLevel > curElevation;
        var neighborSubmerged = neighborWaterLevel > neighborElevation;

        return IsImpassableCliff(currentPlayerElevation, neighborPlayerElevation, curSubmerged, neighborSubmerged, curWaterLevel, neighborWaterLevel, settings);
    }

    public static bool IsImpassableCliff(int currentPlayerElevation, int neighborPlayerElevation, bool isCurrentSubmerged, bool isNeighborSubmerged, int currentWaterLevel, int neighborWaterLevel, PathfindingDesc settings)
    {
        if (isCurrentSubmerged & isNeighborSubmerged)
        {
            return IsImpassableWaterCliff(currentWaterLevel, neighborWaterLevel, settings);
        }
        var elevationDiff = currentPlayerElevation - neighborPlayerElevation;
        return elevationDiff > settings.MaxClimbUpElevation | elevationDiff < settings.MaxClimbDownElevation;
    }

    public static bool IsImpassableWaterCliff(int currentWaterLevel, int neighborWaterLevel, PathfindingDesc settings)
    {
        var elevationDiff = currentWaterLevel - neighborWaterLevel;
        return Mathf.Abs(elevationDiff) > settings.MaxSwimHeightDelta;
    }

    public static bool HasHitboxFootprint(SmallHexTile coordinates)
    {
        return FootprintTileState.IsHitbox(coordinates);
    }
    #endregion

    #region Utils
    private static int WaterDepth(int elevation, int waterLevel)
    {
        return Mathf.Max(0, waterLevel - elevation);
    }

    private static bool IsTileInRange(SmallHexTile tile)
    {
        return IsTileInRange(tile.ToCenterPositionVector2());
    }

    private static bool IsTileInRange(LargeHexTile tile)
    {
        return IsTileInRange(tile.ToCenterPosition2());
    }

    private static bool IsTileInRange(Vector2 tilePos)
    {
        var nodeStartVec = tilePos - StartPosition;
        var nodeTargetVec = tilePos - TargetPosition;
        var nodeStartMag = nodeStartVec.magnitude;
        var nodeTargetMag = nodeTargetVec.magnitude;

        //Quick check
        if (nodeStartMag < MAX_DISTANCE_MULTIPLIER_REVERSE * TargetDistance |
            nodeTargetMag < MAX_DISTANCE_MULTIPLIER_FORWARD * TargetDistance)
        {
            return true;
        }

        var projection = Vector2.Dot(TargetVector, nodeStartVec) / TargetDistance;
        var normalized = projection / TargetDistance;
        var angleCos = projection / nodeStartMag;
        float maxDistanceMul;
        float distance;
        if (normalized < 0f) //Node is behind start point
        {
            maxDistanceMul = Mathf.LerpUnclamped(MAX_DISTANCE_MULTIPLIER_SIDE, MAX_DISTANCE_MULTIPLIER_REVERSE, -angleCos);
            distance = nodeStartMag;
        }
        else if (normalized > 1f) //Node is "behind" target (going past target)
        {
            maxDistanceMul = Mathf.LerpUnclamped(MAX_DISTANCE_MULTIPLIER_SIDE, MAX_DISTANCE_MULTIPLIER_FORWARD, angleCos);
            distance = nodeTargetMag;
        }
        else //Node is between start and target
        {
            maxDistanceMul = MAX_DISTANCE_MULTIPLIER_SIDE;
            var projectedPoint = StartPosition + TargetVector * normalized;
            distance = (tilePos - projectedPoint).magnitude;
        }
        return distance < maxDistanceMul * TargetDistance;
    }

    private static void AssertPathValidity<T, P>(List<T> path, Func<T, P> positionGetter, string pathType) where P : IEquatable<P>
    {
        while (path.Count > 1 && positionGetter(path[0]).Equals(positionGetter(path[1])))
        {
            //Log.Error($"!!! {pathType} path has duplicate first node. Please tell Steve !!!");
            path.RemoveAt(1);
        }
    }
    #endregion

    #region Interiors
    //Hard-coded to 1 chunk for performance reasons
    private static InteriorShapeDesc CachedInteriorShape;
    private static int CachedInteriorShapeId;
    const int INTERIOR_CACHED_MAP_WIDTH = TerrainChunkState.Width * 3;
    const int INTERIOR_CACHED_MAP_HEIGHT = TerrainChunkState.Height * 3;
    private static readonly FootprintType[,] InteriorFootprintMap = new FootprintType[INTERIOR_CACHED_MAP_WIDTH, INTERIOR_CACHED_MAP_HEIGHT];

    public static void CacheInterior()
    {
        var curDimension = Dimensions.CurrentDimension;
        if (curDimension == null)
        {
            CachedInteriorShape = null;
            CachedInteriorShapeId = 0;
            return;
        }

        var instance = SpacetimeService.conn.Db.InteriorInstanceDesc.Id.Find(curDimension.InteriorInstanceId);
        if (instance == null)
        {
            CachedInteriorShape = null;
            CachedInteriorShapeId = 0;
            return;
        }
        if (instance.InteriorShapeId == CachedInteriorShapeId)
        {
            return;
        }

        CachedInteriorShapeId = instance.InteriorShapeId;
        CachedInteriorShape = SpacetimeService.conn.Db.InteriorShapeDesc.Id.Find(CachedInteriorShapeId);

        for (int x = 0; x < INTERIOR_CACHED_MAP_WIDTH; x++)
        {
            for (int y = 0; y < INTERIOR_CACHED_MAP_HEIGHT; y++)
            {
                InteriorFootprintMap[x, y] = FootprintType.Hitbox;
            }
        }

        int minx = CachedInteriorShape.MinX;
        int minz = CachedInteriorShape.MinZ;

        foreach (var fp in CachedInteriorShape.Footprint)
        {
            InteriorFootprintMap[fp.X - minx, fp.Z - minz] = fp.FootprintType;
        }
    }

    public static bool IsInteriorTileWalkable(SmallHexTile tile)
    {
        return IsInteriorTileWalkable_Raw(tile) | !IsInteriorStartTileWalkable;
    }

    private static bool IsInteriorTileWalkable_Raw(SmallHexTile tile)
    {
        if (CachedInteriorShape == null)
        {
            return true;
        }
        var oc = tile.Coordinates.ToOffsetCoordinates();

        //Note: we don't need to subtract interior shape's minx and minz here because both mesh and cached map are already offset
        if (oc.X < 0 || oc.X >= InteriorFootprintMap.GetUpperBound(0) || oc.Z < 0 || oc.Z >= InteriorFootprintMap.GetUpperBound(1))
        {
            return false;
        }

        return InteriorFootprintMap[oc.X, oc.Z] != FootprintType.Hitbox;
    }
    #endregion
    #endregion



    #region Chunk pathfinding
    //Not currently used. Original intent was for long-range pathfinding
    //This idea is based on Factorio's pathfinding (https://factorio.com/blog/post/fff-317)
    //Generally pathfinding is (or will be) performed in 3 stages: chunks, cells and tiles
    // 0) Each TerrainChunk that gets loaded is processed by OnChunkAppeared to create a land mass graph. This graph COULD be received from server later on
    // 1) This graph is later used to find if a destination can be reached and calculated path is used as heuristic for second step
    // 2) We attempt to find a path using large hex tiles and use previous step as heuristic. This will usually result in a good-enough idea of where we need to go
    // 3) We do the actual pathfinding on hex tiles using output of second step as heuristic. This is the actual path character will take

    public class ChunkPathfindingInfo
    {
        public class LandMassGraphNode
        {
            public ChunkPathfindingInfo Parent;
            public List<LandMassGraphNode> Edges = new List<LandMassGraphNode>();

#if DEBUG
            public OffsetCoordinates LandMassCenter;
            public int LandMassCells;
#endif
        }

        public ChunkCoordinates Coordinates;
        public List<LandMassGraphNode> LandMasses = new List<LandMassGraphNode>();
        public byte[,] LandMassMap = new byte[TerrainChunkState.Width, TerrainChunkState.Height];

        public const byte WATER = 255;

        public ChunkPathfindingInfo()
        {
            LandMasses.Add(null);//Hack to allow LandMassMap use 0 as undefined
        }
    }

    internal static Dictionary<int, ChunkPathfindingInfo> PathfindingChunks = new Dictionary<int, ChunkPathfindingInfo>(TerrainChunkState.MaxNumChunkWidth * TerrainChunkState.MaxNumChunkHeight);
    static Stack<OffsetCoordinates> FloodFillOpenList = new Stack<OffsetCoordinates>(TerrainChunkState.Width * TerrainChunkState.Height);
    static readonly OffsetCoordinates[] FloodFillDirections = new OffsetCoordinates[]{
        new OffsetCoordinates(1, 0, 0),
        new OffsetCoordinates(-1, 0, 0),
        new OffsetCoordinates(0, 1, 0),
        new OffsetCoordinates(0, -1, 0),
    };
    #endregion



    #region Debug
#if !MOB_MONITOR
    private static void DbgDrawPathfinderState<T>(PathFinder<T>.PathFinderState state, Color? c = null) where T : IEquatable<T>
    {
        foreach (var n in state.ClosedDict)
        {
            var v1 = (n.Value.Coord as IConvertableToWorldPosition).ToWorldPosition();
            var v2 = (n.Value.ParentCoord as IConvertableToWorldPosition).ToWorldPosition();
            Dbg.DrawLine(v1, v2, c);
        }
    }
#endif

#if DEBUG_PATHFINDING
    private static Vector3 dbgGetNodeCoordinates(FloatHexTile tile)
    {
        var curCoord = tile.ParentLargeTile;
        var elevation = TerrainChunks.GetElevation(curCoord);
        var pos = tile.ToCenterPosition(elevation) + Vector3.up * 0.01f;
        return pos;
    }

    private static readonly Vector2[] HexVertDirectionMultipliers = new Vector2[] {
                new Vector2(1, 0.5f), //ENE
                new Vector2(1, -0.5f), //ESE
                new Vector2(0, -1f), //S
                new Vector2(-1, -0.5f), //WSW
                new Vector2(-1, 0.5f), //WNW
                new Vector2(0, 1) //N
        };

    private static void dbgDrawTile(SmallHexTile tile)
    {
        float tileW = HexMetrics.InnerRadius;
        float tileH = HexMetrics.OuterRadius;

        var start = tile.ToCenterPosition();
        var nodePos = start;
        var elevation = TerrainChunks.GetElevation(tile);
        var v0 = nodePos + new Vector3(HexVertDirectionMultipliers[0].x * tileW, elevation, HexVertDirectionMultipliers[0].y * tileH);
        var v1 = nodePos + new Vector3(HexVertDirectionMultipliers[1].x * tileW, elevation, HexVertDirectionMultipliers[1].y * tileH);
        var v2 = nodePos + new Vector3(HexVertDirectionMultipliers[2].x * tileW, elevation, HexVertDirectionMultipliers[2].y * tileH);
        var v3 = nodePos + new Vector3(HexVertDirectionMultipliers[3].x * tileW, elevation, HexVertDirectionMultipliers[3].y * tileH);
        var v4 = nodePos + new Vector3(HexVertDirectionMultipliers[4].x * tileW, elevation, HexVertDirectionMultipliers[4].y * tileH);
        var v5 = nodePos + new Vector3(HexVertDirectionMultipliers[5].x * tileW, elevation, HexVertDirectionMultipliers[5].y * tileH);
        Debug.DrawLine(v0, v1, Color.blue);
        Debug.DrawLine(v1, v2, Color.blue);
        Debug.DrawLine(v2, v3, Color.blue);
        Debug.DrawLine(v3, v4, Color.blue);
        Debug.DrawLine(v4, v5, Color.blue);
        Debug.DrawLine(v5, v0, Color.blue);
    }

    public static void dbg()
    {
        if (LastPath.Count > 1)
        {
            UnityEditor.EditorApplication.isPaused = true;

            var startTileOffset = LastPath[0].ParentSmallTile.Coordinates.ToOffsetCoordinates();
            for (int i = -10; i < 10; i++)
            {
                for (int j = -10; j < 10; j++)
                {
                    var curOffset = startTileOffset;
                    curOffset.X += i;
                    curOffset.Z += j;
                    dbgDrawTile(new SmallHexTile(curOffset));
                }
            }

            //dbgDrawTile(LastPath[0].ParentSmallTile);
            //dbgDrawTile(LastPath[1].ParentSmallTile);

            //if (LastPathOffGrid != null)
            //{
            //    for (int i = 0; i < LastPathOffGrid.Count - 1; i++)
            //    {
            //        var p1 = GetNodeCoordinates(LastPathOffGrid[i]);
            //        var p2 = GetNodeCoordinates(LastPathOffGrid[i + 1]);
            //        Debug.DrawLine(p1, p2, Color.yellow);
            //    }
            //
            //    SmoothPath(LastPathOffGrid, IsTileWalkable, true);
            //}

            for (int i = 0; i < LastPath.Count - 1; i++)
            {
                var p1 = dbgGetNodeCoordinates(LastPath[i]);
                var p2 = dbgGetNodeCoordinates(LastPath[i + 1]);
                Debug.DrawLine(p1, p2, Color.red);
            }

            //var p = MakePathOffGrid(mpogStart, mpogTarget, mpogLastPath, HexMetrics.InnerRadius / 3, IsTileWalkable);
            //for (int i = 0; i < p.Count - 1; i++)
            //{
            //    var p1 = GetNodeCoordinates(p[i]);
            //    var p2 = GetNodeCoordinates(p[i + 1]);
            //    Debug.DrawLine(p1, p2, Color.yellow);
            //}
        }
    }
#endif
    #endregion
}