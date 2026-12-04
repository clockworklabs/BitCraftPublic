using System;
using UnityEngine;
using BitCraft.Spacetime;
using System.Collections.Generic;
using BitCraft;
using SpacetimeDB;
using BitCraft.StaticData;
using BitCraft.VFX;
using BitCraft.VFX.Emitters;
using System.Linq;
using System.Collections;
using Sirenix.OdinInspector;

public class PetEntityPathfinding : MonoBehaviour, IMobileEntityOwner
{
    private const int MAX_PATHFIND_CALLS_PER_FRAME = 3;
    private static int LastPathfindingFrame;
    private static int FramePathfindingCount;

    private ulong OwnerEntityId { get; set; }

    [SerializeField]
    private Animator _animator;

    [SerializeField]
    private Pathfinding pathfinding;

    private MobileEntityBehavior _mobileEntityBehavior;

    public Vector2 MinMaxSpeed;

    private SmallHexTile ownerLastKnownLocation;

    [SerializeField]
    private Vector2 ownerRange = new Vector2(2, 3); // x => distance at which the pet will stop from the player; y => distance at which the pet will start moving

    public float acceleration = 5;

    public float decceleration = 8;

    private List<WorldPathFinder.PathfindingResult.PathNode> pathToFollow = new(0);

    private PetEntity _petEntity;
    private DeployableEntity _deployableEntity;

    private bool IsPet => _petEntity != null;


    private float speed;
    private float targetSpeed;
    private int pathIndex;
    private float nextIdle;

    private PathfindingDesc pathfindingSettings;

    [SerializeField]
    private Vector2 IdleDelayMinMax = new Vector2(15f, 30f);

    private float nextPathfindStamp;

    private void Awake()
    {
        _petEntity = GetComponent<PetEntity>();
        _deployableEntity = GetComponent<DeployableEntity>();
    }

    private void OnEnable()
    {
        if (_petEntity != null)
        {
            _petEntity.OnInit += Init;
            _petEntity.OnDespawn += OnDespawn;
            _petEntity.OnSpawn += OnSpawn;
        }
    }

    private void OnDisable()
    {
        if (_petEntity != null)
        {
            _petEntity.OnInit -= Init;
            _petEntity.OnDespawn -= OnDespawn;
            _petEntity.OnSpawn -= OnSpawn;
        }
    }

    public void Init(Player owner)
    {
        OwnerEntityId = owner.EntityId;

        _mobileEntityBehavior = GetComponent<MobileEntityBehavior>();
        if (IsPet)
        {
            // Deployables already have their mobile entity behavior initialized
            _mobileEntityBehavior.Init(this, 0, false, 0f, false, pathfinding.Id);
            pathfindingSettings = SpacetimeService.conn.Db.PathfindingDesc.Id.Find(pathfinding.Id);
        }
        enabled = true;
    }

    private void OnSpawn()
    {
        SetNextIdle();
    }

    private void OnDespawn()
    {
        pathToFollow.Clear();
        FloatHexTile floatHexTile = FloatHexTile.FromPosition(transform.position, ownerLastKnownLocation.Dimension);
        _mobileEntityBehavior.StopMoveNoCheck(floatHexTile);
    }

    private void SetNextIdle()
    {
        nextIdle = Time.realtimeSinceStartup + UnityEngine.Random.Range(IdleDelayMinMax.x, IdleDelayMinMax.y);
    }

    private void Update()
    {
        if (Dimensions.IsChangingDimensions)
        {
            return;
        }

        var vem = MainSceneController.Shared.VisibleEntityManager;

        if (!vem.Players.TryGetValue(OwnerEntityId, out var owner))
        {
            _petEntity?.Despawn();
            return;
        }

        if (!IsPet && owner.EntityId != Player.LocalEntityId)
        {
            // Only compute owned deployable pathfinding
            return;
        }

        bool ownerChangedTile = owner.SmallHexTileCoordinates != ownerLastKnownLocation;
        if (ownerChangedTile)
        {
            ownerLastKnownLocation = owner.SmallHexTileCoordinates;
        }

        FloatHexTile floatHexTile = FloatHexTile.FromPosition(transform.position, ownerLastKnownLocation.Dimension);
        var distance = owner.FloatCoordinates.DistanceTo(floatHexTile);

        // turn towards the owner
        if (pathToFollow.Count == 0)
        {
            if (IsPet && distance >= _petEntity.DespawnDistance)
            {
                _petEntity.Despawn();
                return;
            }

            var direction = owner.transform.position - transform.position;
            direction.y = 0f;
            if (transform.forward != direction)
            {
                transform.forward = Vector3.RotateTowards(transform.forward, direction, 5f * Time.deltaTime, 0.0f);
            }
        }

        // Check conditions for swimming, climbing, etc.

        // pathfind to the player if too far
        if (distance > ownerRange.y && Time.realtimeSinceStartup > nextPathfindStamp)
        {
            if (owner == Player.Local || _petEntity.AreRenderersEnabled)
            {
                if (!ThrottlePathfinding())
                {
                    StartPathfinding(owner, floatHexTile, distance);
                    nextPathfindStamp = Time.realtimeSinceStartup + 0.5f;
                }
            }
            else
            {
                pathToFollow.Clear();
                speed = 0;
                transform.position = owner.transform.position;
                nextPathfindStamp = Time.realtimeSinceStartup + 0.5f;
            }
        }

        // slow down to a halt whenever the player is close enough
        if (distance <= ownerRange.x)
        {
            StopPathfinding();
        }

        // lerp towards player speed
        if (targetSpeed != 0f)
        {
            targetSpeed = Mathf.Max(targetSpeed, owner.Speed);
        }

        var newSpeed = Mathf.Lerp(speed, targetSpeed,
            Time.deltaTime * (speed > targetSpeed ? decceleration : acceleration));
        if (newSpeed < 0.01f && pathToFollow.Count > 0)
        {
            newSpeed = 0f;
            pathToFollow.Clear();
        }

        if (newSpeed != speed)
        {
            speed = newSpeed;
            if (targetSpeed == 0f)
            {
                // Slow down and recalculate segment
                StartMove();
            }
            else
            {
                _mobileEntityBehavior.SetSpeed(speed);
            }
        }

        if (targetSpeed == 0f && Time.realtimeSinceStartup > nextIdle)
        {
            SetNextIdle();
            var n = UnityEngine.Random.Range(1, 4);
            if (_animator != null)
            {
                _animator.SetTrigger($"Idle{n}");
            }
        }
    }

    private void StopPathfinding()
    {
        if (targetSpeed != 0f && pathIndex < pathToFollow.Count && (pathToFollow[pathIndex].MoveType == WorldPathFinder.MoveType.Walk || pathToFollow[pathIndex].MoveType == WorldPathFinder.MoveType.None))
        {
            targetSpeed = 0f;
            SetNextIdle();
        }
    }

    private void StartPathfinding(Player owner, FloatHexTile currentPos, float distance)
    {
        SetNextIdle();

        var ownerSpeed = owner.Speed;
        var maxSpeed = MinMaxSpeed.y;
        if (PavedTileState.TryGetComponentAtLocation(owner.SmallHexTileCoordinates, out var tile))
        {
            if (PavingTileDesc.TryGet(tile.TileTypeId, out var pavementDesc))
            {
                if (pavementDesc.TryGetStatModifier(CharacterStatType.MovementMultiplier, out var val))
                {
                    if (val.IsPct)
                    {
                        ownerSpeed *= 1f + val.Value;
                        maxSpeed *= 1f + val.Value;
                    }
                    else
                    {
                        ownerSpeed += val.Value;
                        maxSpeed += val.Value;
                    }
                }
            }
        }
        pathIndex = 0;
        targetSpeed = 0f;
        // Deployable tiers and appearance variants may share a prefab, but must
        // follow their own live static-data traversal limits.
        var settings = IsPet ? pathfindingSettings : _deployableEntity.Description.Pathfinding;
        var result = WorldPathFinder.ShortestPath(currentPos, owner.LocalFloatCoordinates, settings);
        if (result.FoundPathToTarget)
        {
            var tooFar = distance > ParametersDesc.Values.WithdrawFromDeployablesRange;
            var speedDistanceMultiplier = tooFar ? 1.25f : 1.0f;
            pathToFollow = result.Path;
            if (tooFar)
            {
                // Possibly go beyond your max speed when really too far from the player
                targetSpeed = Mathf.Max(ownerSpeed * speedDistanceMultiplier, maxSpeed);
            }
            else if (distance > ownerRange.y * 1.5f)
            {
                // accelerate when too far from the player
                targetSpeed = Mathf.Max(ownerSpeed, maxSpeed);
            }
            else
            {
                // match player's speed when somewhat close
                targetSpeed = ownerSpeed;
            }
            speed = Mathf.Lerp(speed, targetSpeed, Time.deltaTime * speedDistanceMultiplier * (speed > targetSpeed ? decceleration : acceleration));
            StartMove();
        }
    }

    private bool ThrottlePathfinding()
    {
        var frame = Time.frameCount;
        if (frame != LastPathfindingFrame)
        {
            LastPathfindingFrame = frame;
            FramePathfindingCount = 1;
            return false;
        }

        return FramePathfindingCount++ > MAX_PATHFIND_CALLS_PER_FRAME;
    }

    void StartMove()
    {
        if (pathToFollow.Count < 2)
        {
            pathToFollow.Clear();
            return;
        }
        var origin = FloatHexTile.FromPosition(transform.position, ownerLastKnownLocation.Dimension);
        var destination = pathToFollow[Math.Min(pathIndex + 1, pathToFollow.Count - 1)].Position;
        var followSpeed = speed;
        if (_deployableEntity != null && _deployableEntity.IsMount)
        {
            var description = _deployableEntity.Description;
            var groundSpeed = BitCraft.Spacetime.MovementSpeed.GetSpeedForSurfaceType(description.Speed, (byte)SurfaceType.Ground);
            if (groundSpeed > 0f)
            {
                // Apply the mount's surface speed ratio without changing its catch-up speed.
                followSpeed *= _deployableEntity.GetBaseMoveSpeed(description, origin) / groundSpeed;
            }
        }
        if (followSpeed <= 0f)
        {
            return;
        }
        var duration = Mathf.Max(0.1f, (origin.ToCenterPosition() - destination.ToCenterPosition()).magnitude / followSpeed);

        if (_mobileEntityBehavior.IsAutoFollow)
        {
            _deployableEntity.SendMoveRequest(origin, destination, WorldPathFinder.MoveType.Walk, false, duration);
        }

        var reducer = BuildMoveReducer(WorldPathFinder.MoveType.None, origin, destination, duration);
        InterpolateMove(reducer);
    }

    #region IMobileEntity

    public void CancelMove(ReducerEventContext ev) => _mobileEntityBehavior?.CancelMove(ev);

    public void InterpolateMove(ReducerEventContext ev, FloatHexTile origin, FloatHexTile destination)
    {
        _mobileEntityBehavior?.InterpolateMove(ev.Event.Reducer, _mobileEntityBehavior.LocalFloatCoordinates,
            destination);
    }

    public void InterpolateMove(Reducer reducer)
    {
        var coord = reducer switch
        {
            Reducer.PlayerMove req => (req.Request.Origin, req.Request.Destination),
            Reducer.DeployableMove req => (req.Request.Origin, req.Request.Destination),
            Reducer.DeployableFollow req => (req.Request.Origin, req.Request.Destination),
            Reducer.EnemyMove req => (req.Request.Origin, req.Request.Destination),
            _ => default,
        };
        _mobileEntityBehavior?.InterpolateMove(reducer, coord.Origin, coord.Destination);
    }

    public bool CanRefreshPosition() => true;
    public bool UseRootMotion() => false;

    public void CancelAnimation(ReducerEventContext ev)
    {
    }

    public void AnimateEvent(Reducer reducer, FloatHexTile origin, float duration)
    {
        var startTile = origin;

        var endTile = reducer switch
        {
            Reducer.PlayerMove req => req.Request.Destination,
            Reducer.DeployableMove req => req.Request.Destination,
            Reducer.DeployableFollow req => req.Request.Destination,
            Reducer.EnemyMove req => req.Request.Destination,
            _ => default,
        };

        _mobileEntityBehavior.DefaultMove(origin, endTile, false, false);
    }


    public void SetJumpUpTrigger()
    {
        if (_animator != null)
        {
            _animator.SetTrigger("JumpUp");
        }
    }

    public void SetJumpDownTrigger()
    {
        if (_animator != null)
        {
            _animator.SetTrigger("JumpDown");
        }
    }

    public Reducer BuildMoveReducer(WorldPathFinder.MoveType moveType, OffsetCoordinatesFloat origin,
        OffsetCoordinatesFloat destination, float duration)
    {
        if (_mobileEntityBehavior.IsAutoFollow)
        {
            var request = new PlayerDeployableMoveRequest() { Destination = destination, Origin = origin, Duration = duration, };
            var reducer = new Reducer.DeployableFollow
            {
                Request = request
            };
            return reducer;
        }
        else
        {
            var request = new EnemyMoveRequest() { Destination = destination, Origin = origin, Duration = duration, };
            var reducer = new Reducer.EnemyMove
            {
                Request = request
            };
            return reducer;
        }
    }

    public void SendMoveRequest(FloatHexTile startTile, FloatHexTile endTile, WorldPathFinder.MoveType moveType,
        bool isEnd, float duration)
    {
        Debug.LogError("Pets don't interact with server");
    }

    public void OnCancelMove()
    {
    }

    public (FloatHexTile, FloatHexTile) GetPositionAndDestinationFromEvent(Reducer reducer)
    {
        var endTile = reducer switch
        {
            Reducer.PlayerMove req => req.Request.Destination.Coordinates,
            Reducer.DeployableMove req => req.Request.Destination.Coordinates,
            Reducer.DeployableFollow req => req.Request.Destination.Coordinates,
            Reducer.EnemyMove req => req.Request.Destination.Coordinates,
            _ => default,
        };

        var startTile = _mobileEntityBehavior.LocalFloatCoordinates;
        return (startTile, endTile);
    }

    public float GetDurationFromEvent(Reducer reducer)
    {
        var duration = reducer switch
        {
            Reducer.PlayerMove req => req.Request.Duration,
            Reducer.DeployableMove req => req.Request.Duration,
            Reducer.DeployableFollow req => req.Request.Duration,
            Reducer.EnemyMove req => req.Request.Duration,
            _ => default,
        };
        return duration;
    }

    #endregion
}