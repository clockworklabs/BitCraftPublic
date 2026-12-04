using System;
using System.Collections;
using BitCraft;
using BitCraft.Spacetime;
using UnityEngine;

public class DeployableMoveAnimator : AbstractPlayerActionAnimator
{
    private static int AnimatorIsRunningHash;

    static DeployableMoveAnimator()
    {
        AnimatorIsRunningHash = Animator.StringToHash("IsRunning");
    }

    public override bool Animates(ReducerEventContext ev)
    {
        return ev.Event.Reducer is Reducer.DeployableMove;
    }

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.DeployableMove;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.DeployableMove;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.DeployableMove.GetLayer();
    }

    public override IEnumerator Animate(Reducer reducer, Player player, Animator animator)
    {
        // Disable running when pulling cart (or moving any kind of vehicle)
        player.Animator.Animator.SetBool(AnimatorIsRunningHash, false);

        var request = (reducer as Reducer.DeployableMove)?.Request;
        if (request == null || player.Deployable == null)
        {
            yield break;
        }

        player.Animator.TraversalAnimator.SetTargetSpeed((request.Origin.Coordinates.ToCenterPositionVector2() - request.Destination.Coordinates.ToCenterPositionVector2()).magnitude / request.Duration, 0f);

        if (player.transform.parent != null) // note: getting often a callstack with a nullref on line 51. It's possible that the remote player left its vehicle before the end of the move animator
        {
            // Turn back instantly towards the slot's heading to avoid fighting coroutines.
            player.transform.forward = player.transform.parent.forward;
        }

        yield return new WaitForSeconds(request.Duration);
    }

    public override void OnEnd(Player player, Animator animator, bool completed)
    {
        if (!player.Deployable?.MobileEntity.HasMoreMoveSegments ?? false)
        {
            if (!player.IsLocalPlayer || !(PlayerActionController.Shared.HoldMove && WasdController.IsMoving))
            {
                player.Animator.TraversalAnimator
                    .SetTargetSpeed(0f, 0.05f); //Shouldn't be instant as this could be "new move" canceling "old move"
            }
        }
    }
}