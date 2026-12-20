using System;
using System.Collections;
using UnityEngine;
using BitCraft;
using BitCraft.Spacetime;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Onboarding.New;
using BitCraft.StaticData;

[DefaultExecutionOrder(100)] //Needs to run RIGHT BEFORE input is processed (ie. right before GameInputManager)
public class PlayerAnimation
{
    // animation coroutine
    private CustomCoroutine _animation = null;

    private PlayerAnimator _playerAnimator;

    private AbstractPlayerActionAnimator _actionAnimator;

    private Player _player;

    private Animator _animator;

    private CustomCoroutineRunner CoroutineRunner = new CustomCoroutineRunner();

    public void Play(PlayerAnimator playerAnimator, AbstractPlayerActionAnimator actionAnimator, Player player, Animator animator, IEnumerator animationCoroutine)
    {
        _playerAnimator = playerAnimator;
        _actionAnimator = actionAnimator;
        _player = player;
        _animator = animator;

        if (animationCoroutine != null)
        {
            _animation = CoroutineRunner.StartCoroutine(Play(animationCoroutine));
        }
    }

    private IEnumerator Play(IEnumerator animationCoroutine)
    {
        yield return animationCoroutine;
        if (_animation != null)
        {
            _animation = null;
            _playerAnimator.StopAnimationLoop(_actionAnimator);
            _actionAnimator.OnEnd(_player, _animator, true);
        }
    }

    public void Cancel()
    {
        if (_animation != null)
        {
            CoroutineRunner.StopCoroutine(_animation);
            _animation = null;
            _playerAnimator.StopAnimationLoop(_actionAnimator);
            _actionAnimator.OnEnd(_player, _animator, false);
        }
    }

    public void Tick()
    {
        CoroutineRunner.Tick();
    }
}

public enum PlayerDeployableAnimation
{
    //Drivers and passengers currently use the same animations. Nothing is using PassengerX animations
    None = 0,
    DriverCart = 1,
    DriverHorse = 2,

    PassengerSitting = 1000,
    PassengerStanding = 1001,
    PassengerKneeling = 1002,
    PassengerBoatKneelSteer = 1003,
    PassengerSitKneeling = 1004,
    PassengerSitCrossLegged = 1005,
    PassengerSitHighBench = 1006,
    PassengerSitLowBench = 1007,
    PassengerSitLowBench2 = 1008,
    PassengerSitLowBenchLookLeft = 1009,
    PassengerBoatStandSteer1 = 1010,
    PassengerBoatStandSteer2 = 1011,
    PassengerBoatStand = 1012,
    PassengerBoatStandFootUp = 1013,
    PassengerBoatStandLean1 = 1014,
    PassengerBoatStandLean2 = 1015,
    PassengerBoatStandLean3 = 1016,
}

public class PlayerAnimator : MonoBehaviour
{
    private class AnimatorData
    {
        public int ActionIdHash;
        public int ActionStartTriggerHash;
        public int ActionEndTriggerHash;
        public PlayerAnimation CurrentAnimation = new PlayerAnimation();
        public AbstractPlayerActionAnimator CurrentAnimator;
        public ulong CurrentAnimationTarget;
        public HashSet<AbstractPlayerActionAnimator> LoopingAnimators = new HashSet<AbstractPlayerActionAnimator>();
        public bool IsActionEnding;
        public bool IsTimedActionInProgress;
    }

    [SerializeField]
    private Animator _animator;

    public Animator Animator => _animator;

    [SerializeField]
    private Player _player;

    [SerializeField]
    private QuestStage _extractionStage;

    public const int BaseLayer = 0;
    public const int UpperBodyWhileMovingLayer = 1;
    public const int UpperBodyAlwaysLayer = 2;

    private static int AnimatorTurnParameterHash;
    private static int AnimatorDeployableStateIdHash;
    private static int AnimatorDeployableChangedTriggerHash;
    private static readonly int AnimatorMountSwimmingHash = Animator.StringToHash("MountSwimming");
    private static int AnimatorIsMovingHash;
    private static int AnimatorNoneStateHash;
    private static int AnimatorHitHash;
    private static int AnimatorInCombatHash;

    private AnimatorData _baseLayerData = new();
    private AnimatorData _upperLayerData = new();

    public PlayerTraversalAnimator TraversalAnimator { get; private set; }
    public RootMotionManager RootMotion { get; private set; }

    public event Action<string, float> OnTimedActionStart;

    public event Action OnTimedActionEnd;

    private readonly AbstractPlayerActionAnimator[] Animators =
    {
        new AttackAnimator(),
        new ProjectSiteAdvanceProjectAnimator(),
        new CraftAnimator(),
        new DeconstructAnimator(),
        new ExtractAnimator(),
        new MoveAnimator(),
        new ClimbAnimator(),
        new ResupplyClaimAnimator(),
        new ResupplyEmpireNodeAnimator(),
        new RepairBuildingAnimator(),
        new SleepAnimator(),
        new DeathAnimator(),
        new TeleportAnimator(),
        new PickUpCargoAnimator(),
        new SpawnCargoAnimator(),
        new StoreDeployableAnimator(),
        new DeployableMoveAnimator(),
        new TerraformAnimator(),
        new PavingAnimator(),
        new PlayerPillarShapingAnimator(),
        new MobileEmoteAnimator(),
        new StationaryEmoteAnimator(),
        new ConvertItemsAnimator(),
        new ActivateCollectibleAnimator(),
        new SetHomeAnimator(),
        new ProspectAnimator(),
        new PlaceablePlaceAnimator(),
        new PlaceableInteractAnimator(),
    };

    // [SerializeField]
    // private float _combatBlendDuration = 0.4f;

    [SerializeField]
    private ExtractAnimationTimings extractAnimationTimings;

    private Coroutine _combatBlendCoroutine;

    private float _combatBlendTarget = -1f;

    //This should only be set while recording with a constant framerate, otherwise the animations will look sped-up
    public static bool UseDeltaTime { get; set; }

    //We shouldn't use Time.deltaTime in predictive animations as that makes server validation have a lot of false positives
    public float DeltaTime => UseDeltaTime ? Time.deltaTime : (float)(Time.realtimeSinceStartupAsDouble - PrevAnimationTimestampSec);
    private double PrevAnimationTimestampSec;

    private AnimationSpeedController _animSpeedController;
    public bool ShouldStopMoveNextFrame; //This is a hack. See comment in MobileEntityBehavior.OnLocalMoveAnimationFinished
    public bool ForceEnableUpperBodyLayer;

    private void Awake()
    {
        TraversalAnimator = GetComponent<PlayerTraversalAnimator>();
        _animSpeedController = new AnimationSpeedController(extractAnimationTimings, _animator);

        AnimatorTurnParameterHash = Animator.StringToHash("Turn");
        _baseLayerData.ActionIdHash = Animator.StringToHash("BaseActionID");
        _baseLayerData.ActionStartTriggerHash = Animator.StringToHash("BaseActionStartTrigger");
        _baseLayerData.ActionEndTriggerHash = Animator.StringToHash("BaseActionEndTrigger");
        _upperLayerData.ActionIdHash = Animator.StringToHash("UpperActionID");
        _upperLayerData.ActionStartTriggerHash = Animator.StringToHash("UpperActionStartTrigger");
        _upperLayerData.ActionEndTriggerHash = Animator.StringToHash("UpperActionEndTrigger");
        AnimatorDeployableStateIdHash = Animator.StringToHash("DeployableStateID");
        AnimatorDeployableChangedTriggerHash = Animator.StringToHash("DeployableChangedTrigger");
        AnimatorIsMovingHash = Animator.StringToHash("IsMoving");
        AnimatorNoneStateHash = Animator.StringToHash("None");
        AnimatorHitHash = Animator.StringToHash("Hit");
        AnimatorInCombatHash = Animator.StringToHash("InCombat");

        // Early exit to avoid error spam in a standalone testing scene.
        if (SpacetimeService.conn == null)
        {
            return;
        }

        SpacetimeService.conn.Db.PlayerActionState.OnUpdate += PlayerActionState_OnUpdate;
        SpacetimeService.conn.Db.EntityAttackStartEvent.OnInsert += EntityAttackStartEvent_OnInsert;
        SpacetimeService.conn.Db.ExtractStartEvent.OnInsert += ExtractStartEvent_OnInsert;
        SpacetimeService.conn.Db.CraftInitiateStartEvent.OnInsert += CraftInitiateStartEvent_OnInsert;
        SpacetimeService.conn.Db.CraftContinueStartEvent.OnInsert += CraftContinueStartEvent_OnInsert;
        SpacetimeService.conn.Db.ProjectSiteAdvanceProjectStartEvent.OnInsert += ProjectSiteAdvanceProjectStartEvent_OnInsert;
        SpacetimeService.conn.Db.TerraformStartEvent.OnInsert += TerraformStartEvent_OnInsert;
        SpacetimeService.conn.Db.BuildingRepairStartEvent.OnInsert += BuildingRepairStartEvent_OnInsert;
        SpacetimeService.conn.Db.BuildingDeconstructStartEvent.OnInsert += BuildingDeconstructStartEvent_OnInsert;
        SpacetimeService.conn.Db.ClaimResupplyStartEvent.OnInsert += ClaimResupplyStartEvent_OnInsert;
        SpacetimeService.conn.Db.EmpireResupplyNodeStartEvent.OnInsert += EmpireResupplyNodeStartEvent_OnInsert;
        SpacetimeService.conn.Db.ItemConvertStartEvent.OnInsert += ItemConvertStartEvent_OnInsert;
        SpacetimeService.conn.Db.EmoteStartEvent.OnInsert += EmoteStartEvent_OnInsert;
        SpacetimeService.conn.Db.DeployableDeployStartEvent.OnInsert += DeployableDeployStartEvent_OnInsert;
        SpacetimeService.conn.Db.DeployableStoreStartEvent.OnInsert += DeployableStoreStartEvent_OnInsert;
        SpacetimeService.conn.Db.PlaceablePlaceStartEvent.OnInsert += PlaceablePlaceStartEvent_OnInsert;
        SpacetimeService.conn.Db.PlaceableInteractStartEvent.OnInsert += PlaceableInteractStartEvent_OnInsert;
        SpacetimeService.conn.Db.PavingPlaceTileStartEvent.OnInsert += PavingPlaceTileStartEvent_OnInsert;
        SpacetimeService.conn.Db.PavingDestroyTileStartEvent.OnInsert += PavingDestroyTileStartEvent_OnInsert;
        SpacetimeService.conn.Db.PillarShapingPlacePillarStartEvent.OnInsert += PillarShapingPlacePillarStartEvent_OnInsert;
        SpacetimeService.conn.Db.PillarShapingDestroyStartEvent.OnInsert += PillarShapingDestroyStartEvent_OnInsert;
        SpacetimeService.conn.Db.PlayerClimbStartEvent.OnInsert += PlayerClimbStartEvent_OnInsert;
        SpacetimeService.conn.Db.PlayerTeleportHomeStartEvent.OnInsert += PlayerTeleportHomeStartEvent_OnInsert;
        SpacetimeService.conn.Db.PlayerTeleportWaystoneStartEvent.OnInsert += PlayerTeleportWaystoneStartEvent_OnInsert;
        SpacetimeService.conn.Db.ProspectStartEvent.OnInsert += ProspectStartEvent_OnInsert;
        SpacetimeService.conn.Db.SleepEvent.OnInsert += SleepEvent_OnInsert;
        SpacetimeService.conn.Db.SetHomeEvent.OnInsert += SetHomeEvent_OnInsert;
        SpacetimeService.conn.Db.PlayerDeathStartEvent.OnInsert += PlayerDeathStartEvent_OnInsert;
        SpacetimeService.conn.Db.ThreatState.OnInsert += ThreatStateOnInsert;
        SpacetimeService.conn.Db.ThreatState.OnDelete += ThreatStateOnDelete;
    }

    private void Start()
    {
        RootMotion = GetComponent<RootMotionManager>();
    }

    private void OnDestroy()
    {
        if (_player != null && _player.IsLocalPlayer)
        {
            TreeTopVisibility.SetChoppingTarget(0);
        }

        SpacetimeService.conn.Db.PlayerActionState.OnUpdate -= PlayerActionState_OnUpdate;
        SpacetimeService.conn.Db.EntityAttackStartEvent.OnInsert -= EntityAttackStartEvent_OnInsert;
        SpacetimeService.conn.Db.ExtractStartEvent.OnInsert -= ExtractStartEvent_OnInsert;
        SpacetimeService.conn.Db.CraftInitiateStartEvent.OnInsert -= CraftInitiateStartEvent_OnInsert;
        SpacetimeService.conn.Db.CraftContinueStartEvent.OnInsert -= CraftContinueStartEvent_OnInsert;
        SpacetimeService.conn.Db.ProjectSiteAdvanceProjectStartEvent.OnInsert -= ProjectSiteAdvanceProjectStartEvent_OnInsert;
        SpacetimeService.conn.Db.TerraformStartEvent.OnInsert -= TerraformStartEvent_OnInsert;
        SpacetimeService.conn.Db.BuildingRepairStartEvent.OnInsert -= BuildingRepairStartEvent_OnInsert;
        SpacetimeService.conn.Db.BuildingDeconstructStartEvent.OnInsert -= BuildingDeconstructStartEvent_OnInsert;
        SpacetimeService.conn.Db.ClaimResupplyStartEvent.OnInsert -= ClaimResupplyStartEvent_OnInsert;
        SpacetimeService.conn.Db.EmpireResupplyNodeStartEvent.OnInsert -= EmpireResupplyNodeStartEvent_OnInsert;
        SpacetimeService.conn.Db.ItemConvertStartEvent.OnInsert -= ItemConvertStartEvent_OnInsert;
        SpacetimeService.conn.Db.EmoteStartEvent.OnInsert -= EmoteStartEvent_OnInsert;
        SpacetimeService.conn.Db.DeployableDeployStartEvent.OnInsert -= DeployableDeployStartEvent_OnInsert;
        SpacetimeService.conn.Db.DeployableStoreStartEvent.OnInsert -= DeployableStoreStartEvent_OnInsert;
        SpacetimeService.conn.Db.PlaceablePlaceStartEvent.OnInsert -= PlaceablePlaceStartEvent_OnInsert;
        SpacetimeService.conn.Db.PlaceableInteractStartEvent.OnInsert -= PlaceableInteractStartEvent_OnInsert;
        SpacetimeService.conn.Db.PavingPlaceTileStartEvent.OnInsert -= PavingPlaceTileStartEvent_OnInsert;
        SpacetimeService.conn.Db.PavingDestroyTileStartEvent.OnInsert -= PavingDestroyTileStartEvent_OnInsert;
        SpacetimeService.conn.Db.PillarShapingPlacePillarStartEvent.OnInsert -= PillarShapingPlacePillarStartEvent_OnInsert;
        SpacetimeService.conn.Db.PillarShapingDestroyStartEvent.OnInsert -= PillarShapingDestroyStartEvent_OnInsert;
        SpacetimeService.conn.Db.PlayerClimbStartEvent.OnInsert -= PlayerClimbStartEvent_OnInsert;
        SpacetimeService.conn.Db.PlayerTeleportHomeStartEvent.OnInsert -= PlayerTeleportHomeStartEvent_OnInsert;
        SpacetimeService.conn.Db.PlayerTeleportWaystoneStartEvent.OnInsert -= PlayerTeleportWaystoneStartEvent_OnInsert;
        SpacetimeService.conn.Db.ProspectStartEvent.OnInsert -= ProspectStartEvent_OnInsert;
        SpacetimeService.conn.Db.SleepEvent.OnInsert -= SleepEvent_OnInsert;
        SpacetimeService.conn.Db.SetHomeEvent.OnInsert -= SetHomeEvent_OnInsert;
        SpacetimeService.conn.Db.PlayerDeathStartEvent.OnInsert -= PlayerDeathStartEvent_OnInsert;
        SpacetimeService.conn.Db.ThreatState.OnInsert -= ThreatStateOnInsert;
        SpacetimeService.conn.Db.ThreatState.OnDelete -= ThreatStateOnDelete;
    }

    private void Update()
    {
        _animSpeedController.Update();
        // Read the mount's swimming state for every rider, including passengers and remote players.
        _animator.SetBool(AnimatorMountSwimmingHash, _player.Deployable?.IsSwimming ?? false);

        // Only "unmute" this upperbody layer while we move.
        // If we start an attack, then move, this will make the base layer go into a running state, and the upperbody will be unmuted and take over.
        // If we're running, attack, and stop moving during the attack, we only want to mute the upper body once the attack anim's done.
        if (_animator.GetBool(AnimatorIsMovingHash) || ForceEnableUpperBodyLayer)
        {
            _animator.SetLayerWeight(UpperBodyWhileMovingLayer, 1.0f);
        }
        else if (_animator.GetCurrentAnimatorStateInfo(UpperBodyWhileMovingLayer).shortNameHash == AnimatorNoneStateHash
                 && !_animator.IsInTransition(UpperBodyWhileMovingLayer))
        {
            _animator.SetLayerWeight(UpperBodyWhileMovingLayer, 0.0f);
        }

        _baseLayerData.CurrentAnimation.Tick();
        _upperLayerData.CurrentAnimation.Tick();
        PrevAnimationTimestampSec = Time.realtimeSinceStartupAsDouble;
    }

    private void PlayerActionState_OnUpdate(EventContext dbEvent, PlayerActionState oldValue, PlayerActionState newValue)
    {
        if (_player == null || newValue.EntityId != _player.EntityId) return;

        _animSpeedController.UpdateFromStateUpdate(dbEvent, oldValue, newValue);

        if (newValue.LastActionResult != PlayerActionResult.Success)
        {
            var animator = GetAnimator(newValue.ActionType);

            if (newValue.LastActionResult == PlayerActionResult.Cancel && animator != null)
            {
                if (animator is DeathAnimator)
                {
                    Debug.LogError("Attempting to cancel a death animation, this should not happen");
                    return;
                }
                else
                {
                    CancelLayer(animator.Layer);
                }
            }

            EndRequest(oldValue.ActionType);
            return;
        }
        else if (newValue.ActionType == PlayerActionType.None)
        {
            var playEndAnimation = oldValue.ActionType != PlayerActionType.InteractPlaceable;
            EndRequest(oldValue.ActionType, playEndAnimation);
            return;
        }

        if (_player.IsLocalPlayer && (newValue.ActionType == PlayerActionType.PlayerMove || newValue.ActionType == PlayerActionType.DeployableMove))
        {
            return; //Local moves are predicted and use AnimateEvent
        }

        ulong target = 0;
        if (dbEvent.Event is SpacetimeDB.Event<Reducer>.Reducer reducer)
        {
            switch (reducer.ReducerEvent.Reducer)
            {
                case Reducer.AttackStart args:
                    target = args.Request.DefenderEntityId;
                    break;
                case Reducer.Attack args:
                    // Don't animate the outcome
                    return;
                case Reducer.ExtractStart args:
                    target = args.Request.TargetEntityId;
                    break;
                case Reducer.Extract args:
                    // Don't animate the outcome
                    return;
            }

            AnimateReducerStart(reducer.ReducerEvent.Reducer, newValue.ActionType, newValue.Layer, target);
        }
    }

    private void EntityAttackStartEvent_OnInsert(EventContext _, EntityAttackStartEvent actionEvent) => AnimateRemoteStart(actionEvent.Request.AttackerEntityId, new Reducer.AttackStart(actionEvent.Request), PlayerActionType.Attack, actionEvent.Request.DefenderEntityId);

    private void ExtractStartEvent_OnInsert(EventContext _, ExtractStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.ExtractStart(actionEvent.Request), PlayerActionType.Extract, actionEvent.Request.TargetEntityId);

    private void CraftInitiateStartEvent_OnInsert(EventContext _, CraftInitiateStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.CraftInitiateStart(actionEvent.Request), PlayerActionType.Craft, 0);

    private void CraftContinueStartEvent_OnInsert(EventContext _, CraftContinueStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.CraftContinueStart(actionEvent.Request), PlayerActionType.Craft, 0);

    private void ProjectSiteAdvanceProjectStartEvent_OnInsert(EventContext _, ProjectSiteAdvanceProjectStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.ProjectSiteAdvanceProjectStart(actionEvent.Request), PlayerActionType.Build, actionEvent.Request.OwnerEntityId);

    private void TerraformStartEvent_OnInsert(EventContext _, TerraformStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.TerraformStart(actionEvent.Request), PlayerActionType.Terraform, 0);

    private void BuildingRepairStartEvent_OnInsert(EventContext _, BuildingRepairStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.BuildingRepairStart(actionEvent.Request), PlayerActionType.RepairBuilding, actionEvent.Request.BuildingEntityId);

    private void BuildingDeconstructStartEvent_OnInsert(EventContext _, BuildingDeconstructStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.BuildingDeconstructStart(actionEvent.Request), PlayerActionType.Deconstruct, actionEvent.Request.BuildingEntityId);

    private void ClaimResupplyStartEvent_OnInsert(EventContext _, ClaimResupplyStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.ClaimResupplyStart(actionEvent.Request), PlayerActionType.ResupplyClaim, actionEvent.Request.BuildingEntityId);

    private void EmpireResupplyNodeStartEvent_OnInsert(EventContext _, EmpireResupplyNodeStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.EmpireResupplyNodeStart(actionEvent.Request), PlayerActionType.ResupplyEmpireNode, actionEvent.Request.BuildingEntityId);

    private void ItemConvertStartEvent_OnInsert(EventContext _, ItemConvertStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.ItemConvertStart(actionEvent.Request), PlayerActionType.ConvertItems, 0);

    private void EmoteStartEvent_OnInsert(EventContext _, EmoteStartEvent actionEvent)
    {
        var actionType = EmoteDesc.Get(actionEvent.Request.EmoteId)?.AllowWhileMoving == true
            ? PlayerActionType.MobileEmote
            : PlayerActionType.StationaryEmote;
        AnimateRemoteStart(actionEvent.ActorId, new Reducer.EmoteStart(actionEvent.Request), actionType, 0);
    }

    private void DeployableDeployStartEvent_OnInsert(EventContext _, DeployableDeployStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.DeployableDeployStart(actionEvent.Request), PlayerActionType.DeployDeployable, 0);

    private void DeployableStoreStartEvent_OnInsert(EventContext _, DeployableStoreStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.DeployableStoreStart(actionEvent.Request), PlayerActionType.StoreDeployable, actionEvent.Request.DeployableEntityId);

    private void PlaceablePlaceStartEvent_OnInsert(EventContext _, PlaceablePlaceStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.PlaceablePlaceStart(actionEvent.Request), PlayerActionType.PlacePlaceable, 0);

    private void PlaceableInteractStartEvent_OnInsert(EventContext _, PlaceableInteractStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.PlaceableInteractStart(actionEvent.Request), PlayerActionType.InteractPlaceable, actionEvent.Request.TargetEntityId);

    private void PavingPlaceTileStartEvent_OnInsert(EventContext _, PavingPlaceTileStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.PavingPlaceTileStart(actionEvent.Request), PlayerActionType.PaveTile, 0);

    private void PavingDestroyTileStartEvent_OnInsert(EventContext _, PavingDestroyTileStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.PavingDestroyTileStart(actionEvent.Request), PlayerActionType.DestroyPaving, 0);

    private void PillarShapingPlacePillarStartEvent_OnInsert(EventContext _, PillarShapingPlacePillarStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.PillarShapingPlacePillarStart(actionEvent.Request), PlayerActionType.PlacePillarShaping, 0);

    private void PillarShapingDestroyStartEvent_OnInsert(EventContext _, PillarShapingDestroyStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.PillarShapingDestroyStart(actionEvent.Request), PlayerActionType.DestroyPillarShaping, 0);

    private void PlayerClimbStartEvent_OnInsert(EventContext _, PlayerClimbStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.PlayerClimbStart(actionEvent.Request), PlayerActionType.Climb, 0);

    private void PlayerTeleportHomeStartEvent_OnInsert(EventContext _, PlayerTeleportHomeStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.PlayerTeleportHomeStart(actionEvent.Request), PlayerActionType.Teleport, 0);

    private void PlayerTeleportWaystoneStartEvent_OnInsert(EventContext _, PlayerTeleportWaystoneStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.PlayerTeleportWaystoneStart(actionEvent.Request), PlayerActionType.Teleport, 0);

    private void ProspectStartEvent_OnInsert(EventContext _, ProspectStartEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.ProspectStart(actionEvent.ProspectingId, actionEvent.Timestamp), PlayerActionType.Prospect, 0);

    private void SleepEvent_OnInsert(EventContext _, SleepEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.Sleep(actionEvent.Request), PlayerActionType.Sleep, 0);

    private void SetHomeEvent_OnInsert(EventContext _, SetHomeEvent actionEvent) => AnimateRemoteStart(actionEvent.ActorId, new Reducer.SetHome(actionEvent.Request), PlayerActionType.SetHome, actionEvent.Request.TargetEntityId);

    private void PlayerDeathStartEvent_OnInsert(EventContext _, PlayerDeathStartEvent actionEvent)
    {
        if (_player == null || _player.EntityId != actionEvent.ActorId)
        {
            return;
        }

        if (_player.IsLocalPlayer)
        {
            var movement = _player._mobileEntityBehavior;
            movement.StopMoveNoCheck(movement.LocalFloatCoordinates);
            movement.ClearMoveCompleteCallback();
            ShouldStopMoveNextFrame = false;
            TraversalAnimator.CancelBlockingTransition();
            TraversalAnimator.StopMove();
            LocalPlayerAction.ClearPath();
        }

        AnimateReducerStart(new Reducer.PlayerDeathStart(actionEvent.Timer), PlayerActionType.Death, PlayerActionLayer.Base, 0);
    }

    private void AnimateRemoteStart(ulong actorId, Reducer reducer, PlayerActionType actionType, ulong target)
    {
        if (_player == null || _player.IsLocalPlayer || _player.EntityId != actorId)
        {
            return;
        }

        AnimateReducerStart(reducer, actionType, actionType.GetLayer(), target);
    }

    private void AnimateReducerStart(Reducer reducer, PlayerActionType actionType, PlayerActionLayer layer, ulong target)
    {
        var animator = GetAnimator(actionType);
        if (animator == null || !animator.Animates(reducer))
        {
            return;
        }

        var data = GetData(layer);
        var targetChanged = data.CurrentAnimationTarget != target;
        data.CurrentAnimationTarget = target;
        AnimateEventInternal(reducer, animator, targetChanged);
    }

    private void ThreatStateOnDelete(EventContext dbEvent, ThreatState deletedvalue)
    {
        //These handlers stay subscribed for a moment after the player they animate has been destroyed,
        //so ThreatState traffic for anyone else still reaches them with no player left to compare against.
        if (_player == null)
        {
            return;
        }
        if (deletedvalue.TargetEntityId != _player.EntityId && deletedvalue.OwnerEntityId != _player.EntityId)
        {
            return;
        }

        Animator.SetBool(AnimatorInCombatHash, _player.InCombat);
    }

    private void ThreatStateOnInsert(EventContext dbEvent, ThreatState insertedvalue)
    {
        if (_player == null)
        {
            return;
        }
        if (insertedvalue.TargetEntityId != _player.EntityId && insertedvalue.OwnerEntityId != _player.EntityId)
        {
            return;
        }

        Animator.SetBool(AnimatorInCombatHash, _player.InCombat);
    }

    public void EndRequest(PlayerActionType playerActionType, bool playEndAnimation = false)
    {
        var animator = GetAnimator(playerActionType);
        if (animator == null)
        {
            return;
        }

        var currentAnimator = GetData(animator.Layer).CurrentAnimator;
        if (currentAnimator != null)
        {
            if (currentAnimator != animator)
            {
                return;
            }

            EndCurrentAnimator(animator.Layer, playEndAnimation);
        }

        StopAnimationLoop(animator);
    }

    public void EndRequest(ReducerEventContext ev)
    {
        var animator = GetAnimator(ev);
        if (animator == null)
        {
            return;
        }

        var currentAnimator = GetData(animator.Layer).CurrentAnimator;

        if (currentAnimator != null)
        {
            if (currentAnimator != animator)
            {
                return;
            }

            EndCurrentAnimator(animator.Layer);
        }

        StopAnimationLoop(animator);
    }

    public void EndRequest(Reducer reducer)
    {
        var animator = GetAnimator(reducer);
        if (animator == null)
        {
            return;
        }

        var currentAnimator = GetData(animator.Layer).CurrentAnimator;

        if (currentAnimator != null)
        {
            if (currentAnimator != animator)
            {
                return;
            }

            EndCurrentAnimator(animator.Layer);
        }

        StopAnimationLoop(animator);
    }

    public void CancelRequest(ReducerEventContext ev)
    {
        var animator = GetAnimator(ev);
        if (animator == null)
        {
            return;
        }

        var currentAnimator = GetData(animator.Layer).CurrentAnimator;

        if (currentAnimator != null)
        {
            var playerAnimation = GetData(currentAnimator.Layer).CurrentAnimation;
            playerAnimation?.Cancel();
        }

        EndRequest(ev);
    }

    public void CancelRequest(Reducer reducer)
    {
        var animator = GetAnimator(reducer);
        if (animator == null)
        {
            return;
        }

        var currentAnimator = GetData(animator.Layer).CurrentAnimator;

        if (currentAnimator != null)
        {
            var playerAnimation = GetData(currentAnimator.Layer).CurrentAnimation;
            playerAnimation?.Cancel();
        }

        EndRequest(reducer);
    }

    public void CancelAll()
    {
        CancelLayer(PlayerActionLayer.Base);
        CancelLayer(PlayerActionLayer.UpperBody);
    }

    public void CancelLayer(PlayerActionLayer layer)
    {
        if (layer == PlayerActionLayer.Base && _baseLayerData.CurrentAnimator != null)
        {
            //Climbing should not be cancelled, otherwise we keep climbing forever
            if (_baseLayerData.CurrentAnimator is ClimbAnimator)
            {
                return;
            }
        }

        var stage = QuestChainManager.Instance.ActiveChains.FirstOrDefault()?.GetCurrentStage();
        if (stage != null && stage.id == _extractionStage.id)
        {
            // Hack - ends our gathering animation on the extraction step of onboarding.
            EndCurrentAnimator(layer, true);
        }

        for (int i = 0; i < Animators.Length; i++)
        {
            if (Animators[i].Layer == layer)
            {
                StopAnimationLoop(Animators[i]);
            }
        }

        StopAnimation(layer);

        // Make sure we end blocking transtions here as well
        if (layer == PlayerActionType.PlayerMove.GetLayer())
        {
            TraversalAnimator.EndBlockingTransition();
        }
    }

    public void CancelProgressBar(PlayerActionLayer layer)
    {
        StopProgressBar(layer);
    }

    public void AnimateEvent(Reducer reducer, float duration)
    {
        //We still need this method for "move prediction"
        var animator = GetAnimator(reducer);
        GetData(animator.Layer).CurrentAnimationTarget = 0;
        AnimateEventInternal(reducer, animator, false);
    }

    private void AnimateEventInternal(Reducer reducer, AbstractPlayerActionAnimator animator, bool targetChanged)
    {
        if (animator == null)
        {
            return;
        }

        var data = GetData(animator.Layer);
        var resetGroundedState = true;
        if (data.CurrentAnimator != null)
        {
            if (reducer is Reducer.PlayerMove)
            {
                // If we are moving and we get a new move request don't reset animator state to grounded
                if (data.CurrentAnimator.Animates(reducer))
                {
                    resetGroundedState = false;
                }
            }

            if (data.CurrentAnimator != animator)
            {
                EndCurrentAnimator(animator.Layer);
            }
        }

        if (_player.EntityId == Player.LocalEntityId && animator.LocalPlayerOutcomeWasCancelled(reducer))
        {
            data.CurrentAnimator = null;
            return;
        }

        if (!IsAnimatorLooping(animator) || targetChanged)
        {
            StopAnimation(animator.Layer, resetGroundedState);
            animator.BeforeAnimate(reducer, _player, _animator);
            var animationCoroutine = animator.Animate(reducer, _player, _animator);
            data.CurrentAnimation.Play(this, animator, _player, _animator, animationCoroutine);
        }

        if (Player.IsLocal(_player.EntityId))
        {
            // Restart progress bar
            var progressBarInfo = animator.ProgressBar(reducer, _player);
            if (progressBarInfo.HasValue)
            {
                AnimateProgressBar(progressBarInfo.Value.description, progressBarInfo.Value.seconds, animator.Layer);
            }
        }

        data.CurrentAnimator = animator;
    }

    private void AnimateProgressBar(string actionName, float seconds, PlayerActionLayer layer)
    {
        GetData(layer).IsTimedActionInProgress = true;

        OnTimedActionStart?.Invoke(actionName, seconds);
    }

    private AbstractPlayerActionAnimator GetAnimator(ReducerEventContext ev)
    {
        for (var i = 0; i != Animators.Length; ++i)
        {
            var animator = Animators[i];
            if (animator.Animates(ev))
            {
                return animator;
            }
        }

        return null;
    }

    private AbstractPlayerActionAnimator GetAnimator(Reducer reducer)
    {
        for (var i = 0; i != Animators.Length; ++i)
        {
            var animator = Animators[i];
            if (animator.Animates(reducer))
            {
                return animator;
            }
        }

        return null;
    }

    private AbstractPlayerActionAnimator GetAnimator(PlayerActionType type)
    {
        for (var i = 0; i != Animators.Length; ++i)
        {
            var animator = Animators[i];
            if (animator.Animates(type))
            {
                return animator;
            }
        }

        return null;
    }

    public void ResetGroundedState()
    {
        _animator.SetFloat(AnimatorTurnParameterHash, 0f);
    }

    public void ForceIdle()
    {
        _animator.SetFloat(AnimatorTurnParameterHash, 0f);
        _animator.ResetTrigger(_baseLayerData.ActionStartTriggerHash);
        _animator.ResetTrigger(_upperLayerData.ActionStartTriggerHash);
        _animator.ResetTrigger(AnimatorDeployableChangedTriggerHash);
        _animator.SetInteger(_baseLayerData.ActionIdHash, 0);
        _animator.SetInteger(_upperLayerData.ActionIdHash, 0);
        _animator.SetInteger(AnimatorDeployableStateIdHash, 0);
        _animator.Play("Walk.Idle");
    }

    private void StopProgressBar(PlayerActionLayer layer)
    {
        var data = GetData(layer);
        if (!data.IsTimedActionInProgress)
        {
            return;
        }

        data.IsTimedActionInProgress = false;

        OnTimedActionEnd?.Invoke();
    }

    private void StopAnimation(PlayerActionLayer layer, bool resetGroundedState = true)
    {
        if (resetGroundedState)
        {
            ResetGroundedState();
        }

        GetData(layer).CurrentAnimation.Cancel();
        StopProgressBar(layer);
    }

    public void StartAnimationLoop(AbstractPlayerActionAnimator animator)
    {
        GetData(animator.Layer).LoopingAnimators.Remove(animator);
        GetData(animator.Layer).LoopingAnimators.Add(animator);
    }

    public void StopAnimationLoop(AbstractPlayerActionAnimator animator)
    {
        if (GetData(animator.Layer).LoopingAnimators.Remove(animator) &&
            animator is ExtractAnimator && _player.IsLocalPlayer)
        {
            TreeTopVisibility.SetChoppingTarget(0);
        }
    }

    public bool IsAnimatorLooping(AbstractPlayerActionAnimator animator)
    {
        return GetData(animator.Layer).LoopingAnimators.Contains(animator);
    }

    public void TriggerHit()
    {
        _animator.SetTrigger(AnimatorHitHash);
    }

    public bool IsPlayingAnimation(string animation)
    {
        return _animator.GetCurrentAnimatorStateInfo(0).IsName(animation);
    }

    private void EndCurrentAnimator(PlayerActionLayer layer, bool playEndAnimation = false)
    {
        var data = GetData(layer);
        if (playEndAnimation)
        {
            TriggerActionEnd(layer);
        }
        else
        {
            Animator.SetInteger(data.ActionIdHash, 0);
        }

        _player.EquipmentRendering.HandEquipmentSetActive(true);
        data.CurrentAnimator = null;
        data.IsActionEnding = true;
    }

    public void TransitionEnded()
    {
        EndCurrentAnimator(PlayerActionLayer.Base, false);
    }

    public void PlayActionAnimation(AnimatedPlayerAction action, PlayerActionLayer layer)
    {
        var data = GetData(layer);

        var curAction = (AnimatedPlayerAction)Animator.GetInteger(data.ActionIdHash);
        var wasPrevActionEnding = data.IsActionEnding;

        Animator.ResetTrigger(data.ActionEndTriggerHash);
        data.IsActionEnding = false;

        Animator.SetInteger(data.ActionIdHash, (int)action);
        if (action != AnimatedPlayerAction.None && (curAction != action || wasPrevActionEnding))
        {
            Animator.SetTrigger(data.ActionStartTriggerHash);
        }
    }

    public void TriggerActionEnd(PlayerActionLayer layer)
    {
        var data = GetData(layer);

        //Trigger action end animation for actions that use it
        if (!data.IsActionEnding)
        {
            Animator.SetTrigger(data.ActionEndTriggerHash);
            data.IsActionEnding = true;
        }
    }

    public void SetDeployableAnimatorValues(Player player, DeployableEntity deployable)
    {
        var deployableState = deployable?.GetPlayerInDeployableState(player) ?? PlayerDeployableAnimation.None;
        _animator.SetBool(AnimatorMountSwimmingHash, deployable?.IsSwimming ?? false);
        _animator.SetInteger(AnimatorDeployableStateIdHash, (int)deployableState);
        _animator.SetTrigger(AnimatorDeployableChangedTriggerHash);
    }

    public void TriggerStopMoveNextFrame()
    {
        //This is a hack. See comment in MobileEntityBehavior.OnLocalMoveAnimationFinished
        if (!_player.IsLocalPlayer)
        {
            throw new Exception("This should only be called for local players");
        }

        ShouldStopMoveNextFrame = true;
        StartCoroutine(StopMoveNextFrameCoroutine());
    }

    private IEnumerator StopMoveNextFrameCoroutine()
    {
        yield return null;
        if (ShouldStopMoveNextFrame)
        {
            TraversalAnimator.SetTargetSpeed(0f);
            TraversalAnimator.StopMove();
            if (_player.ShouldContinueMoveAnimation)
            {
                _player.StopMove();
            }

            ShouldStopMoveNextFrame = false;
        }
    }

    private AnimatorData GetData(PlayerActionLayer layer)
    {
        return layer switch
        {
            PlayerActionLayer.Base => _baseLayerData,
            PlayerActionLayer.UpperBody => _upperLayerData,
            _ => throw new ArgumentOutOfRangeException(nameof(layer), layer, null)
        };
    }
}