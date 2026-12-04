using System.Collections.Generic;
using BitCraft.Spacetime;
using UnityEngine;
using System.Linq;
using BitCraft;

[RequireComponent(typeof(Animator))]
public class PlayerTraversalAnimator : MonoBehaviour
{
    [Tooltip("How changes in player's Y position get gradually applied. Values should start at 0 and end at 1, keys control duration")]
    public AnimationCurve ElevationChangeAnimationCurve;
    private float ElevationChangeAnimationCurveDuration = -1f;

    private Animator animator;
    private Player player;

    private static int AnimatorSpeedParameterHash;
    private static int AnimatorIsSwimmingParameterHash;
    private static int AnimatorIsRunningParameterHash;
    private static int AnimatorIsMovingParameterHash;
    private static int AnimatorVisualSwimWeightHash;
    private static int AnimatorMovementSpeedMultiplierHash;

    private float SpeedLerpTimeStart;
    private float SpeedLerpDuration;
    private float StartSpeed;
    private float TargetSpeed;
    public float CurrentSpeed { get; private set; }

    public bool IsMoving { get; private set; }
    private bool IsRunning;
    public bool IsClimbing { get; private set; }
    private bool WasClimbing;
    private bool IsInWalkSwimTransition; //TODO This is a hack because these animations don't have root motion
    private bool IsInWalkRunTransition; //Needed to maintain previous speed until transition finishes
    public bool IsPlayingBlockingTransition { get; private set; }

    private LargeHexTile CurTile;

    //TODO these can be local vars
    private float WaterLevel;
    private float WaterDepth;
    private float Elevation;
    private bool IsSwimming;

    private float ElevationStart;
    private float ElevationTarget;
    private float WalkElevation;
    private float ElevationCheckTimer;
    private float ElevationChangeStartTime;
    private float ElevationDiff;

    public event System.Action OnBlockingTransitionEnded;

    //Max speed animator can animate
    private const float ANIMATION_BAKED_WALK_SPEED = 13f; //Actual animation is 12f
    private const float ANIMATION_BAKED_RUN_SPEED = 22f; //Actual animation is 14.56f
    //private const float ANIMATION_BAKED_RUN_FAST_SPEED = 22f; //Actual animation is 24.7f
    private const float ANIMATION_BAKED_SWIM_SPEED = 8.95f;
    private const float ANIMATION_BAKED_SWIM_FAST_SPEED = 12.23f;

    public const float SPEED_INTERPOLATION_DURATION = 0.2f;




    static PlayerTraversalAnimator()
    {
        AnimatorSpeedParameterHash = Animator.StringToHash("Forward");
        AnimatorIsSwimmingParameterHash = Animator.StringToHash("IsSwimming");
        AnimatorIsRunningParameterHash = Animator.StringToHash("IsRunning");
        AnimatorIsMovingParameterHash = Animator.StringToHash("IsMoving");
        AnimatorVisualSwimWeightHash = Animator.StringToHash("VisualSwimWeight");
        AnimatorMovementSpeedMultiplierHash = Animator.StringToHash("MovementSpeedMultiplier");
    }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        player = GetComponentInParent<Player>();
    }

    public void Init()
    {
        if (player == null) return;

        ElevationChangeAnimationCurveDuration = ElevationChangeAnimationCurve.keys.Select((a) => a.time).Max();

        CurTile = player.FloatCoordinates.ParentLargeTile;
        var p = player.transform.position;
        ElevationStart = ElevationTarget = p.y;
        Player_OnPlayerLocalXZPositionChanged(player, p, p);

        TerrainChunkState.ElevationChanged += TerrainChunk_ElevationChanged;
        player.OnPlayerLocalXZPositionChanged += Player_OnPlayerLocalXZPositionChanged;
        player.OnPlayerLargeTileChanged += Player_OnPlayerLargeTileChanged;
        player.OnDeployableChanged += Player_OnDeployableChanged;

        WalkElevation = player.transform.position.y;
    }

    private void OnDestroy()
    {
        if (player == null) return;
        TerrainChunkState.ElevationChanged -= TerrainChunk_ElevationChanged;
        player.OnPlayerLocalXZPositionChanged -= Player_OnPlayerLocalXZPositionChanged;
        player.OnPlayerLargeTileChanged -= Player_OnPlayerLargeTileChanged;
        player.OnDeployableChanged -= Player_OnDeployableChanged;
    }

    public void StartMove(bool isRunning)
    {
        WasClimbing = IsClimbing;
        IsClimbing = false;
        IsInWalkSwimTransition = false;

        if (isRunning != IsRunning || animator.GetBool(AnimatorIsRunningParameterHash) != IsRunning)
        {
            if (IsMoving)
            {
                IsInWalkRunTransition = true;
            }
            animator.SetBool(AnimatorIsRunningParameterHash, isRunning);
        }
        if (!IsMoving)
        {
            animator.SetBool(AnimatorIsMovingParameterHash, true);
        }

        IsRunning = isRunning;
        IsMoving = true;
    }

    public void StopMove()
    {
        if (IsMoving)
        {
            IsMoving = false;
            animator.SetBool(AnimatorIsMovingParameterHash, false);
        }
    }

    public void StartTransitionToIdle()
    {
        if (IsMoving)
        {
            IsMoving = false;
            animator.SetBool(AnimatorIsMovingParameterHash, false);
        }
    }

    public void OnClimbStart(LargeHexTile targetTile)
    {
        //"Dedicated" climb action
        IsClimbing = true;
        IsInWalkSwimTransition = false;
        IsMoving = false;
        animator.SetBool(AnimatorIsMovingParameterHash, false);
        ElevationTarget = TerrainChunks.PlayerSurfaceElevation(targetTile);
    }

    public void OnClimbEnd()
    {
        IsClimbing = false;
    }

    public void OnHoistStart()
    {
        //Hop/drop that's part of pathfinding
        IsClimbing = true;
        IsInWalkSwimTransition = false;
        IsMoving = true;
        animator.SetBool(AnimatorIsMovingParameterHash, true);
    }

    public void OnWalkSwimTransition(LargeHexTile targetTile)
    {
        //TODO This is a hack because these animations don't have root motion
        IsInWalkSwimTransition = true;
        IsClimbing = false;
        ElevationStart = player.transform.position.y;
        ElevationTarget = TerrainChunks.PlayerSurfaceElevation(targetTile);
        ElevationCheckTimer = 1f;
        IsMoving = true;
        animator.SetBool(AnimatorIsMovingParameterHash, true);
    }

    public void StartBlockingTransition()
    {
        IsPlayingBlockingTransition = true;
    }

    public void EndBlockingTransition()
    {
        IsPlayingBlockingTransition = false;
        OnBlockingTransitionEnded?.Invoke();
    }

    public void CancelBlockingTransition()
    {
        IsPlayingBlockingTransition = false;
    }

    public void OnWalkRunStateEnter()
    {
        IsInWalkRunTransition = false;
        UpdateAnimatorSpeed();
    }

    private void UpdateAnimatorSpeed()
    {
        animator.SetFloat(AnimatorSpeedParameterHash, CurrentSpeed);
        float speedMultiplier;
        if (IsSwimming)
        {
            speedMultiplier = CurrentSpeed / (IsRunning ? ANIMATION_BAKED_SWIM_FAST_SPEED : ANIMATION_BAKED_SWIM_SPEED);
        }
        else
        {
            speedMultiplier = CurrentSpeed / (IsRunning ? ANIMATION_BAKED_RUN_SPEED : ANIMATION_BAKED_WALK_SPEED);
        }
        animator.SetFloat(AnimatorMovementSpeedMultiplierHash, Mathf.Max(0.5f, speedMultiplier));
    }

    public void SetTargetSpeed(float speed, float lerpDuration = SPEED_INTERPOLATION_DURATION)
    {
        if (animator == null) //This can happen when player gets initialized while in a deployable
        {
            return;
        }

        if (Mathf.Abs(speed - CurrentSpeed) < 0.01f || lerpDuration <= 0.01f)
        {
            TargetSpeed = CurrentSpeed = speed;
            if (!IsInWalkRunTransition)
            {
                UpdateAnimatorSpeed();
            }
            return;
        }

        if (Mathf.Abs(speed - TargetSpeed) > 0.1f || lerpDuration != SpeedLerpDuration)
        {
            SpeedLerpTimeStart = Time.time - Time.deltaTime; //Start animating same frame
            SpeedLerpDuration = lerpDuration;
            StartSpeed = CurrentSpeed;
            TargetSpeed = speed;
        }
    }

    public void Reset()
    {
        SetTargetSpeed(0f);
    }

    //TODOn't
    private Vector3 PrevPosition;
    private void Update()
    {
        if (animator == null)
        {
            return; //Not initialized yet
        }

        //Speed
        if (CurrentSpeed != TargetSpeed)
        {
            //TODO currently lerpDuration is always 0, so this isn't used
            CurrentSpeed = Mathf.Lerp(StartSpeed, TargetSpeed, (Time.time - SpeedLerpTimeStart) / SpeedLerpDuration);
            UpdateAnimatorSpeed();
        }

        //Animate elevation change
        if (!IsClimbing)
        {
            if (ElevationCheckTimer > 0) //Swimming
            {
                //TODO this is a hack until walk <--> swim transitions have vertical root motion
                ElevationCheckTimer -= Time.deltaTime;
                float visualSwimWeight = animator.GetFloat(AnimatorVisualSwimWeightHash);
                var p = player.transform.position;
                p.y = Mathf.Lerp(ElevationStart, ElevationTarget, visualSwimWeight);
                player.transform.position = p;
            }
            else if (Time.time - ElevationChangeStartTime < ElevationChangeAnimationCurveDuration) //Not swimming
            {
                var p = player.transform.position;
                p.y = WalkElevation = ElevationStart + ElevationChangeAnimationCurve.Evaluate(Time.time - ElevationChangeStartTime) * ElevationDiff;
                player.transform.position = p;
            }

            //TODOn't - temporary hack to make sure player never runs in place
            bool IsTransformMoving = (transform.position - PrevPosition).magnitude > 0.01f;
            if (Time.frameCount % 10 == 0 && animator.GetBool(AnimatorIsMovingParameterHash) != IsTransformMoving)
            {
                if (IsTransformMoving)
                {
                    Log.Verbose("Player is moving, but animator thinks they aren't");
                    IsMoving = true;
                    animator.SetBool(AnimatorIsMovingParameterHash, true);
                }
                else
                {
                    Log.Verbose("Player isn't moving, but animator thinks they are");
                    IsMoving = false;
                    animator.SetBool(AnimatorIsMovingParameterHash, IsMoving);
                }
            }
            PrevPosition = transform.position;
        }
    }

    private void TerrainChunk_ElevationChanged(TerrainChunkState oldValue, TerrainChunkState newValue, EventContext dbEvent, LargeHexTile changedLargeHexTile)
    {
        if (changedLargeHexTile == CurTile)
        {
            var p = player.transform.position;
            Player_OnPlayerLocalXZPositionChanged(player, p, p);
        }
    }

    private void Player_OnPlayerLargeTileChanged(Player player, LargeHexTile prevTile, LargeHexTile newTile)
    {
        CurTile = newTile;
    }

    private void Player_OnPlayerLocalXZPositionChanged(Player player, Vector3 prevPos, Vector3 newPos)
    {
        //Since elevation changes gradually we can't simply track when player's large tile changes

        var tile = LargeHexTile.FromPosition(newPos, Dimensions.CurrentDimensionId);
        if (!TerrainChunkState.TryGet(ChunkCoordinates.FromLargeHexTile(tile), out var chunk))
        {
            return;
        }

        var index = chunk.GetIndex(tile);
        var terrainElevation = chunk.GetElevation(index);
        var waterLevelInt = chunk.GetWaterLevelInt(index);
        // The walk animation follows the visual deck; water depth still uses gameplay terrain.
        Elevation = FloatingPlatforms.IsPlatformCell(tile) ? waterLevelInt : terrainElevation;
        WaterLevel = waterLevelInt + BitCraft.HexTerrain.WATER_VISUAL_OFFSET;
        WaterDepth = Mathf.Max(0, waterLevelInt - terrainElevation);
        IsSwimming = WaterDepth >= Player.MIN_SWIM_DEPTH;

        if (!IsClimbing & !IsInWalkSwimTransition && player.Deployable == null)
        {
            if (IsSwimming)
            {
                if (!Mathf.Approximately(newPos.y, WaterLevel))
                {
                    ElevationTarget = WaterLevel;
                    ElevationCheckTimer = 1f;
                    ElevationStart = WalkElevation;
                }
            }
            else //Not swimming
            {
                ElevationCheckTimer = 0f;
                bool isAnimationInProgress = Time.time - ElevationChangeStartTime < ElevationChangeAnimationCurveDuration;
                if ((isAnimationInProgress && Mathf.Abs(Elevation - ElevationTarget) > 0.5f) || //Don't interrupt an existing transition with small changes
                    (!isAnimationInProgress && (WasClimbing || Mathf.Abs(Elevation - newPos.y) > 0.01f)))
                {
                    ElevationStart = newPos.y;
                    ElevationTarget = Elevation;
                    ElevationDiff = ElevationTarget - ElevationStart;
                    ElevationChangeStartTime = Time.time - Time.deltaTime; //Start animating on this frame
                    if (Mathf.Approximately(ElevationStart, ElevationTarget))
                    {
                        ElevationStart = ElevationTarget;
                    }
                }
                else if (isAnimationInProgress)
                {
                    //Transition already in progress. Just increase the value
                    ElevationTarget = Elevation;
                    ElevationDiff = ElevationTarget - ElevationStart;
                }
            }
        }
        WasClimbing = false;

        animator.SetBool(AnimatorIsSwimmingParameterHash, IsSwimming);
    }

    private void Player_OnDeployableChanged(Player player, DeployableEntity deployable)
    {
        if (deployable != null)
        {
            ElevationCheckTimer = 0f;
        }
    }
}
