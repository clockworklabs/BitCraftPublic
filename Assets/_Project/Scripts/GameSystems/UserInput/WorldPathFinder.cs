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

    //Land pathfinding cost model: costs are travel time in seconds
    private const float TRANSITION_RESTART_PENALTY = 0.15f; //Seconds lost re-accelerating after a climb / drop / swim transition. Tunable
    private const float SHORTCUT_TIME_TOLERANCE = 0.02f; //Seconds. Path smoothing may not make a stretch slower than the A* route by more than this
    private const float ROAD_EDGE_SPEED_FACTOR = 0.9f; //Planning only: the outer tiles of a road count as this much slower, so routes keep to the middle. Higher penalties zigzag
    private const float ROAD_CLEARANCE = 1.5f; //World units. Smoothing keeps this far to either side of the line on the road too
    private const float OFF_ROAD_TOLERANCE = 0.1f; //World units. Smoothing may not take a stretch off the road by more than this compared to the A* route
    private const int BLOCKED_NODES_BEFORE_STRIDE = 40; //Smoothing: after this many blocked path nodes in a row...
    private const int BLOCKED_STRIDE = 8; //...only every so many is checked (and the last one), until one is open again
    private const int COARSE_MAX_NODES = 16000; //Large tiles the coarse (heuristic) pass may close per pathfind. A* toward the start: ~12k for a 160-tile click
    private const int COARSE_GOAL_RADIUS_TILES = 10; //Large tiles. The coarse A* aims at a disk this big around the start (covers the fine search's reach)
    private const int CACHE_SHRINK_THRESHOLD = 4096; //Per-pathfind caches bigger than this are replaced instead of cleared
    private const int COARSE_MIN_DISTANCE = 3; //Large tiles. Shorter paths skip the coarse pass

    #region Misc stuff that shouldn't be here
    public static float TravelTime(FloatHexTile start, FloatHexTile end, MoveType moveType, float speed, float runningFactor)
    {
        var transitionDuration = TransitionDuration(moveType);
        if (transitionDuration > 0f)
        {
            return transitionDuration;
        }

        var distance = (start.ToCenterPosition() - end.ToCenterPosition()).magnitude;
        return distance / (speed * runningFactor);
    }

    //Fixed duration of a transition move, 0 for regular moves. Shared by TravelTime and pathfinding costs so they always agree
    public static float TransitionDuration(MoveType moveType)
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
                return 0f;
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
        //Estimated seconds left to the target from the start and from the returned path's end. Only filled in leg mode
        public float? StartEstimate;
        public float? EndEstimate;
        public bool UsedPavingWindow; //Search was confined to the loaded-paving window (leg mode, local player, started in its center chunk)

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

    //Land pathfinding: pick the speed list that matches who is moving, and reset per-pathfind caches
    private static void UpdateCachedValues(PathfindingDesc settings)
    {
        CachedRegion = WorldRegionState.Region;
        IsLocalPlayerPathfind = settings != null && LocalPlayerSettings()?.Id == settings.Id;
        //Pets and auto-following mounts are not the local player: using the local player's (possibly boat) speeds for them made land look impassable
        CurrentSpeedSettings = IsLocalPlayerPathfind ? LocalPlayerSpeedSettings() : ParametersDesc.Values.DefaultSpeed;
        CachedGroundSpeed = Mathf.Max(DEFAULT_SPEED, MovementSpeed.GetSpeedForSurfaceType(CurrentSpeedSettings, (byte)SurfaceType.Ground));

        //A big coarse pass can grow these to ~16k entries; replace them then, so later small pathfinds (pets) don't clear big bucket arrays
        if (SurfaceSpeedCache.Count > CACHE_SHRINK_THRESHOLD) SurfaceSpeedCache = new Dictionary<LargeHexTile, (float, bool)>(1000); else SurfaceSpeedCache.Clear();
        if (OptSpeedCache.Count > CACHE_SHRINK_THRESHOLD) OptSpeedCache = new Dictionary<LargeHexTile, float>(1000); else OptSpeedCache.Clear();
        if (TransitionTimeCache.Count > CACHE_SHRINK_THRESHOLD) TransitionTimeCache = new Dictionary<(LargeHexTile, LargeHexTile), (float, bool)>(1000); else TransitionTimeCache.Clear();
        if (FineEdgeIndex.Count > CACHE_SHRINK_THRESHOLD) FineEdgeIndex = new Dictionary<FloatHexTile, (int, int)>(1000); else FineEdgeIndex.Clear();
        if (FineEdgePool.Count > CACHE_SHRINK_THRESHOLD) FineEdgePool = new List<PathFinder<FloatHexTile>.Edge>(1000); else FineEdgePool.Clear();
        if (DiagonalEdgeCost.Count > CACHE_SHRINK_THRESHOLD) DiagonalEdgeCost = new Dictionary<(FloatHexTile, FloatHexTile), float>(1000); else DiagonalEdgeCost.Clear();
        FineDiagonalCount = 0;
        if (WindowWallTiles.Count > CACHE_SHRINK_THRESHOLD) WindowWallTiles = new HashSet<FloatHexTile>(); else WindowWallTiles.Clear();
        PavingWindowActive = false;
        if (SearchSpeedCache.Count > CACHE_SHRINK_THRESHOLD) SearchSpeedCache = new Dictionary<FloatHexTile, float>(1000); else SearchSpeedCache.Clear();
        if (RoadPlanCache.Count > CACHE_SHRINK_THRESHOLD) RoadPlanCache = new Dictionary<SmallHexTile, float>(1000); else RoadPlanCache.Clear();
        if (RoadEdgeCache.Count > CACHE_SHRINK_THRESHOLD) RoadEdgeCache = new Dictionary<SmallHexTile, bool>(1000); else RoadEdgeCache.Clear();
        if (RoadBonusCache.Count > CACHE_SHRINK_THRESHOLD) RoadBonusCache = new Dictionary<SmallHexTile, bool>(1000); else RoadBonusCache.Clear();
        RouteUsesRoad = false;
        CoarseActive = false;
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
        Func<FloatHexTile, SmallHexTile, bool> shouldContinue = null,
        bool legMode = false
    )
    {
        UpdateCachedValues(settings);
        //Only from the window's center chunk (>= 32 large tiles to its border). Elsewhere, e.g. while the subscription for a
        //newly entered chunk is still loading, the search is unrestricted as before
        PavingWindowCenter = SubscriptionQueries.CurrentChunkCoords;
        PavingWindowActive = legMode && IsLocalPlayerPathfind && startTile.Dimension == Dimensions.OVERWORLD &&
                             ChunkCoordinates.FromLargeHexTile(startTile.ParentLargeTile) == PavingWindowCenter;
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
            RunCoarsePass(startTile, targetTile, allTargetTiles, settings, dimension);
            var fineTimer = IsLocalPlayerPathfind ? System.Diagnostics.Stopwatch.StartNew() : null;
            var nodes = PathFinder<FloatHexTile>.Walk(
                startTile,
                cell => HScoreTravelTime(cell, targetTile),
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
            if (IsLocalPlayerPathfind)
            {
                Log.Verbose($"Fine pass: {nodes.Count} small tiles closed, {FineDiagonalCount} diagonal edges, {fineTimer.Elapsed.TotalMilliseconds:0.0} ms");
            }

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
            //Plain move, target not reached: end the partial path where the travel-time heuristic says the least time is left,
            //not at the straight-line closest node. With the coarse pass this follows the route around a lake bend instead
            //of stopping at the bottom of it; with the fallback heuristic it matches straight-line distance
            if (IsLocalPlayerPathfind && distanceFromTarget == 0f && allTargetTiles == null && closestTileDistance > distanceFromTarget)
            {
                var bestH = float.MaxValue;
                var bestDistance = float.MaxValue;
                var bestG = float.MaxValue;
                FloatHexTile? best = null;
                //Target beyond the paving window: if the search reached the window wall, leave through the exit with the least
                //estimated total time (time to the wall + estimate beyond). Min-H alone picks any wall tile nearer the target,
                //because the search keeps spending its budget along the wall
                bool preferWall = PavingWindowActive && WindowWallTiles.Count > 0 && !IsInPavingWindow(pathfindingTarget.ParentLargeTile);
                var wallBestF = float.MaxValue;
                var wallBestH = float.MaxValue;
                var wallBestG = float.MaxValue;
                FloatHexTile? wallBest = null;
                //When the coarse pass reached the start, end only on tiles it closed (exact times), never on a tile whose
                //value is just a bound. Falls back to every node if none qualifies
                bool exactOnly = CoarseActive && CoarseStartReached;
                if (exactOnly)
                {
                    exactOnly = false;
                    foreach (var node in nodes.Values)
                    {
                        if (CoarseClosed.ContainsKey(node.Coord.ParentLargeTile))
                        {
                            exactOnly = true;
                            break;
                        }
                    }
                }
                foreach (var node in nodes.Values)
                {
                    var cell = node.Coord;
                    if (exactOnly && !CoarseClosed.ContainsKey(cell.ParentLargeTile))
                    {
                        continue;
                    }
                    var cellSmall = cell.ParentSmallTile;
                    if (HasHitboxFootprint(cellSmall) && FootprintTileState.GetOwnerEntityId(cellSmall) != startTileOwnerEntityId)
                    {
                        continue;
                    }
                    if (shouldContinue(cell, cellSmall))
                    {
                        continue;
                    }
                    //HScore subtracts a slack that is larger on slow tiles: next to a road or a shore it would prefer the slow side
                    float exactTime = 0f;
                    bool hasExactTime = exactOnly && CoarseClosed.TryGetValue(cell.ParentLargeTile, out exactTime);
                    var h = hasExactTime && node.HScore > 0f ? exactTime : node.HScore; //Keep 0 near the target, where the distance decides
                    if (preferWall && WindowWallTiles.Contains(cell))
                    {
                        var wallH = hasExactTime ? exactTime : node.HScore; //The target is outside the window, so this time is never 0
                        var f = node.GScore + wallH;
                        if (f < wallBestF || (f == wallBestF && (wallH < wallBestH || (wallH == wallBestH && node.GScore < wallBestG))))
                        {
                            wallBestF = f;
                            wallBestH = wallH;
                            wallBestG = node.GScore;
                            wallBest = cell;
                        }
                    }
                    var distance = cell.DistanceTo(pathfindingTarget);
                    //Ties are common: one H per large tile, and H is 0 near the target
                    if (h < bestH || (h == bestH && (distance < bestDistance || (distance == bestDistance && node.GScore < bestG))))
                    {
                        bestH = h;
                        bestDistance = distance;
                        bestG = node.GScore;
                        best = cell;
                    }
                }
                if (wallBest.HasValue)
                {
                    best = wallBest;
                }
                if (best.HasValue)
                {
                    closestTile = best.Value;
                    TerrainChunks.TryGetElevation(closestTile.ParentLargeTile, out int bestElevation);
                    closestElevationDiff = Mathf.Abs(bestElevation - targetElevation);
                }
            }
            var targetNode = nodes[closestTile];
            var pathGrid = PathFinder<FloatHexTile>.PathToNode(startTile, targetNode, FloatTilePathfindingState);
            AssertPathValidity(pathGrid, a => a, "Grid");
#if DEBUG_PATHFINDING
            LastOutput.PathOnGrid = pathGrid;
#endif

            //Travel time from the start to each grid node, re-summed from edge costs. Not read from GScore:
            //PathFinder.Walk re-parents closed nodes without re-expanding them, so descendants' GScores can be stale
            float[] pathTimes = null;
            if (pathGrid != null && pathGrid.Count > 1)
            {
                pathTimes = new float[pathGrid.Count];
                for (int i = 1; i < pathGrid.Count; i++)
                {
                    pathTimes[i] = pathTimes[i - 1] + StepTime(pathGrid[i - 1], pathGrid[i]);
                }
            }

            float playerRadius = HexMetrics.InnerRadius / 2;
            var ogmTarget = CalculateOgmTargetTile(targetTile, closestTile, playerRadius, distanceFromTarget, allTargetTiles);
            var smoothTimer = IsLocalPlayerPathfind ? System.Diagnostics.Stopwatch.StartNew() : null;
            var ogmPath = GetOffGridPath(startTile, ogmTarget, pathGrid, playerRadius, distanceFromTarget, settings, IsTileWalkable, false, pathTimes);
            LastPath = ogmPath;
            AssertPathValidity(ogmPath, a => a, "Off-grid");
#if DEBUG_PATHFINDING
            LastOutput.PathThetaStar = ogmPath;
#endif

            var path = PostProcessPath(ogmPath, playerRadius, settings, IsTileWalkable, false);
            if (IsLocalPlayerPathfind)
            {
                Log.Verbose($"Smoothing: {pathGrid?.Count ?? 0} -> {path.Count} nodes, road {RouteUsesRoad}, {smoothTimer.Elapsed.TotalMilliseconds:0.0} ms");
            }

            //sw.Stop();
            //Debug.Log(sw.ElapsedMilliseconds);

            //BitCraft.MapToolsRenderer.Instance.GeneratePathfindingChunkCellOutputMesh(LargeTilePathfindingState.ClosedDict);
            //BitCraft.MapToolsRenderer.Instance.GeneratePathfindingChunkCellOutputMesh(SmallTilePathfindingState.ClosedDict);
            //BitCraft.MapToolsRenderer.Instance.GeneratePathfindingTileOutputMesh();

            //Progress numbers for leg mode, from the returned (post-processed) path end, while this pathfind's coarse data is current
            float? startEstimate = null;
            float? endEstimate = null;
            if (legMode && path != null && path.Count > 0)
            {
                startEstimate = HScoreTravelTime(startTile, targetTile);
                endEstimate = HScoreTravelTime(path[^1].Position, targetTile);
            }

            ResetValues();
            return new PathfindingResult()
            {
                FoundPathToTarget = FinalDistanceToTarget(ogmTarget, targetTile, allTargetTiles) <= distanceFromTarget && closestElevationDiff <= maxCliffHeight,
                Path = path,
                ClosestTile = closestTile,
                Settings = settings,
                StartEstimate = startEstimate,
                EndEstimate = endEstimate,
                UsedPavingWindow = PavingWindowActive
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

    public static PathfindingResult ShortestPath(FloatHexTile startTile, FloatHexTile targetTile, PathfindingDesc pathfindingSettings = null, bool legMode = false)
    {
        if (pathfindingSettings == null)
        {
            pathfindingSettings = LocalPlayerSettings();
        }

        var result = PathfindInternal(startTile, targetTile, pathfindingSettings, false, distanceFromTarget: 0, legMode: legMode);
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
            var ogmTarget = CalculateOgmTargetTile(targetTile, closestTile, playerRadius, distanceFromTarget, allTargetTiles);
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
                FoundPathToTarget = FinalDistanceToTarget(ogmTarget, targetTile, allTargetTiles) <= distanceFromTarget,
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

    private static FloatHexTile CalculateOgmTargetTile(FloatHexTile originalTarget, FloatHexTile lastTile, float playerRadius, float distanceFromTarget, HashSet<SmallHexTile> allTargetTiles = null)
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
        if (lastSmall.IsCorner && IsUnwalkableCorner(lastSmall))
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
        PathfindingDesc settings, Func<SmallHexTile, bool> isTileWalkable, bool isNautical, float[] pathTimes = null)
    {
        if (pathGrid == null)
        {
            return new List<FloatHexTile>(0);
        }

        List<FloatHexTile> pathOffGrid;
        if (pathGrid.Count > 1)
        {
            pathOffGrid = MakePathOffGrid(targetTile, pathGrid, playerRadius, settings, isTileWalkable, isNautical, pathTimes);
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
    private static Dictionary<LargeHexTile, (int elevation, int waterLevel, int playerElevation, bool isSubmerged)> ThetaStarTerrain = new Dictionary<LargeHexTile, (int, int, int, bool)>(1000);
    private static Dictionary<long, bool> ThetaStarTileShouldSwim = new Dictionary<long, bool>(1000);
    private static List<FloatHexTile> MakePathOffGrid(FloatHexTile target, List<FloatHexTile> path, float playerRadius, PathfindingDesc settings,
        Func<SmallHexTile, bool> isTileWalkable, bool isNautical, float[] pathTimes = null)
    {
        //Theta* with a few custom bells and whistles

        //'target' is added to the path. 'start' is already part of the path
        var r = new List<FloatHexTile>(path.Count / 2);
        var start = path[0];
        r.Add(start);
        int lastAddedIndex = 0;
        var addedIndices = new List<int>(path.Count / 2) { 0 }; //Path index of each node in r (target excluded)
        var lastAddedTile = start; //start and path[0] are the same tile, so you're guaranteed a circle cast
        var lastTile = path[1];
        //Distance off the road from the start to each path node. Null when the rule does not apply (boats, pets, no road on the route)
        float[] pathOffRoad = null;
        if (!isNautical && IsLocalPlayerPathfind && pathTimes != null && path.Exists(tile => HasRoadBonus(tile.ParentSmallTile)))
        {
            RouteUsesRoad = true;
            pathOffRoad = new float[path.Count];
            for (int i = 1; i < path.Count; i++)
            {
                pathOffRoad[i] = pathOffRoad[i - 1] + OffRoadLength(path[i - 1].ToCenterPositionVector2(), path[i].ToCenterPositionVector2(), start.Dimension);
            }
        }
        var shortcuts = new List<int>();
        bool leavesRoad(FloatHexTile a, FloatHexTile b, float routeOffRoad)
        {
            float limit = routeOffRoad + OFF_ROAD_TOLERANCE;
            return OffRoadLength(a.ToCenterPositionVector2(), b.ToCenterPositionVector2(), a.Dimension, limit) > limit;
        }
        int expectedWaterTransitions = 0; //We should make sure not to add any extra walk<->swim transitions. This counter keeps track of A* transitions and uses it when simplifying path

        ThetaStarProcessedTiles.Clear();
        ThetaStarTerrain.Clear();
        ThetaStarTileShouldSwim.Clear();

        #region Helper methods
        Func<SmallHexTile, SmallHexTile, bool> canTransitionSmallTile = (start, next) => CanTransitionSmallTile(start, next, isTileWalkable);
        HexTerrain.RaycastOnGridDelegate<LargeHexTile> canTransitionLargeTile = (start, next, p1, p2) => CanTransitionLargeTile(start, next, isNautical, settings);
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
        void addPathNode(FloatHexTile tile, int pathIndex)
        {
            r.Add(tile);
            addedIndices.Add(pathIndex);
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
        int lastValidIndex = 0;
        //bool wasNodeAdded = false;
        while (lastAddedIndex < path.Count - 1)
        {
            lastValidIndex = lastAddedIndex + 1; //We can always go to the next node
            shortcuts.Clear();
            int blockedInARow = 0;
            //Find the furthest point we can raycast to
            for (int i = lastValidIndex + 1; i < path.Count; i++)
            {
                var curTile = path[i];

                //Used to prevent unnecessary water transitions
                processNextTile(lastTile, curTile, isNautical);

                //Checking the whole rest of a long path from every corner froze the game for most of a second on a winding shore. It can't
                //just stop: on open ground the grid path bows out, and one tree can hide a long stretch of it but not the far end
                if (!isNautical && IsLocalPlayerPathfind && blockedInARow >= BLOCKED_NODES_BEFORE_STRIDE && i % BLOCKED_STRIDE != 0 && i != path.Count - 1)
                {
                    continue;
                }

                if (!checkSegmentCircleCast(lastAddedTile, curTile, isNautical)) //Obstacle or unnecessary water transition in the way
                {
                    blockedInARow++;
                    continue;
                }
                blockedInARow = 0;

                //A shortcut must not be slower than the route A* found (e.g. leaving a road, crossing water, dropping off a ledge).
                //Stop looking further ahead once one is: on a curving road every later shortcut would be checked and rejected too
                if (pathTimes != null &&
                    SegmentTravelTime(lastAddedTile, curTile) > pathTimes[i] - pathTimes[lastAddedIndex] + SHORTCUT_TIME_TOLERANCE)
                {
                    break;
                }

                if (pathOffRoad != null)
                {
                    shortcuts.Add(i);
                    continue;
                }
                lastValidIndex = i;
            }

            //On roads: take the furthest shortcut that does not clip the grass where the route stays on the road, even if that would
            //be a little faster. From the far end, so a straight road needs one check, not one per tile
            for (int s = shortcuts.Count - 1; s >= 0; s--)
            {
                int i = shortcuts[s];
                if (!leavesRoad(lastAddedTile, path[i], pathOffRoad[i] - pathOffRoad[lastAddedIndex]))
                {
                    lastValidIndex = i;
                    break;
                }
            }

            lastTile = lastAddedTile = path[lastValidIndex];
            addPathNode(lastTile, lastValidIndex);
            lastAddedIndex = lastValidIndex;
            if (lastValidIndex < path.Count - 1) //Make sure we don't miss any water transitions
            {
                processNextTile(lastTile, path[lastValidIndex + 1], isNautical);
            }
        }

        processNextTile(lastTile, target, isNautical);
        bool finalShortcutIsFastEnough = pathTimes == null || r.Count < 2 ||
            SegmentTravelTime(r[^2], target) <=
                pathTimes[^1] - pathTimes[addedIndices[^2]] + SegmentTravelTime(path[^1], target) + SHORTCUT_TIME_TOLERANCE;
        if (finalShortcutIsFastEnough && pathOffRoad != null && r.Count >= 2)
        {
            float routeOffRoad = pathOffRoad[^1] - pathOffRoad[addedIndices[^2]] +
                OffRoadLength(path[^1].ToCenterPositionVector2(), target.ToCenterPositionVector2(), target.Dimension);
            finalShortcutIsFastEnough = !leavesRoad(r[^2], target, routeOffRoad);
        }
        if (finalShortcutIsFastEnough && checkSegmentCircleCast(r[^2], target, isNautical))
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
        const int STEPS_PER_SEGMENT = 5; //How many points along the segment to check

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

        var legTime1 = new float[STEPS_PER_SEGMENT + 1];
        var legTime2 = new float[STEPS_PER_SEGMENT + 1];
        var legOffRoad1 = new float[STEPS_PER_SEGMENT + 1];
        var legOffRoad2 = new float[STEPS_PER_SEGMENT + 1];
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

                //Costs of the two legs a cut replaces, by how much of them it cuts off (the same for every j1 / j2 pairing)
                bool checkTime = !isNautical;
                bool checkRoad = !isNautical && RouteUsesRoad;
                for (int j = 1; j <= STEPS_PER_SEGMENT; j++)
                {
                    var leg1 = v2 + d1 * (j * maxDistance1 / STEPS_PER_SEGMENT);
                    var leg2 = v2 + d2 * (j * maxDistance2 / STEPS_PER_SEGMENT);
                    if (checkTime)
                    {
                        legTime1[j] = SegmentTravelTime(leg1, v2, dimension);
                        legTime2[j] = SegmentTravelTime(v2, leg2, dimension);
                    }
                    if (checkRoad)
                    {
                        legOffRoad1[j] = OffRoadLength(leg1, v2, dimension);
                        legOffRoad2[j] = OffRoadLength(v2, leg2, dimension);
                    }
                }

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

                            //Don't cut a corner if the cut is slower than going round it (e.g. cutting a road corner across rough ground)
                            if (checkTime && SegmentTravelTime(ip1, ip2, dimension) > legTime1[j1] + legTime2[j2] + SHORTCUT_TIME_TOLERANCE)
                            {
                                continue;
                            }
                            if (checkRoad)
                            {
                                float offRoadLimit = legOffRoad1[j1] + legOffRoad2[j2] + OFF_ROAD_TOLERANCE;
                                if (OffRoadLength(ip1, ip2, dimension, offRoadLimit) > offRoadLimit)
                                {
                                    continue;
                                }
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
                if (!IsImpassableCliff(lastLargeTile, otherLargeTile, settings))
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


    #region Diagonal steps (local player)
    //On a 6-neighbor hex grid an off-axis road is a staircase up to 2/sqrt(3) longer than the road really walks, which eats most of
    //the paving bonus: the search hopped onto grass and the smoothing then accepted grass chords across bends.
    //So the local player's search also gets straight "diagonal" steps u -> v across the shared edge of two common neighbors m1, m2.
    private static List<PathFinder<FloatHexTile>.Edge> FineEdgePool = new List<PathFinder<FloatHexTile>.Edge>(1000); //Neighbor edges of every tile seen this search
    private static Dictionary<FloatHexTile, (int start, int count)> FineEdgeIndex = new Dictionary<FloatHexTile, (int, int)>(1000); //Tile -> its range in FineEdgePool
    private static Dictionary<(FloatHexTile, FloatHexTile), float> DiagonalEdgeCost = new Dictionary<(FloatHexTile, FloatHexTile), float>(1000); //Cost of every diagonal yielded this search
    private static int FineDiagonalCount;

    //Paving window: entities (incl. paving) are only loaded for the player's chunk +-EntityChunkRadius, terrain for +-2.
    //Leg searches must not plan through the terrain-only ring, where every road looks like grass.
    private static bool PavingWindowActive;
    private static ChunkCoordinates PavingWindowCenter;
    private static HashSet<FloatHexTile> WindowWallTiles = new HashSet<FloatHexTile>(); //Tiles whose step out of the window was legal but cut off

    private static bool IsChunkInPavingWindow(int chunkX, int chunkZ) =>
        Math.Abs(chunkX - PavingWindowCenter.X) <= SubscriptionQueries.EntityChunkRadius &&
        Math.Abs(chunkZ - PavingWindowCenter.Z) <= SubscriptionQueries.EntityChunkRadius;

    private static bool IsInPavingWindow(LargeHexTile tile)
    {
        var chunk = ChunkCoordinates.FromLargeHexTile(tile);
        return IsChunkInPavingWindow(chunk.X, chunk.Z);
    }
    //Scratch for one tile's diagonal candidates. Safe as a static: filled and drained before the first diagonal is yielded
    private static readonly List<(FloatHexTile v, float inv1, float inv2, int middles, bool offRoadMiddle)> DiagonalScratch = new List<(FloatHexTile, float, float, int, bool)>(36);
    private static readonly List<FloatHexTile> GeometricNeighborScratch = new List<FloatHexTile>(6);
    private static readonly List<PathFinder<FloatHexTile>.Edge> DiagonalOut = new List<PathFinder<FloatHexTile>.Edge>(6);

    private static IEnumerable<PathFinder<FloatHexTile>.Edge> EdgesForSmallTile(FloatHexTile tile, DimensionDescriptionState dimensionDesc, PathfindingDesc settings, bool checkLightCache)
    {
        if (!IsLocalPlayerPathfind) //Pets and auto-following mounts: unchanged
        {
            return NeighborEdgesForSmallTile(tile, dimensionDesc, settings, checkLightCache);
        }
        return EdgesWithDiagonals(tile, dimensionDesc, settings, checkLightCache);
    }

    //A tile's legal neighbor edges, computed once per search
    private static (int start, int count) CachedNeighborEdges(FloatHexTile tile, DimensionDescriptionState dimensionDesc, PathfindingDesc settings, bool checkLightCache)
    {
        if (FineEdgeIndex.TryGetValue(tile, out var range))
        {
            return range;
        }
        int start = FineEdgePool.Count;
        foreach (var edge in NeighborEdgesForSmallTile(tile, dimensionDesc, settings, checkLightCache))
        {
            FineEdgePool.Add(edge);
        }
        range = (start, FineEdgePool.Count - start);
        FineEdgeIndex[tile] = range;
        return range;
    }

    private static IEnumerable<PathFinder<FloatHexTile>.Edge> EdgesWithDiagonals(FloatHexTile tile, DimensionDescriptionState dimensionDesc, PathfindingDesc settings, bool checkLightCache)
    {
        var (start, count) = CachedNeighborEdges(tile, dimensionDesc, settings, checkLightCache);
        for (int i = start; i < start + count; i++)
        {
            yield return FineEdgePool[i];
        }

        ComputeDiagonals(tile, start, count, dimensionDesc, settings, checkLightCache);
        for (int i = 0; i < DiagonalOut.Count; i++)
        {
            yield return DiagonalOut[i];
        }
    }

    //Fills DiagonalOut with u's diagonal edges. Pool indices, not references: the pool can grow while middles are expanded
    private static void ComputeDiagonals(FloatHexTile tile, int start, int count, DimensionDescriptionState dimensionDesc, PathfindingDesc settings, bool checkLightCache)
    {
        DiagonalOut.Clear();
        var (uSmall, uLarge) = tile.ParentSmallAndLargeTiles();
        if (HasHitboxFootprint(uSmall)) //Escaping a building or resource: single steps only
        {
            return;
        }

        DiagonalScratch.Clear();
        for (int i = start; i < start + count; i++)
        {
            var m = FineEdgePool[i].Value;
            var mLarge = m.ParentLargeTile;
            if (mLarge != uLarge && RequiresTransition(uLarge, mLarge)) //Plain walking only: climbs, drops and swims stay single steps
            {
                continue;
            }
            float invM = 1f / SpeedOnTile(m);
            bool mOffRoad = !HasRoadBonus(m.ParentSmallTile);
            var (mStart, mCount) = CachedNeighborEdges(m, dimensionDesc, settings, checkLightCache);
            for (int k = mStart; k < mStart + mCount; k++)
            {
                var v = FineEdgePool[k].Value;
                //Same small tile: an off-center start or a corner sub-tile reaching its own small tile's canonical node
                if (v.Equals(tile) || v.ParentSmallTile == uSmall)
                {
                    continue;
                }
                var vLarge = v.ParentLargeTile;
                if (vLarge != mLarge && RequiresTransition(mLarge, vLarge))
                {
                    continue;
                }
                int j = 0;
                while (j < DiagonalScratch.Count && !DiagonalScratch[j].v.Equals(v))
                {
                    j++;
                }
                if (j == DiagonalScratch.Count)
                {
                    DiagonalScratch.Add((v, invM, float.MaxValue, 1, mOffRoad));
                }
                else
                {
                    //Keep the two smallest inverse speeds (on a true diagonal there are exactly two middles)
                    var c = DiagonalScratch[j];
                    if (invM < c.inv1) { c.inv2 = c.inv1; c.inv1 = invM; }
                    else if (invM < c.inv2) { c.inv2 = invM; }
                    c.middles++;
                    c.offRoadMiddle |= mOffRoad;
                    DiagonalScratch[j] = c;
                }
            }
        }

        if (DiagonalScratch.Count == 0)
        {
            return;
        }

        //Geometric neighbors, legal or not: a blocked direct step must not come back as a "diagonal"
        GeometricNeighborScratch.Clear();
        foreach (var n in NeighborsForTile(tile, uSmall))
        {
            GeometricNeighborScratch.Add(n);
        }

        var uPos = tile.ToCenterPositionVector2();
        float invU = 1f / SpeedOnTile(tile);
        bool uOnRoad = HasRoadBonus(uSmall);
        foreach (var c in DiagonalScratch)
        {
            if (c.middles < 2 || GeometricNeighborScratch.Contains(c.v))
            {
                continue;
            }
            //A diagonal runs along the border of its two middles. From road to road with grass on one side it would clip the notch
            //between two paved large tiles (paving a large tile leaves its corners bare): go through the road tiles instead.
            //Allowed on one-tile-wide paths: without it those count as a staircase, 15% too long, and lose against the grass
            if (c.offRoadMiddle && uOnRoad && HasRoadBonus(c.v.ParentSmallTile) &&
                !(IsOneTilePath(uSmall) && IsOneTilePath(c.v.ParentSmallTile)))
            {
                continue;
            }
            //Length 3 * OuterRadius: one OuterRadius in u, one along the m1/m2 shared edge, one in v
            float distance = (c.v.ToCenterPositionVector2() - uPos).magnitude;
            float cost = distance * (2f * invU + c.inv1 + c.inv2 + 2f / SpeedOnTile(c.v)) / 6f;
            DiagonalEdgeCost[(tile, c.v)] = cost;
            FineDiagonalCount++;
            DiagonalOut.Add(new PathFinder<FloatHexTile>.Edge { Distance = cost, Value = c.v });
        }
    }
    #endregion

    private static IEnumerable<PathFinder<FloatHexTile>.Edge> NeighborEdgesForSmallTile(FloatHexTile tile, DimensionDescriptionState dimensionDesc, PathfindingDesc settings, bool checkLightCache)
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
            //After the passability checks, so a tile facing a cliff or deep water across the border is never an exit
            if (PavingWindowActive && !IsChunkInPavingWindow(neighborTerrainChunk.ChunkX, neighborTerrainChunk.ChunkZ))
            {
                WindowWallTiles.Add(tile);
                continue;
            }

            PathFinder<FloatHexTile>.Edge x = default;
            x.Distance = EdgeTime(tile, neighbor); //Travel time in seconds, including climb / drop / swim transitions
            x.Value = neighbor;
            //!!! If you change cost here you may also need to change HScoreTravelTime and RunCoarsePass !!!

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
            if (elevation1 > waterLevel1 | elevation2 > waterLevel2 | elevation3 > waterLevel3)
            {
                return true; //Corner is part-land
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

    #region Travel-time cost model (land)
    //Land pathfinding costs are travel time in seconds, using the speeds the server validates moves against (player_move.rs):
    //surface speed from the speed list, x the paving tile's MovementMultiplier stat, plus the extra time climb / drop / swim
    //transitions take. A coarse reverse Dijkstra over large tiles (RunCoarsePass) gives the fine A* a terrain-aware heuristic.

    private static bool IsLocalPlayerPathfind;
    private static float CachedGroundSpeed = DEFAULT_SPEED;
    private static readonly Dictionary<int, float> PavingSpeedMultipliers = new Dictionary<int, float>(); //Static data, filled lazily
    private static Dictionary<LargeHexTile, (float speed, bool isDry)> SurfaceSpeedCache = new Dictionary<LargeHexTile, (float, bool)>(1000);
    private static Dictionary<LargeHexTile, float> OptSpeedCache = new Dictionary<LargeHexTile, float>(1000);
    private static Dictionary<(LargeHexTile, LargeHexTile), (float extra, bool requiresTransition)> TransitionTimeCache = new Dictionary<(LargeHexTile, LargeHexTile), (float, bool)>(1000);

    private static float PavingSpeedMultiplier(int tileTypeId)
    {
        if (PavingSpeedMultipliers.TryGetValue(tileTypeId, out var multiplier))
        {
            return multiplier;
        }
        if (!PavingTileDesc.TryGet(tileTypeId, out var desc))
        {
            return 1f; //Not cached: static data may not be loaded yet
        }

        multiplier = 1f;
        //All live pavings use a percentage stat, which the server applies as speed * (1 + value), unclamped
        if (desc.TryGetStatModifier(CharacterStatType.MovementMultiplier, out var stat))
        {
            multiplier = stat.ApplyToValue(1f);
        }
        PavingSpeedMultipliers[tileTypeId] = multiplier;
        return multiplier;
    }

    //Not cached: the lookup is one probe of PavedTileState's in-memory location dictionary, and caching misses grew
    //by 13 entries per coarse tile
    private static float PavingMultiplierAt(SmallHexTile tile)
    {
        var pavement = PavedTileState.GetComponentAtLocation(tile);
        return pavement != null ? PavingSpeedMultiplier(pavement.TileTypeId) : 1f;
    }

    private static float? MaxPavingMultiplierCached; //Static data
    //Largest speed multiplier any paving type gives. Null if static data is not loaded yet
    private static float? MaxPavingMultiplier()
    {
        if (MaxPavingMultiplierCached.HasValue)
        {
            return MaxPavingMultiplierCached;
        }
        float best = 1f;
        int count = 0;
        foreach (var desc in PavingTileDesc.Enumerator)
        {
            count++;
            if (desc.TryGetStatModifier(CharacterStatType.MovementMultiplier, out var stat))
            {
                best = Mathf.Max(best, stat.ApplyToValue(1f));
            }
        }
        if (count == 0)
        {
            return null;
        }
        MaxPavingMultiplierCached = best;
        return best;
    }

    //Speed of a large tile's surface (no paving), and whether it is dry enough for paving to count
    private static (float speed, bool isDry) SurfaceInfo(LargeHexTile tile)
    {
        if (!SurfaceSpeedCache.TryGetValue(tile, out var info))
        {
            var depth = TerrainChunks.GetWaterDepthInt(tile);
            var speed = Mathf.Max(0.01f, MovementSpeed.GetSpeedForSurfaceType(CurrentSpeedSettings, TerrainChunks.GetSurfaceType(tile), depth));
            info = (speed, depth <= 0);
            SurfaceSpeedCache[tile] = info;
        }
        return info;
    }

    //Tile speeds for the current search: a fine pass asks ~20-30 times per expanded node, mostly for the same few dozen tiles.
    //Cleared in UpdateCachedValues.
    private static Dictionary<FloatHexTile, float> SearchSpeedCache = new Dictionary<FloatHexTile, float>(1000);

    private static float SpeedOnTile(FloatHexTile tile)
    {
        if (!SearchSpeedCache.TryGetValue(tile, out var speed))
        {
            speed = ComputeSpeedOnTile(tile);
            SearchSpeedCache[tile] = speed;
        }
        return speed;
    }

    private static float ComputeSpeedOnTile(FloatHexTile tile)
    {
        var (smallTile, largeTile) = tile.ParentSmallAndLargeTiles();
        var (speed, isDry) = SurfaceInfo(largeTile);
        return isDry ? speed * RoadPlanMultiplier(smallTile) : speed;
    }

    #region Keep to the middle of roads
    //Planning-only costs: they change which route is picked, never how fast anyone moves. Local player only.
    //A tile is only penalized if a better, more central one is next to it. Narrow roads are all edge:
    //penalizing those would just make them less attractive and push routes off the road.
    private static Dictionary<SmallHexTile, float> RoadPlanCache = new Dictionary<SmallHexTile, float>(1000); //Paving multiplier, reduced on road edges
    private static Dictionary<SmallHexTile, bool> RoadEdgeCache = new Dictionary<SmallHexTile, bool>(1000);
    private static Dictionary<SmallHexTile, bool> RoadBonusCache = new Dictionary<SmallHexTile, bool>(1000);
    private static bool RouteUsesRoad; //This search's land route touches a road, so smoothing has to check for leaving it

    private static float RoadPlanMultiplier(SmallHexTile tile)
    {
        if (!IsLocalPlayerPathfind)
        {
            return PavingMultiplierAt(tile);
        }
        if (RoadPlanCache.TryGetValue(tile, out var multiplier))
        {
            return multiplier;
        }

        multiplier = PavingMultiplierAt(tile);
        if (multiplier > 1f && IsRoadEdge(tile))
        {
            foreach (var direction in HexDirectionExtensions.Flat)
            {
                var neighbor = tile.Neighbor(direction);
                if (HasRoadBonus(neighbor) && !IsRoadEdge(neighbor))
                {
                    multiplier = Mathf.Max(1f, multiplier * ROAD_EDGE_SPEED_FACTOR); //Never worse than leaving the road
                    break;
                }
            }
        }
        RoadPlanCache[tile] = multiplier;
        return multiplier;
    }

    private static bool HasRoadBonus(SmallHexTile tile)
    {
        if (!RoadBonusCache.TryGetValue(tile, out var hasBonus))
        {
            hasBonus = PavingMultiplierAt(tile) > 1f;
            RoadBonusCache[tile] = hasBonus;
        }
        return hasBonus;
    }

    private static bool IsOneTilePath(SmallHexTile tile)
    {
        int paved = 0;
        foreach (var direction in HexDirectionExtensions.Flat)
        {
            if (HasRoadBonus(tile.Neighbor(direction)))
            {
                paved++;
            }
        }
        return paved <= 2;
    }

    //How much of a straight segment is off the road, averaged over the line itself and one ROAD_CLEARANCE to either side.
    //Stops early once over the limit
    private static float OffRoadLength(Vector2 a, Vector2 b, uint dimension, float limit = float.MaxValue)
    {
        var delta = b - a;
        var length = delta.magnitude;
        if (length < 0.0001f)
        {
            return 0f;
        }
        var side = new Vector2(-delta.y, delta.x) * (ROAD_CLEARANCE / length);
        int steps = Mathf.Max(1, Mathf.CeilToInt(length / (HexMetrics.InnerRadius / 2f)));
        float perSample = length / (steps * 3);
        float offRoad = 0f;
        for (int s = 0; s < steps; s++)
        {
            var p = a + delta * ((s + 0.5f) / steps);
            for (int k = -1; k <= 1; k++)
            {
                if (!HasRoadBonus(SmallHexTile.FromPosition(p + side * k, dimension)))
                {
                    offRoad += perSample;
                    if (offRoad > limit)
                    {
                        return offRoad;
                    }
                }
            }
        }
        return offRoad;
    }

    //A paved tile with at least one neighbor that gives no speed bonus
    private static bool IsRoadEdge(SmallHexTile tile)
    {
        if (RoadEdgeCache.TryGetValue(tile, out var isEdge))
        {
            return isEdge;
        }
        foreach (var direction in HexDirectionExtensions.Flat)
        {
            if (!HasRoadBonus(tile.Neighbor(direction)))
            {
                isEdge = true;
                break;
            }
        }
        RoadEdgeCache[tile] = isEdge;
        return isEdge;
    }
    #endregion

    //Extra seconds a climb / drop / swim transition between two large tiles costs over walking the ground its animation covers
    private static float TransitionExtraTime(LargeHexTile from, LargeHexTile to) => TransitionInfo(from, to).extra;

    //Whether moving between two large tiles plays a transition animation at all (extra time can be 0 even when it does)
    private static bool RequiresTransition(LargeHexTile from, LargeHexTile to) => TransitionInfo(from, to).requiresTransition;

    private static (float extra, bool requiresTransition) TransitionInfo(LargeHexTile from, LargeHexTile to)
    {
        if (TransitionTimeCache.TryGetValue((from, to), out var info))
        {
            return info;
        }

        float extra = 0f;
        bool requiresTransition = false;
        if (CurrentSettings != null && DoTilesRequireTransition(from, to, CurrentSettings, out var startOffset, out var endOffset, out var moveType))
        {
            requiresTransition = true;
            var duration = TransitionDuration(moveType); //0 for Walk / None / FinishMove
            if (duration > 0f)
            {
                extra = Mathf.Max(0f, duration + TRANSITION_RESTART_PENALTY - startOffset / SurfaceInfo(from).speed - endOffset / SurfaceInfo(to).speed);
            }
        }
        info = (extra, requiresTransition);
        TransitionTimeCache[(from, to)] = info;
        return info;
    }

    //Fine A* edge cost, also used to re-sum path times. If you change this, check HScoreTravelTime and RunCoarsePass too
    private static float EdgeTime(FloatHexTile from, FloatHexTile to)
    {
        var distance = (from.ToCenterPositionVector2() - to.ToCenterPositionVector2()).magnitude;
        var time = distance * 0.5f * (1f / SpeedOnTile(from) + 1f / SpeedOnTile(to));
        var fromLarge = from.ParentLargeTile;
        var toLarge = to.ParentLargeTile;
        if (fromLarge != toLarge)
        {
            time += TransitionExtraTime(fromLarge, toLarge);
        }
        return time;
    }

    //Cost of one grid step of a found path: the diagonal's own cost if the search took a diagonal edge, else EdgeTime
    private static float StepTime(FloatHexTile from, FloatHexTile to) =>
        DiagonalEdgeCost.TryGetValue((from, to), out var cost) ? cost : EdgeTime(from, to);

    private static float SegmentTravelTime(FloatHexTile a, FloatHexTile b) => SegmentTravelTime(a.ToCenterPositionVector2(), b.ToCenterPositionVector2(), a.Dimension);

    //Time to walk a straight segment: speed sampled every InnerRadius, plus transitions at each large-tile crossing
    private static float SegmentTravelTime(Vector2 a, Vector2 b, uint dimension)
    {
        var length = (b - a).magnitude;
        if (length < 0.0001f)
        {
            return 0f;
        }

        int steps = Mathf.Max(1, Mathf.CeilToInt(length / HexMetrics.InnerRadius));
        float stepLength = length / steps;
        float time = 0f;
        for (int s = 0; s < steps; s++)
        {
            var p = Vector2.Lerp(a, b, (s + 0.5f) / steps);
            time += stepLength / ComputeSpeedOnTile(FloatHexTile.FromPosition(p, dimension)); //Arbitrary sample positions: never cached
        }
        HexTerrain.RaycastOnLargeGrid(a, b, dimension, (from, to, p1, p2) =>
        {
            time += TransitionExtraTime(from, to);
            return true;
        });
        return time;
    }

    //Fine A* heuristic (land)
    private static float HScoreTravelTime(FloatHexTile tile, FloatHexTile targetTile)
    {
        //Hex metric at ground speed: exact for straight grid moves on open ground, so the search stays a narrow beam there
        float fallback = tile.DistanceTo(targetTile) * 2f * HexMetrics.InnerRadius / CachedGroundSpeed;
        if (!CoarseActive || !CoarseStartReached)
        {
            return fallback;
        }

        var largeTile = tile.ParentLargeTile;
        //Coarse times run center to center; both this node and the target can be anywhere in their large tiles
        float slack = HexMetrics.TerrainOuterRadius / OptSpeed(largeTile) + HexMetrics.TerrainOuterRadius / CoarseMinSeedOptSpeed;
        if (CoarseClosed.TryGetValue(largeTile, out var coarseG))
        {
            return Mathf.Max(0f, coarseG - slack);
        }
        if (CoarseFrontierF.HasValue)
        {
            //A* with a consistent heuristic closes tiles in F order, so an unclosed tile n has g*(n) >= frontier F - h(n).
            //h is 0 inside the goal disk, so near the start this bound is flat and never below the start's own time
            return Mathf.Max(fallback, CoarseFrontierF.Value - CoarseH(largeTile) - slack);
        }
        return fallback;
    }
    #endregion

    #region Coarse pass (heuristic for land pathfinding)
    private static bool CoarseActive;
    private static bool CoarseStartReached;
    private static float? CoarseFrontierF;
    private static float CoarseVMax = DEFAULT_SPEED; //Upper bound on any coarse edge's speed, so CoarseH never overestimates
    private static Vector2 CoarseStartPosition;
    private static float CoarseMinSeedOptSpeed = DEFAULT_SPEED;
    private static readonly Dictionary<LargeHexTile, float> CoarseClosed = new Dictionary<LargeHexTile, float>(COARSE_MAX_NODES);
    private static readonly Dictionary<LargeHexTile, float> CoarseBestG = new Dictionary<LargeHexTile, float>(COARSE_MAX_NODES);
    private static readonly List<(float F, float G, LargeHexTile Tile)> CoarseHeap = new List<(float, float, LargeHexTile)>(COARSE_MAX_NODES);
    private static readonly HashSet<LargeHexTile> CoarseSeeds = new HashSet<LargeHexTile>();
    private static List<(int dx, int dz)> LargeTileSmallOffsets; //The 13 small tiles of a large tile (7 inner + 6 corners), relative to its center tile
    private static bool LargeTileSmallOffsetsValid;

    //Fastest a large tile can be crossed: its surface speed, x the best paving on any of its small tiles if it is dry.
    //Optimistic on purpose (paving is per small tile), so coarse times stay a lower bound
    private static float OptSpeed(LargeHexTile tile)
    {
        if (OptSpeedCache.TryGetValue(tile, out var speed))
        {
            return speed;
        }

        var (surfaceSpeed, isDry) = SurfaceInfo(tile);
        speed = surfaceSpeed;
        if (isDry && PavingWindowActive && !IsInPavingWindow(tile))
        {
            //Paving is not loaded here: unknown, not absent. Optimistic keeps the coarse heuristic admissible
            speed *= MaxPavingMultiplier() ?? 1f;
        }
        else if (isDry)
        {
            float best = 1f;
            if (EnsureLargeTileSmallOffsets(tile))
            {
                var center = tile.CenterTile.Coordinates;
                for (int i = 0; i < LargeTileSmallOffsets.Count; i++)
                {
                    var (dx, dz) = LargeTileSmallOffsets[i];
                    best = Mathf.Max(best, PavingMultiplierAt(new SmallHexTile(center.X + dx, center.Z + dz, tile.Dimension)));
                }
            }
            else
            {
                foreach (var smallTile in FloatingPlatformDesc.TilesOnCell(tile))
                {
                    best = Mathf.Max(best, PavingMultiplierAt(smallTile));
                }
            }
            speed *= best;
        }
        OptSpeedCache[tile] = speed;
        return speed;
    }

    //Builds the small-tile offset table once and checks it against a neighboring tile before trusting it.
    //Returns false if membership is not translation-invariant, in which case callers use FloatingPlatformDesc.TilesOnCell
    private static bool EnsureLargeTileSmallOffsets(LargeHexTile tile)
    {
        if (LargeTileSmallOffsets == null)
        {
            var center = tile.CenterTile.Coordinates;
            LargeTileSmallOffsets = FloatingPlatformDesc.TilesOnCell(tile).Select(t => (t.Coordinates.X - center.X, t.Coordinates.Z - center.Z)).ToList();
            var other = tile.Neighbor(HexDirectionExtensions.Flat[0]);
            var otherCenter = other.CenterTile.Coordinates;
            var expected = new HashSet<long>(FloatingPlatformDesc.TilesOnCell(other).Select(t => t.GetLongHashCode()));
            LargeTileSmallOffsetsValid = expected.Count == LargeTileSmallOffsets.Count &&
                LargeTileSmallOffsets.All(o => expected.Contains(new SmallHexTile(otherCenter.X + o.dx, otherCenter.Z + o.dz, other.Dimension).GetLongHashCode()));
        }
        return LargeTileSmallOffsetsValid;
    }

    //Covers every small tile the fine search can reach in this large tile: in range if its center or any corner is
    private static bool IsCoarseTileInRegion(LargeHexTile tile, DimensionDescriptionState dimensionDesc)
    {
        if (TerrainChunks.GetTerrainChunk(tile) == null || !Dimensions.IsInBounds(dimensionDesc, tile))
        {
            return false;
        }
        var center = tile.ToCenterPosition2();
        if (IsTileInRange(center))
        {
            return true;
        }
        for (int i = 0; i < 6; i++) //LargeHexTileCorners2D[6] repeats [0]
        {
            if (IsTileInRange(center + HexMetrics.LargeHexTileCorners2D[i]))
            {
                return true;
            }
        }
        return false;
    }

    //Reverse Dijkstra over large tiles, from the target(s) toward the start, in travel time. Runs once per pathfind, before the fine A*
    private static void RunCoarsePass(FloatHexTile startTile, FloatHexTile targetTile, HashSet<SmallHexTile> allTargetTiles, PathfindingDesc settings, DimensionDescriptionState dimensionDesc)
    {
        CoarseActive = false;
        CoarseStartReached = false;
        CoarseFrontierF = null;
        CoarseClosed.Clear();
        CoarseBestG.Clear();
        CoarseHeap.Clear();
        CoarseSeeds.Clear();

        //Only the local player's own pathfinds (on foot or on their deployable). Pets and auto-following mounts pathfind every 0.5 s
        if (!IsLocalPlayerPathfind)
        {
            return;
        }
        var coarseTimer = System.Diagnostics.Stopwatch.StartNew();

        var startCell = startTile.ParentLargeTile;
        if (allTargetTiles != null && allTargetTiles.Count > 0)
        {
            foreach (var target in allTargetTiles)
            {
                CoarseSeeds.Add(target.ParentLargeTile);
            }
        }
        else
        {
            CoarseSeeds.Add(targetTile.ParentLargeTile);
        }

        int minDistance = int.MaxValue;
        float minSeedSpeed = float.MaxValue;
        foreach (var seed in CoarseSeeds)
        {
            minDistance = Math.Min(minDistance, seed.DistanceTo(startCell));
            minSeedSpeed = Mathf.Min(minSeedSpeed, OptSpeed(seed));
        }
        if (minDistance <= COARSE_MIN_DISTANCE)
        {
            return; //Short path: the fallback heuristic is good enough
        }

        CoarseActive = true;
        CoarseMinSeedOptSpeed = minSeedSpeed;
        //A* toward the start: the heuristic needs the fastest speed any coarse edge can have (surface x best paving)
        float maxSurfaceSpeed = CachedGroundSpeed;
        foreach (var movementSpeed in CurrentSpeedSettings)
        {
            maxSurfaceSpeed = Mathf.Max(maxSurfaceSpeed, movementSpeed.Speed);
        }
        CoarseVMax = maxSurfaceSpeed * (MaxPavingMultiplier() ?? 2f); //Too high only weakens the heuristic
        CoarseStartPosition = startCell.ToCenterPosition2();
        //The client only holds terrain near the player. A target outside it can't seed the search; instead seed the
        //edge of the loaded terrain with the straight-line ground-speed time from there to the target
        CoarseUnknownSeeds.Clear();
        foreach (var seed in CoarseSeeds)
        {
            if (!TerrainChunks.ElevationAndWaterLevelInt(seed, out _, out _))
            {
                CoarseUnknownSeeds.Add(seed);
                continue;
            }
            CoarseBestG[seed] = 0f;
            CoarseHeapPush(CoarseH(seed), 0f, seed);
        }
        int edgeSeeds = CoarseUnknownSeeds.Count > 0 ? AddEdgeSeeds(startCell, settings, dimensionDesc) : 0;
        if (edgeSeeds > 0)
        {
            //Slack term in HScoreTravelTime: the search's sources are now the edge tiles too
            foreach (var seed in CoarseBestG.Keys)
            {
                minSeedSpeed = Mathf.Min(minSeedSpeed, OptSpeed(seed));
            }
            CoarseMinSeedOptSpeed = minSeedSpeed;
        }

        const float coarseStep = 2f * HexMetrics.TerrainInnerRadius; //Center to center distance of neighboring large tiles
        while (CoarseHeap.Count > 0 && CoarseClosed.Count < COARSE_MAX_NODES)
        {
            var (_, g, tile) = CoarseHeapPop();
            if (CoarseClosed.ContainsKey(tile) || g > CoarseBestG[tile])
            {
                continue; //Stale heap entry
            }
            CoarseClosed[tile] = g;

            if (!TerrainChunks.ElevationAndWaterLevelInt(tile, out int tileElevation, out int tileWaterLevel))
            {
                continue;
            }
            int tilePlayerElevation = TerrainChunks.PlayerSurfaceElevationInt(tileElevation, tileWaterLevel);
            bool tileIsSubmerged = tileWaterLevel > tileElevation;
            bool tileShouldSwim = ShouldSwim(tileElevation, tileWaterLevel);

            foreach (var direction in HexDirectionExtensions.Flat)
            {
                var neighbor = tile.Neighbor(direction);
                if (CoarseClosed.ContainsKey(neighbor) || !IsCoarseTileInRegion(neighbor, dimensionDesc) ||
                    !TerrainChunks.ElevationAndWaterLevelInt(neighbor, out int neighborElevation, out int neighborWaterLevel))
                {
                    continue;
                }
                if (neighbor != startCell && !CanWalkInWater(WaterDepth(neighborElevation, neighborWaterLevel), settings))
                {
                    continue;
                }

                //The search runs backwards, so the player would move neighbor -> tile. Same argument order as EdgesForSmallTile (current, next)
                int neighborPlayerElevation = TerrainChunks.PlayerSurfaceElevationInt(neighborElevation, neighborWaterLevel);
                bool neighborIsSubmerged = neighborWaterLevel > neighborElevation;
                if (IsImpassableCliff(neighborPlayerElevation, tilePlayerElevation, neighborIsSubmerged, tileIsSubmerged, neighborWaterLevel, tileWaterLevel, settings))
                {
                    continue;
                }

                float cost = coarseStep * 0.5f * (1f / OptSpeed(neighbor) + 1f / OptSpeed(tile));
                if (neighborElevation != tileElevation || ShouldSwim(neighborElevation, neighborWaterLevel) != tileShouldSwim)
                {
                    cost += TransitionExtraTime(neighbor, tile);
                }

                var newG = g + cost;
                if (!CoarseBestG.TryGetValue(neighbor, out var oldG) || newG < oldG)
                {
                    CoarseBestG[neighbor] = newG;
                    CoarseHeapPush(newG + CoarseH(neighbor), newG, neighbor);
                }
            }

            if (tile == startCell)
            {
                CoarseStartReached = true;
                break;
            }
        }

        //Smallest time still waiting in the open set: a lower bound for every tile the pass did not close
        while (CoarseHeap.Count > 0)
        {
            var top = CoarseHeap[0];
            if (CoarseClosed.ContainsKey(top.Tile) || top.G > CoarseBestG[top.Tile])
            {
                CoarseHeapPop();
                continue;
            }
            CoarseFrontierF = top.F;
            break;
        }

        coarseTimer.Stop();
        Log.Verbose($"Coarse pass: {CoarseClosed.Count} large tiles closed, start reached {CoarseStartReached}, {coarseTimer.Elapsed.TotalMilliseconds:0.0} ms, distance {minDistance} large tiles, edge seeds {edgeSeeds}");
    }

    private static readonly List<LargeHexTile> CoarseUnknownSeeds = new List<LargeHexTile>();
    private static readonly HashSet<(int, int)> CoarseLoadedChunks = new HashSet<(int, int)>();

    //A chunk the player could walk into that the client has not loaded (outside the subscription window, inside the world)
    private static bool IsMissingInBoundsChunk(int chunkX, int chunkZ)
    {
        return !CoarseLoadedChunks.Contains((chunkX, chunkZ)) &&
               chunkX >= CachedRegion.RegionMinChunkX && chunkX <= CachedRegion.RegionMaxChunkX &&
               chunkZ >= CachedRegion.RegionMinChunkZ && chunkZ <= CachedRegion.RegionMaxChunkZ;
    }

    //Seeds every walkable loaded tile next to unloaded in-bounds terrain, at the straight-line ground-speed time to the
    //nearest unknown target. Overworld only: other dimensions are a single chunk with no unloaded neighbors.
    //Returns the number of seeds pushed
    private static int AddEdgeSeeds(LargeHexTile startCell, PathfindingDesc settings, DimensionDescriptionState dimensionDesc)
    {
        var dimension = startCell.Dimension;
        if (dimension != Dimensions.OVERWORLD)
        {
            return 0;
        }

        CoarseLoadedChunks.Clear();
        foreach (var chunk in SpacetimeService.conn.Db.TerrainChunkState.Iter())
        {
            if (chunk.Dimension == dimension)
            {
                CoarseLoadedChunks.Add((chunk.ChunkX, chunk.ChunkZ));
            }
        }

        const float coarseStep = 2f * HexMetrics.TerrainInnerRadius;
        int pushed = 0;
        foreach (var chunk in SpacetimeService.conn.Db.TerrainChunkState.Iter())
        {
            if (chunk.Dimension != dimension)
            {
                continue;
            }
            bool hasMissingNeighbor = false;
            for (int dx = -1; dx <= 1 && !hasMissingNeighbor; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    if ((dx != 0 || dz != 0) && IsMissingInBoundsChunk(chunk.ChunkX + dx, chunk.ChunkZ + dz))
                    {
                        hasMissingNeighbor = true;
                        break;
                    }
                }
            }
            if (!hasMissingNeighbor)
            {
                continue; //Interior chunk of the window
            }

            for (int lz = 0; lz < TerrainChunkState.Height; lz++)
            {
                for (int lx = 0; lx < TerrainChunkState.Width; lx++)
                {
                    if (lx != 0 && lx != TerrainChunkState.Width - 1 && lz != 0 && lz != TerrainChunkState.Height - 1)
                    {
                        continue; //Only border tiles can touch another chunk
                    }
                    var tile = LargeHexTile.FromOffsetCoordinates(chunk.ChunkX * TerrainChunkState.Width + lx, chunk.ChunkZ * TerrainChunkState.Height + lz, dimension);
                    bool isEdge = false;
                    foreach (var direction in HexDirectionExtensions.Flat)
                    {
                        var neighborChunk = tile.Neighbor(direction).ChunkCoordinates;
                        if ((neighborChunk.X != chunk.ChunkX || neighborChunk.Z != chunk.ChunkZ) && IsMissingInBoundsChunk(neighborChunk.X, neighborChunk.Z))
                        {
                            isEdge = true;
                            break;
                        }
                    }
                    if (!isEdge || !IsCoarseTileInRegion(tile, dimensionDesc))
                    {
                        continue;
                    }
                    var index = chunk.GetIndex(tile);
                    if (!CanWalkInWater(WaterDepth(chunk.GetElevation(index), chunk.GetWaterLevelInt(index)), settings))
                    {
                        continue;
                    }

                    float g0 = float.MaxValue;
                    foreach (var unknown in CoarseUnknownSeeds)
                    {
                        g0 = Mathf.Min(g0, tile.DistanceTo(unknown) * coarseStep / CachedGroundSpeed);
                    }
                    if (CoarseBestG.TryGetValue(tile, out var existing) && existing <= g0)
                    {
                        continue;
                    }
                    CoarseBestG[tile] = g0;
                    CoarseHeapPush(g0 + CoarseH(tile), g0, tile);
                    pushed++;
                }
            }
        }
        return pushed;
    }

    //Time lower bound from a large tile to the goal disk around the start (A* heuristic of the reverse coarse search).
    //Consistent: neighbors are exactly one coarse step apart and every coarse edge costs at least coarseStep / CoarseVMax
    private static float CoarseH(LargeHexTile tile)
    {
        float distance = (tile.ToCenterPosition2() - CoarseStartPosition).magnitude - COARSE_GOAL_RADIUS_TILES * 2f * HexMetrics.TerrainInnerRadius;
        return distance > 0f ? distance / CoarseVMax : 0f;
    }

    private static bool CoarseHeapLess(int a, int b)
    {
        var x = CoarseHeap[a];
        var y = CoarseHeap[b];
        return x.F < y.F || (x.F == y.F && x.G < y.G);
    }

    private static void CoarseHeapPush(float f, float g, LargeHexTile tile)
    {
        CoarseHeap.Add((f, g, tile));
        int i = CoarseHeap.Count - 1;
        while (i > 0)
        {
            int parent = (i - 1) / 2;
            if (!CoarseHeapLess(i, parent))
            {
                break;
            }
            (CoarseHeap[parent], CoarseHeap[i]) = (CoarseHeap[i], CoarseHeap[parent]);
            i = parent;
        }
    }

    private static (float F, float G, LargeHexTile Tile) CoarseHeapPop()
    {
        var top = CoarseHeap[0];
        int last = CoarseHeap.Count - 1;
        CoarseHeap[0] = CoarseHeap[last];
        CoarseHeap.RemoveAt(last);
        int i = 0;
        while (true)
        {
            int left = 2 * i + 1;
            int right = left + 1;
            int smallest = i;
            if (left < CoarseHeap.Count && CoarseHeapLess(left, smallest))
            {
                smallest = left;
            }
            if (right < CoarseHeap.Count && CoarseHeapLess(right, smallest))
            {
                smallest = right;
            }
            if (smallest == i)
            {
                break;
            }
            (CoarseHeap[smallest], CoarseHeap[i]) = (CoarseHeap[i], CoarseHeap[smallest]);
            i = smallest;
        }
        return top;
    }
    #endregion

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