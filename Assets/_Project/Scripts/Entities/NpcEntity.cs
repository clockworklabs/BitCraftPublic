using System;
using UnityEngine;
using System.Collections;
using BitCraft.Spacetime;
using System.Collections.Generic;
using System.Linq;
using BitCraft;
using BitCraft.UI.Randy;
using UnityEngine.Serialization;

public class NpcEntity : MonoBehaviour, IEntity, IOutline
{
    [SerializeField]
    private Animator _animator;

    protected ulong _entityId;

    private Coroutine _moveAction;

    private HexDirection _facingHexDirection;

    private Renderer[] _renderers;

    protected bool _atDestination;
    protected static readonly int MovingHash = Animator.StringToHash("Moving");

    public NpcState State => NpcState.Get(_entityId);

    public Vector3 FacingDirection => _facingHexDirection.Forward();

    public HexDirection FacingHexDirection
    {
        get => _facingHexDirection;
        set
        {
            _facingHexDirection = value;
            transform.forward = FacingDirection;
        }
    }

    public LargeHexTile CurrentTerrainCell => FloatCoordinates.ParentLargeTile;

    public LargeHexTile PhysicalTerrainCell => LargeHexTile.FromPosition(transform.position, MobileEntityState.Get(_entityId).Location.Dimension);

    public SmallHexTile SmallHexTileCoordinates
    {
        get
        {
            return MobileEntityState.Get(_entityId).Location.ParentSmallTile;
        }
    }

    public FloatHexTile FloatCoordinates
    {
        get
        {
            return MobileEntityState.Get(_entityId).Location;
        }
    }

    public ulong EntityId => _entityId;

    public virtual void Init(NpcState state, ulong entityId)
    {
        _entityId = entityId;
        _atDestination = AtDestination();
        FacingHexDirection = (HexDirection)State.Direction;
        _renderers = GetComponentsInChildren<Renderer>(true);
        Render();

        SpacetimeService.conn.Db.NpcState.OnUpdate += OnNpcUpdated;
        SpacetimeService.conn.Db.NpcState.OnDelete += NpcState_OnDelete;
    }

    private void OnNpcUpdated(EventContext dbEvent, NpcState oldValue, NpcState newValue)
    {
        if (oldValue.EntityId == _entityId)
        {
            OnTeleportedAway(oldValue.BuildingEntityId);
            OnTeleportedInto(newValue.BuildingEntityId);
        }
    }

    private void NpcState_OnDelete(EventContext dbEvent, NpcState deletedValue)
    {
        if (deletedValue.EntityId == _entityId)
        {
            OnTeleportedAway(deletedValue.BuildingEntityId);
            Destroy(this.gameObject);
        }
    }

    public virtual void ShowDialog()
    {
    }

    public void Render()
    {
        transform.position = TerrainChunks.Position(FloatCoordinates, true);
    }

    public void InterruptMove(bool render = false)
    {
        DoToAnimator(a => a.SetBool(MovingHash, false));

        if (_moveAction != null)
        {
            StopCoroutine(_moveAction);
            _moveAction = null;
        }

        if (render)
        {
            Render();
        }
    }

    protected virtual void DoToAnimator(Action<Animator> action)
    {
        if (_animator != null)
        {
            action.Invoke(_animator);
        }
    }

    private void OnDestroy()
    {
        SpacetimeService.conn.Db.NpcState.OnUpdate -= OnNpcUpdated;
        SpacetimeService.conn.Db.NpcState.OnDelete -= NpcState_OnDelete;
    }

    protected bool AtDestination()
    {
        if (State.BuildingEntityId > 0)
        {
            var currentBuildingEntityId = BuildingState.GetBuildingEntityId(SmallHexTileCoordinates);
            return currentBuildingEntityId == State.BuildingEntityId;
        }
        return false;
    }

    public virtual void OnMoved() { }

    void OnTeleportedAway(ulong buildingEntityId)
    {
        // Dismantle previous camp if leaving ruins
        var vem = MainSceneController.Shared.VisibleEntityManager;
        var ruins = vem.GetRuins(buildingEntityId);
        ruins?.LeaveCamp();

        if (TravelerEntity.PlayerTalkingToTravelerEntityId == _entityId)
        {
            DialogueContext.Cancel(_entityId);
        }
    }

    void OnTeleportedInto(ulong buildingEntityId)
    {
        var vem = MainSceneController.Shared.VisibleEntityManager;
        var ruins = vem.GetRuins(buildingEntityId);
        ruins?.SetCamp((NpcType)State.NpcType, true);
    }

    public Renderer[] GetRenderers()
    {
        return _renderers;
    }

    public bool OutlineRendersThroughGeometry => false;
}