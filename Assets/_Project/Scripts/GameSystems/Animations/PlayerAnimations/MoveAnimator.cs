using System.Collections;
using System.Collections.Generic;
using BitCraft;
using BitCraft.Spacetime;
using UnityEngine;

//There's currently a lot of commented out code in this file. I left it here either because it's a WIP feature that shouldn't be enabled yet (WASD) or for reference. Will clean this file up once animation rework is finished
public class MoveAnimator : AbstractPlayerActionAnimator
{
    private static int AnimatorVisualSwimWeightHash;
    private static int AnimatorIsSwimmingHash;
    private static int AnimatorIsRunningHash;
    private static int AnimatorTriggerWalkSwimTransitionHash;
    private static int AnimatorTriggerTurnHash;
    private static int AnimatorTurnGradualHash;

    static MoveAnimator()
    {
        AnimatorVisualSwimWeightHash = Animator.StringToHash("VisualSwimWeight");
        AnimatorIsSwimmingHash = Animator.StringToHash("IsSwimming");
        AnimatorIsRunningHash = Animator.StringToHash("IsRunning");
        AnimatorTriggerWalkSwimTransitionHash = Animator.StringToHash("TriggerWalkSwimTransition");
        AnimatorTriggerTurnHash = Animator.StringToHash("TriggerTurn");
        AnimatorTurnGradualHash = Animator.StringToHash("TurnGradual");
    }

    public override bool Animates(ReducerEventContext ev)
    {
        return ev.Event.Reducer is Reducer.PlayerMove;
    }

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.PlayerMove;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.PlayerMove;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.PlayerMove.GetLayer();
    }

    private readonly float _turnSpeed = 560f;

    public const float STEP_UP_DURATION = 12f / 24f;
    public const float HOIST_DROP_DURATION = 18f / 24f;
    public const float SWIM_HOIST_DURATION = 19f / 24f;
    public const float WALK_TO_SWIM_DURATION = 21f / 24f;
    public const float DOWN1_SWIM_DURATION = 25f / 24f;

    private static readonly Dictionary<WorldPathFinder.MoveType, AnimatedPlayerAction> HoistAnimations =
        new Dictionary<WorldPathFinder.MoveType, AnimatedPlayerAction>()
    {
        { WorldPathFinder.MoveType.StepUp, AnimatedPlayerAction.ClimbStepUp },
        { WorldPathFinder.MoveType.Down1, AnimatedPlayerAction.ClimbDownDrop1 },
        { WorldPathFinder.MoveType.Down1Swim, AnimatedPlayerAction.ClimbDownDrop1Swim },
        { WorldPathFinder.MoveType.Hoist1, AnimatedPlayerAction.ClimbUpHoist1 },
    };

    public override void BeforeAnimate(Reducer reducer, Player player, Animator animator)
    {
        if (reducer is not Reducer.PlayerMove playerMoveReducer)
        {
            return;
        }

        //This is a hack. Input is processed AFTER coroutines run, but BEFORE animator update.
        //So there is more than a frame after HTM issues transition request before animator responds and sets "blocking transition" flag.
        //To prevent HTM from issuing multiple transitions (and jittering character animation), we manually set blocking transition here.
        WorldPathFinder.MoveType moveType = (WorldPathFinder.MoveType)playerMoveReducer.Request.MoveType;
        bool isBlockingTransition = moveType != WorldPathFinder.MoveType.Walk && moveType != WorldPathFinder.MoveType.FinishMove && moveType != WorldPathFinder.MoveType.None;
        if (isBlockingTransition)
        {
            player.Animator.TraversalAnimator.StartBlockingTransition();
        }
    }

    public override IEnumerator Animate(Reducer reducer, Player player, Animator animator)
    {
        if (reducer is not Reducer.PlayerMove playerMoveReducer)
        {
            yield break;
        }

        var request = playerMoveReducer.Request;
        WorldPathFinder.MoveType moveType = (WorldPathFinder.MoveType)request.MoveType;
        var startPosition = player.transform.position - FloatingOriginManager.Offset.Data;
        var target = request.Destination.Coordinates;
        var targetPosition = TerrainChunks.Position(target, false) - FloatingOriginManager.Offset.Data;
        targetPosition.y = TerrainChunks.PlayerSurfaceElevation(target.ParentLargeTile);
        var targetOnSamePlane = targetPosition;
        targetOnSamePlane.y = startPosition.y;
        //float waterLevel;
        var traversalAnimator = player.Animator.TraversalAnimator;

        // instantly turn towards targetPosition
        var move = targetOnSamePlane - startPosition;
        var turnAmount = Mathf.Atan2(move.x, move.z) * 180f / Mathf.PI;
        turnAmount = Mathf.DeltaAngle(player.transform.localRotation.eulerAngles.y, turnAmount);
        var targetTurn = player.transform.localRotation.eulerAngles.y + turnAmount;
        //float prevTurn = animator.GetFloat(AnimatoTurnGradualgHash);
        //animator.SetFloat("Turn", turnAmount); //TODO WASD
        //animator.SetTrigger(AnimatorTriggerTurnHash);
        //player.transform.localRotation = Quaternion.Euler(0, targetTurn, 0);

        if (moveType == WorldPathFinder.MoveType.StepUp || moveType == WorldPathFinder.MoveType.Down1 ||
            moveType == WorldPathFinder.MoveType.Hoist1)
        {
            player.transform.localRotation = Quaternion.Euler(0, targetTurn, 0);
            traversalAnimator.OnHoistStart();
            var startElevation = TerrainChunks.PlayerSurfaceElevation(request.Origin.Coordinates.ParentLargeTile);
            var anim = HoistAnimations[moveType];
            player.Animator.RootMotion.StartAnimationWithDynamicVerticalMotion(anim, targetPosition.y - startElevation);
            player.Animator.PlayActionAnimation(anim, Layer);

            //var centerPos = new Vector3((targetPosition.x + startPosition.x) / 2, targetPosition.y, (targetPosition.z + startPosition.z) / 2);
            //var direction = targetPosition - startPosition;
            //direction.y = 0;
            //direction = direction.normalized;
            //centerPos += direction;
            //var handOffset = new Vector3(direction.z, 0f, -direction.x);
            //handOffset *= 0.5f;
            //Quaternion handRotation = Quaternion.LookRotation(Vector3.up, direction); //This will make palm face down
            //player.IKManager.SetHandIKTargets(centerPos - handOffset, handRotation, centerPos + handOffset, handRotation);

            yield return new WaitForSeconds(moveType == WorldPathFinder.MoveType.StepUp
                ? STEP_UP_DURATION
                : HOIST_DROP_DURATION);
            //player.transform.position = targetPosition;
            player.Animator.TransitionEnded();
            yield break;
        }
        else if (moveType == WorldPathFinder.MoveType.WalkSwimTransition)
        {
            player.transform.localRotation = Quaternion.Euler(0, targetTurn, 0);
            traversalAnimator.OnWalkSwimTransition(target.ParentLargeTile);
            bool isSwimming = animator.GetBool(AnimatorIsSwimmingHash);
            if (!isSwimming)
            {
                targetPosition.y = TerrainChunks.GetWaterLevel(target.ParentLargeTile);
            }

            var startElevation = player.transform.position.y;
            player.Animator.RootMotion.StartAnimationWithDynamicVerticalMotion(AnimatedPlayerAction.WalkSwimTransition, targetPosition.y - startElevation);
            player.Animator.PlayActionAnimation(AnimatedPlayerAction.Move, Layer);
            animator.SetBool(AnimatorIsRunningHash, !request.IsRpWalk);

            animator.SetTrigger(AnimatorTriggerWalkSwimTransitionHash);
            yield return new WaitForSeconds(isSwimming ? SWIM_HOIST_DURATION : WALK_TO_SWIM_DURATION);
            animator.ResetTrigger(AnimatorTriggerWalkSwimTransitionHash);

            //player.transform.position = targetPosition;
            player.Animator.TransitionEnded();
            yield break;
        }
        else if (moveType == WorldPathFinder.MoveType.Down1Swim)
        {
            player.transform.localRotation = Quaternion.Euler(0, targetTurn, 0);
            var startElevation = player.transform.position.y;
            targetPosition.y = TerrainChunks.GetWaterLevel(target.ParentLargeTile);
            player.Animator.RootMotion.StartAnimationWithDynamicVerticalMotion(AnimatedPlayerAction.ClimbDownDrop1Swim,
                targetPosition.y - startElevation);
            animator.SetBool(AnimatorIsRunningHash, !request.IsRpWalk);

            traversalAnimator.OnHoistStart();
            player.Animator.PlayActionAnimation(AnimatedPlayerAction.ClimbDownDrop1Swim, Layer);
            animator.SetBool(AnimatorIsSwimmingHash, true);
            yield return new WaitForSeconds(DOWN1_SWIM_DURATION);

            //player.transform.position = targetPosition;
            player.Animator.TransitionEnded();
            yield break;
        }
        else if (moveType == WorldPathFinder.MoveType.SwimHoist)
        {
            player.transform.localRotation = Quaternion.Euler(0, targetTurn, 0);
            traversalAnimator.OnClimbStart(target.ParentLargeTile);
            bool isSwimming = animator.GetBool(AnimatorIsSwimmingHash);
            var startElevation = player.transform.position.y;
            player.Animator.RootMotion.StartAnimationWithDynamicVerticalMotion(AnimatedPlayerAction.ClimbHoistSwim,
                targetPosition.y - startElevation);
            animator.SetBool(AnimatorIsSwimmingHash, !isSwimming);
            player.Animator.PlayActionAnimation(AnimatedPlayerAction.ClimbHoistSwim, Layer);

            yield return new WaitForSeconds(SWIM_HOIST_DURATION); //TODO
                                                                  //player.transform.position = targetPosition;
            player.Animator.TransitionEnded();
            yield break;
        }

        Vector3 directionToTarget = targetOnSamePlane - player.transform.position + FloatingOriginManager.Offset.Data;
        var targetDistanceSqr = directionToTarget.sqrMagnitude;
        var targetDistance = Mathf.Sqrt(targetDistanceSqr);
        directionToTarget.Normalize();

        //var startTime = Time.time - Time.deltaTime; //Subbing deltatime ensures we start moving on the same frame
        const float IDLE_TO_WALK_SPEEDUP_DURATION = 0.1f;
        const float IDLE_TO_RUN_SPEEDUP_DURATION = 0.3f;
        const float MOVE_STOP_DURATION = 0.3f;
        float speedUpInterpolationDuration = request.IsRpWalk ? IDLE_TO_WALK_SPEEDUP_DURATION : IDLE_TO_RUN_SPEEDUP_DURATION;
        float duration = player == Player.Local ? request.Duration : request.Duration + 0.1f; //Prevent remote players from starting and stopping between move segments
        float targetSpeed = targetDistance / duration;

        if (traversalAnimator.CurrentSpeed > targetSpeed)
        {
            speedUpInterpolationDuration = 0f; //Walking off pavement should instantly slow you down, otherwise move validation fails
        }
        const float slowDownInterpolationDuration = MOVE_STOP_DURATION;

        player.Animator.PlayActionAnimation(AnimatedPlayerAction.Move, Layer);
        traversalAnimator.StartMove(!request.IsRpWalk);
        traversalAnimator.SetTargetSpeed(targetSpeed, speedUpInterpolationDuration);

        //float walkElevation = player.transform.position.y;
        float distance;
        bool isSlowingDown = false;
        while (true)
        {
            //TODO WASD
            //var rotationDiff = targetTurn - player.transform.localRotation.eulerAngles.y;
            //const float MAX_TURN = 10;
            //rotationDiff = Mathf.Clamp(rotationDiff, -MAX_TURN, MAX_TURN);
            //float rotationNormalized = rotationDiff / MAX_TURN;
            //float turnLerped = Mathf.Lerp(prevTurn, rotationNormalized, 0.15f);
            //animator.SetFloat(AnimatoTurnGradualgHash, turnLerped);
            //prevTurn = turnLerped;

            //var elapsedTime = Time.time - startTime;

            // Update animation target position for current state
            //var nextPosition2 = Vector2.Lerp(startPosition.xz(), targetOnSamePlane.xz(), elapsedTime / request.Duration);
            //var nextPosition = new Vector3(nextPosition2.x, player.transform.position.y, nextPosition2.y);
            var playerPos = player.transform.position - FloatingOriginManager.Offset.Data;
            float deltaTime = player.AnimationDeltaTime;
            var nextPosition = playerPos + directionToTarget * traversalAnimator.CurrentSpeed * deltaTime;
            nextPosition.y = playerPos.y;

            // calculate degrees we need to turn to face target
            playerPos.y = targetOnSamePlane.y;
            move = player.transform.InverseTransformDirection(targetOnSamePlane - playerPos);
            move = Vector3.ProjectOnPlane(move, Vector3.up);
            turnAmount = Mathf.Atan2(move.x, move.z);

            // turn towards targetPosition
            player.transform.Rotate(0, turnAmount * _turnSpeed * deltaTime, 0);

            //var tile = LargeHexTile.FromPosition(nextPosition, target.Dimension);
            //waterLevel = TerrainChunks.GetWaterLevel(LargeHexTile.FromPosition(nextPosition, target.Dimension));
            //var elevation = HexTerrainUtil.GetElevation(nextPosition);
            //if (elevation <= waterLevel - SWIM_MIN_DEPTH) //Swimming
            //{
            //    float visualSwimWeight = animator.GetFloat(AnimatorVisualSwimWeightHash);
            //    player.transform.position = new Vector3(player.transform.position.x, Mathf.Lerp(walkElevation, waterLevel, visualSwimWeight), player.transform.position.z);
            //}
            //else //Not swimming
            //{
            //    walkElevation = elevation;
            //    player.transform.position = new Vector3(player.transform.position.x, Mathf.Lerp(player.transform.position.y, elevation, Time.deltaTime * 20f), player.transform.position.z);
            //}

            //Elevation is updated in PlayerTraversalAnimator.LateUpdate
            player.transform.position = nextPosition + FloatingOriginManager.Offset.Data;

            distance = (nextPosition - startPosition).xz().magnitude;

            if (!isSlowingDown)
            {
                var startSlowingDown = !player.ShouldContinueMoveAnimation &&
                                       !(PlayerActionController.Shared.HoldMove || WasdController.IsMoving) &&
                                       targetDistance - distance < traversalAnimator.CurrentSpeed / 2f * 0.9f * slowDownInterpolationDuration;
                if (startSlowingDown)
                {
                    player.Animator.TraversalAnimator.SetTargetSpeed(2f, slowDownInterpolationDuration);
                    player.Animator.TraversalAnimator.StartTransitionToIdle();
                    isSlowingDown = true;
                }
            }

            if (distance >= targetDistance)
            {
                break;
            }

            yield return null;
        }

        if (!player.ShouldContinueMoveAnimation)
        {
            player.transform.position = targetPosition + FloatingOriginManager.Offset.Data;
        }
    }

    public override void OnEnd(Player player, Animator animator, bool completed)
    {
        player.UpdateSwim(false);
        if (!player.ShouldContinueMoveAnimation)
        {
            if (!player.IsLocalPlayer || !(PlayerActionController.Shared.HoldMove || WasdController.IsMoving))
            {
                player.Animator.TraversalAnimator
                    .SetTargetSpeed(0f, 0.05f); //Shouldn't be instant as this could be "new move" canceling "old move"
                player.Animator.TraversalAnimator.StopMove();
            }
        }

        if (player.IsLocalPlayer && completed)
        {
            player._mobileEntityBehavior.OnLocalMoveAnimationFinished();
        }
    }
}
