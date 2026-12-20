using UnityEngine;
using BitCraft.Spacetime;
using System.Collections.Generic;
using System;
using System.Linq;
using BitCraft.VFX;
using BitCraft;
using UnityEditor;
using System.Collections;

public class DeployableEntity : MonoBehaviour, IMobileEntityOwner, IOutline, IEntity, IWorldSpaceTooltipProvider
{
    [SerializeField]
    protected Animator _animator;

    [SerializeField]
    protected Transform[] _slots;

    [SerializeField]
    protected Transform[] _accessPoints;

    [field: SerializeField]
    public bool EnablePlayerIK { get; private set; }

    public ulong EntityId => _entityId;

    public bool OutlineRendersThroughGeometry => _deployableType == DeployableType.Boat;
    private DeployableType _deployableType;

    private ulong _entityId;

    private HexDirection _facingHexDirection;

    public DeployableStateV2 State => DeployableStateV2.TryGet(_entityId, out var deployableState) ? deployableState : null;
    public DeployableDesc Description => DeployableDesc.Get(State?.DeployableDescriptionId ?? -1);

    public MobileEntityBehavior MobileEntity { get; private set; }
    public DeployableAnimator AnimatorScript { get; private set; }

    public FloatHexTile Coordinates => MobileEntityState.Get(_entityId).Location;

    public bool TryGetCoordinates(out FloatHexTile coordinates)
    {
        if (MobileEntityState.TryGet(_entityId, out var mobileEntityState))
        {
            coordinates = mobileEntityState.Location;
            return true;
        }

        coordinates = default;
        return false;
    }

    public Vector3 FacingDirection => _facingHexDirection.Forward();

    private ulong _driverEntityId;
    public ulong DriverEntityId => _driverEntityId;

    public FloatHexTile LocalFloatCoordinates => MobileEntity.LocalFloatCoordinates;

    public static DeployableEntity Local { get; private set; }

    private FloatHexTile _destinationAtLastMoveRequest = new FloatHexTile(0, 0, 0);

    private float _moveAngle;

    private const float
        SEND_MOVE_THROTTLING_DISTANCE =
            0f; //The way it's currently implemented if it's not 0 we can lose path segments and cause state errors

    private static readonly float FullWindBonusAngleRadians = 60f * Mathf.Deg2Rad;
    private static readonly float PartialWindBonusAngleRadians = 120f * Mathf.Deg2Rad;

    private Renderer[] _renderers;
    private LargeHexTile PrevTile;
    private FloatHexTile PrevFloatTile;
    private float _animMoveFactor;
    private bool _supportsSwimming;

    public bool IsSwimming { get; private set; }

    public bool ShouldFloatOnWater => Description.DeployableType == DeployableType.Boat;

    public bool IsMount => Description?.DeployableType == DeployableType.Mount;

    public IEnumerable<ulong> DriverAndPassengers
    {
        get
        {
            // Board all logged-in players already in the deployable at spawn time
            foreach (var state in SpacetimeService.conn.Db.MountingState.DeployableEntityId.Filter(EntityId))
            {
                yield return state.EntityId;
            }
        }
    }

    public int PassengerCount => SpacetimeService.conn.Db.MountingState.DeployableEntityId.Filter(EntityId).Count(m => m.DeployableSlot > 0);

    public bool IsMoving => MobileEntity?.IsMoving ?? false;

    public float Speed
    {
        get
        {
            if (_driverEntityId == 0)
            {
                return 0f;
            }

            return GetMoveSpeed(LocalFloatCoordinates, false, _moveAngle);
        }
    }

    public Transform DriverSlot => _slots != null && _slots.Length > 0 ? _slots[0] : null;

    private float GetDriverSpeedModifier(DeployableType deployableType)
    {
        var movementStat = GetMovementStatForDeployableType(deployableType);
        return movementStat.HasValue ? CharacterStatsState.Stat(_driverEntityId, movementStat.Value) : 1f;
    }

    private static CharacterStatType? GetMovementStatForDeployableType(DeployableType deployableType) => deployableType switch
    {
        DeployableType.Cart => CharacterStatType.CartSpeed,
        DeployableType.Mount => CharacterStatType.MountSpeed,
        DeployableType.Boat => CharacterStatType.BoatSpeed,
        _ => null
    };

    public float GetMountSurfaceElevation(Vector2 position)
    {
        var driverSlotHeight = DriverSlot != null ? DriverSlot.position.y - transform.position.y : 0f;

        return HexTerrainUtil.GetElevation_Internal(position.xyz(), tile =>
        {
            var surface = TerrainChunks.PlayerSurfaceElevation(tile);
            if (FloatingPlatforms.IsPlatformCell(tile) || TerrainChunks.GetWaterDepthInt(tile) < Player.MIN_SWIM_DEPTH)
            {
                return surface;
            }
            return Mathf.Max(TerrainChunks.GetElevation(tile), surface - driverSlotHeight);
        });
    }

    public float GetBaseMoveSpeed(DeployableDesc deployableDesc, FloatHexTile samplingPosition) => MovementSpeed.GetSpeedForSurfaceType(deployableDesc.Speed, samplingPosition.ParentLargeTile, useWaterDepth: deployableDesc.DeployableType == DeployableType.Mount);

    public float GetMoveSpeed(FloatHexTile samplingPosition, bool includeWind, float moveAngle)
    {
        if (_driverEntityId == 0)
        {
            return 0f;
        }

        var deployableDesc = DeployableDesc.Get(State.DeployableDescriptionId);
        var baseSpeed = GetBaseMoveSpeed(deployableDesc, samplingPosition);
        var deployableBonus = GetDriverSpeedModifier(deployableDesc.DeployableType) - 1f;
        var playerBonus = 0f;
        var pavementBonus = 0f;
        var windBonus = 0f;

        if (deployableDesc.UsePlayerSpeedModifier)
        {
            playerBonus = CharacterStatsState.Stat(_driverEntityId, CharacterStatType.MovementMultiplier) - 1f;
        }

        if (PavedTileState.TryGetComponentAtLocation(samplingPosition.ParentSmallTile, out var pavement) &&
            PavingTileDesc.TryGet(pavement.TileTypeId, out var pavementDesc))
        {
            pavementBonus = pavementDesc.ApplyStatToValue(1f, CharacterStatType.MovementMultiplier) - 1f;
        }

        if (includeWind && Mathf.Abs(deployableDesc.AffectedByWind) > 0.01f)
        {
            var windAngle = WindSystem.Sample(samplingPosition); // wind direction
            var angle = (moveAngle - windAngle) % (Mathf.PI * 2f);
            if (angle > Mathf.PI)
            {
                angle -= Mathf.PI * 2f;
            }
            else if (angle < -Mathf.PI)
            {
                angle += Mathf.PI * 2f;
            }

            angle = Mathf.Abs(angle);

            var sailingLevel = (float)Player.Local.State.LevelInSkill((int)SkillType.Sailing);
            if (angle < FullWindBonusAngleRadians)
            {
                windBonus = (0.4f + sailingLevel / 100f * 0.4f) * deployableDesc.AffectedByWind;
            }
            else if (angle < PartialWindBonusAngleRadians)
            {
                windBonus = (0.2f + sailingLevel / 100f * 0.2f) * deployableDesc.AffectedByWind;
            }
        }

        return baseSpeed * (1f + deployableBonus + playerBonus + pavementBonus + windBonus);
    }

    public HexDirection FacingHexDirection
    {
        get => _facingHexDirection;
        set
        {
            _facingHexDirection = value;
            transform.forward = FacingDirection;
        }
    }

    private static int animatorForwardParamId = Animator.StringToHash("Forward");
    private static readonly int AnimatorSwimmingHash = Animator.StringToHash("Swimming");

    public virtual void Init(ulong entityId, DeployableStateV2 state)
    {
        _renderers = GetComponentsInChildren<Renderer>(true);
        transform.forward = HexDirectionExtensions.Forward((HexDirection)state.Direction);
        AnimatorScript = GetComponent<DeployableAnimator>();
        _entityId = entityId;
        MobileEntity = GetComponent<MobileEntityBehavior>();
        var isLocal = GetComponent<PetEntityPathfinding>() != null && MountingState.Get(EntityId) == null && State.OwnerId == Player.LocalEntityId;
        MobileEntity.Init(this, _entityId, isLocal, Speed,
                                   ShouldFloatOnWater, Description.PathfindingId); //"local" deployable will get re-inited with correct parameter in Board
        _supportsSwimming = IsMount && _animator != null && _animator.parameters.Any(parameter => parameter.nameHash == AnimatorSwimmingHash && parameter.type == AnimatorControllerParameterType.Bool);
        UpdateSwimming(Coordinates);
        if (_supportsSwimming)
        {
            _animator.Play(IsSwimming ? "New Layer.Swimming Locomotion" : "New Layer.Locomotion", 0, 0f);
        }
        StartCoroutine(DelayedRender());

        _deployableType = Description?.DeployableType ?? DeployableType.Cart;

        // Board all logged-in players already in the deployable at spawn time
        foreach (var ms in SpacetimeService.conn.Db.MountingState.DeployableEntityId.Filter(entityId))
        {
            if (PlayerState.TryGet(ms.EntityId, out var playerState) && (playerState.SignedIn || Player.IsLocal(ms.EntityId)))
            {
                var vem = MainSceneController.Shared.VisibleEntityManager;
                if (vem.Players.TryGetValue(ms.EntityId, out var playerEntity))
                {
                    // Player is already boarding the deployable
                    Board(playerEntity, ms.DeployableSlot);
                }
            }
        }

        UserPrefs.HideUnusedDeployables.ValueChanged -= OnChangeDeployableVisibility;
        UserPrefs.HideUnusedDeployables.ValueChanged += OnChangeDeployableVisibility;
        SpacetimeService.conn.Db.DeployableCollectibleState.OnUpdate -= DeployableCollectibleState_OnUpdate;
        SpacetimeService.conn.Db.DeployableCollectibleState.OnUpdate += DeployableCollectibleState_OnUpdate;

        RefreshDeployableVisibility();

        PrevTile = LocalFloatCoordinates.ParentLargeTile;

        if (state.OwnerId == Player.LocalEntityId)
        {
            ResetAutoFollowSettings();
        }
    }

    public void ResetAutoFollowSettings()
    {
        var pathfinder = GetComponent<PetEntityPathfinding>();
        if (pathfinder != null)
        {
            if (MobileEntity.IsAutoFollow)
            {
                pathfinder.Init(Player.Local);
            }
            else
            {
                pathfinder.enabled = false;
            }
        }
    }


    private void DeployableCollectibleState_OnUpdate(EventContext context, DeployableCollectibleState oldRow, DeployableCollectibleState newRow)
    {
        if (newRow.DeployableEntityId == EntityId && oldRow.AutoFollow != newRow.AutoFollow)
        {
            ResetAutoFollowSettings();
        }
    }

    void OnDestroy()
    {
        UserPrefs.HideUnusedDeployables.ValueChanged -= OnChangeDeployableVisibility;
        SpacetimeService.conn.Db.DeployableCollectibleState.OnUpdate -= DeployableCollectibleState_OnUpdate;
    }

    private void OnChangeDeployableVisibility(bool enabled)
    {
        RefreshDeployableVisibility();
    }

    private void RefreshDeployableVisibility()
    {
        var hideFromSettings =
            UserPrefs.HideUnusedDeployables &&
            State.OwnerId != Player.LocalEntityId &&    // Not owned by the player
            Description.Capacity <= 1 && // No passenger seat
            (Description.DeployableType == DeployableType.Cart ||   // Cart, Boat, Mount or Cache only
            Description.DeployableType == DeployableType.Boat ||
            Description.DeployableType == DeployableType.Mount ||
            Description.DeployableType == DeployableType.Cache) &&
            SpacetimeService.conn.Db.MountingState.DeployableEntityId.Filter(_entityId).FirstOrDefault() == null;   // No passenger or driver

        gameObject.SetActive(!hideFromSettings);
    }


    IEnumerator DelayedRender()
    {
        Render();
        // Upon changing dimension while mounting a vehicle, the vehicle can be spawned before the terrain chunk is inserted, thus forcing its elevation to 0.
        // Let's force a render (e.g. a positioning) again at the end of the frame in case it happened.
        yield return new WaitForEndOfFrame();
        Render();
    }

    private void UpdateSwimming(FloatHexTile position)
    {
        if (!_supportsSwimming)
        {
            IsSwimming = false;
            return;
        }

        var tile = position.ParentLargeTile;
        IsSwimming = !FloatingPlatforms.IsPlatformCell(tile) && TerrainChunks.GetWaterDepthInt(tile) >= Player.MIN_SWIM_DEPTH;
        _animator.SetBool(AnimatorSwimmingHash, IsSwimming);
    }

    private void Update()
    {
        // Useful to exit early here to avoid error spam in a testing scene.
        if (SpacetimeService.conn == null)
        {
            return;
        }

        var currentFloatTile = LocalFloatCoordinates;
        if (_animator != null)
        {
            var moving = currentFloatTile != PrevFloatTile;
            _animMoveFactor = Mathf.Clamp01(_animMoveFactor + (moving ? 1.0f : -1.0f) * 4 * Time.deltaTime);
            _animator.SetFloat(animatorForwardParamId, _animMoveFactor);
            UpdateSwimming(currentFloatTile);
            PrevFloatTile = currentFloatTile;
            // Sync rider with mount
            if (IsMount && Local == this && !_animator.IsInTransition(0) && !Player.Local.Animator.Animator.IsInTransition(0))
            {
                Player.Local.Animator.Animator.Play(0, -1, _animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
            }
        }

        //TODO change after deployables start using root motion
        if (MobileEntity != null)
        {
            var curTile = currentFloatTile.ParentLargeTile;
            if (curTile != PrevTile)
            {
                foreach (var slot in _slots)
                {
                    if (slot.childCount > 0)
                    {
                        var p = slot.GetChild(0).GetComponent<Player>();
                        if (p != null)
                        {
                            p.InvokeLargeTileChanged(PrevTile, curTile);
                        }
                    }
                }

                PrevTile = curTile;
            }

            if (IsMoving)
            {
                UpdateSpeed(currentFloatTile);
            }
        }
    }

    public float UpdateSpeed(FloatHexTile samplingPosition)
    {
        var speed = GetMoveSpeed(samplingPosition, true, _moveAngle);
        MobileEntity.SetSpeed(speed);
        return speed;
    }

    public void InitMovement()
    {
        if (MobileEntityState.TryGet(EntityId, out var state) && state.Location != state.Destination)
        {
            var reducer = BuildMoveReducer(WorldPathFinder.MoveType.None, state.Location.ToFloatOffsetCoordinates(), state.Destination.ToFloatOffsetCoordinates(), 0f);
            InterpolateMove(reducer, state.Location, state.Destination);
        }
    }

    public void Render()
    {
        var position = TerrainChunks.Position(Coordinates, true);
        if (IsMount)
        {
            position.y = GetMountSurfaceElevation(position.xz());
        }
        transform.position = position;
    }

    public void StopMove(bool sendToServer = true, bool cancelAnimations = true)
    {
        if (this == Local)
        {
            LocalPlayerAction.EndLegs(); //Any explicit stop ends a mounted multi-leg click
        }
        if (cancelAnimations)
        {
            InterruptMoveAnimation();
        }

        MobileEntity.StopMove(sendToServer);
    }

    public void InterruptMoveAnimation()
    {
        // End deployable movement on driver
        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Players.TryGetValue(_driverEntityId, out var driver))
        {
            driver.Animator.EndRequest(PlayerActionType.DeployableMove);
        }
    }

    public void OnDelete()
    {
        InterruptMoveAnimation();
    }

    public void Board(Player player, int slot)
    {
        RefreshDeployableVisibility();
        if (slot < _slots.Length)
        {
            if (slot == 0)
            {
                if (Player.IsLocal(player.EntityId))
                {
                    Local = this;
                    MobileEntity.Init(this, _entityId, true, Speed, ShouldFloatOnWater, Description.PathfindingId);
                }

                _driverEntityId = player.EntityId;

                if (MobileEntity != null)
                {
                    MobileEntity.SetSpeed(Speed);
                }

                AnimatorScript?.OnMount(player, this);
            }

            if (Player.IsLocal(player.EntityId))
            {
                player.StopMove(false);
            }
            else
            {
                player.CancelAllAnimations();
            }

            Vector3 originalPos = player.transform.position;

            player.transform.SetParent(_slots[slot], true);
            player.transform.localPosition = Vector3.zero;
            player.transform.localRotation = Quaternion.identity;
            player.UpdateSwim();
            player.Animator.ResetGroundedState();
            player.Animator.TraversalAnimator.SetTargetSpeed(0f, 0f);
            player.InvokeDeployableChanged(this);
            VfxEvents.RaiseDeployableMountedEvent(player.EntityId, originalPos, player.transform.position, Description.Id);
        }
        else
        {
            Debug.LogError($"Unable to board deployable at slot {slot}");
        }

        ResetAutoFollowSettings();
    }

    public void Disembark(Player player)
    {
        bool localPlayerIsDriver = false;
        if (_driverEntityId == player.EntityId)
        {
            if (player == Player.Local)
            {
                localPlayerIsDriver = true;
                if (MobileEntity.IsMoving)
                {
                    // Sending the stop command to the server will send a vehicle move request that will be processed after the disembark.
                    // Also, disembarking will stop the move on the server side, so this is unnecessary.
                    MobileEntity.StopMove(false);
                }
            }

            _driverEntityId = 0;
            if (MobileEntity != null)
            {
                MobileEntity.SetSpeed(0f);
            }

            AnimatorScript?.OnDismount(player, this);

            RefreshDeployableVisibility();
        }

        Vector3 originalPos = player.transform.position;
        player.transform.SetParent(null, true);
        player.transform.localRotation = transform.localRotation; //Mounts can affect player's rotation and leave them in weird orientation. This line makes rotation more predictable
        player.UpdateSwim();
        player.Animator.ResetGroundedState();
        player.Animator.TraversalAnimator.SetTargetSpeed(0f, 0f);
        player.InvokeDeployableChanged(null);
        player.InvokeOnPlayerLocalXZPositionChanged(originalPos, player.transform.position);
        VfxEvents.RaiseDeployableMountedEvent(player.EntityId, originalPos, player.transform.position, Description.Id);

        if (localPlayerIsDriver)
        {
            Local = null;
        }

        ResetAutoFollowSettings();
    }

    public void DisembarkAll()
    {
        foreach (var player in GetComponentsInChildren<Player>())
        {
            Disembark(player);
        }
    }

    public PlayerDeployableAnimation GetPlayerInDeployableState(Player p)
    {
        if (Description.PlayerAnimationsInDeployableSlots.Count == 0)
        {
            return PlayerDeployableAnimation.PassengerKneeling;
        }

        var mountingState = SpacetimeService.conn.Db.MountingState.DeployableEntityId.Filter(this.EntityId).SingleOrDefault(x => x.EntityId == p.EntityId);
        var slot = mountingState?.DeployableSlot ?? 0;
        slot = Mathf.Clamp(slot, 0, Description.PlayerAnimationsInDeployableSlots.Count - 1);
        return (PlayerDeployableAnimation)Description.PlayerAnimationsInDeployableSlots[slot];
    }


    #region IMobileEntity

    public void RefreshPosition() => MobileEntity?.RefreshPosition();

    public void CancelMove(ReducerEventContext ev)
    {
        if (this == Local)
        {
            LocalPlayerAction.EndLegs(); //Server rejected a move: don't keep riding a multi-leg click
        }
        MobileEntity?.CancelMove(ev);
    }

    public void InterpolateMove(Reducer reducer, FloatHexTile origin, FloatHexTile destination) => MobileEntity?.InterpolateMove(reducer, origin, destination, () => InterruptMoveAnimation());

    public void InterpolateMove(ReducerEventContext ev, FloatHexTile origin, FloatHexTile destination)
    {
        MobileEntity?.InterpolateMove(ev.Event.Reducer, MobileEntity.LocalFloatCoordinates, destination, () => InterruptMoveAnimation());
    }

    public bool CanRefreshPosition() => true;

    //public bool UseRootMotion() => AnimatorScript != null; //Only carts have these and only carts use root motion
    public bool UseRootMotion() => false;

    public void CancelAnimation(Reducer reducer)
    {
    }

    public void CancelAnimation(ReducerEventContext ev)
    {
    }

    public void AnimateEvent(Reducer reducer, FloatHexTile origin, float duration)
    {
        var endTile = reducer switch
        {
            Reducer.PlayerMove req => req.Request.Destination,
            Reducer.DeployableMove req => req.Request.Destination,
            Reducer.DeployableFollow req => req.Request.Destination,
            Reducer.EnemyMove req => req.Request.Destination,
            _ => default,
        };

        MobileEntity.DefaultMove(LocalFloatCoordinates, endTile, DeployableDesc.Get(State.DeployableDescriptionId).MovementType == MovementType.Water, !MobileEntity.HasMoreMoveSegments);
        if (MainSceneController.Shared.VisibleEntityManager.Players.TryGetValue(_driverEntityId, out var player))
        {
            player.AnimateEvent(reducer, origin, duration);
        }
    }

    public Reducer BuildMoveReducer(WorldPathFinder.MoveType moveType, OffsetCoordinatesFloat origin, OffsetCoordinatesFloat destination, float duration)
    {
        var request = new PlayerDeployableMoveRequest()
        {
            Destination = destination,
            Origin = origin,
            Duration = duration,
        };

        if (!MobileEntity.IsAutoFollow)
        {
            var reducer = new Reducer.DeployableMove
            {
                Request = request
            };
            return reducer;
        }
        else
        {
            var reducer = new Reducer.DeployableFollow
            {
                Request = request
            };
            return reducer;
        }
    }

    public void SendMoveRequest(FloatHexTile startTile, FloatHexTile endTile, WorldPathFinder.MoveType moveType, bool isEnd, float duration)
    {
        if (GameInitializer.Shared.IsReconnecting) return;
        if (startTile != endTile)
        {
            var vOrigin = startTile.ToCenterPositionVector2NoOriginOffset();
            var vDestination = endTile.ToCenterPositionVector2NoOriginOffset();
            var moveVector = vDestination - vOrigin;
            _moveAngle = Mathf.Atan2(moveVector.y, moveVector.x);
            UpdateSpeed(startTile);
        }

        if (MobileEntity.IsAutoFollow)
        {
            RequestManager.Shared.AutoFollowToTile(_entityId, startTile, endTile, duration);
            return;
        }

        var distance = _destinationAtLastMoveRequest.DistanceTo(endTile);
        if (isEnd || distance > SEND_MOVE_THROTTLING_DISTANCE)
        {
            _destinationAtLastMoveRequest = endTile;
            RequestManager.Shared.MoveDeployableToTile(_entityId, startTile, endTile, duration);
        }
    }

    public void OnCancelMove()
    {
        InterruptMoveAnimation();
    }

    public (FloatHexTile, FloatHexTile) GetPositionAndDestinationFromEvent(Reducer reducer)
    {
        var coord = reducer switch
        {
            Reducer.DeployableMove move => (move.Request.Origin.Coordinates, move.Request.Destination.Coordinates),
            Reducer.DeployableFollow move => (move.Request.Origin.Coordinates, move.Request.Destination.Coordinates),
            _ => throw new ArgumentOutOfRangeException("Reducer", $"Unsupported move reducer {reducer}")
        };
        return coord;
    }

    public float GetDurationFromEvent(Reducer reducer)
    {
        var duration = reducer switch
        {
            Reducer.DeployableMove move => move.Request.Duration,
            Reducer.DeployableFollow move => move.Request.Duration,
            _ => throw new ArgumentOutOfRangeException("Reducer", $"Unsupported move reducer {reducer}")
        };
        return duration;
    }

    #endregion

    public void StartMove(List<WorldPathFinder.PathfindingResult.PathNode> pathToFollow, Action onMoveCompleteAction = null)
    {
        if (Player.Local.State.Incapacitated)
        {
            return;
        }

        if (!MobileEntity.IsMoving)
        {
            RequestManager.Shared.StartMove();
        }

        _destinationAtLastMoveRequest = new FloatHexTile(0, 0, 0);

        MobileEntity.StartLocalMove(pathToFollow, onMoveCompleteAction);
    }

    public List<FloatHexTile> GetEntrancePoints(Vector3 startPoint)
    {
        List<Transform> entrancePoints = new List<Transform>(Mathf.Max(1, _slots.Length + _accessPoints.Length));
        entrancePoints.AddRange(_accessPoints);
        entrancePoints.Sort((a, b) => (int)((a.position - startPoint).sqrMagnitude - (b.position - startPoint).sqrMagnitude));
        if (Description.MovementType is MovementType.Ground or MovementType.Amphibious)
        {
            //Prioritize driver slot for carts
            entrancePoints.InsertRange(0, _slots);
        }

        if (entrancePoints.Count == 0)
        {
            entrancePoints.Add(transform);
        }

        var dimension = Dimensions.CurrentDimensionId;
        var deployableElevation = TerrainChunks.PlayerSurfaceElevationInt(LargeHexTile.FromPosition(transform.position, dimension));
        var maxElevation = ParametersDesc.Values.DeployableDisembarkMaxElevation;
        var accessTiles = entrancePoints.Select(a => FloatHexTile.FromPosition(a.position, dimension))
            .Where(coord => Mathf.Abs(TerrainChunks.PlayerSurfaceElevationInt(coord.ParentLargeTile) - deployableElevation) < maxElevation) //Don't use tiles over cliffs
            .ToList();

        accessTiles.RemoveAll(coord =>
        {
            if (FootprintTileState.TryGetFootprintsOnLocation(coord.ParentSmallTile, out var footprints))
            {
                foreach (var footprint in footprints)
                {
                    if (footprint.FootprintType == FootprintType.Hitbox)
                    {
                        return true;
                    }
                }
            }

            return false;
        });

        return accessTiles;
    }

    public List<FloatHexTile> GetExitPoints()
    {
        List<Transform> exitPoints = new List<Transform>(Mathf.Max(1, _slots.Length + _accessPoints.Length + 1));
        var playerPos = Player.Local.transform.position;
        exitPoints.AddRange(_accessPoints);
        exitPoints.Sort((a, b) => (int)((a.position - playerPos).sqrMagnitude - (b.position - playerPos).sqrMagnitude));
        var deployableDesc = Description;
        if (deployableDesc.MovementType is MovementType.Ground or MovementType.Amphibious)
        {
            //Prioritize driver slot for carts
            exitPoints.InsertRange(0, _slots);
        }

        exitPoints.Add(transform); //Always include deployable position in case all other access points are unoccupiable

        var dimension = Dimensions.CurrentDimensionId;
        var deployableElevation = TerrainChunks.PlayerSurfaceElevationInt(LargeHexTile.FromPosition(transform.position, dimension));
        var maxElevation = ParametersDesc.Values.DeployableDisembarkMaxElevation;
        var accessTiles = exitPoints.Select(a => FloatHexTile.FromPosition(a.position, dimension))
            .Where(coord =>
            {
                (var small, var large) = coord.ParentSmallAndLargeTiles();
                return !FootprintTileState.IsHitbox(small) &&  // Remove occupied tiles from exit points
                    Mathf.Abs(TerrainChunks.PlayerSurfaceElevationInt(large) - deployableElevation) < maxElevation; //Don't disembark over cliffs
            })
            .ToList();

        if (deployableDesc.MovementType == MovementType.Water)
        {
            // Sort ground points first to exit
            int i = 0;
            for (int j = 0; j < accessTiles.Count; j++)
            {
                if (TerrainChunks.TryGetIsCellSubmerged(accessTiles[i].ParentLargeTile, out var submerged))
                {
                    if (submerged)
                    {
                        // Push at the end of the list, next point will now occupy i so we won't increment
                        var t = accessTiles[i];
                        accessTiles.RemoveAt(i);
                        accessTiles.Add(t);
                    }
                    else
                    {
                        // Process next point
                        i++;
                    }
                }
            }
        }

        return accessTiles;
    }

    public Renderer[] GetRenderers()
    {
        return _renderers;
    }

    #region Tooltip

    private void OnEnable()
    {
        StartCoroutine(OnEnable_Delayed());
    }

    private IEnumerator OnEnable_Delayed()
    {
        //Wait until state (or rather entity id) is assigned 
        while (State == null)
        {
            yield return null;
            if (this == null || !enabled)
            {
                yield break;
            }
        }

        SpawnTooltip();
    }

    private void SpawnTooltip()
    {
        var state = State;
        var desc = DeployableDesc.Get(state.DeployableDescriptionId);
        //Ignore deployables that aren't yours and that you can't interact with
        if (state.OwnerId == Player.LocalEntityId ||
            desc.DeployableType == DeployableType.Stall ||
            desc.DeployableType == DeployableType.SiegeEngine)
        {
            WorldSpaceTooltipManager.OnTooltipProviderSpawned(this);
            WorldSpaceTooltip_WasTooltipSpawned = true;
        }
    }

    private void OnDisable()
    {
        if (WorldSpaceTooltip_WasTooltipSpawned)
        {
            WorldSpaceTooltipManager.OnTooltipProviderDestroyed(this);
            WorldSpaceTooltip_WasTooltipSpawned = false;
        }
    }

    private bool WorldSpaceTooltip_WasTooltipSpawned;
    public int WorldSpaceTooltip_Priority => 0;

    public Vector3 WorldSpaceTooltip_Position => transform.position;

    public bool WorldSpaceTooltip_CanBeGrouped => false;
    public bool WorldSpaceTooltip_IsYourObject => State?.OwnerId == Player.LocalEntityId;

    public string WorldSpaceTooltip_GetText()
    {
        return State.CensoredNickname;
    }

    #endregion
}