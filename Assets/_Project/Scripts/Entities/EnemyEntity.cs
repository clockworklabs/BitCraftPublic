using UnityEngine;
using System.Collections;
using Random = System.Random;
using System;
using BitCraft.Spacetime;
using BitCraft;
using System.Collections.Generic;
using UnityEditor;
using System.Linq;
using SpacetimeDB;
using BitCraft.VFX;
using Sirenix.OdinInspector;

public class EnemyEntity : MonoBehaviour, IOutline, IMobileEntityOwner, IEntity, IAttackableEntity, IBuffAttachmentPoints
{
    [SerializeField]
    private Animator _animator;

    [SerializeField]
    private GameObject TargetMarker;

    [SerializeField]
    private GameObject AggressiveMarker;

    [SerializeField]
    private Collider _attackModeCollider;

    [SerializeField]
    private int _idleRandomAnims = 0;

    [SerializeField]
    private int _awareRandomAnims = 0;

    [SerializeField]
    private float _minRandomAnimDelay = 1f;
    [SerializeField]
    private float _maxRandomAnimDelay = 15f;

    private string _nextRandomAnimTrigger;
    private float _nextRandomAnimTimestamp = 0f;

    public bool OutlineRendersThroughGeometry => true;

    private bool IsMoving => _mobileEntityBehavior.FloatCoordinates != _mobileEntityBehavior.LocalFloatCoordinates;

    public FloatHexTile LocalFloatCoordinates => _mobileEntityBehavior.LocalFloatCoordinates;

    [field: SerializeField]
    public Transform TargetTransform { get; private set; }

    [field: SerializeField]
    public Transform RangedAttackOrigin { get; private set; }

    [SerializeField, FoldoutGroup("Transforms")]
    private Transform overheadTransform;
    [SerializeField, FoldoutGroup("Transforms")]
    private Transform headTransform;
    [SerializeField, FoldoutGroup("Transforms")]
    private Transform chestTransform;
    [SerializeField, FoldoutGroup("Transforms")]
    private Transform mainHandTransform;
    [SerializeField, FoldoutGroup("Transforms")]
    private Transform offHandTransform;
    [SerializeField, FoldoutGroup("Transforms")]
    private Transform[] footTransforms;

    private ulong _entityId;

    public ulong EntityId => _entityId;
    public SmallHexTile SmallHexTileCoordinates => _mobileEntityBehavior.SmallHexTileCoordinates;

    private Coroutine _meleeAttackAction;

    private Coroutine _moveAction;

    private HexDirection _facingHexDirection;

    public EnemyState State => EnemyState.Get(_entityId);

    public event Action<ulong> EnemyInitialized; // int: state id

    public Vector3 FacingDirection => _facingHexDirection.Forward();

    private MobileEntityBehavior _mobileEntityBehavior;
    private static readonly int HitHash = Animator.StringToHash("Hit");

    private HeadTracker _headTracker;

    private VisibleEntityManager vem;

    private Renderer[] _renderers;

    private Dictionary<VfxAttachmentPoint, Transform[]> _attachmentPoints;

    // IAttackable
    public int ToolbarIndex => State.Description.Huntable ? 0 : 1;
    public float CombatRadius => State.Description.Radius;
    public EntityType EntityType => EntityType.Enemy;
    public int Tier => State.Description.Tier;
    public bool Huntable => State.Description.Huntable;



    public void SetTargetedMarker(bool active)
    {
        Targeted = active;
        UpdateTargetMarker();
    }

    public void SetAggressiveMarker(bool active)
    {

    }

    public ulong Target => TargetState.Get(EntityId)?.TargetEntityId ?? 0;

    private void UpdateTargetMarker()
    {
        TargetMarker.SetActive(Targeted && !AwareOfLocalPlayer);
        AggressiveMarker.SetActive(Targeted && AwareOfLocalPlayer);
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

    public LargeHexTile CurrentTerrainCell => GameState.CoordinatesFloat(_entityId).ParentLargeTile;

    public LargeHexTile PhysicalTerrainCell => LargeHexTile.FromPosition(transform.position, _mobileEntityBehavior.FloatCoordinates.Dimension);

    private bool Aware;
    private bool AwareOfLocalPlayer;
    private bool InCombat;
    private bool Targeted;

    public void Init(ulong entityId)
    {
        if (_animator == null)
        {
            _animator = null; //Don't ask
        }

        vem = MainSceneController.Shared.VisibleEntityManager;
        _entityId = entityId;
        var idx = new Random().Next(0, 4);
        FacingHexDirection = HexDirectionExtensions.All[idx];
        _renderers = GetComponentsInChildren<Renderer>(true);

        SpacetimeService.conn.Db.HealthState.OnUpdate += HealthState_OnUpdate;

        if (HealthState.GetHealth(_entityId) <= 0)
        {
            _animator?.Play("Dead", 0, 1);
        }

        EnemyInitialized?.Invoke(_entityId);
        Render();

        _mobileEntityBehavior = GetComponent<MobileEntityBehavior>();
        _mobileEntityBehavior.Init(this, _entityId, false, State.Description.MinSpeed, false, State.Description.PathfindingId);

        SpacetimeService.conn.Db.TargetState.OnInsert += TargetState_OnInsert;
        SpacetimeService.conn.Db.TargetState.OnUpdate += TargetState_OnUpdate;
        SpacetimeService.conn.Db.TargetState.OnDelete += TargetState_OnDelete;
        SpacetimeService.conn.Db.ThreatState.OnInsert += ThreatState_OnInsert;
        SpacetimeService.conn.Db.ThreatState.OnDelete += ThreatState_OnDelete;

        _headTracker = GetComponentInChildren<HeadTracker>();

        RefreshAttachmentPoints();
    }

    void SetupNextRandomAnim(float offset = 0f)
    {
        _nextRandomAnimTimestamp = 0;

        if (InCombat)
        {
            return;
        }

        if (Aware)
        {
            if (_awareRandomAnims > 0)
            {
                _nextRandomAnimTimestamp = Time.realtimeSinceStartup + UnityEngine.Random.Range(_minRandomAnimDelay, _maxRandomAnimDelay) + offset;
                _nextRandomAnimTrigger = $"Idle{1 + UnityEngine.Random.Range(0, _awareRandomAnims)}";
            }
            return;
        }

        if (_idleRandomAnims > 0)
        {
            _nextRandomAnimTimestamp = Time.realtimeSinceStartup + UnityEngine.Random.Range(_minRandomAnimDelay, _maxRandomAnimDelay) + offset;
            _nextRandomAnimTrigger = $"Idle{1 + UnityEngine.Random.Range(0, _idleRandomAnims)}";
        }
    }

    private void ThreatState_OnDelete(EventContext dbEvent, ThreatState deletedValue)
    {
        if (deletedValue.OwnerEntityId == _entityId && SpacetimeService.conn.Db.ThreatState.OwnerEntityId.Filter(_entityId).FirstOrDefault() == null)
        {
            InCombat = false;
            _animator?.SetBool("Combat", InCombat);
            SetupNextRandomAnim();
        }
    }

    private void ThreatState_OnInsert(EventContext dbEvent, ThreatState insertedValue)
    {
        if (insertedValue.OwnerEntityId == _entityId)
        {
            InCombat = true;
            _animator?.SetBool("Combat", InCombat);
            SetupNextRandomAnim();
        }
    }

    private void TargetState_OnDelete(EventContext dbEvent, TargetState deletedValue)
    {
        if (deletedValue.EntityId == _entityId)
        {
            Aware = false;
            AwareOfLocalPlayer = false;

            _animator?.SetBool("Aware", Aware);

            _headTracker?.SetTarget(0);
            SetupNextRandomAnim();
            UpdateTargetMarker();
        }
    }

    private void TargetState_OnInsert(EventContext dbEvent, TargetState insertedValue)
    {
        if (insertedValue.EntityId == _entityId)
        {
            Aware = true;
            AwareOfLocalPlayer = insertedValue.TargetEntityId == Player.LocalEntityId;

            _animator?.SetBool("Aware", Aware);
            _headTracker?.SetTarget(insertedValue.TargetEntityId);

            SetupNextRandomAnim();
            UpdateTargetMarker();
        }
    }

    private void TargetState_OnUpdate(EventContext dbEvent, TargetState oldValue, TargetState newValue)
    {
        if (newValue.EntityId == _entityId)
        {
            if (oldValue.TargetEntityId == Player.LocalEntityId)
            {
                AwareOfLocalPlayer = false;
                UpdateTargetMarker();
            }
            else if (newValue.TargetEntityId == Player.LocalEntityId)
            {
                AwareOfLocalPlayer = true;
                UpdateTargetMarker();
            }

            _headTracker?.SetTarget(newValue.TargetEntityId);
        }
    }


    public void InitMovement(Reducer reducer)
    {
        InterpolateMove(reducer);
    }

    private bool HasThreatState => SpacetimeService.conn.Db.ThreatState.OwnerEntityId.Filter(_entityId).Any();

    private void OnDestroy()
    {
        SpacetimeService.conn.Db.HealthState.OnUpdate -= HealthState_OnUpdate;
        SpacetimeService.conn.Db.TargetState.OnInsert -= TargetState_OnInsert;
        SpacetimeService.conn.Db.TargetState.OnUpdate -= TargetState_OnUpdate;
        SpacetimeService.conn.Db.TargetState.OnDelete -= TargetState_OnDelete;
        SpacetimeService.conn.Db.ThreatState.OnInsert -= ThreatState_OnInsert;
        SpacetimeService.conn.Db.ThreatState.OnDelete -= ThreatState_OnDelete;
    }

    private void HealthState_OnUpdate(EventContext dbEvent, HealthState oldvalue, HealthState newvalue)
    {
        if (newvalue.EntityId != EntityId)
        {
            return;
        }

        if (newvalue.Health > 0 && newvalue.Health < oldvalue.Health)
        {
            TriggerHit();
        }
    }

    public Renderer[] GetRenderers()
    {
        return _renderers;
    }

    public void Render()
    {
        transform.position = TerrainChunks.Position(GameState.CoordinatesFloat(_entityId), false);
    }

    public void InterruptMove(bool render = false)
    {
        _mobileEntityBehavior.StopMoveNoCheck(LocalFloatCoordinates);

        if (render)
        {
            Render();
        }
    }

    public void InterruptMeleeAttack(bool render = true)
    {
        if (_meleeAttackAction != null)
        {
            StopCoroutine(_meleeAttackAction);
            _meleeAttackAction = null;
        }

        if (render)
        {
            Render();
        }
    }

    public void AnimateMeleeAttack(ulong targetEntityId, int actionId)
    {
        if (_meleeAttackAction != null)
        {
            StopCoroutine(_meleeAttackAction);
            _meleeAttackAction = null;
        }

        _meleeAttackAction = StartCoroutine(AnimateMeleeAttackCoroutine(actionId));
    }

    private IEnumerator AnimateMeleeAttackCoroutine(int actionId)
    {
        var action = SpacetimeService.conn.Db.CombatActionDesc.Id.Find(actionId);
        // Play melee animation
        _animator?.CrossFade(action.NpcAnimationName, 0.25f);

        var t = 0f;
        // DAB Note TODO => Animate proper action and find which action has been used
        var end = action.GlobalCooldown;

        while (t < end)
        {
            t += Time.deltaTime;
            if (vem.GetEntityPosition(Target, out var targetPosition))
            {
                // Instantly face the target to avoid multiple coroutines fighting each other
                var delta = targetPosition - transform.position;
                delta.y = 0f;
                transform.forward = Vector3.RotateTowards(transform.forward, delta, 3f * Time.deltaTime, 0.0f);
            }
            yield return null;
        }
        _meleeAttackAction = null;
    }

    public void BecomeCorpse()
    {
        InterruptMeleeAttack(false);
        InterruptMove(false);

        _animator?.CrossFade("Dead", 0.08f);
        StartCoroutine(DelayedDeathVFX());
    }

    IEnumerator DelayedDeathVFX()
    {
        yield return new WaitForSeconds(2.75f);
        VfxEvents.RaiseEnemyKilled(EntityId);
        yield return new WaitForSeconds(0.25f);
        gameObject.SetActive(false);
    }


    public void OnDelete()
    {
        InterruptMeleeAttack(false);
        InterruptMove(false);
    }

    public void TriggerHit()
    {
        _animator?.SetTrigger(HitHash);
    }

    public void EnableAttackModeCollider(bool enabled)
    {
        if (_attackModeCollider != null)
        {
            _attackModeCollider.enabled = enabled;
        }
    }

    public void RefreshAttachmentPoints()
    {
        _attachmentPoints = new Dictionary<VfxAttachmentPoint, Transform[]>
        {
            { VfxAttachmentPoint.Origin, new[] { transform } },
            { VfxAttachmentPoint.Overhead, new[] { overheadTransform } },
            { VfxAttachmentPoint.Head, new []{headTransform} },
            { VfxAttachmentPoint.Chest, new []{chestTransform} },
            { VfxAttachmentPoint.MainHand, new []{mainHandTransform} },
            { VfxAttachmentPoint.OffHand, new []{offHandTransform} },
            { VfxAttachmentPoint.BothHands, new []{mainHandTransform, offHandTransform} },
            { VfxAttachmentPoint.Feet, footTransforms }
        };
    }

    Transform[] IBuffAttachmentPoints.GetAttachmentPoints(VfxAttachmentPoint attachmentPoint)
    {
        if (_attachmentPoints != null && _attachmentPoints.TryGetValue(attachmentPoint, out var result))
        {
            return result;
        }

        Debug.LogError($"Enemy entity {transform.GetFullScenePath()} couldn't find buff attachment points for {attachmentPoint}.");
        return new[] { transform };
    }

    void Update()
    {
        if (!IsMoving && !InCombat && _meleeAttackAction == null)
        {
            if (Aware)
            {
                if (vem.GetEntityPosition(Target, out var position))
                {
                    var direction = position - transform.position;
                    direction.y = 0f;
                    // turn towards the target
                    if (transform.forward != direction)
                    {
                        transform.forward = Vector3.RotateTowards(transform.forward, direction, 5f * Time.deltaTime, 0.0f);
                    }
                }
            }
            if (_nextRandomAnimTimestamp == 0f)
            {
                SetupNextRandomAnim();
            }
            else
            {
                if (Time.realtimeSinceStartup > _nextRandomAnimTimestamp)
                {
                    _animator?.SetTrigger(_nextRandomAnimTrigger);
                    SetupNextRandomAnim(30f);
                }
            }
        }
        else
        {
            _nextRandomAnimTimestamp = 0;
        }
    }

    #region IMobileEntity

    public void CancelMove(ReducerEventContext ev) => _mobileEntityBehavior?.CancelMove(ev);

    public void InterpolateMove(ReducerEventContext ev, FloatHexTile origin, FloatHexTile destination)
    {
        _mobileEntityBehavior?.InterpolateMove(ev.Event.Reducer, _mobileEntityBehavior.LocalFloatCoordinates, destination);
    }

    public void InterpolateMove(Reducer reducer)
    {
        var request = GetRequestFromReducer(reducer);
        _mobileEntityBehavior?.InterpolateMove(reducer, _mobileEntityBehavior.LocalFloatCoordinates, request.Destination);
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
            Reducer.EnemyMove req => req.Request.Destination,
            Reducer.EnemyMoveBatch req => req.Requests.Where(r => r.EntityId == EntityId).First().Destination,
            _ => default,
        };

        _mobileEntityBehavior.DefaultMove(origin, endTile, false, !HasThreatState);
    }


    public void SetJumpUpTrigger() { _animator?.SetTrigger("JumpUp"); }
    public void SetJumpDownTrigger() { _animator?.SetTrigger("JumpDown"); }

    public Reducer BuildMoveReducer(WorldPathFinder.MoveType moveType, OffsetCoordinatesFloat origin, OffsetCoordinatesFloat destination, float duration)
    {
        var reducer = new Reducer.EnemyMove
        {
            Request = new EnemyMoveRequest()
            {
                Destination = destination,
                Origin = origin,
                Duration = duration,
            }
        };
        return reducer;
    }

    public void SendMoveRequest(FloatHexTile startTile, FloatHexTile endTile, WorldPathFinder.MoveType moveType, bool isEnd, float duration)
    {
        Debug.LogError("Enemies should be handled by the server, at least for now.");
    }

    public void OnCancelMove()
    {
        InterruptMove();
    }

    public (FloatHexTile, FloatHexTile) GetPositionAndDestinationFromEvent(Reducer reducer)
    {
        var request = GetRequestFromReducer(reducer);
        var startTile = _mobileEntityBehavior.LocalFloatCoordinates;
        var endTile = request.Destination.Coordinates;
        return (startTile, endTile);
    }

    public float GetDurationFromEvent(Reducer reducer) => GetRequestFromReducer(reducer).Duration;

    private EnemyMoveRequest GetRequestFromReducer(Reducer reducer)
    {
        if (reducer is Reducer.EnemyMove r)
        {
            return r.Request;
        }
        else
        {
            return ((Reducer.EnemyMoveBatch)reducer).Requests.Where(r => r.EntityId == EntityId).First();
        }
    }

    #endregion
}