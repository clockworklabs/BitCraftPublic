using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft;
using BitCraft.UI.Randy;
using System.Collections;
using SpacetimeDB;
using BitCraft.VFX;
using BitCraft.GameSystems.AssetManagement;
using RishUI.MemoryManagement;
using Sappy;
using TMPro;

public class Player : MonoBehaviour, IOutline, IEquatable<Player>, IActionCooldown, IMobileEntityOwner, IEntity, IAttackableEntity, IBuffAttachmentPoints
{
    [SerializeField]
    private EquipmentRendering _equipmentRendering;
    public EquipmentRendering EquipmentRendering => _equipmentRendering;

    [field: SerializeField]
    public CharacterTransforms CharacterTransforms { get; private set; }

    [SerializeField]
    private PlayerAnimator _animator;
    public PlayerAnimator Animator => _animator;
    public PlayerIKManager IKManager { get; private set; }
    public float AnimationDeltaTime => _animator.DeltaTime;

    private FloatHexTile _destinationAtLastMoveRequest = new FloatHexTile(0, 0, 0);

    private const float SEND_MOVE_THROTTLING_DISTANCE = 0; //The way it's currently implemented if it's not 0 we can lose path segments and cause state errors
    public const int MIN_SWIM_DEPTH = 5;
    public bool OutlineRendersThroughGeometry => true;

    public bool IsCrafting { get; private set; }

    private Renderer[] _renderers;

    private bool _enableToolOverride;
    private bool _enableWeaponOverride;
    private PlayerActionLayer _toolOverrideLayer;
    private PlayerActionLayer _weaponOverrideLayer;
    private ToolDesc _toolOverride;
    private WeaponDesc _weaponOverride;
    private bool _huntingWeaponOverride;
    private int _toolMeshIndex;
    private PetEntity activePet;

    private List<ToolRequirement> _cachedToolRequirements;

    public delegate void ItemExtractedDelegate(string itemName, int amount);
    public static event ItemExtractedDelegate OnItemExtracted;


    public void RefreshWeaponOverride()
    {
        if (_enableWeaponOverride)
        {
            EnableWeaponOverride(true, _weaponOverrideLayer, _huntingWeaponOverride);
        }
    }

    private void ClearWeaponOverride()
    {
        if (!_enableWeaponOverride && _weaponOverride == null)
        {
            return;
        }

        _enableWeaponOverride = false;
        _weaponOverride = null;
        EquipmentRendering.SetWeaponOverride(false, null, EntityId);
    }

    private void ClearToolOverride()
    {
        if (!_enableToolOverride && _toolOverride == null)
        {
            return;
        }

        _enableToolOverride = false;
        _toolOverride = null;
        _toolMeshIndex = 0;
        EquipmentRendering.SetToolOverride(false, null, EntityId, 0);
    }

    public void EnableWeaponOverride(bool enabled, PlayerActionLayer toolLayer, bool huntingWeapon = false)
    {
        if (MobileEntityState.Get(EntityId) == null)
        {
            // Player is being deleted right now
            return;
        }

        if (enabled)
        {
            ClearToolOverride();
        }

        WeaponDesc weapon = null;

        if (enabled)
        {
            _weaponOverrideLayer = toolLayer;
            _huntingWeaponOverride = huntingWeapon;
            weapon = _huntingWeaponOverride ? WeaponUtil.GetHuntingWeapon(State) : WeaponUtil.GetWeapon(State);
        }

        if (_enableWeaponOverride != enabled || _weaponOverride != weapon)
        {
            _enableWeaponOverride = enabled;
            _weaponOverride = weapon;
            EquipmentRendering.SetWeaponOverride(_enableWeaponOverride, _weaponOverride, EntityId);
        }
    }

    public void RefreshToolOverride()
    {
        if (_toolOverride != null && _enableToolOverride)
        {
            EnableToolOverride(_cachedToolRequirements, _toolMeshIndex, _toolOverrideLayer);
        }
    }

    private IEnumerator WaitUntilAnimEnd(Action onComplete)
    {
        var animatorStateInfo = Animator.Animator.GetCurrentAnimatorStateInfo(0);
        var lastNormalizedTime = animatorStateInfo.normalizedTime;
        while (true)
        {
            yield return null;
            var newStateInfo = Animator.Animator.GetCurrentAnimatorStateInfo(0);
            if (newStateInfo.fullPathHash != animatorStateInfo.fullPathHash)
            {
                break;
            }
            var newNormalizedTime = animatorStateInfo.normalizedTime;
            if (newNormalizedTime <= lastNormalizedTime)
            {
                break;
            }
            newNormalizedTime = lastNormalizedTime;
        }
        onComplete.Invoke();
    }


    public void EnableToolOverride(List<ToolRequirement> toolRequirements, int toolMeshIndex, PlayerActionLayer toolLayer)
    {
        if (MobileEntityState.Get(EntityId) == null)
        {
            // Player is being deleted right now
            return;
        }

        if (_enableWeaponOverride || _weaponOverride != null)
        {
            ClearWeaponOverride();
        }

        var tool = RecipeUtils.GetToolOverride(toolRequirements, this);
        _cachedToolRequirements = toolRequirements;
        EnableToolOverride(true, toolLayer, tool, toolMeshIndex);
    }

    public void EnableToolOverride(bool enabled, PlayerActionLayer toolLayer, ToolDesc value = null, int toolMeshIndex = 0)
    {
        if (MobileEntityState.Get(EntityId) == null)
        {
            // Player is being deleted right now
            return;
        }

        if (!enabled && toolLayer != _toolOverrideLayer)
        {
            // We are only allowed to disable a tool that's on the correct layer.
            // Prevents situations like an Eat ending from disabling the gathering tool in hand.
            return;
        }

        if (enabled && (_enableWeaponOverride || _weaponOverride != null))
        {
            ClearWeaponOverride();
        }

        if (enabled)
        {
            _toolOverrideLayer = toolLayer;
        }

        if (_enableToolOverride == enabled && _toolOverride == value && _toolMeshIndex == toolMeshIndex)
        {
            return;
        }

        _enableToolOverride = enabled;
        _toolOverride = value;
        _toolMeshIndex = toolMeshIndex;
        EquipmentRendering.SetToolOverride(_enableToolOverride, _toolOverride, EntityId, toolMeshIndex);
    }

    [SerializeField]
    private bool _isLocalPlayer;
    public bool IsLocalPlayer => _isLocalPlayer;

    public static Player Local { get; private set; }

    public bool InCombat => SpacetimeService.conn?.Db.ThreatState.OwnerEntityId.Filter(EntityId).Any() == true;

    private long _localGlobalTimestamp;
    private long _localGlobalEndTimestamp;

    private Dictionary<ulong, long> _localActionTimestamp;
    private Dictionary<ulong, long> _nextActionTimestamp;

    public int ___id;

    public static ulong LocalEntityId => GameInitializer.LocalEntityId;
    public ulong EntityId { get; set; }

    private SapStem PlayerMovedStem { get; } = new();
    public SapTargets PlayerMoved => PlayerMovedStem.Targets;
    public event Action PlayerInitialized;
    public static event Action<Player, bool> VisibilityChanged;

    public delegate void DeployableChangedDelegate(Player player, DeployableEntity deployable);
    public event DeployableChangedDelegate OnDeployableChanged;
    public delegate void PlayerLargeTileChangedDelegate(Player player, LargeHexTile prevTile, LargeHexTile newTile);
    public event PlayerLargeTileChangedDelegate OnPlayerLargeTileChanged;
    public delegate void PlayerLocalPositionChangedDelegate(Player player, Vector3 prevPos, Vector3 newPos);
    public event PlayerLocalPositionChangedDelegate OnPlayerLocalXZPositionChanged;

    private bool _isRpWalking;
    public bool IsRpWalking
    {
        get => _isRpWalking;
        set
        {
            if (_isRpWalking == value)
            {
                return;
            }
            _isRpWalking = value;
            UpdateSpeed();
            IsRpWalkingChanged?.Invoke();
        }
    }

    private bool _isSwimming;
    public bool IsSwimming
    {
        get => _isSwimming;
        private set
        {
            if (value != _isSwimming)
            {
                _isSwimming = value;
                UpdateSpeed();
            }
        }
    }

    public bool IsMoving
    {
        get => _mobileEntityBehavior?.IsMoving ?? false;
    }
    public bool WasLastMoveCanceled => _mobileEntityBehavior?.WasLastMoveCanceled ?? false;

    public bool ShouldContinueMoveAnimation => _mobileEntityBehavior.HasMoreMoveSegments;

    public event Action IsRpWalkingChanged;

    public PlayerState State => PlayerState.Get(EntityId);
    public ulong EmpireEntityId => BitCraft.Global.EmpirePlayerDataState.Get(EntityId)?.EmpireEntityId ?? 0;

    public ActiveBuffState ActiveBuffState => ActiveBuffState.Get(EntityId);

    public BuildingState CurrentBuilding => BuildingState.GetBuildingState(SmallHexTileCoordinates);

    [Obsolete("Use FloatCoordinates or SmallHexTileCoordinates instead", false)]
    public HexCoordinates Coordinates => SmallHexTileCoordinates.Coordinates;

    public FloatHexTile FloatCoordinates => _mobileEntityBehavior != null ? _mobileEntityBehavior.FloatCoordinates : default;
    public SmallHexTile SmallHexTileCoordinates => _mobileEntityBehavior != null ? _mobileEntityBehavior.SmallHexTileCoordinates : default;
    public LargeHexTile LargeHexTileCoordinates => FloatCoordinates.ParentLargeTile;
    public FloatHexTile LocalFloatCoordinates => _mobileEntityBehavior != null ? _mobileEntityBehavior.LocalFloatCoordinates : default;

    public int RegionIndex => SmallHexTileCoordinates.Region.ToRegionIndex();

    // IAttackable
    public int ToolbarIndex => 1;
    public float CombatRadius => 0.5f;
    public EntityType EntityType => EntityType.Player;
    public int Tier => 0;
    public bool Huntable => false;

    [SerializeField]
    private GameObject TargetMarker;

    [SerializeField]
    private GameObject AggressiveMarker;



    public uint Dimension => FloatCoordinates.Coordinates.Dimension;

    private Vector3 PrevPosition;
    private LargeHexTile PrevTile;

    public PlayerActionState BaseActionState => PlayerActionState.GetBaseLayer(EntityId);
    public PlayerActionState UpperBodyActionState => PlayerActionState.GetUpperBodyLayer(EntityId);
    public PlayerActionState GetActionState(PlayerActionLayer layer) =>
        PlayerActionState.GetLayer(EntityId, layer);

    public float Stamina => SpacetimeService.conn.Db.StaminaState.EntityId.Find(EntityId).Stamina;

    public const int MainInventoryIndex = 0;
    public InventoryState Inventory => InventoryState.GetByOwner(EntityId, MainInventoryIndex);
    public const int ToolbeltInventoryIndex = 1;
    public InventoryState Toolbelt => InventoryState.GetByOwner(EntityId, ToolbeltInventoryIndex);
    public const int WalletInventoryIndex = 2;
    public InventoryState Wallet => InventoryState.GetByOwner(EntityId, WalletInventoryIndex);

    public VaultState Vault => VaultState.Get(EntityId);

    public ExperienceState Experience => ExperienceState.Get(EntityId);

    public ExplorationChunksStateV2 ExplorationState => ExplorationChunksStateV2.Get(EntityId);
    public IEnumerable<ChunkCoordinates> ExploredChunks => ExplorationState.ExploredChunks;
    public PlayerCachedExplorationMap CachedExplorationMap { get; private set; } //Currently only set for local player

    public MobileEntityBehavior _mobileEntityBehavior { get; private set; }

    public DeployableEntity Deployable
    {
        get
        {
            if (State == null)
            {
                return null;
            }
            if (MountingState.TryGet(EntityId, out var mountingState))
            {
                var deployableEntityId = mountingState.DeployableEntityId;
                var vem = MainSceneController.Shared.VisibleEntityManager;
                if (vem.Deployables.TryGetValue(deployableEntityId, out var deployable))
                {
                    return deployable;
                }
            }
            return null;
        }
    }

    public bool IsPassenger
    {
        get
        {
            if (MountingState.TryGet(State.EntityId, out var mountingState))
            {
                return mountingState.DeployableSlot != 0;
            }
            return false;
        }
    }

    private bool _targetingDeployable = false;

    public float DefaultSpeed => MovementSpeed.GetSpeedForSurfaceType(ParametersDesc.Values.DefaultSpeed, LargeHexTileCoordinates, true) * CharacterStatsState.Stat(EntityId, CharacterStatType.MovementMultiplier);

    public float Speed { get; private set; }

    public float SwimSpeed => MovementSpeed.GetSpeedForSurfaceType(ParametersDesc.Values.DefaultSpeed, LargeHexTileCoordinates, true);
    public static bool IsLocal(ulong entityId) => Local?.EntityId == entityId;
    public bool IsInvisible => HasActiveInvisibilityCloak(Vault);


    protected void Awake()
    {
        IKManager = GetComponentInChildren<PlayerIKManager>();
        if (_isLocalPlayer)
        {
            if (Local != null)
            {
                GameObject.Destroy(Local);
            }
            Local = this;
        }
        compassLocalPosition = prospectingCompassAnchor.localPosition;
    }

    public void SetAggressiveMarker(bool active)
    {
        AggressiveMarker.SetActive(active);
    }

    public void SetTargetedMarker(bool active)
    {
        //Only show aggressive markers for players
        //TargetMarker.SetActive(active);
    }

    public void InitMobileEntity()
    {
        if (_mobileEntityBehavior == null)
        {
            _mobileEntityBehavior = GetComponent<MobileEntityBehavior>();
            _mobileEntityBehavior.Init(this, EntityId, _isLocalPlayer, 0f, false);
        }
        UpdateSpeed(); // Update speed based on swim state
    }

    public void InitMovement()
    {
        if (!IsLocalPlayer && MobileEntityState.TryGet(EntityId, out var state) && state.Location != state.Destination)
        {
            var reducer = new Reducer.PlayerMove
            {
                Request = new PlayerMoveRequest()
                {
                    IsRpWalk = IsRpWalking,
                    Destination = new OffsetCoordinatesFloat()
                    {
                        X = state.DestinationX,
                        Z = state.DestinationZ,
                        Dimension = state.Destination.Dimension,
                    },
                    Origin = new OffsetCoordinatesFloat()
                    {
                        X = state.LocationX,
                        Z = state.LocationZ,
                        Dimension = state.Location.Dimension,
                    },
                    Duration = 0.5f
                }
            };
            InterpolateMove(reducer, state.Location, state.Destination);
        }
    }


    public void AnimateEvent(Reducer reducer, FloatHexTile origin, float duration)
    {
        _animator.AnimateEvent(reducer, duration);
    }

    public void CancelAllAnimations()
    {
        _animator.CancelAll();
    }

    public void CancelAnimationOnLayer(PlayerActionLayer layer)
    {
        _animator.CancelLayer(layer);
    }

    public void CancelAnimation(ReducerEventContext ev)
    {
        _animator.CancelRequest(ev);
    }

    public void CancelAnimation(Reducer reducer)
    {
        _animator.CancelRequest(reducer);
    }

    public void CancelAllProgressBars()
    {
        _animator.CancelProgressBar(PlayerActionLayer.Base);
        _animator.CancelProgressBar(PlayerActionLayer.UpperBody);
    }

    public void Init()
    {
        if (IsLocalPlayer)
        {
            CachedExplorationMap = new PlayerCachedExplorationMap(EntityId);
        }

        _renderers = GetComponentsInChildren<Renderer>(true);
        _equipmentRendering.Init();
        CraftHandlerHelper.OnLocalPlayerCraftStateChange += OnCraftStateChange;
        SpacetimeService.conn.Db.ExperienceState.OnUpdate += ExperienceTable_OnUpdate;
        SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;
        SpacetimeService.conn.Db.CombatState.OnUpdate += OnCombatUpdated;
        SpacetimeService.conn.Db.PlayerActionState.OnUpdate += OnPlayerActionStateUpdated;
        SpacetimeService.conn.Db.OnDurabilityZeroTimer.OnInsert += OnDurabilityZeroTimer_OnInsert;
        SpacetimeService.conn.Db.MountingState.OnDelete += MountingState_OnDelete;
        SpacetimeService.conn.Db.AbilityState.OnUpdate += AbilityState_OnUpdate;
        SpacetimeService.conn.Db.AbilityState.OnInsert += AbilityState_OnInsert;
        SpacetimeService.conn.Db.AbilityState.OnDelete += AbilityState_OnDelete;

        if (IsLocal(EntityId))
        {
            SpacetimeService.conn.Db.CharacterStatsState.OnUpdate += OnStatsUpdated;
            SpacetimeService.conn.Db.HealthState.OnUpdate += HealthState_OnUpdate;
            HealthState_OnUpdate(null, null, SpacetimeService.conn.Db.HealthState.EntityId.Find(EntityId));
            SpacetimeService.conn.Db.DuelState.OnInsert += DuelState_OnInsert;
            SpacetimeService.conn.Db.DuelState.OnDelete += DuelState_OnDelete;
        }
        SpacetimeService.conn.Db.ThreatState.OnDelete += ThreatState_OnDelete;
        SpacetimeService.conn.Db.EquipmentState.OnUpdate += EquipmentState_OnUpdate;
        SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate += EquipmentPresetState_OnUpdate;
        SpacetimeService.conn.Db.VaultState.OnUpdate += VaultState_OnUpdate;
        TerrainChunkState.ElevationChanged += TerrainChunk_ElevationChanged;
        SpacetimeService.conn.Db.ProspectingState.OnUpdate += ProspectingState_OnUpdate;
        SpacetimeService.conn.Db.ProspectingState.OnInsert += ProspectingState_OnInsert;
        SpacetimeService.conn.Db.ProspectingState.OnBeforeDelete += ProspectingState_OnBeforeDelete;
        SpacetimeService.conn.Db.ExposedBreadcrumbs.OnInsert += ExposedBreadcrumbs_OnInsert;
        SpacetimeService.conn.Db.ExposedBreadcrumbs.OnUpdate += ExposedBreadcrumbs_OnUpdate;
        RenderLevelCanvas();
        StartCoroutine(DelayedRenderEquipment());

        _localActionTimestamp = new Dictionary<ulong, long>();
        _nextActionTimestamp = new Dictionary<ulong, long>();
        PlayerInitialized?.Invoke();
        InitMobileEntity();

        if (Deployable != null)
        {
            // RefreshPosition() will fail to update the transform if a deployable is found for the player.
            // If this happens, we will set the player's position to what the State provides, then the deployable will update it.
            if (transform.position == Vector3.zero)
            {
                // This was handling some bug where a player would be created at 0,0,0 because it was in a deployable that spawned after
                // We don't want to offset the player's position if it's already been updated by the boat it boards
                var chunk = TerrainChunks.GetTerrainChunk(FloatCoordinates.ParentLargeTile);
                var index = chunk.GetIndex(FloatCoordinates.ParentLargeTile);
                var elevation = chunk.GetElevation(index);
                transform.position = FloatCoordinates.ToCenterPosition(elevation);
            }
        }
        else
        {
            RefreshPosition();
        }

        UpdateSwim();
        if (IsSwimming)
        {
            Animator.Animator.Play("Swim.Swim-Idle");
        }

        PrevPosition = transform.position;
        PrevTile = LargeHexTile.FromPosition(PrevPosition, Dimension);

        OnPlayerLocalXZPositionChanged?.Invoke(this, Vector3.zero, PrevPosition);
        InvokeLargeTileChanged(default, PrevTile);
        PlayerMovedStem.Send();

        GetComponentInChildren<PlayerTraversalAnimator>().Init();

        foreach (var ability in SpacetimeService.conn.Db.AbilityState.OwnerEntityId.Filter(EntityId))
        {
            // On init, use the slightly less accurate server values instead of the current login time. This way you don't have to wait 15 minutes to
            // do a 15 minutes cooldown action right after login
            _localActionTimestamp[ability.EntityId] = (long)ability.Cooldown.Timestamp;
            _nextActionTimestamp[ability.EntityId] = _localActionTimestamp[ability.EntityId] + (long)(ability.Cooldown.Cooldown * 1000);
        }

        var playerPet = SpacetimeService.conn.Db.VaultState.EntityId.Find(EntityId).Collectibles.FirstOrDefault(c => c.Activated && c.CollectibleDefinition.CollectibleType == CollectibleType.Pet);
        UpdatePet(playerPet);
    }

    private void MountingState_OnDelete(EventContext context, MountingState row)
    {
        if (row.EntityId != EntityId)
        {
            return;
        }
        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Deployables.TryGetValue(row.DeployableEntityId, out var deployable))
        {
            deployable.Disembark(this);
        }

        if (State != null)
        {
            RefreshPosition();
            CancelAllAnimations();
            UpdateSwim();
        }

        if (this.IsLocalPlayer)
        {
            LocalPlayerAction.BlockMovement = false;
            LocalPlayerAction.ClearPath();
        }
    }

    private void TerrainChunk_ElevationChanged(TerrainChunkState oldValue, TerrainChunkState newValue, EventContext dbEvent, LargeHexTile changedLargeHexTile)
    {
        if (changedLargeHexTile == LocalFloatCoordinates.ParentLargeTile)
        {
            UpdateSwim();
        }
    }

    private void DuelState_OnDelete(EventContext context, DuelState row)
    {
        if (IAttackableEntity.TryGet(row.GetOpponent(), out var attackable, true))
        {
            attackable.SetAggressiveMarker(false);
        }
        if (row.Victor.Value == LocalEntityId)
        {
            UIState.ShowBannerNotification("You won the duel", NotificationSeverity.Info);
        }
        else
        {
            UIState.ShowBannerNotification("You lost the duel", NotificationSeverity.Info);
        }
    }

    private void DuelState_OnInsert(EventContext context, DuelState row)
    {
        if (IAttackableEntity.TryGet(row.GetOpponent(), out var attackable))
        {
            attackable.SetAggressiveMarker(true);
            TargetManager.LocalTargetChange(0);
            TargetManager.ServerTargetChange(((Player)attackable).EntityId);
            UIState.ShowBannerNotification("Duel Start!", NotificationSeverity.Info);
        }
    }

    private void HealthState_OnUpdate(EventContext dbEvent, HealthState oldValue, HealthState newValue)
    {
        if (newValue.EntityId == EntityId)
        {
            if (newValue.Health <= 0f)
            {
                var respawnTime = newValue.DiedTimestamp + SpacetimeService.conn.Db.ParametersDesc.Version.Find(0).RespawnSeconds;
                var now = (int)(ServerTime.CurrentTime / 1000);
                StartCoroutine(WaitForRespawn(respawnTime > now ? respawnTime - now : 0));
            }
        }
    }

    private void ExposedBreadcrumbs_OnInsert(EventContext context, CrumbTrailExposedState row)
    {
        // The insert will be useful if you start a prospecting late to see if anyone is already ahead.
        UpdateProspectingFastTrack();
    }

    private void ExposedBreadcrumbs_OnUpdate(EventContext context, CrumbTrailExposedState oldRow, CrumbTrailExposedState newRow)
    {
        // If one of the other participants reached a node that's further than yours, the compass does not disappear.
        UpdateProspectingFastTrack();
    }

    private void UpdateProspectingFastTrack()
    {
        var prospecting = SpacetimeService.conn.Db.ProspectingState.EntityId.Find(Player.LocalEntityId);
        if (prospecting != null)
        {
            var exposedCrumbs = SpacetimeService.conn.Db.ExposedBreadcrumbs.Iter().FirstOrDefault();
            if (exposedCrumbs != null)
            {
                if (exposedCrumbs.ExposedLocations.Count > prospecting.OngoingStep ||
                    exposedCrumbs.ExposedLocations.Count == prospecting.TotalSteps)
                {
                    if (prospectingCoroutine != null)
                    {
                        StopCoroutine(prospectingCoroutine);
                    }
                    if (prospectingFastTrackCoroutine == null)
                    {
                        prospectingFastTrackCoroutine = StartCoroutine(FastTrackProspecting());
                    }
                }
            }
        }
    }

    private bool ShouldFastTrack(ProspectingState row)
    {
        var exposedProspecting = SpacetimeService.conn.Db.ExposedBreadcrumbs.Iter().FirstOrDefault();
        return exposedProspecting != null &&
                exposedProspecting.CrumbTrailEntityId == row.CrumbTrailEntityId &&
                row.OngoingStep >= 0 && row.OngoingStep < exposedProspecting.ExposedLocations.Count;
    }

    private void ProspectingState_OnInsert(EventContext context, ProspectingState row)
    {
        if (row.EntityId != EntityId)
        {
            return;
        }

        if (ShouldFastTrack(row))
        {
            if (prospectingFastTrackCoroutine == null)
            {
                prospectingFastTrackCoroutine = StartCoroutine(FastTrackProspecting());
            }
        }
        else
        {
            if (prospectingCoroutine != null)
            {
                StopCoroutine(prospectingCoroutine);
            }
            prospectingCoroutine = StartCoroutine(ShowProspectingResult(row));
        }
    }

    private void ProspectingState_OnUpdate(EventContext context, ProspectingState oldRow, ProspectingState newRow)
    {
        if (newRow.EntityId != EntityId)
        {
            return;
        }

        if (prospectingFastTrackCoroutine != null)
        {
            if (!ShouldFastTrack(newRow))
            {
                StopCoroutine(prospectingFastTrackCoroutine);
                prospectingFastTrackCoroutine = null;
            }
        }

        // Keep displaying the compass unless the update comes from a decreasing contribution count
        if (newRow.Contribution >= oldRow.Contribution)
        {
            if (prospectingCoroutine != null)
            {
                StopCoroutine(prospectingCoroutine);
            }

            if (ShouldFastTrack(newRow))
            {
                if (prospectingFastTrackCoroutine == null)
                {
                    prospectingFastTrackCoroutine = StartCoroutine(FastTrackProspecting());
                }
            }
            else
            {
                prospectingCoroutine = StartCoroutine(ShowProspectingResult(newRow));
            }
        }

        if (IsLocal(EntityId))
        {
            if (newRow.OngoingStep != oldRow.OngoingStep)
            {
                var prospectingDesc = SpacetimeService.conn.Db.ProspectingDesc.Id.Find(newRow.ProspectingId);
                string message = "";
                if (newRow.OngoingStep == newRow.TotalSteps - 1)
                {
                    // Uncovering the resource
                    message = (oldRow.OngoingStep == newRow.OngoingStep - 1) ?
                        prospectingDesc.ResourceUncoveredMessage : prospectingDesc.ResourceUncoveredBySomeoneElseMessage;
                }
                else
                {
                    // Uncovering a bread crumb
                    message = $"{{0}} {{1}} / {{2}}|~{((oldRow.OngoingStep == newRow.OngoingStep - 1) ? prospectingDesc.BreadcrumbFoundMessage : prospectingDesc.BreadcrumbFoundBySomeoneElseMessage)}|~{newRow.OngoingStep}|~{newRow.TotalSteps - 1}";
                }
                UIState.ShowBannerNotification(message, NotificationSeverity.Info);
            }
        }
    }

    private void ProspectingState_OnBeforeDelete(EventContext context, ProspectingState row)
    {
        if (row.EntityId != EntityId)
        {
            return;
        }

        if (prospectingCoroutine != null)
        {
            StopCoroutine(prospectingCoroutine);
            prospectingCoroutine = null;
        }
        if (prospectingFastTrackCoroutine != null)
        {
            StopCoroutine(prospectingFastTrackCoroutine);
            prospectingFastTrackCoroutine = null;
        }

        ClearProspectingAnchor();
    }

    void ClearProspectingAnchor()
    {
        prospectingCompassAnchor.gameObject.SetActive(false);
        prospectingCompassAnchor.SetParent(transform, false);
        prospectingCompassAnchor.localPosition = compassLocalPosition;
        SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= MobileEntityState_OnUpdate;
    }

    // TODO - Handle Origin shift?
    [SerializeField]
    private Transform prospectingCompassAnchor;
    [SerializeField]
    private TextMeshPro prospectingCompassDistance;
    private Vector3 compassLocalPosition;
    private float interruptProspectingIn;
    private Coroutine prospectingCoroutine;
    private Coroutine prospectingFastTrackCoroutine;

    IEnumerator ShowProspectingResult(ProspectingState prospecting)
    {
        prospectingCompassAnchor.gameObject.SetActive(true);
        prospectingCompassAnchor.SetParent(null, true);
        prospectingCompassAnchor.transform.position = transform.position + compassLocalPosition;
        prospectingCompassDistance.text = Mathf.CeilToInt(prospecting.ToNextNode).ToString();

        interruptProspectingIn = float.MaxValue;
        SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= MobileEntityState_OnUpdate;
        SpacetimeService.conn.Db.MobileEntityState.OnUpdate += MobileEntityState_OnUpdate;

        var a1 = prospecting.NextCrumbAngle.First();
        var a2 = prospecting.NextCrumbAngle.Last();
        if (Mathf.Abs(a1 - a2) > Mathf.PI)
        {
            if (a1 > a2)
            {
                a2 += Mathf.PI * 2;
            }
            else
            {
                a1 += Mathf.PI * 2;
            }
        }

        var t = 0f;
        while (interruptProspectingIn > 0f)
        {
            t += Time.deltaTime;
            interruptProspectingIn -= Time.deltaTime;
            var angle = (a1 + a2) * 0.5f + (a2 - a1) * 0.5f * Mathf.Sin(t);
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            prospectingCompassAnchor.transform.forward = direction;
            yield return null;
        }

        prospectingCoroutine = null;
        ClearProspectingAnchor();
    }

    IEnumerator FastTrackProspecting()
    {
        prospectingCompassAnchor.gameObject.SetActive(true);
        prospectingCompassAnchor.SetParent(null, true);

        while (true)
        {
            var prospecting = SpacetimeService.conn.Db.ProspectingState.EntityId.Find(EntityId);

            if (prospecting == null)
            {
                break;
            }

            var exposedProspecting = SpacetimeService.conn.Db.ExposedBreadcrumbs.Iter().FirstOrDefault();
            if (exposedProspecting == null)
            {
                break;
            }

            if (!ShouldFastTrack(prospecting))
            {
                break;
            }

            var destination = exposedProspecting.ExposedLocations[prospecting.OngoingStep];
            var destFloat = (FloatHexTile)SmallHexTile.FromOffsetCoordinates(destination);
            var v3Dest = SmallHexTile.FromOffsetCoordinates(destination).ToCenterPosition();

            if (exposedProspecting.ExposedHerdEntityId != 0)
            {
                var enemy = MainSceneController.Shared.VisibleEntityManager.Enemies.Values.FirstOrDefault(e => e.State.HerdEntityId == exposedProspecting.ExposedHerdEntityId);
                if (enemy != null)
                {
                    destFloat = enemy.LocalFloatCoordinates;
                    v3Dest = enemy.transform.position;
                }
            }
            v3Dest.y = transform.position.y;

            var distance = destFloat.DistanceTo(LocalFloatCoordinates);
            prospectingCompassDistance.text = distance > 10f ? distance.ToString("F0") : distance.ToString("F1");

            Vector3 direction = v3Dest - transform.position;
            prospectingCompassAnchor.transform.forward = direction;

            prospectingCompassAnchor.gameObject.transform.position = transform.position + compassLocalPosition;

            yield return null;
        }

        prospectingFastTrackCoroutine = null;
        ClearProspectingAnchor();
    }


    private void MobileEntityState_OnUpdate(EventContext context, MobileEntityState oldRow, MobileEntityState newRow)
    {
        if (newRow.EntityId == EntityId)
        {
            var prospectingId = SpacetimeService.conn.Db.ProspectingState.EntityId.Find(EntityId).ProspectingId;
            interruptProspectingIn = SpacetimeService.conn.Db.ProspectingDesc.Id.Find(prospectingId).PointerDuration;
            SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= MobileEntityState_OnUpdate;
        }
    }

    IEnumerator WaitForRespawn(int seconds)
    {
        yield return new WaitForSeconds(seconds);

        using (ManagedContext.New())
        {
            UIState.ShowTakeover(new SimpleTakeover
            {
                title = "Knocked Out",
                message = "You were knocked out.",
                submitText = "Go Home",
                showCancel = true,
                cancelText = "Get Up",
                submitAction = () =>
                {
                    SpacetimeService.conn.Reducers.PlayerRespawn(true);
                },
                cancelAction = () =>
                {
                    SpacetimeService.conn.Reducers.PlayerRespawn(false);
                    Animator.ForceIdle();
                    LocalPlayerAction.BlockMovement = false;
                }
            });
        }
    }

    private void VaultState_OnUpdate(EventContext dbEvent, BitCraft.Spacetime.VaultState oldValue, BitCraft.Spacetime.VaultState newValue)
    {
        if (newValue.EntityId == EntityId)
        {
            var previousPet = oldValue.Collectibles.FirstOrDefault(c => c.Activated && c.CollectibleDefinition.CollectibleType == CollectibleType.Pet);
            var newPet = newValue.Collectibles.FirstOrDefault(c => c.Activated && c.CollectibleDefinition.CollectibleType == CollectibleType.Pet);

            if (previousPet != newPet)
            {
                UpdatePet(newPet);
            }

            RenderEquipment();

            var wasInvisible = HasActiveInvisibilityCloak(oldValue);
            var isInvisible = HasActiveInvisibilityCloak(newValue);
            if (wasInvisible == isInvisible)
            {
                return;
            }

            VisibilityChanged?.Invoke(this, isInvisible);
            _equipmentRendering.UpdateInvisibilityStatus(isInvisible);
        }
    }

    private void EquipmentState_OnUpdate(EventContext dbEvent, EquipmentState oldValue, EquipmentState newValue)
    {
        if (newValue.EntityId == EntityId)
        {
            RenderEquipment();
        }
    }

    private void EquipmentPresetState_OnUpdate(EventContext context, EquipmentPresetState oldRow, EquipmentPresetState newRow)
    {
        if (newRow.PlayerEntityId == EntityId)
        {
            RenderEquipment();
        }
    }

    private void OnStatsUpdated(EventContext dbEvent, CharacterStatsState oldValue, CharacterStatsState newValue)
    {
        if (oldValue.EntityId == EntityId && IsLocal(EntityId))
        {
            //Descriptors are not necessarily subscribed yet when the first stats updates arrive.
            CharacterStatDesc cs = CharacterStatDesc.Get(CharacterStatType.MovementMultiplier);
            if (cs == null)
            {
                return;
            }

            var statType = cs.StatType;
            bool updateSpeed = newValue.Values[statType] != oldValue.Values[statType];
            if (updateSpeed)
            {
                UpdateSpeed();
            }
        }
    }

    private void AbilityState_OnUpdate(EventContext dbEvent, AbilityState oldValue, AbilityState newValue)
    {
        UpdateTimestamps(newValue);
    }

    private void AbilityState_OnInsert(EventContext dbEvent, AbilityState row)
    {
        UpdateTimestamps(row);
    }


    private void AbilityState_OnDelete(EventContext dbEvent, AbilityState row)
    {
        _localActionTimestamp.Remove(row.EntityId);
        _nextActionTimestamp.Remove(row.EntityId);
    }

    private void UpdateTimestamps(AbilityState ability)
    {
        _localActionTimestamp[ability.EntityId] = ServerTime.CurrentTime;
        _nextActionTimestamp[ability.EntityId] = _localActionTimestamp[ability.EntityId] + (long)(ability.Cooldown.Cooldown * 1000);
    }

    private void OnCombatUpdated(EventContext dbEvent, CombatState oldValue, CombatState newValue)
    {
        if (oldValue.EntityId == EntityId)
        {
            if (newValue.GlobalCooldown?.Timestamp != oldValue.GlobalCooldown?.Timestamp)
            {
                if (newValue.GlobalCooldown != null)
                {
                    _localGlobalTimestamp = ServerTime.CurrentTime;
                    _localGlobalEndTimestamp = _localGlobalTimestamp + (long)(newValue.GlobalCooldown.Cooldown * 1000);
                }
            }
        }
    }

    private void ThreatState_OnDelete(EventContext dbEvent, ThreatState deletedValue)
    {
        // When player leaves combat, remove weapon from hand. We assume that the player won't be able to have a tool override
        // while in combat since those actions are blocked.
        if ((deletedValue.OwnerEntityId == EntityId || deletedValue.TargetEntityId == EntityId) && SpacetimeService.conn.Db.ThreatState.OwnerEntityId.Filter(EntityId).FirstOrDefault() == null)
        {
            EnableWeaponOverride(false, PlayerActionType.Attack.GetLayer());
        }
    }

    private void OnPlayerActionStateUpdated(EventContext dbEvent, PlayerActionState oldValue, PlayerActionState newValue)
    {
        if (oldValue.EntityId == EntityId && newValue.LastActionResult == PlayerActionResult.Cancel)
        {
            var actionType = oldValue.ActionType;

            if (_isLocalPlayer && (actionType == PlayerActionType.Extract || actionType == PlayerActionType.Build || actionType == PlayerActionType.Terraform))
            {
                UIState.HideActionProgress();
            }

            if (actionType == PlayerActionType.Extract)
            {
                ExtractHandler.OnExtractEnded?.Invoke();
            }
        }
    }

    private void LogInventoryDelta(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
    {
        if (dbEvent.Event is Event<Reducer>.Reducer reducer)
        {
            if (reducer.ReducerEvent.Reducer is Reducer.Extract args)
            {
                // Only log extraction originating from this client (note, we can't use the inventory owner
                // since some extractions can end up in a nearby deployable or building)
                if (reducer.ReducerEvent.CallerIdentity != SpacetimeService.conn.Identity)
                {
                    return;
                }

                var gained = new Dictionary<int, ItemStack>();
                // Check if any item was gained (new stack or bigger quantity)
                for (int i = 0; i < newValue.Pockets.Count; i++)
                {
                    var newContent = newValue.Pockets[i].Contents;
                    if (newContent != null)
                    {
                        var quantity = newContent.Quantity;
                        var oldContent = oldValue.Pockets[i].Contents;
                        if (oldContent != null && oldContent.ItemId == newContent.ItemId)
                        {
                            quantity = newContent.Quantity - oldContent.Quantity;
                        }
                        if (quantity > 0)
                        {
                            if (gained.TryGetValue(newContent.ItemId, out var existingStack))
                            {
                                gained[newContent.ItemId].Quantity += quantity;
                            }
                            else
                            {
                                gained[newContent.ItemId] = new ItemStack { ItemId = newContent.ItemId, ItemType = newContent.ItemType, Quantity = quantity };
                            }
                        }
                    }
                }
                foreach ((var itemId, var itemStack) in gained)
                {
                    var playerGain = itemStack.Quantity;
                    if (playerGain > 0)
                    {
                        OnItemExtracted?.Invoke(itemStack.ItemType == ItemType.Item ? itemStack.Item.Name : itemStack.Cargo.Name, playerGain);
                    }
                }
            }
        }
    }

    private void OnInventoryUpdated(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
    {
        if (EntityId == LocalEntityId)
        {
            // Check ANY inventory update from an extract ONCE for the LOCAL player only to log messages.
            LogInventoryDelta(dbEvent, oldValue, newValue);
        }

        if (newValue.OwnerEntityId == EntityId)
        {
            // The only way player render can change with inventory is if the cargo differs
            if (newValue.HasCargoChanged(oldValue))
            {
                RenderEquipment();
            }

            if (newValue.EntityId == Toolbelt.EntityId)
            {
                for (var i = 0; i < oldValue.Pockets.Count && i < newValue.Pockets.Count; i++)
                {
                    var oldItem = oldValue.Pockets[i].Contents;
                    var newItem = newValue.Pockets[i].Contents;
                    if (oldItem == null || newItem == null || (oldItem.ItemId == newItem.ItemId && oldItem.ItemType == newItem.ItemType))
                    {
                        continue;
                    }

                    RefreshWeaponOverride();
                    RefreshToolOverride();
                    break;
                }
            }
        }
    }

    private void OnDurabilityZeroTimer_OnInsert(EventContext dbEvent, OnDurabilityZeroTimer insertedValue)
    {
        if (insertedValue.PlayerEntityId != EntityId)
        {
            return;
        }

        StartCoroutine(WaitUntilAnimEnd(() =>
        {

            if (SpacetimeService.conn.Db.WeaponDesc.ItemId.Find(insertedValue.BrokenItemId) != null)
            {
                RefreshWeaponOverride();
            }
            else
            {
                RefreshToolOverride();
            }

            var oldItemName = SpacetimeService.conn.Db.ItemDesc.Id.Find(insertedValue.BrokenItemId).Name;
            string message;

            if (insertedValue.ConvertInto == 0)
            {
                message = $"Your {{0}} reached 0 durability and broke|~{oldItemName}";
            }
            else
            {
                var newItemName = SpacetimeService.conn.Db.ItemDesc.Id.Find(insertedValue.ConvertInto).Name;
                if (insertedValue.StillEquipped || insertedValue.AddedToInventory)
                {
                    message = $"Your {{0}} reached 0 durability and became a {{1}}|~{oldItemName}|~{newItemName}";
                }
                else
                {
                    message = $"Your {{0}} reached 0 durability and became a {{1}} and fell on the ground|~{oldItemName}|~{newItemName}";
                }
            }
            Log.Info(message);
            UIState.ShowBannerNotification(message, NotificationSeverity.Info);
        }));

    }

    private void ExperienceTable_OnUpdate(EventContext dbEvent, ExperienceState oldValue, ExperienceState newValue)
    {
        if (oldValue.EntityId == EntityId)
        {
            RenderLevelCanvas();
        }
    }

    IEnumerator DelayedRenderEquipment()
    {
        var activeRenderers = GetComponentsInChildren<Renderer>();
        foreach (var renderer in activeRenderers)
        {
            renderer.enabled = false;
        }
        yield return null;
        RenderEquipment();

        foreach (var renderer in activeRenderers)
        {
            renderer.enabled = true;
        }

        _equipmentRendering.UpdateInvisibilityStatus(IsInvisible);
    }

    private void RenderEquipment()
    {
        _equipmentRendering.RenderEquipment(State, Vault);
    }

    public void OnDestroy()
    {
        // DAB Note: A lot of those (such as ExperienceState.OnUpdate) could be only subscribed to if IsLocal(EntityId)
        CraftHandlerHelper.OnLocalPlayerCraftStateChange -= OnCraftStateChange;
        SpacetimeService.conn.Db.ExperienceState.OnUpdate -= ExperienceTable_OnUpdate;
        SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdated;
        SpacetimeService.conn.Db.CombatState.OnUpdate -= OnCombatUpdated;
        SpacetimeService.conn.Db.PlayerActionState.OnUpdate -= OnPlayerActionStateUpdated;
        SpacetimeService.conn.Db.AbilityState.OnUpdate -= AbilityState_OnUpdate;
        SpacetimeService.conn.Db.AbilityState.OnInsert -= AbilityState_OnInsert;
        SpacetimeService.conn.Db.AbilityState.OnDelete -= AbilityState_OnDelete;

        SpacetimeService.conn.Db.OnDurabilityZeroTimer.OnInsert -= OnDurabilityZeroTimer_OnInsert;
        if (IsLocal(EntityId))
        {
            SpacetimeService.conn.Db.CharacterStatsState.OnUpdate -= OnStatsUpdated;
            SpacetimeService.conn.Db.HealthState.OnUpdate -= HealthState_OnUpdate;
            SpacetimeService.conn.Db.DuelState.OnInsert -= DuelState_OnInsert;
            SpacetimeService.conn.Db.DuelState.OnDelete -= DuelState_OnDelete;

        }
        SpacetimeService.conn.Db.ThreatState.OnDelete -= ThreatState_OnDelete;
        SpacetimeService.conn.Db.EquipmentState.OnUpdate -= EquipmentState_OnUpdate;
        SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate -= EquipmentPresetState_OnUpdate;
        SpacetimeService.conn.Db.VaultState.OnUpdate -= VaultState_OnUpdate;
        TerrainChunkState.ElevationChanged -= TerrainChunk_ElevationChanged;
        SpacetimeService.conn.Db.MountingState.OnDelete -= MountingState_OnDelete;
        SpacetimeService.conn.Db.ProspectingState.OnUpdate -= ProspectingState_OnUpdate;
        SpacetimeService.conn.Db.ProspectingState.OnInsert -= ProspectingState_OnInsert;
        SpacetimeService.conn.Db.ProspectingState.OnBeforeDelete -= ProspectingState_OnBeforeDelete;
        SpacetimeService.conn.Db.ExposedBreadcrumbs.OnInsert -= ExposedBreadcrumbs_OnInsert;
        SpacetimeService.conn.Db.ExposedBreadcrumbs.OnUpdate -= ExposedBreadcrumbs_OnUpdate;

        // In case it was detached
        Destroy(prospectingCompassAnchor.gameObject);
    }

    private void RenderLevelCanvas()
    {
        var highestExperienceStack = new ExperienceStack(SkillDesc.Enumerator.First(), -1);
        foreach (var experienceStack in Experience.ExperienceStacks)
        {
            if (experienceStack.Quantity > highestExperienceStack.Quantity)
            {
                highestExperienceStack = experienceStack;
            }
        }
    }

    public void InvokeDeployableChanged(DeployableEntity deployable)
    {
        if (IsLocalPlayer)
        {
            if (deployable != null)
            {
                var desc = deployable.Description;
                Log.Info($"Board deployable {deployable.EntityId} (name: {desc?.Name}, id: {desc?.Id}, driver: {deployable.DriverEntityId == EntityId})");
            }
            else
            {
                transform.localScale = Vector3.one;
                Log.Info("Disembark from deployable");
            }
        }
        OnDeployableChanged?.Invoke(this, deployable);
    }

    public void InvokeLargeTileChanged()
    {
        var newTile = LargeHexTileCoordinates;
        InvokeLargeTileChanged(PrevTile, newTile);
        PrevTile = newTile;
    }

    public void InvokeLargeTileChanged(LargeHexTile prevTile, LargeHexTile newTile)
    {
        UpdateSpeed(false);
        OnPlayerLargeTileChanged?.Invoke(this, prevTile, newTile);
    }

    public void InvokeOnPlayerLocalXZPositionChanged(Vector3 prevPos, Vector3 newPos)
    {
        OnPlayerLocalXZPositionChanged?.Invoke(this, prevPos, newPos);
    }

    #region IMobileEntity

    public void RefreshPosition()
    {
        _mobileEntityBehavior?.RefreshPosition();
        PlayerMovedStem.Send();
    }

    public void CancelMove(ReducerEventContext ev)
    {
        if (IsLocalPlayer)
        {
            LocalPlayerAction.EndLegs(); //Server rejected a move: don't keep walking a multi-leg click
        }
        Animator.TraversalAnimator.SetTargetSpeed(0f);
        _mobileEntityBehavior?.CancelMove(ev);
    }

    public void InterpolateMove(Reducer reducer, FloatHexTile origin, FloatHexTile destination) => _mobileEntityBehavior?.InterpolateMove(reducer, origin, destination);

    public void InterpolateMove(ReducerEventContext ev, FloatHexTile origin, FloatHexTile destination)
    {
        InterpolateMove(ev.Event.Reducer, origin, destination);
    }

    public bool CanRefreshPosition() => Deployable == null;

    public bool UseRootMotion() => true;

    public void OnCancelMove()
    {
    }

    public Reducer BuildMoveReducer(WorldPathFinder.MoveType moveType, OffsetCoordinatesFloat origin, OffsetCoordinatesFloat destination, float duration)
    {
        if (Deployable != null)
        {
            Debug.LogError("Cannot call Player.BuildMoveRequest when riding a deployable.");
            return null;
        }

        var reducer = new Reducer.PlayerMove
        {
            Request = new PlayerMoveRequest()
            {
                IsRpWalk = IsRpWalking,
                Destination = destination,
                Origin = origin,
                Duration = duration,
                MoveType = (int)moveType
            }
        };
        return reducer;
    }


    public void SendMoveRequest(FloatHexTile startTile, FloatHexTile endTile, WorldPathFinder.MoveType moveType, bool isEnd, float duration)
    {
        if (GameInitializer.Shared.IsReconnecting) return;
        var distance = _destinationAtLastMoveRequest.DistanceTo(endTile);
        if (isEnd || distance > SEND_MOVE_THROTTLING_DISTANCE || _mobileEntityBehavior.WasLastMoveCanceled)
        {
            _destinationAtLastMoveRequest = endTile;
            RequestManager.Shared.MoveToTile(startTile, endTile, moveType, IsRpWalking, duration);
        }
    }

    public (FloatHexTile, FloatHexTile) GetPositionAndDestinationFromEvent(Reducer reducer)
    {
        var request = ((Reducer.PlayerMove)reducer).Request;
        var startTile = _mobileEntityBehavior.LocalFloatCoordinates;
        var endTile = request.Destination.Coordinates;
        return (startTile, endTile);
    }

    public float GetDurationFromEvent(Reducer reducer) => ((Reducer.PlayerMove)reducer).Request.Duration;

    void IMobileEntityOwner.OnMovingToNextNode()
    {
        UpdateSwim();
    }
    #endregion

    void LateUpdate()
    {
        //Safeguard against NaN position
        if (IsLocalPlayer)
        {
            if (transform.position.IsInfinityOrNaN() | Camera.main.transform.position.IsInfinityOrNaN())
            {
                var loc = SpacetimeService.conn.Db.MobileEntityState.EntityId.Find(EntityId).Location;
                var coord = loc.ToCenterPosition(TerrainChunks.GetElevation(loc.ParentLargeTile));
                if (transform.position.IsInfinityOrNaN())
                {
                    Log.Error($"Player transform is invalid: {transform.position}. Resetting to {coord}");
                    transform.position = coord;
                }
                if (Camera.main.transform.position.IsInfinityOrNaN())
                {
                    Log.Error($"Camera transform is invalid: {Camera.main.transform.position}");
                    //Don't reset camera position - it will update itself on the next frame
                }
            }
        }

        // Handle Deployable Camera targeting swap
        DeployableEntity deployable = Deployable;
        if ((deployable != null) != _targetingDeployable)
        {
            _targetingDeployable = deployable != null;
        }
        Vector3 worldPosition = deployable != null ? deployable.transform.position : transform.position;

        //Safeguard against players having incorrect elevation on deployables
        if (deployable != null && transform.IsChildOf(deployable.transform))
        {
            transform.localPosition = Vector3.zero;
        }

        if (_isLocalPlayer)
        {
            Shader.SetGlobalVector("_PlayerPosition", worldPosition);
        }

        if (Local == null || Local.State == null || _mobileEntityBehavior == null)
        {
            return;
        }


        if (worldPosition != PrevPosition)
        {
            if (worldPosition.x != PrevPosition.x || worldPosition.z != PrevPosition.z)
            {
                OnPlayerLocalXZPositionChanged?.Invoke(this, PrevPosition, worldPosition);
            }

            PrevPosition = worldPosition;
            var curTile = LargeHexTile.FromPosition(worldPosition, Dimension);
            if (curTile != PrevTile && deployable == null) //DeployableEntity will invoke this event
            {
                InvokeLargeTileChanged(PrevTile, curTile);
                PrevTile = curTile;
            }

            PlayerMovedStem.Send();
        }

        ////Draw grid around player. 42 is max radius. Can call this every frame
        //Dbg.DrawSmallGridOutline(SmallHexTileCoordinates, 42, Color.black, 0f);
        //Dbg.DrawLargeGridOutline(LargeHexTileCoordinates, 42, Color.red, 0f);
    }

    public void OverrideSwim(bool newValue)
    {
        IsSwimming = newValue;
    }

    public void UpdateSwim(bool updatePath = true)
    {
        if (_mobileEntityBehavior == null) { return; }
        var newValue = MountingState.TryGet(EntityId, out var _) ? false : _mobileEntityBehavior.IsSwimming;
        if (IsSwimming != newValue)
        {
            if (updatePath)
            {
                IsSwimming = newValue; //This also updates speed
            }
            else
            {
                //TODOn't - this is a hack, but otherwise MobileEntityBehavior freaks out with land <--> water transitions
                _isSwimming = newValue;
                UpdateSpeed(updatePath);
            }
        }
    }

    public void StartMove(List<WorldPathFinder.PathfindingResult.PathNode> pathToFollow, Action onMoveCompleteAction = null)
    {
        if (State.Incapacitated)
        {
            return;
        }

        if (!_mobileEntityBehavior.IsMoving)
        {
            RequestManager.Shared.StartMove();
        }

        _mobileEntityBehavior.StartLocalMove(pathToFollow, onMoveCompleteAction);
    }

    public void StopMove(bool sendToServer = true, bool cancelAnimations = true, bool checkIncapacitated = true)
    {
        if (IsLocalPlayer)
        {
            LocalPlayerAction.EndLegs(); //Any explicit stop ends a multi-leg click
        }

        if (Deployable != null && !IsPassenger)
        {
            Deployable.StopMove(sendToServer, cancelAnimations);
        }

        //Stops you where you are instead of canceling move and reverting your position
        if (checkIncapacitated && State.Incapacitated)
        {
            return;
        }

        if (cancelAnimations && Animator.TraversalAnimator.IsClimbing && Animator.TraversalAnimator.IsMoving)
        {
            Debug.LogError("Stopping move while climbing. Player will likely be stuck in climb animation");
        }

        // This fixes an occasional case of the combat animator trying to play an attack animation while IsMoving is true for one frame,
        // resulting in no combat animation playing at all. This guarantees that IsMoving is false in the frame we attack.
        Animator.TraversalAnimator.StopMove();

        if (_mobileEntityBehavior.IsMoving)
        {
            _mobileEntityBehavior.StopMove(sendToServer);

            if (cancelAnimations)
            {
                CancelAllAnimations();
            }
        }
    }

    public static bool operator ==(Player a, Player b)
    {
        if ((a as UnityEngine.Object) == null && (b as UnityEngine.Object) == null)
        {
            return true;
        }
        return a?.EntityId == b?.EntityId;
    }

    public static bool operator !=(Player a, Player b)
    {
        return !(a == b);
    }

    public bool Equals(Player other)
    {
        return this == other;
    }

    public override bool Equals(object other)
    {
        return base.Equals(other);
    }

    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    public Transform[] GetAttachmentPoints(VfxAttachmentPoint attachmentPoint)
    {
        return CharacterTransforms.GetAttachmentPoints(attachmentPoint);
    }

    public Renderer[] GetRenderers()
    {
        return _renderers;
    }

    void OnCraftStateChange(bool isCrafting)
    {
        IsCrafting = isCrafting;
    }


    public float RemainingCooldownPercentById(ulong actionEntityId, bool ignoreGlobalCooldown = false)
    {
        float remainingGlobal = 0f;
        float remainingGlobalPct = 0f;

        var abilityState = SpacetimeService.conn.Db.AbilityState.EntityId.Find(actionEntityId);
        if (abilityState == null)
        {
            // This action is not mapped
            return 0f;
        }

        // TODO - Global cooldown versus non combat abilities?
        if (abilityState.Ability is AbilityType.CombatAction combatAbility)
        {
            var actionId = combatAbility.CombatAction_;
            if (!CombatActionDesc.Get(actionId).IgnoreGlobalCooldown)
            {
                if (ServerTime.CurrentTime >= _localGlobalEndTimestamp)
                {
                    remainingGlobal = 0f;
                    remainingGlobalPct = 0f;
                }
                else
                {
                    remainingGlobal = ServerTime.CurrentTime - _localGlobalTimestamp;
                    remainingGlobalPct = 1f - remainingGlobal / (_localGlobalEndTimestamp - _localGlobalTimestamp);
                }
            }
        }

        // Action cooldown is over, return what's left of the global cooldown
        if (!ignoreGlobalCooldown && ServerTime.CurrentTime >= _nextActionTimestamp[actionEntityId])
        {
            return remainingGlobalPct;
        }

        float remainingAction = (float)(ServerTime.CurrentTime - _localActionTimestamp[actionEntityId]);
        if (!ignoreGlobalCooldown && remainingAction < remainingGlobal)
        {
            // Global timer is higher.
            return remainingGlobalPct;
        }

        float remainingActionPct = 1f - remainingAction / (_nextActionTimestamp[actionEntityId] - _localActionTimestamp[actionEntityId]);
        return remainingActionPct;
    }

    public void UpdateSpeed(bool updatePath = true)
    {
        if (IsSwimming)
        {
            Speed = SwimSpeed;
        }
        else if (IsRpWalking)
        {
            Speed = ParametersDesc.Values.RpWalkSpeed;
        }
        else
        {
            Speed = DefaultSpeed;
        }

        _mobileEntityBehavior.SetSpeed(Speed, updatePath);
    }

    public float SpeedOnPossiblyPavedTile(float baseSpeed, SmallHexTile tile)
    {
        float r = baseSpeed;
        if (PavedTileState.TryGetComponentAtLocation(tile, out var pavement))
        {
            var pavementDesc = SpacetimeService.conn.Db.PavingTileDesc.Id.Find(pavement.TileTypeId);
            if (pavementDesc.TryGetStatModifier(CharacterStatType.MovementMultiplier, out var moveMul))
            {
                r = moveMul.ApplyToValue(r);
            }
        }
        return r;
    }

    public void OnTeleportEnded(bool isTeleportSpell = false)
    {
        if (!MountingState.TryGet(EntityId, out var _))
        {
            Animator.ForceIdle();
        }

        // Refresh character and VEM
        RefreshPosition();
        UpdateSwim();

        if (IsLocalPlayer)
        {
            LocalPlayerAction.EndLegs(); //Not every teleport path calls ClearPath
            Animator.TraversalAnimator.CancelBlockingTransition();
            LocalPlayerAction.BlockMovement = false;
            enabled = true;
        }

        if (isTeleportSpell)
        {
            VfxEvents.RaiseTeleportArriveEvent(EntityId);
        }
    }

    // This is a placeholder that will probably eventually be replaced by hot bar actions.
    public void QuickDeployDeployable()
    {
        var prefs = SpacetimeService.conn.Db.PlayerPrefsState.EntityId.Find(EntityId);
        if (prefs.DefaultDeployableCollectibleId != 0)
        {
            var vault = VaultState.Get(EntityId);
            var i = vault.Collectibles.FindIndex(c => c.Id == prefs.DefaultDeployableCollectibleId);
            if (i >= 0)
            {
                var deployableId = vault.Collectibles[i].Id;
                var deployable = SpacetimeService.conn.Db.DeployableCollectibleState.OwnerEntityId.Filter(LocalEntityId).FirstOrDefault(d => d.CollectibleId == deployableId);
                if (deployable != null && deployable.Location != null)
                {
                    // Store
                    if (MobileEntityState.TryGet(deployable.DeployableEntityId, out var location))
                    {
                        if (location.Location.DistanceTo(Player.Local.FloatCoordinates) <= 10f)
                        {
                            LocalPlayerAction.StoreDeployable(deployable.DeployableEntityId);
                        }
                    }
                }
                else
                {
                    // Deploy
                    var direction = HexDirectionExtensions.FromEulerForForward(transform.rotation.eulerAngles);
                    RequestManager.Shared.DeployDeployable(i, SmallHexTileCoordinates, direction);
                }
            }
        }
    }

    public void QuickBoardDeployable()
    {
        var mountingState = SpacetimeService.conn.Db.MountingState.EntityId.Find(Player.LocalEntityId);
        if (mountingState != null)
        {
            if (MobileEntityState.TryGet(mountingState.DeployableEntityId, out var location))
            {
                LocalPlayerAction.DismountDeployable(location.Location, true);
            }
        }
        else
        {
            DeployableEntity closestPlayerDeployable = null;
            DeployableEntity closestRandomDeployable = null;

            var maxQuickboardRange = ParametersDesc.Values.QuickBoardRange;

            // Scan all mobile entities around the player
            foreach (var (entityId, deployable) in MainSceneController.Shared.VisibleEntityManager.Deployables)
            {
                // Only consider vehicles
                if (deployable.Description.Capacity > 0)
                {
                    var distance = deployable.LocalFloatCoordinates.DistanceTo(Player.Local.FloatCoordinates);
                    if (distance > maxQuickboardRange)
                    {
                        continue;
                    }

                    // Player deployables have priority. Pick the closest one.
                    if (deployable.State.OwnerId == Player.LocalEntityId)
                    {
                        if (closestPlayerDeployable == null || distance < closestPlayerDeployable.LocalFloatCoordinates.DistanceTo(Player.Local.FloatCoordinates))
                        {
                            closestPlayerDeployable = deployable;
                            closestRandomDeployable = null;
                        }
                    }
                    // Only consider other players deployables if we don't have a player deployable close by
                    else if (closestPlayerDeployable == null)
                    {
                        var passengersInVehicle = deployable.PassengerCount;
                        var passengerCapacity = deployable.Description.Capacity - 1;
                        if (passengersInVehicle < passengerCapacity)
                        {
                            if (closestRandomDeployable == null || distance < closestRandomDeployable.LocalFloatCoordinates.DistanceTo(Player.Local.FloatCoordinates))
                            {
                                closestRandomDeployable = deployable;
                            }
                        }
                    }
                }
            }
            var targetDeployable = closestPlayerDeployable ?? closestRandomDeployable;
            if (targetDeployable != null)
            {
                var ability = new AbilityDeployableMount(targetDeployable.EntityId);
                ability.TryExecute(out var _);
            }
        }
    }

    // This is a placeholder that will probably eventually be replaced by hot bar actions.
    public void QuickEat()
    {
        for (int i = 0; i < Inventory.Pockets.Count; i++)
        {
            var p = Inventory.Pockets[i].Contents;
            if (p != null && FoodDesc.Get(p.ItemId) != null)
            {
                RequestManager.Shared.PlayerEat(i);
                return;
            }
        }
    }

    public bool ItemFitsIntoInventory(ItemStack stack)
    {
        return Inventory.Fits(stack) || (stack.IsHexCoin && Wallet.Fits(stack));
    }

    public static bool HasActiveInvisibilityCloak(VaultState vaultState) => vaultState?.Collectibles.FirstOrDefault(x => x.Activated && x.CollectibleDefinition.CollectibleType == CollectibleType.Title && x.Id == 4) != null;

    private void UpdatePet(VaultCollectible petCollectible)
    {
        if (activePet != null)
        {
            activePet.Store();
            activePet = null;
        }

        if (petCollectible != null)
        {
            AddressableAssetsManager.LoadPrefab(petCollectible.CollectibleDefinition.ModelAssetName, prefab =>
            {
                var go = Instantiate(prefab);
                activePet = go.GetComponent<PetEntity>();
                activePet.Init(this);
            });
        }
    }

    public void ToggleAnimator(bool isOn)
    {
        _animator.Animator.enabled = isOn;
    }

    public bool AreRenderersEnabled { get; private set; } = true;
    public event Action<bool> OnRenderersToggled;
    public void ToggleRenderers(bool isEnable)
    {
        if (AreRenderersEnabled == isEnable) { return; }

        AreRenderersEnabled = isEnable;
        foreach (var renderer in GetRenderers())
        {
            renderer.enabled = isEnable;
        }

        EquipmentRendering.UpdateInvisibilityStatus(!isEnable);
        OnRenderersToggled?.Invoke(isEnable);
    }

}