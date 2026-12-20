using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using BitCraft;
using BitCraft.StaticData;
using System.Reflection;
using RishUI.MemoryManagement;

public class LocalPlayerAction : MonoBehaviour
{
    public static List<WorldPathFinder.PathfindingResult.PathNode> Path { get; private set; }

    private static bool _blockMovement;
    public static bool BlockMovement
    {
        get => _blockMovement || (GameInitializer.Shared?.IsReconnecting ?? false);
        set => _blockMovement = value;
    }

    public static event System.Action<List<WorldPathFinder.PathfindingResult.PathNode>> StartedNewMove;

    public static System.Action<FloatHexTile> OnPlayerInitiatedMove;


    private static Player _player;
    private static FloatHexTile LocalFloatCoordinates => _player.Deployable != null ? _player.Deployable.LocalFloatCoordinates : _player.LocalFloatCoordinates;

    private void Awake()
    {
        _player = GetComponentInChildren<Player>();
    }

    public static void ResetMovementState()
    {
        ClearPath();
    }

    public static void ClearPath()
    {
        EndLegs();
        Path = new List<WorldPathFinder.PathfindingResult.PathNode>();
        StartedNewMove?.Invoke(Path);
    }

    public static void InitiateMoveCallback(FloatHexTile destination)
    {
        OnPlayerInitiatedMove?.Invoke(destination);
    }

    public static bool FollowPath(WorldPathFinder.PathfindingResult path, System.Action onMoveComplete = null, bool keepCallbackOnPartial = false)
    {
        if (!keepCallbackOnPartial)
        {
            EndLegs(); //Any move that is not the next leg of a long-distance move ends its leg chain
        }
        if (BlockMovement || Player.Local.Animator.TraversalAnimator.IsPlayingBlockingTransition)
        {
            return false;
        }
        if (path.Path == null || path.Path.Count < 2)
        {
            if (path.FoundPathToTarget)
            {
                onMoveComplete?.Invoke();
            }
            else
            {
                //MainSceneController.Shared.SendNotification("No path found.");
            }
            return path.FoundPathToTarget;
        }

        Path = path.Path;
        StartedNewMove?.Invoke(Path);
        if (!path.FoundPathToTarget && !keepCallbackOnPartial)//Only callback on success
        {
            onMoveComplete = null;
        }

        if (DeployableEntity.Local != null)
        {
            DeployableEntity.Local.StartMove(path.Path, onMoveComplete);
        }
        else
        {
            Player.Local.StartMove(path.Path, onMoveComplete);
        }

        return true;
    }

    public static bool FollowPathToNeighbor(SmallHexTile target, System.Action callback = null)
    {
        if (BlockMovement)
        {
            return false;
        }

        var start = LocalFloatCoordinates;
        var path = WorldPathFinder.ShortestPathToNeighbor(start, target);

        FollowPath(path, callback);
        return true;
    }

    public static bool FollowPathToOneOfNeighbors(HashSet<SmallHexTile> targets, HashSet<SmallHexTile> offLimits = null, System.Action callback = null)
    {
        if (BlockMovement)
        {
            return false;
        }

        var start = LocalFloatCoordinates;
        var path = WorldPathFinder.ShortestPathToOneOfNeighbors(start, targets.First(), targets, offLimits: offLimits);

        FollowPath(path, callback);
        return true;
    }

    public static bool TryFollowPathToOneOfNeighbors(HashSet<SmallHexTile> targets, HashSet<SmallHexTile> offLimits,
        System.Func<FloatHexTile, bool> isInvalidDestination, System.Action callback = null)
    {
        if (BlockMovement)
        {
            return false;
        }

        var path = WorldPathFinder.ShortestPathToOneOfNeighbors(LocalFloatCoordinates, targets.First(), targets, offLimits: offLimits,
            isInvalidDestination: isInvalidDestination);
        if (!path.FoundPathToTarget)
        {
            return false;
        }
        return FollowPath(path, callback);
    }

    public static bool FollowPathToOneOfTiles(HashSet<SmallHexTile> targets, HashSet<SmallHexTile> offLimits = null, System.Action callback = null)
    {
        if (BlockMovement)
        {
            return false;
        }

        var start = LocalFloatCoordinates;
        var path = WorldPathFinder.ShortestPathToOneOfNeighbors(start, targets.First(), targets, offLimits: offLimits, distanceFromTarget: 0.1f);

        FollowPath(path, callback);
        return true;
    }

    public static bool FollowPathToNpc(FloatHexTile target, NpcEntity npc, System.Action callback = null)
    {
        if (BlockMovement)
        {
            return false;
        }

        var start = LocalFloatCoordinates;
        var path = WorldPathFinder.ShortestPathToNeighbor(start, target.ParentSmallTile, distanceFromTarget: 2.8f);

        FollowPath(path, callback);
        return true;
    }

    public static bool FollowPathTo(FloatHexTile target, System.Action callback = null, bool allowLegs = false)
    {
        EndLegs();
        if (BlockMovement)
        {
            return false;
        }

        if (!Dimensions.IsInBounds(target.ParentSmallTile))
        {
            return false;
        }

        var start = LocalFloatCoordinates;
        if (!allowLegs || _player.Deployable != null || !CanMoveNow())
        {
            var singlePath = WorldPathFinder.ShortestPath(start, target);
            FollowPath(singlePath, callback);
            return singlePath.FoundPathToTarget;
        }

        var path = WorldPathFinder.ShortestPath(start, target, legMode: true);
        if ((!path.FoundPathToTarget && MakesProgress(path)) || IsBlindPathBeyondWindow(path, target))
        {
            //Too far for one search budget: walk it in legs
            if (!WindowHandlerSubscribed)
            {
                SubscriptionQueries.OnSubscriptionsUpdated += OnSubscriptionsUpdated;
                WindowHandlerSubscribed = true;
            }
            LegsActive = true;
            LegDeployableId = 0;
            LegTarget = target;
            LegCallback = callback;
            LegCount = 0;
            WindowReplans = 0;
            return StartLeg(path);
        }

        FollowPath(path, callback);
        return path.FoundPathToTarget;
    }

    #region Long-distance moves, split into legs
    //A click too far for one pathfind's node budget is walked as a chain of ordinary pathfinds ("legs"), each to the
    //original target. Just before a leg's final segment starts (MobileEntityBehavior hook) the next leg is planned from
    //where the player stands. The chain ends when a leg reaches the target, makes no progress, hits MAX_LEGS, or the
    //player does anything else (any other move, stop, teleport, WASD, ClearPath).
    private const int MAX_LEGS = 40;
    private const float MIN_LEG_PROGRESS_SECONDS = 1f; //A leg must cut the estimated travel time left by at least this

    private static bool LegsActive;
    private static FloatHexTile LegTarget;
    private static System.Action LegCallback;
    private static System.Action LegContinuation; //Move-complete action of the current leg; a distinct instance per leg
    private static int LegCount;
    private static int LegGeneration; //Bumped on every leg start and on EndLegs, so stale continuations do nothing
    private static int LegPendingGeneration; //0 = none. Set when a leg ended without a preemptive re-plan

    //Paving window re-plans: paving is only loaded for the player's chunk +-1, so legs are planned inside that window and
    //re-planned at the next waypoint once it has moved.
    private const int MAX_WINDOW_REPLANS = 40; //Per click; window re-plans do not count against MAX_LEGS
    private const int WINDOW_REPLAN_MIN_LARGE_TILES = 16; //A road along a chunk seam must not re-plan every few tiles
    private static bool LegWindowDirty;
    private static ChunkCoordinates LegPlannedCenter;
    private static LargeHexTile LegPlannedTile;
    private static bool LegPlanWasBlind; //Last leg plan could not use the paving window (start was not in its center chunk)
    private static int WindowReplans;
    private static bool WindowHandlerSubscribed;

    //Loop guard: from different loaded windows the best way on can differ, so a chain can turn back and forth between two
    //places. Coming back to where a plan started: first finish legs without window re-plans, then give up
    private const int LEG_LOOP_RETURN_LARGE_TILES = 4; //This close to an earlier plan's start...
    private const int LEG_LOOP_AWAY_LARGE_TILES = 12; //...after a plan started this far from it
    private static readonly System.Collections.Generic.List<LargeHexTile> LegPlanStarts = new System.Collections.Generic.List<LargeHexTile>();
    private static bool LegLoopSeen;

    private static bool IsBackAtEarlierPlan()
    {
        var here = LocalFloatCoordinates.ParentLargeTile;
        bool wasAway = false;
        for (int i = LegPlanStarts.Count - 1; i >= 0; i--)
        {
            int distance = LegPlanStarts[i].DistanceTo(here);
            if (wasAway && distance <= LEG_LOOP_RETURN_LARGE_TILES)
            {
                return true;
            }
            wasAway |= distance >= LEG_LOOP_AWAY_LARGE_TILES;
        }
        return false;
    }

    //Mounted chains (land mounts): the same legs, moving the mount.
    private static ulong LegDeployableId; //0 = on foot

    //The mover is still the one the chain started with (and, for a mount, the player is still driving it)
    private static bool LegMoverValid(ulong deployableId)
    {
        if (_player == null || (_player.Deployable?.EntityId ?? 0) != deployableId)
        {
            return false;
        }
        return deployableId == 0 ||
               (DeployableEntity.Local != null && DeployableEntity.Local.EntityId == deployableId && !_player.IsPassenger);
    }

    private static bool CanMoverMoveNow(ulong deployableId)
    {
        if (deployableId == 0)
        {
            return CanMoveNow();
        }
        //Mounts ignore player speed modifiers, so no movement-multiplier check
        var player = Player.Local;
        return player != null && player.State != null && !player.State.Incapacitated && !BlockMovement && LegMoverValid(deployableId);
    }

    private static MobileEntityBehavior LegMoverBehavior() =>
        LegDeployableId != 0 ? DeployableEntity.Local?.MobileEntity : Player.Local?._mobileEntityBehavior;

    //A stopped mount whose move did not end through FollowDeployablePath's wrapper must still end the driver's animation
    private static void SettleMount()
    {
        var mount = DeployableEntity.Local;
        if (mount != null && !mount.IsMoving)
        {
            mount.InterruptMoveAnimation();
        }
    }

    //FollowDeployablePath returns true even when StartMove refused (incapacitated, not local). Prove the move started.
    //wrapCallback: end the driver's animation at arrival, as FollowDeployablePath does; leg continuations are passed bare
    //so the move-complete identity check holds
    private static bool FollowDeployablePathAndProveStart(WorldPathFinder.PathfindingResult path, System.Action onComplete, bool wrapCallback)
    {
        var mount = DeployableEntity.Local;
        if (path.Path == null || path.Path.Count < 2 || mount == null || mount.MobileEntity == null)
        {
            return false;
        }
        var behavior = mount.MobileEntity;
        var startsBefore = behavior.LocalMoveStarts;
        Path = path.Path;
        StartedNewMove?.Invoke(Path);
        mount.StartMove(path.Path, wrapCallback ? () => { DeployableEntity.Local?.InterruptMoveAnimation(); onComplete?.Invoke(); } : onComplete);
        return behavior.LocalMoveStarts != startsBefore && behavior.IsMoving;
    }

    private static void OnSubscriptionsUpdated()
    {
        if (LegsActive && SubscriptionQueries.CurrentChunkCoords != LegPlannedCenter)
        {
            LegWindowDirty = true;
        }
    }

    //A search that could not use the paving window (subscription for the player's chunk still loading) found a target
    //beyond the window: walk it as a leg, so the window re-plan corrects it once paving arrives, instead of walking it blind
    private static bool IsBlindPathBeyondWindow(WorldPathFinder.PathfindingResult path, FloatHexTile target)
    {
        //MakesProgress: arrival and sub-second hops fall through to the normal found-target handling, which ends the chain
        if (!path.FoundPathToTarget || path.UsedPavingWindow || !MakesProgress(path) || target.Dimension != Dimensions.OVERWORLD)
        {
            return false;
        }
        var chunk = ChunkCoordinates.FromLargeHexTile(target.ParentLargeTile);
        var center = SubscriptionQueries.CurrentChunkCoords;
        return System.Math.Abs(chunk.X - center.X) > SubscriptionQueries.EntityChunkRadius ||
               System.Math.Abs(chunk.Z - center.Z) > SubscriptionQueries.EntityChunkRadius;
    }

    private static void NoteLegPlan()
    {
        LegWindowDirty = false;
        LegPlannedCenter = SubscriptionQueries.CurrentChunkCoords;
        LegPlannedTile = LocalFloatCoordinates.ParentLargeTile;
    }

    public static void EndLegs()
    {
        if (LegDeployableId != 0 && LegPendingGeneration != 0)
        {
            SettleMount(); //A mount leg arrived and was waiting for its continuation
        }
        LegDeployableId = 0;
        LegsActive = false;
        LegGeneration++;
        LegPendingGeneration = 0;
        LegWindowDirty = false;
        LegPlanWasBlind = false;
        WindowReplans = 0;
        LegPlanStarts.Clear();
        LegLoopSeen = false;
        LegContinuation = null;
        LegCallback = null;
    }

    //Same conditions under which Player.StartMove / StartLocalMove silently refuse to move
    private static bool CanMoveNow()
    {
        var player = Player.Local;
        return player != null && player.State != null && !player.State.Incapacitated && !BlockMovement &&
               CharacterStatsState.Stat(Player.LocalEntityId, CharacterStatType.MovementMultiplier) > 0.01f;
    }

    private static bool MakesProgress(WorldPathFinder.PathfindingResult path)
    {
        //Compared within one pathfind only: estimates from different legs may use different heuristics
        return path.Path != null && path.Path.Count >= 2 &&
               path.StartEstimate.HasValue && path.EndEstimate.HasValue &&
               path.StartEstimate.Value - path.EndEstimate.Value >= MIN_LEG_PROGRESS_SECONDS;
    }

    //FollowPath can return true without starting a move (path too short, incapacitated, zero speed). Prove it started
    private static bool FollowPathAndProveStart(WorldPathFinder.PathfindingResult path, System.Action onMoveComplete, bool keepCallbackOnPartial)
    {
        var behavior = Player.Local != null ? Player.Local._mobileEntityBehavior : null;
        if (behavior == null)
        {
            return false;
        }
        var startsBefore = behavior.LocalMoveStarts;
        var followed = FollowPath(path, onMoveComplete, keepCallbackOnPartial);
        return followed && behavior.LocalMoveStarts != startsBefore && behavior.IsMoving;
    }

    //windowRefresh: re-planned because the paving window moved; counted against MAX_WINDOW_REPLANS, not MAX_LEGS
    private static bool StartLeg(WorldPathFinder.PathfindingResult path, bool windowRefresh = false)
    {
        LegGeneration++;
        var generation = LegGeneration;
        bool started;
        if (LegDeployableId != 0)
        {
            LegContinuation = () =>
            {
                if (!LegsActive || generation != LegGeneration)
                {
                    DeployableEntity.Local?.InterruptMoveAnimation(); //Chain already ended: arrive like a normal mounted move
                }
                OnLegFinished(generation);
            };
            started = FollowDeployablePathAndProveStart(path, LegContinuation, false);
        }
        else
        {
            LegContinuation = () => OnLegFinished(generation); //Capturing closure: a new delegate instance per leg
            started = FollowPathAndProveStart(path, LegContinuation, true);
        }
        if (!started)
        {
            EndLegs();
            return false;
        }
        if (windowRefresh)
        {
            WindowReplans++;
        }
        else
        {
            LegCount++;
        }
        LegPlanWasBlind = !path.UsedPavingWindow;
        NoteLegPlan();
        LegPlanStarts.Add(LegPlannedTile);
        var window = LegPlanWasBlind ? "blind" : $"({LegPlannedCenter.X}, {LegPlannedCenter.Z})";
        Log.Verbose($"Click-to-move {(LegDeployableId != 0 ? "mount " : "")}{(windowRefresh ? "re-plan" : "leg")} {(windowRefresh ? WindowReplans : LegCount)} towards {LegTarget}: estimate {path.StartEstimate:0.0}s -> {path.EndEstimate:0.0}s, paving window {window}");
        return true;
    }

    //Called by MobileEntityBehavior at a completed waypoint, before the next segment starts. True only if a new move started
    public static bool TryContinueLegsAtNode(MobileEntityBehavior behavior)
    {
        if (!LegsActive || behavior == null || Player.Local == null || behavior != LegMoverBehavior())
        {
            return false;
        }
        if (!behavior.IsMoveCompleteAction(LegContinuation))
        {
            return false;
        }
        if (LegDeployableId == 0 && Player.Local.Animator.TraversalAnimator.IsPlayingBlockingTransition)
        {
            return false;
        }
        if (behavior.NextSegmentIsFinalWalk)
        {
            return ContinueLegs(true);
        }
        //Paving window moved: re-plan with the new paving once the subscription for the player's own chunk has completed
        //(otherwise the search could not use the window and would plan blind)
        if (LegWindowDirty && !LegLoopSeen && behavior.NextSegmentIsWalk && WindowReplans < MAX_WINDOW_REPLANS &&
            ChunkCoordinates.FromLargeHexTile(LocalFloatCoordinates.ParentLargeTile) == SubscriptionQueries.CurrentChunkCoords &&
            (LegPlanWasBlind || LocalFloatCoordinates.ParentLargeTile.DistanceTo(LegPlannedTile) >= WINDOW_REPLAN_MIN_LARGE_TILES))
        {
            Log.Verbose($"Click-to-move re-plan: paving window moved to ({SubscriptionQueries.CurrentChunkCoords.X}, {SubscriptionQueries.CurrentChunkCoords.Z})");
            return ContinueLegs(true, windowOnly: true);
        }
        return false;
    }

    private static void OnLegFinished(int generation)
    {
        //Never start a move in-line here: MobileEntityBehavior clears the callback and disables itself right after this
        if (LegsActive && generation == LegGeneration)
        {
            LegPendingGeneration = generation;
        }
    }

    private void Update()
    {
        if (LegPendingGeneration == 0)
        {
            return;
        }
        var generation = LegPendingGeneration;
        LegPendingGeneration = 0;
        if (LegsActive && generation == LegGeneration)
        {
            ContinueLegs(false);
        }
    }

    private void OnDestroy()
    {
        EndLegs();
    }

    //preemptive: called at a waypoint while the current leg is still moving; false: the leg already ended.
    //windowOnly: a paving-window refresh mid-leg. Failure must not end the chain: the current leg keeps walking and its
    //own end-of-leg re-plan still happens
    private static bool ContinueLegs(bool preemptive, bool windowOnly = false)
    {
        bool isMount = LegDeployableId != 0; //Captured before anything below calls EndLegs (which resets it)
        bool started = ContinueLegsCore(preemptive, windowOnly, isMount);
        if (!started && !preemptive && isMount)
        {
            SettleMount(); //The leg already ended and nothing new started
        }
        return started;
    }

    private static bool ContinueLegsCore(bool preemptive, bool windowOnly, bool isMount)
    {
        if (windowOnly && LegsActive && !LegMoverValid(LegDeployableId))
        {
            EndLegs(); //Dismounted / switched mounts: the chain cannot continue
            return false;
        }
        bool blocked = !LegsActive || _player == null || !LegMoverValid(LegDeployableId) || !CanMoverMoveNow(LegDeployableId) ||
                       LocalFloatCoordinates.ParentSmallTile.Dimension != LegTarget.ParentSmallTile.Dimension;
        if (windowOnly && blocked)
        {
            if (LegsActive)
            {
                NoteLegPlan(); //Window seen; the current plan stays
            }
            return false;
        }
        if (blocked || (!windowOnly && LegCount >= MAX_LEGS)) //Window re-plans are capped by MAX_WINDOW_REPLANS instead
        {
            EndLegs();
            return false;
        }

        var path = WorldPathFinder.ShortestPath(LocalFloatCoordinates, LegTarget, legMode: true);
        if (IsBlindPathBeyondWindow(path, LegTarget))
        {
            return StartLeg(path, windowOnly);
        }
        if (path.FoundPathToTarget)
        {
            var callback = LegCallback;
            EndLegs();
            if (path.Path == null || path.Path.Count < 2)
            {
                if (!preemptive)
                {
                    if (isMount)
                    {
                        DeployableEntity.Local?.InterruptMoveAnimation();
                        callback?.Invoke(); //Already there: arrive like a normal mounted move
                    }
                    else
                    {
                        FollowPath(path, callback); //Already there: invokes the callback like a normal arrival
                    }
                }
                return false; //Preemptive: the current leg's final segment runs normally
            }
            return isMount ? FollowDeployablePathAndProveStart(path, callback, true) : FollowPathAndProveStart(path, callback, false);
        }

        bool giveUp = false;
        if (IsBackAtEarlierPlan())
        {
            giveUp = LegLoopSeen;
            LegLoopSeen = true;
            LegPlanStarts.Clear(); //Only another full loop counts, not a second plan on this same return
            Log.Verbose($"Click-to-move towards {LegTarget}: back where an earlier leg was planned, {(giveUp ? "giving up" : "no more window re-plans")}");
            if (windowOnly)
            {
                NoteLegPlan();
                return false; //The current leg goes on to its end
            }
        }
        if (!giveUp && MakesProgress(path))
        {
            return StartLeg(path, windowOnly);
        }

        if (windowOnly)
        {
            NoteLegPlan(); //Window seen; the current plan stays
            return false;
        }
        EndLegs();
        return false;
    }
    #endregion

    public static bool FollowDeployablePathTo(FloatHexTile target, MovementType movementType, System.Action onMoveComplete = null, bool allowLegs = false)
    {
        EndLegs();
        if (!Dimensions.IsInBounds(target.ParentSmallTile))
        {
            // Tried to clamp but the raft does funny things when hold-clicking against the boundaries of the world
            return false;
        }

        RequestManager.Shared.CancelQueue(PlayerActionType.DeployableMove.GetLayer());

        var deployableId = _player.Deployable.EntityId;

        var deployable = DeployableEntity.Local;
        var start = deployable.LocalFloatCoordinates;
        WorldPathFinder.PathfindingResult path;
        if (movementType is MovementType.Ground or MovementType.Amphibious)
        {
            if (allowLegs && CanMoverMoveNow(deployableId))
            {
                path = WorldPathFinder.ShortestPath(start, target, legMode: true);
                if ((!path.FoundPathToTarget && MakesProgress(path)) || IsBlindPathBeyondWindow(path, target))
                {
                    //Too far for one search budget: ride it in legs
                    if (!WindowHandlerSubscribed)
                    {
                        SubscriptionQueries.OnSubscriptionsUpdated += OnSubscriptionsUpdated;
                        WindowHandlerSubscribed = true;
                    }
                    LegsActive = true;
                    LegDeployableId = deployableId;
                    LegTarget = target;
                    LegCallback = onMoveComplete;
                    LegCount = 0;
                    WindowReplans = 0;
                    return StartLeg(path);
                }
            }
            else
            {
                path = WorldPathFinder.ShortestPath(start, target);
            }
        }
        else
        {
            path = WorldPathFinder.ShortestNauticalPath(start, target);
        }
        return FollowDeployablePath(path, onMoveComplete);
    }

    public static bool FollowDeployablePathToNpc(FloatHexTile target, NpcEntity npc, System.Action callback = null)
    {
        RequestManager.Shared.CancelQueue(PlayerActionType.DeployableMove.GetLayer());

        var deployableId = _player.Deployable.EntityId;

        var deployable = DeployableEntity.Local;
        var start = deployable.LocalFloatCoordinates;
        var path = WorldPathFinder.ShortestPathToNeighbor(start, target.ParentSmallTile, distanceFromTarget: 3.8f);

        FollowDeployablePath(path, callback);
        return true;
    }

    public static void FollowDeployablePathToResource(ResourceState resource, MovementType movementType, int range, System.Action onMoveComplete = null)
    {
        var footprint = resource.Footprint(GameState.Coordinates(resource.EntityId));
        var coords = GameState.Coordinates(resource.EntityId);

        HashSet<SmallHexTile> targetCoords;

        if (footprint != null)
        {
            targetCoords = footprint.Where(fp => fp.Item2 != FootprintType.Perimeter).Select(fp => fp.Item1).ToHashSet();
        }
        else
        {
            targetCoords = new HashSet<SmallHexTile>(1) { coords };
        }

        var start = DeployableEntity.Local.LocalFloatCoordinates;
        var startTile = (SmallHexTile)start;
        WorldPathFinder.PathfindingResult path;

        if (range > 1)
        {
            if (coords.DistanceTo(Player.Local.SmallHexTileCoordinates) > range)
            {
                if (movementType is MovementType.Ground or MovementType.Amphibious)
                {
                    path = WorldPathFinder.ShortestPathToOneOfNeighbors(start, coords, targetCoords, distanceFromTarget: range);
                }
                else
                {
                    path = WorldPathFinder.ShortestNauticalPathToRange(start, coords, targetCoords, range);
                }
            }
            else
            {
                path = new WorldPathFinder.PathfindingResult()
                {
                    FoundPathToTarget = true,
                };
            }
        }
        else
        {
            if (movementType is MovementType.Ground or MovementType.Amphibious)
            {
                path = WorldPathFinder.ShortestPathToOneOfNeighbors(start, coords, targetCoords);
            }
            else
            {
                path = WorldPathFinder.ShortestNauticalPathToNeighbor(start, coords);
            }
        }
        FollowDeployablePath(path, onMoveComplete);
    }

    public static bool FollowDeployablePath(WorldPathFinder.PathfindingResult path, System.Action onMoveComplete = null)
    {
        EndLegs();
        if (path.Path == null || path.Path.Count < 2)
        {
            if (path.FoundPathToTarget)
            {
                onMoveComplete?.Invoke();
            }
            return false;
        }

        if (DeployableEntity.Local == null)
        {
            return false;
        }

        Path = path.Path;
        StartedNewMove?.Invoke(Path);
        DeployableEntity.Local.StartMove(path.Path, () => { DeployableEntity.Local.InterruptMoveAnimation(); onMoveComplete?.Invoke(); });
        return true;
    }

    private static void ShowSwimAlert()
    {
        UIState.ShowBannerNotification("You cannot perform this action while swimming", NotificationSeverity.ActionDenied);
    }


    public static bool ExtractOn(SmallHexTile targetTile, ExtractionRecipeDesc recipe, ulong resourceEntityId, bool clearFromClaim)
    {
        var start = LocalFloatCoordinates;
        var resource = ResourceState.Get(resourceEntityId);
        var deployableRadius = _player.Deployable?.Description.Radius ?? 0f;

        if (start.DistanceTo(targetTile) > recipe.Range + deployableRadius + 0.5f)
        {
            if (_player.Deployable != null)
            {
                if (!_player.IsPassenger)
                {
                    _player.Deployable.StopMove();

                    var desc = _player.Deployable.Description;
                    var movementType = desc.MovementType;
                    FollowDeployablePathToResource(resource, movementType, recipe.Range + (int)deployableRadius, () =>
                    {
                        if (Player.Local.IsSwimming)
                        {
                            ShowSwimAlert();
                        }
                        else
                        {
                            RequestManager.Shared.Extract(resourceEntityId, recipe, clearFromClaim);
                        }
                    });
                }
            }
            else
            {
                FollowPathToResource(resourceEntityId, targetTile, recipe.Range, () =>
                {
                    if (Player.Local.IsSwimming)
                    {
                        ShowSwimAlert();
                    }
                    else
                    {
                        var valid = PlayerActionClientValidation.ValidateExtractResource(targetTile, resource, clearFromClaim, out var error, out _, false);
                        if (valid)
                        {
                            RequestManager.Shared.Extract(resourceEntityId, recipe, clearFromClaim);
                        }
                        else
                        {
                            UIState.ShowBannerNotification(error, NotificationSeverity.ActionDenied);
                        }
                    }
                });
            }
        }
        else
        {
            if (_player.Deployable != null)
            {
                if (!_player.IsPassenger)
                {
                    _player.Deployable.StopMove();
                }
            }
            else
            {
                _player.StopMove();
            }

            var valid = PlayerActionClientValidation.ValidateExtractResource(targetTile, resource, clearFromClaim, out var error, out _,
                false);
            if (valid)
            {
                RequestManager.Shared.Extract(resourceEntityId, recipe, clearFromClaim);
            }
            else
            {
                UIState.ShowBannerNotification(error, NotificationSeverity.ActionDenied);
            }
        }

        return true;
    }

    public static void PlaceProjectSite(SmallHexTile target, HexDirection direction, ConstructionRecipeDesc constructionRecipe, ResourcePlacementRecipeDesc resourcePlacementRecipe, ulong siteEntityId)
    {
#if !BITCRAFT_PRODUCTION
        if (CheatModes.PlaceBuilding)
        {
            RequestManager.Shared.CheatPlaceProjectSite(target, direction, constructionRecipe, resourcePlacementRecipe);
            return;
        }
#endif
        var start = LocalFloatCoordinates;

        // player should not end path on building footprint
        HashSet<SmallHexTile> projectSiteFootprint = new HashSet<SmallHexTile>();

        // Player should walk to the cell nearest to the building
        var footprint = constructionRecipe?.Building.Footprint ?? resourcePlacementRecipe.Resource.Footprint;
        var isTerraformingBase = constructionRecipe?.Building.HasCategory(BuildingCategory.TerrraformingBase) ?? false;

        foreach (var d in footprint)
        {
            // Allow to step on a walkable footprint to build a TERRAFORMING BASE. Not applying this for ALL buildings as it
            // could cause the player to end up inside a construction site, but this allows the player to build a terraforming
            // on the top of a pillar.
            if (isTerraformingBase && d.FootprintType == FootprintType.Perimeter)
            {
                continue;
            }

            // Perimeter footprints are part of the construction site, therefore they can't be walked on and should be considered
            // as potential build points
            var coords = new HexCoordinates(target.Coordinates.X + d.X, target.Coordinates.Z + d.Z, target.Dimension);
            coords = coords.RotateAround(target.Coordinates, (int)direction / 2);
            var coordsTile = new SmallHexTile(coords);
            projectSiteFootprint.Add(coordsTile);
        }

        // Ignore seabed elevation when approaching a floating platform from shore or the water.
        var isFloatingPlatform = constructionRecipe != null && FloatingPlatformDesc.IsFloatingPlatform(constructionRecipe.BuildingDescriptionId);
        var maxCliffHeight = isFloatingPlatform ? float.MaxValue : 2;

        // Walk towards construction site's neighbors, but don't stop on any construction site footprints
        WorldPathFinder.PathfindingResult path = WorldPathFinder.ShortestPathToOneOfNeighbors(start, projectSiteFootprint.First(), projectSiteFootprint, maxCliffHeight,
            offLimits: projectSiteFootprint);
        if (!path.FoundPathToTarget)
        {
            UIState.ShowBannerNotification("Can't reach that location", NotificationSeverity.ActionDenied);
            return;
        }

        FollowPath(path, () =>
        {
            var playerPos = Player.Local.transform.position;
            var targetPos = target.ToCenterPosition(playerPos.y);
            if (playerPos != targetPos)
            {
                var forward = targetPos - playerPos;
                Player.Local.transform.forward = forward;
            }
            RequestManager.Shared.PlaceProjectSite(target, direction, constructionRecipe, resourcePlacementRecipe);
        });
    }

    public static void PlacePlaceable(SmallHexTile target, HexDirection direction, PlaceablePlacementDesc placeablePlacementDesc, bool massPlace = false)
    {
        var start = LocalFloatCoordinates;
        var placementFootprint = new HashSet<SmallHexTile>(1) { target };
        var path = WorldPathFinder.ShortestPathToOneOfNeighbors(start, target, placementFootprint, offLimits: placementFootprint);

        FollowPath(path, () =>
        {
            var playerPos = Player.Local.transform.position;
            var targetPos = target.ToCenterPosition(playerPos.y);
            if (playerPos != targetPos)
            {
                var forward = targetPos - playerPos;
                Player.Local.transform.forward = forward;
            }

            SubmitPlaceablePlacement(target, direction, placeablePlacementDesc, massPlace);
        });
    }

    public static void PlacePlaceableAtFeet(PlaceablePlacementDesc placeablePlacementDesc)
    {
        Player.Local.StopMove();
        SubmitPlaceablePlacement(Player.Local.LocalFloatCoordinates.ParentSmallTile, HexDirection.Ne, placeablePlacementDesc);
    }

    private static void SubmitPlaceablePlacement(SmallHexTile target, HexDirection direction, PlaceablePlacementDesc placeablePlacementDesc, bool massPlace = false)
    {
        if (massPlace)
        {
            RequestManager.Shared.PlaceablePlace(target, placeablePlacementDesc, direction, massPlace: true);
            return;
        }
        if (TryGetFullPlaceableGroup(placeablePlacementDesc, out var fullPlaceableGroup))
        {
            using (ManagedContext.New())
            {
                UIState.ShowTakeover(new SimpleTakeover
                {
                    title = $"{{0}} limit reached|~{fullPlaceableGroup.Name}",
                    message = "Do you want to replace the oldest one with this new placement?",
                    submitText = "Replace",
                    submitAction = () => RequestManager.Shared.PlaceablePlace(target, placeablePlacementDesc, direction, true),
                    showCancel = true,
                    cancelText = "Cancel",
                });
            }

            return;
        }

        RequestManager.Shared.PlaceablePlace(target, placeablePlacementDesc, direction);

        static bool TryGetFullPlaceableGroup(PlaceablePlacementDesc placeablePlacementDesc, out PlaceableGroupDesc placeableGroupDesc)
        {
            foreach (var group in SpacetimeService.conn.Db.PlaceableGroupDesc.Iter().Where(x => x.PlaceableIds.Contains(placeablePlacementDesc.PlacedPlaceableId)))
            {
                var count = SpacetimeService.conn.Db.PlaceableState.OwnerEntityId.Filter(Player.LocalEntityId).Count(x => group.PlaceableIds.Contains(x.PlaceableId));
                if (count >= group.PlacementLimit)
                {
                    placeableGroupDesc = group;
                    return true;
                }
            }

            placeableGroupDesc = null;
            return false;
        }
    }

    public static void DeploySiegeEngine(SmallHexTile target, HexDirection direction, ulong buildingEntityId)
    {
        var start = LocalFloatCoordinates;

        // Force the engine to face the watchtower.
        if (LocationState.TryGet(buildingEntityId, out var buildingLocation))
        {
            var enginePos = TerrainChunks.Position(target);
            var buildingPos = TerrainChunks.Position(buildingLocation.SmallHexTileCoordinates);
            direction = HexDirectionExtensions.DirectionOfPoint(enginePos, buildingPos);
        }

        // player should not end path on building footprint
        HashSet<SmallHexTile> projectSiteFootprint = new HashSet<SmallHexTile>();

        // Walk towards construction site's neighbors, but don't stop on any construction site fotprints
        WorldPathFinder.PathfindingResult path = WorldPathFinder.ShortestPathToNeighbor(start, target);

        FollowPath(path, () =>
        {
            var playerPos = Player.Local.transform.position;
            var targetPos = target.ToCenterPosition(playerPos.y);
            if (playerPos != targetPos)
            {
                var forward = targetPos - playerPos;
                Player.Local.transform.forward = forward;
            }
            RequestManager.Shared.EmpireDeploySiegeEngine(target, direction, buildingEntityId);
        });
    }


    public static void DeployDeployable(SmallHexTile target, HexDirection direction, int vaultIndex)
    {
        if (_player.Animator.TraversalAnimator.IsClimbing)
        {
            UIState.ShowBannerNotification("Can't deploy a deployable while climbing", NotificationSeverity.ActionDenied);
            return;
        }

        var start = LocalFloatCoordinates;

        // player should not end path on building footprint
        HashSet<SmallHexTile> projectSiteFootprint = new HashSet<SmallHexTile>();

        // Walk towards construction site's neighbors, but don't stop on any construction site fotprints
        WorldPathFinder.PathfindingResult path = WorldPathFinder.ShortestPathToNeighbor(start, target);

        FollowPath(path, () =>
        {
            var playerPos = Player.Local.transform.position;
            var targetPos = target.ToCenterPosition(playerPos.y);
            if (playerPos != targetPos)
            {
                var forward = targetPos - playerPos;
                Player.Local.transform.forward = forward;
            }
            RequestManager.Shared.DeployDeployable(vaultIndex, target, direction);
        });
    }


    public static void FollowPathToBuilding(BuildingState building, System.Action onMoveComplete = null)
    {
        FollowPathToStandNextToFootprint(building.Footprint(GameState.Coordinates(building.EntityId)), onMoveComplete);
    }

    public static bool FollowPathToResource(ulong resourceEntityId, SmallHexTile intent, int range, System.Action onMoveComplete = null)
    {
        var resource = ResourceState.Get(resourceEntityId);
        var footprint = resource.Footprint(GameState.Coordinates(resourceEntityId));
        var coords = GameState.Coordinates(resourceEntityId);
        var start = LocalFloatCoordinates;

        HashSet<SmallHexTile> targetCoords;
        if (footprint != null && range <= 1)
        {
            FollowPathToStandNextToFootprint(footprint, onMoveComplete);
        }
        else
        {
            targetCoords = new HashSet<SmallHexTile>(1) { coords };
            var targetTile = coords;
            if (start.ParentSmallTile != intent)
            {
                var path = WorldPathFinder.ShortestPathToOneOfNeighbors(start, coords, targetCoords, 30, distanceFromTarget: range);
                if (Player.Local.Deployable != null)
                {
                    return FollowDeployablePath(path, onMoveComplete);
                }
                else
                {
                    return FollowPath(path, onMoveComplete);
                }
            }
        }

        return false;
    }

    public static bool FollowPathToStandNextToFootprint(List<(SmallHexTile, FootprintType)> footprint, System.Action onMoveComplete)
    {
        var hitboxTiles = footprint
            .Where((a) => a.Item2 == FootprintType.Hitbox)
            .Select((a) => a.Item1)
            .ToHashSet();
        var targetTiles = hitboxTiles;
        float distanceFromTarget = 1;
        if (targetTiles.Count == 0)
        {
            targetTiles = footprint
                .Where((a) => a.Item2 != FootprintType.Perimeter && a.Item2 != FootprintType.Hitbox)    // walkable & walkable resources
                .Select((a) => a.Item1)
                .ToHashSet();
        }

        var start = LocalFloatCoordinates;
        var targetTile = footprint[0].Item1;
        WorldPathFinder.PathfindingResult path = WorldPathFinder.ShortestPathToOneOfNeighbors(start, targetTile, targetTiles, 2, hitboxTiles, distanceFromTarget);
        FollowPath(path, onMoveComplete);
        return path.FoundPathToTarget;
    }

    public static void DonateSupplies(ulong buildingEntityId, PocketKey fromPocket, int paidSupplies, float pricePerSupply)
    {
        var building = BuildingState.Get(buildingEntityId);
        FollowPathToBuilding(building, () =>
        {
            SpacetimeService.conn.Reducers.ClaimPurchaseSuppliesFromPlayer(new ClaimPurchaseSuppliesFromPlayerRequest
            {
                BuildingEntityId = buildingEntityId,
                FromPocket = fromPocket,
                PaidSupplies = paidSupplies,
                PricePerSupply = pricePerSupply
            });
        });
    }

    public static void ResupplyClaim(ulong buildingEntityId, ulong inventoryEntityId, int pocketIndex)
    {
        var building = BuildingState.Get(buildingEntityId);
        FollowPathToBuilding(building, () =>
        {
            RequestManager.Shared.ResupplyClaim(buildingEntityId, inventoryEntityId, pocketIndex);
        });
    }

    public static void ResupplyEmpireNode(ulong buildingEntityId, ulong inventoryEntityId, int pocketIndex)
    {
        var building = BuildingState.Get(buildingEntityId);

        var node = SpacetimeService.global.Db.EmpireNodeState.EntityId.Find(buildingEntityId);
        if (node.Energy >= ParametersDesc.Values.EmpireNodeMaxEnergy)
        {
            UIState.ShowBannerNotification("Watchtower is already at full capacity", NotificationSeverity.ActionDenied);
            return;
        }

        FollowPathToBuilding(building, () =>
        {
            RequestManager.Shared.ResupplyEmpireNode(buildingEntityId, inventoryEntityId, pocketIndex);
        });
    }

    public static void Deconstruct(BuildingState building)
    {
        FollowPathToBuilding(building, () =>
        {
            RequestManager.Shared.Deconstruct(building.EntityId);
        });
    }

    public static void MoveBuilding(ulong buildingEntityId, SmallHexTile newCoordinates, HexDirection facingDirection)
    {
#if !BITCRAFT_PRODUCTION
        if (CheatModes.MoveBuilding)
        {
            RequestManager.Shared.CheatBuildingMove(buildingEntityId, newCoordinates, facingDirection);
            return;
        }
#endif

        RequestManager.Shared.SendMoveBuilding(buildingEntityId, newCoordinates, facingDirection);
    }

    public static void PassiveCraftCollect(ulong passiveCraftEntityId)
    {
        RequestManager.Shared.PlayerPassiveCraftCollect(passiveCraftEntityId);
    }

    // Begins path following to the passed dropped inventory Entity and open up Dropped Inventory Window
    public static void InteractWithDroppedInventory(DroppedInventoryEntity droppedInventory)
    {
        var start = LocalFloatCoordinates;
        var target = GameState.Coordinates(droppedInventory.EntityId);
        var targetFloat = new FloatHexTile(target);

        if (target == default)
        {
            return; // No dropped inventory Location found, exit
        }

        const float inventoryInteractDistance = 3.0f;
        var path = WorldPathFinder.ShortestPathToNeighbor(start, targetFloat.ParentSmallTile, distanceFromTarget: inventoryInteractDistance);
        if (!path.FoundPathToTarget && path.Path.Count > 0 && path.Path[^1].Position.DistanceTo(targetFloat) <= inventoryInteractDistance)
        {
            //Allow opening dropped inventories that we don't have a path directly to, but near enough to the path's end.
            path.FoundPathToTarget = true;
        }

        FollowPath(path, () =>
        {
            UIState.OpenInterior(droppedInventory.EntityId);
        });
    }

    public static void DropItems(UIPocketKey pocketKey)
    {
        var ability = new AbilityDrop(pocketKey.index, pocketKey.inventoryEntityId, pocketKey.type);
        if (!ability.TryExecute(out var error))
        {
            UIState.ShowBannerNotification(error, NotificationSeverity.ActionDenied);
        }
    }

    public static void PickUpItems(int pocketIndex, int itemId, ulong droppedInventoryEntityId, bool toDeployable)
    {
        RequestManager.Shared.PlayerPickupItemsInDroppedInventory(pocketIndex, itemId, droppedInventoryEntityId, toDeployable);
    }

    public static void RetrieveLostItem(ulong buildingEntityId, int itemId, bool isCargo, int durability)
    {
        RequestManager.Shared.RetrieveLostItem(buildingEntityId, itemId, isCargo, durability);
    }

    public static void RetrieveLostItem(ulong buildingEntityId, int itemId, bool isCargo, ulong targetInventoryEntityId, int targetIndex)
    {
        RequestManager.Shared.RetrieveLostItem(buildingEntityId, itemId, isCargo, targetInventoryEntityId, targetIndex);
    }


    public static void ConvertItems(uint conversionRecipeId, uint locationContext, uint count)
    {
        RequestManager.Shared.PlayerConvertItems(conversionRecipeId, locationContext, count);
    }

    public static void EatItem(int pocketIndex)
    {
        var contents = _player.Inventory.GetPocketContents(pocketIndex);
        if (contents != null)
        {
            RequestManager.Shared.PlayerEat(pocketIndex);
        }
    }

    public static void ReadItem(int pocketIndex)
    {
        var contents = _player.Inventory.GetPocketContents(pocketIndex);
        if (contents != null)
        {
            RequestManager.Shared.PlayerRead(pocketIndex);
        }
    }

    public static void SetDestinationMarker(SmallHexTile? coordinates)
    {
        RequestManager.Shared.SetDestinationMarker(coordinates);
    }

    public static void ChangeFavoriteCraftingRecipe(int recipeId)
    {
        RequestManager.Shared.ChangeFavoriteCraftingRecipe(recipeId);
    }

    public static void Climb(LargeHexTile startTile, LargeHexTile endTile, int elevationDelta)
    {
        if (BlockMovement)
        {
            return;
        }

        ClimbController.GetClimbingFloatTiles(startTile, endTile, elevationDelta, out var start, out var end, out var climbType);

        var pos = LocalFloatCoordinates;
        if (pos.DistanceTo(start) < 0.1f)
        {
            //Climb animation will slide player to the correct position
            _player.StopMove();
            RequestManager.Shared.Climb(start, end, climbType);
            QuickClimbController.EnableCliffUpdate(false);
        }
        else
        {
            WorldPathFinder.AllowStoppingOnCliffEdges = true; //Some climb animations need player to be standing right on the edge
            var path = WorldPathFinder.ShortestPath(pos, start);
            if (path.FoundPathToTarget)
            {
                QuickClimbController.EnableCliffUpdate(false);
                FollowPath(path, () =>
                {
                    RequestManager.Shared.Climb(start, end, climbType);
                });
            }
        }
    }

    public static void PlaceCargo(SmallHexTile coordTile)
    {
        // todo -> add a constructor to abilitydrop with a hextile?
        var start = LocalFloatCoordinates;
        if (_player.State.CargoId == 0 || _player.IsPassenger)
        {
            return;
        }
        var cargoDesc = CargoDesc.Get(_player.State.CargoId);
        var startTile = start.ParentSmallTile;
        if (startTile == coordTile && !cargoDesc.BlocksPath)
        {
            DropItems(new UIPocketKey { index = Player.Local.Inventory.CargoIndex, inventoryEntityId = Player.Local.Inventory.EntityId });
        }
        else
        {
            var path = WorldPathFinder.ShortestPathToNeighbor(start, coordTile);
            FollowPath(path, () =>
            {
                DropItems(new UIPocketKey { index = Player.Local.Inventory.CargoIndex, inventoryEntityId = Player.Local.Inventory.EntityId });
            });
        }
    }

    public static void StoreDeployable(ulong deployableEntityId)
    {
        if (DeployableStateV2.TryGet(deployableEntityId, out _))
        {
            UIState.CloseInterior(deployableEntityId);

            if (Player.Local.Deployable?.EntityId == deployableEntityId)
            {
                Player.Local.Deployable.InterruptMoveAnimation();
                // Can store a deployable at any time while riding it
                RequestManager.Shared.StoreDeployable(deployableEntityId, false);
            }
            else
            {
                var start = LocalFloatCoordinates;
                var coordTile = MobileEntityState.Get(deployableEntityId).Location.ParentSmallTile;
                var startTile = start.ParentSmallTile;
                if (startTile == coordTile)
                {
                    Player.Local.Deployable?.InterruptMoveAnimation();
                    RequestManager.Shared.StoreDeployable(deployableEntityId, false);
                }
                else
                {
                    var path = WorldPathFinder.ShortestPathToNeighbor(start, coordTile);
                    FollowPath(path, () =>
                    {
                        RequestManager.Shared.StoreDeployable(deployableEntityId, false);
                    });
                }
            }
        }
    }

    private static FloatHexTile? GetExitPoint()
    {
        var accessTiles = _player.Deployable.GetExitPoints();

        if (accessTiles.Count == 0)
        {
            Debug.LogError("Deployable can't be disembarked from there.");
            return null;
        }
        return accessTiles[0];
    }

    public static void DismountDeployable(FloatHexTile coord, bool isPassenger)
    {
        if (isPassenger ||
            coord.ParentSmallTile == _player.Deployable.Coordinates.ParentSmallTile ||
            Player.Local.LocalFloatCoordinates.ParentSmallTile.DistanceTo(coord.ParentSmallTile) <= 1)
        {
            RequestManager.Shared.DismountDeployable(GetExitPoint(), true);
            return;
        }

        var deployableDesc = _player.Deployable.Description;
        var movementType = deployableDesc.MovementType;

        if (!FollowDeployablePathTo(coord, movementType,
                () => RequestManager.Shared.DismountDeployable(GetExitPoint(), false)))
        {
            RequestManager.Shared.DismountDeployable(GetExitPoint(), false);
        }
    }

    public static void ConvertCollectibleIntoDeed(int vaultIndex)
    {
        RequestManager.Shared.ConvertCollectibleIntoDeed(vaultIndex);
    }

    public static void ConvertDeedIntoCollectible(int pocketIndex)
    {
        RequestManager.Shared.ConvertDeedIntoCollectible(pocketIndex);
    }

    public static bool CanEquipCollectible(int vaultIndex, bool isEquipped)
    {
        var vault = Player.Local.Vault;
        var collectibleId = vault.GetCollectibleIdAtIndex(vaultIndex);
        var collectible = CollectibleDesc.Get(collectibleId);
        if (collectible.CollectibleType == CollectibleType.Emote || collectible.CollectibleType == CollectibleType.DeployableAppearanceOverride) return true;
        var collectibleBit = 1 << (int)collectible.CollectibleType;
        return (int.MaxValue | BitCraft.Spacetime.VaultState.GetEquipableBits() & collectibleBit) != 0 && !isEquipped && collectible.MaxEquipCount > 0;
    }

    public static bool CanUnequipCollectible(int vaultIndex, bool isEquipped)
    {
        var vault = Player.Local.Vault;
        var collectibleId = vault.GetCollectibleIdAtIndex(vaultIndex);
        var collectible = CollectibleDesc.Get(collectibleId);
        if (collectible.CollectibleType == CollectibleType.DeployableAppearanceOverride) return true;
        var collectibleBit = 1 << (int)collectible.CollectibleType;
        return (BitCraft.Spacetime.VaultState.GetEquipableBits() & collectibleBit) != 0 && isEquipped;
    }

    public static void ToggleCollectible(int vaultIndex)
    {
        var vault = Player.Local.Vault;

        var collectibleId = vault.GetCollectibleIdAtIndex(vaultIndex);
        var collectible = CollectibleDesc.Get(collectibleId);

        if (collectible != null)
        {
            if (collectible.CollectibleType == CollectibleType.Emote)
            {
                var emote = SpacetimeService.conn.Db.EmoteDesc.EnabledByCollectibleId.Filter(collectibleId).FirstOrDefault();
                if (emote != null)
                {
                    RequestManager.Shared.Emote(emote.Id, null);
                    return;
                }
            }

            var vaultCollectible = vault.GetCollectibleAtIndex(vaultIndex);
            bool isEquipped = vaultCollectible.Activated;
            if (!isEquipped)
            {
                // Make sure this slot is not deactivated by another collectible
                var activeCollectibles = vault.Collectibles.Select((c, i) => (c, i)).Where(c => c.Item1.Activated);
                foreach (var req in vaultCollectible.CollectibleDefinition.RequiredKnowledgesToUse)
                {
                    if (!Discovery.AcquiredSecondaryKnowledge(req))
                    {
                        UIState.ShowBannerNotification("You don't have the required knowledges to use this collectible", NotificationSeverity.ActionDenied);
                        return;
                    }
                }
                var canActivate = !activeCollectibles.Any(c => c.Item1.CollectibleDefinition.InvalidatesType == collectible.CollectibleType);
                if (canActivate)
                {
                    bool isDeployable = vaultCollectible.CollectibleDefinition.CollectibleType == CollectibleType.Deployable;
                    if (isDeployable)
                    {
                        if (Player.Local.Deployable == null)
                        {
                            var deployableId = SpacetimeService.conn.Db.DeployableDesc.DeployFromCollectibleId.Find(vaultCollectible.Id).Id;
                            ConstructionController.EnterDeployMode();
                            MainSceneController.Shared.BeingDeployMode(Player.Local.SmallHexTileCoordinates, deployableId, new Vector2Int(0, 0),
                                (coord, dir, collId) =>
                                {
                                    var vaultIndex = SpacetimeService.conn.Db.VaultState.EntityId.Find(Player.LocalEntityId).Collectibles.FindIndex(c => c.Id == collId);
                                    DeployDeployable(coord, dir, vaultIndex);
                                });
                        }
                        else
                        {
                            UIState.ShowBannerNotification("Can't place a deployable while in a deployable", NotificationSeverity.ActionDenied);
                        }
                        return;
                    }

                    LocalPlayerAction.EquipCollectible(vaultIndex, true);

                    // Potentially deactivate other collectibles
                    if (collectible.InvalidatesType != (int)CollectibleType.Default)
                    {
                        var deactivatedCollectibles = activeCollectibles.Where(c => c.Item1.CollectibleDefinition.CollectibleType == collectible.InvalidatesType);
                        foreach (var c in deactivatedCollectibles)
                        {
                            LocalPlayerAction.EquipCollectible(c.Item2, false);
                        }
                    }
                }
                else
                {
                    UIState.ShowBannerNotification("Something you are wearing is blocking that slot", NotificationSeverity.ActionDenied);
                }
            }
            else if (CanUnequipCollectible(vaultIndex, isEquipped))
            {
                LocalPlayerAction.EquipCollectible(vaultIndex, false);
            }
        }
    }

    public static void EquipCollectible(int vaultIndex, bool equipped)
    {
        RequestManager.Shared.ActivateCollectible(vaultIndex, equipped);
    }

    public static void SetDefaultDeployable(int deployableCollectibleId)
    {
        RequestManager.Shared.SetDefaultDeployable(deployableCollectibleId);
    }

    public static void RepairBuilding(ulong buildingEntityId)
    {
        var start = LocalFloatCoordinates;

        if (!BuildingState.TryGet(buildingEntityId, out var building))
        {
            return;
        }

        var footprint = building.Footprint(GameState.Coordinates(building.EntityId));
        var hitboxes = footprint.Where(f => f.Item2 == FootprintType.Hitbox)
            .Select(f => f.Item1).ToHashSet();
        var path = WorldPathFinder.ShortestPathToOneOfNeighbors(Player.Local.FloatCoordinates, hitboxes.First(), hitboxes, offLimits: hitboxes, distanceFromTarget: 1f);

        FollowPath(path, () =>
        {
            RequestManager.Shared.RepairBuilding(buildingEntityId);
        });

    }

    public static bool IsPathEmpty()
    {
        // NOTE: The path is empty even when there is one coordinate still in the path because the player should always
        // be standing on the first coordinate in the path. When the path is complete then the first coordinate is also
        // the target coordinate. The current path never fully resets to zero but also the current players coordinates
        // do not update before _player function DON'T CHECK THAT THE LAST THING IN THE LIST IS EQUALS TO THE PLAYERS COORDINATES
        return Path == null || Path.Count == 0 || Path.Count == 1;
    }
}