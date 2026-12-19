using BitCraft.Spacetime;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Action = System.Action;
using BitCraft;
using BitCraft.UI.Randy;
using System.Linq;

public class MobileEntityBehavior : MonoBehaviour
{
    private List<WorldPathFinder.PathfindingResult.PathNode> PathToFollow = new List<WorldPathFinder.PathfindingResult.PathNode>(0);
    private FloatHexTile PathStartTile;
    private FloatHexTile PathNextTile;
    private Action OnMoveCompleteAction;
    private int CurPathToFollowIndex;
    private float PositionInterpolationCurTime;
    private float PositionInterpolationDuration;
    private float TargetDistance;
    private WorldPathFinder.MoveType CurMoveType;
    private Vector2 StartPosition;
    private bool OverlapPrevention;
    private Reducer _reducer;

    private CustomCoroutineRunner CoroutineRunner => MainSceneController.CoroutineRunner;

    public bool IsMoving => CurPathToFollowIndex < PathToFollow.Count - 1;
    public bool HasMoreMoveSegments => CurPathToFollowIndex < PathToFollow.Count - 2;
    //Number of local moves that actually started (StartLocalMove got past its early returns). Lets callers prove a move began
    public int LocalMoveStarts { get; private set; }
    //True at a waypoint when the segment that just finished was a Walk and the one about to start is the path's last and a Walk
    public bool NextSegmentIsFinalWalk => CurMoveType == WorldPathFinder.MoveType.Walk &&
                                          CurPathToFollowIndex + 1 == PathToFollow.Count - 2 &&
                                          PathToFollow[CurPathToFollowIndex + 2].MoveType == WorldPathFinder.MoveType.Walk;
    //True at a waypoint when the segment that just finished was a Walk and the next one exists and is a Walk
    public bool NextSegmentIsWalk => CurMoveType == WorldPathFinder.MoveType.Walk &&
                                     CurPathToFollowIndex + 2 < PathToFollow.Count &&
                                     PathToFollow[CurPathToFollowIndex + 2].MoveType == WorldPathFinder.MoveType.Walk;
    public bool IsMoveCompleteAction(Action action) => action != null && ReferenceEquals(OnMoveCompleteAction, action);
    public bool WasLastMoveCanceled { get; private set; }

    // Need to continue fetching the local model position until we are sure that the server updated the MobileEntityState value. 1 second should be enough to compensate for the lag.
    // Note: NPCs and other players always move based on an updated MobileEntityState, so we shouldn't to use this value.
    private bool JustFinishedMoving => EntityId == Player.LocalEntityId && PositionInterpolationDuration > 0 && PositionInterpolationCurTime < PositionInterpolationDuration + 1f;
    public FloatHexTile FloatCoordinates => IsMoving || JustFinishedMoving ? LocalFloatCoordinates : MobileEntityState.Get(EntityId)?.Location ?? default;
    public SmallHexTile SmallHexTileCoordinates => FloatCoordinates.ParentSmallTile;
    public LargeHexTile LargeHexTileCoordinates => FloatCoordinates.ParentLargeTile;
    public FloatHexTile LocalFloatCoordinates => FloatHexTile.FromPosition(transform.position, Dimension);
    public uint Dimension => _dimension != 0 ? _dimension : MobileEntityState.Get(EntityId)?.Dimension ?? 0;

    private uint _dimension;
    private ulong EntityId { get; set; }

    private bool IsLocal { get; set; }

    private bool _staysAfloat;
    public bool StaysAfloat => _staysAfloat;

    private IMobileEntityOwner Entity { get; set; }

    private float _speed;
    private bool _useDefaultMove;
    private bool _stopAfterTransition;

    CustomCoroutine _moveAction;
    private PathfindingDesc _pathfinding;

    public bool IsAutoFollow => IsLocal &&
                                GetComponent<PetEntityPathfinding>() != null &&
                                MountingState.Get(Player.LocalEntityId)?.DeployableEntityId != EntityId &&
                                (DeployableCollectibleState.Get(EntityId)?.AutoFollow ?? false);

    /// <summary>
    /// Every live mobile entity (players, deployables, enemies, pets...). Registered for the whole lifetime of the component
    /// since it toggles its own `enabled` flag to skip LateUpdate. Used e.g. by FloatingPlatformEntityBob.
    /// </summary>
    public static readonly HashSet<MobileEntityBehavior> All = new();

    private void Awake()
    {
        All.Add(this);
    }

    private void Start()
    {
        SpacetimeService.conn.Db.MobileEntityState.OnUpdate += MobileEntityState_OnUpdate;
    }

    private void OnDestroy()
    {
        All.Remove(this);
        SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= MobileEntityState_OnUpdate;

        if (_moveAction != null)
        {
            CoroutineRunner.StopCoroutine(_moveAction);
            _moveAction = null;
        }
    }

    private void MobileEntityState_OnUpdate(EventContext dbEvent, MobileEntityState oldValue, MobileEntityState newValue)
    {
        if (newValue.EntityId == EntityId && JustFinishedMoving && newValue.Location == newValue.Destination)
        {
            PositionInterpolationCurTime = float.MaxValue; //Sets JustFinishedMoving to false
        }
    }

    public void Init(IMobileEntityOwner entity, ulong entityId, bool isLocal, float speed, bool staysAfloat, int pathfindingId = 0, bool useDefaultMove = true)
    {
        Entity = entity;
        EntityId = entityId;
        IsLocal = isLocal;
        _speed = speed;
        _useDefaultMove = useDefaultMove;
        _staysAfloat = staysAfloat;
        enabled = false;    // Don't run LateUpdate until a move is happening for a local-controlled entity
        if (pathfindingId != 0)
        {
            _pathfinding = SpacetimeService.conn.Db.PathfindingDesc.Id.Find(pathfindingId);
        }
    }


    public void StartLocalMove(List<WorldPathFinder.PathfindingResult.PathNode> pathToFollow, Action onMoveCompleteAction = null)
    {
        if (!IsLocal)
        {
            Debug.LogError("Use InterpolateMove instead of StartLocalMove for non local entities");
            return;
        }

        // Players or driven deployables checks only
        if (!IsAutoFollow)
        {
            Player.Local.Animator.ShouldStopMoveNextFrame = false;
            if (IsMoving)
            {
                StopMove(true);
            }

            if (CharacterStatsState.Stat(EntityId, CharacterStatType.MovementMultiplier) <= 0.01f && Player.Local.Deployable == null)
            {
                UIState.ShowBannerNotification("Can't move", NotificationSeverity.ActionDenied);
                PlayerActionController.Shared.DisableHoldToMoveOnce();
                return;
            }
        }

        PathToFollow = pathToFollow ?? new List<WorldPathFinder.PathfindingResult.PathNode>(0);
        CurPathToFollowIndex = -1;
        OnMoveCompleteAction = onMoveCompleteAction;
        _stopAfterTransition = false;

        if (pathToFollow.Count < 2) // Not moving anywhere
        {
            onMoveCompleteAction?.Invoke();
            enabled = false;
        }
        else
        {
            LocalMoveStarts++;
            MoveNextNode();
            enabled = true;
        }

        WasLastMoveCanceled = false; //This should be after MoveNextNode as it's checked by SendMoveRequest

#if UNITY_EDITOR
        // Trace path in scene
        if (pathToFollow.Count > 1)
        {
            var duration = 0f;
            for (int i = -1; i < pathToFollow.Count - 1; i++)
            {
                var p1 = GetNodeCoordinates(pathToFollow, i);
                var p2 = GetNodeCoordinates(pathToFollow, i + 1);

                var distance = (p1 - p2).magnitude;
                duration += distance / _speed;

                Debug.DrawLine(p1, p2, Color.red, duration);
            }
        }
#endif
    }

    public void UpdateLocalMobileEntityEntry()
    {
        // DAB Note: Local changes not supported yet
        /*var ocStart = PathStartTile.Coordinates.ToOffsetCoordinates();
        var ocEnd = PathNextTile.Coordinates.ToOffsetCoordinates();
        MobileEntityState.Update(EntityId, new MobileEntityState()
        {
            DestinationX = ocEnd.X,
            DestinationZ = ocEnd.Z,
            LocationX = ocStart.X,
            LocationZ = ocStart.Z,
            Dimension = FloatCoordinates.Coordinates.Dimension
        });*/
    }

    private Vector3 GetNodeCoordinates(List<WorldPathFinder.PathfindingResult.PathNode> pathToFollow, int i)
    {
        FloatHexTile tile = i == -1 ? FloatCoordinates : pathToFollow[i].Position;
        var curCoord = tile.ParentLargeTile;
        var elevation = TerrainChunks.GetElevation(curCoord);
        var pos = tile.ToCenterPosition(elevation) + Vector3.up * 0.5f;
        return pos;
    }

    public void RefreshPosition()
    {
        var curCoord = LargeHexTileCoordinates;
        var terrainChunk = TerrainChunks.GetTerrainChunk(curCoord);
        if (terrainChunk == null)
        {
            return;
        }

        if (Entity.CanRefreshPosition())
        {
            if (transform.parent != null)
            {
                transform.parent = null;
            }

            if (!IsMoving)
            {
                if (Entity is DeployableEntity deployable && deployable.IsMount)
                {
                    var mountPosition = FloatCoordinates.ToCenterPositionVector2();
                    transform.position = mountPosition.xyz(deployable.GetMountSurfaceElevation(mountPosition));
                    return;
                }
                var elevation = terrainChunk.GetElevation(curCoord.ToOffsetCoordinates());
                var position = FloatCoordinates.ToCenterPosition(TerrainCell.GetPosition(curCoord, elevation).y);
                if (!_staysAfloat && FloatingPlatforms.IsPlatformCell(curCoord))
                {
                    position.y = TerrainChunks.GetWaterLevelInt(curCoord);
                }
                if (_staysAfloat || IsSwimming)
                {
                    var waterLevel = TerrainChunks.GetWaterLevel(LargeHexTileCoordinates);
                    if (waterLevel > elevation)
                    {
                        position.y = waterLevel;
                    }
                }
                transform.position = position;
            }
        }
    }

    public void CancelMove(ReducerEventContext ev)
    {
        Entity.CancelAnimation(ev);
        if (_moveAction != null)
        {
            CoroutineRunner.StopCoroutine(_moveAction);
            _moveAction = null;
        }

        WasLastMoveCanceled = true;
        CurPathToFollowIndex = PathToFollow.Count - 1;
        TargetDistance = -1f;
        PositionInterpolationCurTime = PositionInterpolationDuration + 10f;
        PathNextTile = PathStartTile = FloatCoordinates;
        transform.position = FloatCoordinates.ToCenterPosition();

        // Forcefully teleport character back to his position.
        RefreshPosition();

        Entity.OnCancelMove();
    }

    public void InterpolateMove(Reducer reducer, FloatHexTile origin, FloatHexTile destination, Action onMoveCompleteAction = null)
    {
        var moveType = WorldPathFinder.MoveType.Walk;
        _dimension = origin.Dimension;
        _reducer = reducer;

        //Don't animate end of move to allow previous animations to finish smoothly
        switch (reducer)
        {
            case null:
                return;
            case Reducer.PlayerMove red:
                if (red.Request.Origin.Coordinates == red.Request.Destination.Coordinates)
                {
                    return;
                }
                moveType = (WorldPathFinder.MoveType)red.Request.MoveType;
                break;
            case Reducer.DeployableMove red:
                if (red.Request.Origin.Coordinates == red.Request.Destination.Coordinates)
                {
                    return;
                }
                break;
            case Reducer.DeployableFollow red:
                // Do not interpolate follow update received from the server
                if (IsLocal && red.Request.DeployableEntityId != 0)
                {
                    return;
                }
                if (red.Request.Origin.Coordinates == red.Request.Destination.Coordinates)
                {
                    return;
                }
                break;
            case Reducer.EnemyMove red:
                {
                    if (origin == destination)
                    {
                        return;
                    }
                    var newSpeed = (destination.ToCenterPositionVector2() - origin.ToCenterPositionVector2()).magnitude / red.Request.Duration;
                    SetSpeed(newSpeed);
                    OverlapPrevention = red.Request.OverlapPrevention;
                    break;
                }
            case Reducer.EnemyMoveBatch reds:
                {
                    if (origin == destination)
                    {
                        return;
                    }
                    var red = reds.Requests.Where(r => r.EntityId == EntityId).First();
                    var newSpeed = (destination.ToCenterPositionVector2() - origin.ToCenterPositionVector2()).magnitude / red.Duration;
                    SetSpeed(newSpeed);
                    OverlapPrevention = red.OverlapPrevention;
                    break;
                }
        }

        OnMoveCompleteAction = onMoveCompleteAction;

        PositionInterpolationCurTime = 0f;
        // PositionInterpolationCurTime is not used for movement interpolation since it's for non-local entities we have all the server information
        PositionInterpolationCurTime = PositionInterpolationDuration = TravelTime(origin, destination, moveType, _speed);

        Entity.AnimateEvent(reducer, origin, PositionInterpolationDuration);
    }

    public void OnLocalMoveAnimationFinished()
    {
        if (!IsAutoFollow)
        {
            if (_stopAfterTransition)
            {
                StopMove(true);
                return;
            }

            if (!IsLocal)
            {
                Debug.LogError("Only local player should call this");
                return;
            }

            if (PlayerActionController.Shared.HasQueuedAction)
            {
                //Hack. Otherwise the following can happen
                //  - Player jumps down from a ledge
                //  - While transition aniamtion is playing, player right-clicks to extract a resource near where they land
                //  - Once they land, move is not stopped because it assumes queued action will trigger a move or an animation
                //  - Queued action fails (ex. don't have tool to gather resource)
                //  - Player never stops move animation because action doesn't trigger
                Player.Local.Animator.TriggerStopMoveNextFrame();

                return; //Otherwise we may end up calling MoveNextNode before queued action is processed and cause animations to freak out
            }
        }

        //Long-distance moves are split into legs: just before a partial path's final segment starts, the next leg may replace it.
        //Done here, at a completed waypoint and before MoveNextNode sends the final segment, so the switch is the same
        //"path ended, new path started" sequence as finishing a walk and clicking again
        if (IsLocal && !IsAutoFollow && (Entity is Player || Entity is DeployableEntity) && LocalPlayerAction.TryContinueLegsAtNode(this))
        {
            UpdateLocalMobileEntityEntry();
            Entity.OnMovingToNextNode(); //Keeps Player.UpdateSwim() at this node boundary
            return;
        }

        MoveNextNode();
        if (!IsMoving)
        {
            PathStartTile = PathNextTile = LocalFloatCoordinates;
            Entity.SendMoveRequest(PathNextTile, PathNextTile, WorldPathFinder.MoveType.FinishMove, true, 0);
            OnMoveCompleteAction?.Invoke();
            OnMoveCompleteAction = null;
            this.enabled = false;
        }
        UpdateLocalMobileEntityEntry();
        Entity.OnMovingToNextNode(); //Needs to be called after MoveNextNode as it can generate a new path
    }

    public void MoveNextNode()
    {
        CurPathToFollowIndex++;
        if (CurPathToFollowIndex < PathToFollow.Count - 1)
        {
            var startTile = PathToFollow[CurPathToFollowIndex].Position;
            var nextTile = PathToFollow[CurPathToFollowIndex + 1].Position;
            var moveType = PathToFollow[CurPathToFollowIndex + 1].MoveType;

            PositionInterpolationCurTime = 0f;
            PositionInterpolationDuration = TravelTime(startTile, nextTile, moveType, _speed);
            PathStartTile = startTile;
            PathNextTile = nextTile;
            StartPosition = new Vector2(transform.position.x, transform.position.z);
            TargetDistance = (StartPosition - PathNextTile.ToCenterPositionVector2()).magnitude - 0.2f;
            TargetDistance = TargetDistance * TargetDistance;
            CurMoveType = moveType;
            if (PositionInterpolationDuration < 0.001f)
            {
                Log.Verbose($"Move segment duration is very small: {PositionInterpolationDuration}");
            }
            if (TargetDistance < 0.0001f)
            {
                Log.Verbose($"TargetDistance is very small: {TargetDistance}");
            }

            var ocStart = startTile.Coordinates.ToOffsetCoordinates();
            var ocNext = nextTile.Coordinates.ToOffsetCoordinates();

            var origin = new OffsetCoordinatesFloat()
            {
                X = ocStart.X,
                Z = ocStart.Z,
                Dimension = FloatCoordinates.Coordinates.Dimension,
            };

            var destination = new OffsetCoordinatesFloat()
            {
                X = ocNext.X,
                Z = ocNext.Z,
                Dimension = FloatCoordinates.Coordinates.Dimension,
            };

            _reducer = Entity.BuildMoveReducer(moveType, origin, destination, PositionInterpolationDuration);

            Entity.SendMoveRequest(startTile, nextTile, moveType, false, PositionInterpolationDuration);
            if (_useDefaultMove) // temporary hack - player will freeze clicking on the minimap with this call
            {
                UpdateLocalMobileEntityEntry();
            }
            Entity.AnimateEvent(_reducer, startTile, PositionInterpolationDuration);
        }
    }

    private float TravelTime(FloatHexTile startTile, FloatHexTile endTile, WorldPathFinder.MoveType moveType, float speed)
    {
        if (IsLocal &&
            !IsAutoFollow &&
            Entity is DeployableEntity deployable &&
            (moveType == WorldPathFinder.MoveType.Walk || moveType == WorldPathFinder.MoveType.FinishMove || moveType == WorldPathFinder.MoveType.None))
        {
            var startPosition = startTile.ToCenterPositionVector2NoOriginOffset();
            var endPosition = endTile.ToCenterPositionVector2NoOriginOffset();
            var moveAngle = Mathf.Atan2(endPosition.y - startPosition.y, endPosition.x - startPosition.x);
            speed = deployable.GetMoveSpeed(startTile, true, moveAngle);
        }
        else if (IsLocal && (moveType == WorldPathFinder.MoveType.Walk || moveType == WorldPathFinder.MoveType.FinishMove))
        {
            speed = Player.Local.SpeedOnPossiblyPavedTile(speed, startTile.ParentSmallTile);
        }
        return WorldPathFinder.TravelTime(startTile, endTile, moveType, speed, 1f);
    }


    public void SetSpeed(float speed, bool updatePath = true)
    {
        if (speed == _speed)
        {
            return;
        }

        _speed = speed;

        if (!IsLocal || !IsMoving || PathToFollow == null || !updatePath)
        {
            return;
        }

        List<WorldPathFinder.PathfindingResult.PathNode> path = new List<WorldPathFinder.PathfindingResult.PathNode>(PathToFollow);
        path.RemoveRange(0, CurPathToFollowIndex);
        path[0] = new WorldPathFinder.PathfindingResult.PathNode(FloatHexTile.FromPosition(transform.position, Dimension), path[0].MoveType);
        if (path[0].Position.DistanceTo(path[1].Position) < 0.1f) //We're pretty much at the start of next node
        {
            path[1] = path[0];
            path.RemoveAt(0);
        }
        if (path.Count > 1)
        {
            StartLocalMove(path, OnMoveCompleteAction);
        }
    }

    public void StopMoveNoCheck(FloatHexTile currentTile)
    {
        if (_moveAction != null)
        {
            CoroutineRunner.StopCoroutine(_moveAction);
            _moveAction = null;
        }
        PathStartTile = PathNextTile = currentTile;
        PositionInterpolationDuration = 0;
        PathToFollow = new List<WorldPathFinder.PathfindingResult.PathNode>(0);
        this.enabled = false;
    }

    public void ClearMoveCompleteCallback()
    {
        // WASD doesn't call StartMove, which overrides the move complete callback.
        // When we interrupt a move with a WASD control, we need to manually clear it.
        OnMoveCompleteAction = null;
    }

    public void StopMove(bool sendToServer = true)
    {
        //Stops you where you are instead of canceling move and reverting your position
        if (!IsMoving)
        {
            return;
        }

        if (CurMoveType != WorldPathFinder.MoveType.Walk && !(IsLocal && Player.Local.Animator.ShouldStopMoveNextFrame))
        {
            //Don't interrupt transitions or player may get stuck in them
            _stopAfterTransition = true;
            return;
        }
        _stopAfterTransition = false;

        if (_moveAction != null)
        {
            CoroutineRunner.StopCoroutine(_moveAction);
            _moveAction = null;
        }

        var curTile = FloatHexTile.FromPosition(transform.position, Dimension);
        PathStartTile = PathNextTile = curTile;
        PositionInterpolationDuration = 0;
        PathToFollow = new List<WorldPathFinder.PathfindingResult.PathNode>(0);

        if (sendToServer)
        {
            Entity.SendMoveRequest(curTile, curTile, WorldPathFinder.MoveType.FinishMove, true, 0);
        }
        this.enabled = false;
        UpdateLocalMobileEntityEntry();
    }

    public void DefaultMove(FloatHexTile startTile, FloatHexTile endTile, bool nautical, bool syncPositionOnStop)
    {
        if (_moveAction != null)
        {
            CoroutineRunner.StopCoroutine(_moveAction);
        }
        _moveAction = CoroutineRunner.StartCoroutine(DefaultMoveCoroutine(startTile, endTile, nautical, syncPositionOnStop));
    }

    private IEnumerator DefaultMoveCoroutine(FloatHexTile startTile, FloatHexTile endTile, bool nautical, bool syncPositionOnStop)
    {
        if (startTile == endTile)
        {
            _moveAction = null;
            yield break;
        }

        float t = 0f;

        var mount = Entity is DeployableEntity deployable && deployable.IsMount ? deployable : null;
        System.Func<Vector2, float> getElevation = mount != null ? mount.GetMountSurfaceElevation :
            nautical ? HexTerrainUtil.GetWaterLevel : HexTerrainUtil.GetPlayerSurfaceElevation;
        System.Func<FloatHexTile, Vector3> getPosition = tile =>
        {
            var pos2 = tile.ToCenterPositionVector2();
            return pos2.xyz(getElevation(pos2));
        };

        var startPosition = getPosition(startTile);
        var endPosition = getPosition(endTile);
        var endPositionSamePlane = endPosition;
        endPositionSamePlane.y = startPosition.y;
        // It's likely that an end position y of 0 means a destination off-chunks.
        // In this case, we will keep the Y the same as the source's as an approximation.
        if (endPosition.y == 0f)
        {
            endPosition.y = startPosition.y;
        }

        var duration = Entity.GetDurationFromEvent(_reducer);

        var direction = endPosition - startPosition;
        direction.y = 0f;
        direction.Normalize();

        // turn towards facing direction
        var rotationSpeed = 0f;

        if (transform.forward != direction)
        {
            var angle = Vector3.Angle(direction, transform.forward) / 360 * 2 * Mathf.PI;
            // DAB Note: add a turn speed parameter
            rotationSpeed = 3f * Mathf.Abs(angle) / Mathf.Max(duration, 1f);    // very short duration makes the rotation too snappy.
        }

        void UpdateEntityTransform(Vector3 p)
        {
            float elevation = getElevation(p.xz());
            // Mount elevation already interpolates across hex edges.
            p.y = mount != null ? elevation : Mathf.Lerp(transform.position.y, elevation, Time.deltaTime * 20f);
            transform.position = p;
            if (!OverlapPrevention)
            {
                transform.forward = Vector3.RotateTowards(transform.forward, direction, rotationSpeed * Time.deltaTime, 0.0f);
            }
        }

        if (Entity.UseRootMotion()) //Root motion entities update their XZ position elsewhere, we just need to update elevation here
        {
            var targetDistanceSqr = (endPositionSamePlane - startPosition).sqrMagnitude;
            float distanceSqr;
            do
            {
                var p = transform.position;
                UpdateEntityTransform(p);
                p.y = startPosition.y;
                distanceSqr = (p - startPosition).sqrMagnitude;
                yield return null;
            }
            while (distanceSqr < targetDistanceSqr && this != null);
        }
        else
        {
            var deltaY = endPosition.y - startPosition.y;
            if (_pathfinding != null)
            {
                try
                {
                    var moveType = _pathfinding.GetMoveType((int)deltaY);
                    if (moveType == WorldPathFinder.MoveType.Hoist1)
                    {
                        Entity.SetJumpUpTrigger();
                    }
                    else if (moveType == WorldPathFinder.MoveType.Down1)
                    {
                        Entity.SetJumpDownTrigger();
                    }
                }
                catch (System.Exception e)
                {
                    Log.Warning(e.Message);
                }
            }

            while (t < duration && this != null)
            {
                // These recalculations are needed to handle origin shifting
                startPosition = getPosition(startTile);
                endPosition = getPosition(endTile);
                endPositionSamePlane = endPosition;
                endPositionSamePlane.y = startPosition.y;

                t += Time.deltaTime;
                var p = Vector3.LerpUnclamped(startPosition, endPositionSamePlane, t / duration);
                UpdateEntityTransform(p);

                if (t < duration)
                {
                    yield return null;
                }
            }
        }

        if (this == null)
        {
            yield break;
        }

        // Aggressive enemies should not sync on stop since this is called all the time when they're chasing their mark.
        // A slight position desync on the client that gets fixed as soon as the entity moves again is better than the visual jerk happening at every attack
        // Note: passive enemies or retreating enemies don't stop.
        if (syncPositionOnStop)
        {
            transform.position = endPosition;
        }

        //      transform.forward = direction;

        _moveAction = null;

        if (Entity is DeployableEntity v && Player.IsLocal(v.DriverEntityId) || IsAutoFollow) //Hack
        {
            OnLocalMoveAnimationFinished();
        }
    }

    public bool IsSwimming
    {
        get
        {
            if (CameraManager.MovingPlayer) return false;

            TerrainChunks.ElevationAndWaterLevelInt(LocalFloatCoordinates.ParentLargeTile, out int elevation, out int waterLevel);
            return waterLevel - elevation >= Player.MIN_SWIM_DEPTH;
        }
    }
}