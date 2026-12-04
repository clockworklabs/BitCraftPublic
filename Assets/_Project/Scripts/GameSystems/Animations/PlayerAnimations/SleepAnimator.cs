using System.Collections;
using BitCraft.Spacetime;
using UnityEngine;

public class SleepAnimator : AbstractPlayerActionAnimator
{
    public override bool IsLoopingAnimator => true;

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.Sleep;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.Sleep;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.Sleep.GetLayer();
    }

    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {
        return (AnimatedPlayerAction.Sleep, 0f, null, null);
    }
}