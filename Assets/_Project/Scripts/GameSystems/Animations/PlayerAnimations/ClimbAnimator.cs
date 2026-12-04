using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.Spacetime;
using UnityEngine;
using System.Linq;
using BitCraft;
using SpacetimeDB;

public class ClimbAnimator : AbstractPlayerActionAnimator
{
    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.Climb;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.PlayerClimbStart;
    }

    abstract class AbstractClimbAnimation
    {
        public abstract IEnumerator Animate(PlayerClimbRequest request, Player player, Animator animator, PlayerActionLayer layer);
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.Climb.GetLayer();
    }

    private static readonly Dictionary<ClimbController.ClimbType, AbstractClimbAnimation> ClimbAnimations = new Dictionary<ClimbController.ClimbType, AbstractClimbAnimation>()
    {
        { ClimbController.ClimbType.Hoist1, new NonLoopingClimbAnimation(AnimatedPlayerAction.ClimbUpHoist1, 18f / 24f) },
        { ClimbController.ClimbType.Hoist2, new NonLoopingClimbAnimation(AnimatedPlayerAction.ClimbUpHoist2, 18f / 24f) },
        { ClimbController.ClimbType.ClimbUp, new ClimbUpAnimation() },

        { ClimbController.ClimbType.Down1, new NonLoopingClimbAnimation(AnimatedPlayerAction.ClimbDownDrop1, 18f / 24f) },
        { ClimbController.ClimbType.Down2, new NonLoopingClimbAnimation(AnimatedPlayerAction.ClimbDownDrop2, 18f / 24f) },
        { ClimbController.ClimbType.Down1Swim, new NonLoopingClimbAnimation(AnimatedPlayerAction.ClimbDownDrop1Swim, 25f / 24f) },
        { ClimbController.ClimbType.ClimbDown, new ClimbDownAnimation() },
    };

    class NonLoopingClimbAnimation : AbstractClimbAnimation
    {
        private readonly AnimatedPlayerAction ActionId;
        private readonly float Duration;

        public NonLoopingClimbAnimation(AnimatedPlayerAction actionId, float duration)
        {
            ActionId = actionId;
            Duration = duration;
        }

        public override IEnumerator Animate(PlayerClimbRequest request, Player player, Animator animator, PlayerActionLayer layer)
        {
            var startPosition = TerrainChunks.PlayerSurfacePosition(request.Origin.Coordinates);
            var targetPosition = TerrainChunks.PlayerSurfacePosition(request.Destination.Coordinates);

            player.Animator.TraversalAnimator.OnHoistStart();
            player.Animator.RootMotion.StartAnimationWithDynamicVerticalMotion(ActionId, targetPosition.y - startPosition.y);

            yield return AnimationUtil.RunSimultaneously(
                AnimationUtil.TurnToFaceLinear(targetPosition, player.transform, animator),
                AnimationUtil.SlideToPosition(startPosition, player.transform));
            player.Animator.PlayActionAnimation(ActionId, layer);
            yield return new WaitForSeconds(Duration);
        }
    }

    class ClimbDownAnimation : AbstractClimbAnimation
    {
        public override IEnumerator Animate(PlayerClimbRequest request, Player player, Animator animator, PlayerActionLayer layer)
        {
            var startPosition = TerrainChunks.PlayerSurfacePosition(request.Origin.Coordinates);
            var targetPosition = TerrainChunks.PlayerSurfacePosition(request.Destination.Coordinates);

            const float END_CLIMB_VERTICAL_MOTION = 0.5f;
            const float END_CLIMB_SWIM_VERTICAL_MOTION = 0.4f;
            const float END_CLIMB_DURATION = 8f / 24f;

            Log.Verbose($"Start climb down from {startPosition} to {targetPosition}");

            // face TOWARDS cliff, player will turn around as part of the animation
            yield return AnimationUtil.RunSimultaneously(
                AnimationUtil.TurnToFaceLinear(targetPosition, player.transform, animator),
                AnimationUtil.SlideToPosition(startPosition, player.transform));

            var targetTile = LargeHexTile.FromPosition(targetPosition, player.State.CoordinatesFloat.Dimension);
            var inWater = TerrainChunks.ShouldSwimOnTile(targetTile);
            player.Animator.PlayActionAnimation(AnimatedPlayerAction.ClimbDownStart, layer);

            float endOffset = inWater ? END_CLIMB_SWIM_VERTICAL_MOTION : END_CLIMB_VERTICAL_MOTION;
            Log.Verbose($"In water: {inWater}, end offset: {endOffset}");
            do
            {
                yield return null;
            }
            while (player.transform.position.y - endOffset > targetPosition.y + 0.01f);

            //Ensure player is at exact distance from bottom of the cliff
            var pos = player.transform.position;
            pos.y = targetPosition.y + endOffset;
            player.transform.position = pos;

            if (inWater)
            {
                player.Animator.PlayActionAnimation(AnimatedPlayerAction.ClimbDownEndSwim, layer);
            }
            else
            {
                player.Animator.PlayActionAnimation(AnimatedPlayerAction.ClimbDownEnd, layer);
            }
            yield return new WaitForSeconds(END_CLIMB_DURATION);

            //Ensure player elevation matches the tile they're standing on
            pos = player.transform.position;
            pos.y = targetPosition.y;
            player.transform.position = pos;
        }
    }

    class ClimbUpAnimation : AbstractClimbAnimation
    {
        public override IEnumerator Animate(PlayerClimbRequest request, Player player, Animator animator, PlayerActionLayer layer)
        {
            var startPosition = TerrainChunks.PlayerSurfacePosition(request.Origin.Coordinates);
            var targetPosition = TerrainChunks.PlayerSurfacePosition(request.Destination.Coordinates);

            Log.Verbose($"Start climb up from {startPosition} to {targetPosition}");

            const float END_CLIMB_VERTICAL_MOTION = 7.06f;
            const float END_CLIMB_DURATION = 18f / 24f;
            // face towards cliff
            yield return AnimationUtil.RunSimultaneously(
                AnimationUtil.TurnToFaceLinear(targetPosition, player.transform, animator),
                AnimationUtil.SlideToPosition(startPosition, player.transform));

            // play climb up start and wait for root motion
            var inWater = TerrainChunks.ShouldSwimOnTile(player.LargeHexTileCoordinates);
            if (inWater)
            {
                player.Animator.PlayActionAnimation(AnimatedPlayerAction.ClimbUpStartFromSwim, layer);
            }
            else
            {
                player.Animator.PlayActionAnimation(AnimatedPlayerAction.ClimbUpStart, layer);
            }

            Log.Verbose($"In water: {inWater}");
            do
            {
                yield return null;
            }
            while (player.transform.position.y + END_CLIMB_VERTICAL_MOTION < targetPosition.y - 0.01f);

            //Ensure player is at exact distance from top of the cliff
            var pos = player.transform.position;
            pos.y = targetPosition.y - END_CLIMB_VERTICAL_MOTION;
            player.transform.position = pos;

            player.Animator.PlayActionAnimation(AnimatedPlayerAction.ClimbUpEnd, layer);
            yield return new WaitForSeconds(END_CLIMB_DURATION);

            //Ensure player elevation matches the tile they're standing on
            pos = player.transform.position;
            pos.y = targetPosition.y;
            player.transform.position = pos;
        }
    }

    private static PlayerClimbRequest LastLocalRequest;

    public override IEnumerator Animate(Reducer reducer, Player player, Animator animator)
    {
        if (!(reducer is Reducer.PlayerClimbStart red))
        {
            yield break;
        }

        var climbType = (ClimbController.ClimbType)red.Request.ClimbType;

        player.Animator.TraversalAnimator.OnClimbStart(red.Request.Destination.Coordinates.ParentLargeTile);

        if (ClimbAnimations.TryGetValue(climbType, out var animation))
        {
            if (player.IsLocalPlayer)
            {
                LocalPlayerAction.BlockMovement = true;
                LastLocalRequest = red.Request;
                player.Animator.TraversalAnimator.OnBlockingTransitionEnded += LocalPlayer_TraversalAnimator_OnBlockingTransitionEnded;
            }

            yield return animation.Animate(red.Request, player, animator, Layer);
        }
        else
        {
            Debug.LogError("Missing animation for climb type " + climbType);
        }

        player.Animator.TraversalAnimator.OnClimbEnd();
        player.UpdateSwim();

        if (player.IsLocalPlayer)
        {
            //Wait for animation to finish
            while (LastLocalRequest != null)
            {
                yield return null;
            }
        }
    }

    public override void OnEnd(Player player, Animator animator, bool completed)
    {
        try
        {
            throw new Exception();
        }
        catch (Exception e)
        {
            Log.Verbose($"ClimbAnimator.OnEnd completed: {completed}. Stacktrace: {e.StackTrace}");
        }

        base.OnEnd(player, animator, completed);

        if (player.IsLocalPlayer & !completed)
        {
            Player.Local.Animator.TraversalAnimator.OnBlockingTransitionEnded -= LocalPlayer_TraversalAnimator_OnBlockingTransitionEnded;
        }
    }

    private void LocalPlayer_TraversalAnimator_OnBlockingTransitionEnded()
    {
        Log.Verbose($"ClimbAnimator.OnBlockingTransitionEnded completed");

        var player = Player.Local;
        var traversalAnimator = player.Animator.TraversalAnimator;

        traversalAnimator.OnBlockingTransitionEnded -= LocalPlayer_TraversalAnimator_OnBlockingTransitionEnded;
        LocalPlayerAction.BlockMovement = false;
        RequestManager.Shared.ClimbEnd(LastLocalRequest.Origin, player.transform.position, (ClimbController.ClimbType)LastLocalRequest.ClimbType);
        LastLocalRequest = null;

        if (!player.ShouldContinueMoveAnimation)
        {
            traversalAnimator.SetTargetSpeed(0f);
            traversalAnimator.StopMove();
        }
    }
}