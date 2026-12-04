using System.Collections;
using BitCraft.Spacetime;
using UnityEngine;

public class DeathAnimator : AbstractPlayerActionAnimator
{
    public override bool IsLoopingAnimator => true;

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.Death;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.PlayerDeathStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.Death.GetLayer();
    }

    public override void EnableToolOverride(EventContext ev, Player player)
    {
        player.EnableToolOverride(false, PlayerActionLayer.Base);
        player.EnableToolOverride(false, PlayerActionLayer.UpperBody);
    }

    public override void EnableToolOverride(Reducer reducer, Player player)
    {
        player.EnableToolOverride(false, PlayerActionLayer.Base);
        player.EnableToolOverride(false, PlayerActionLayer.UpperBody);
    }

    public override void OnEnd(Player player, Animator animator, bool completed)
    {
        // Don't exit this animation if Death is cancelled. Because it can't - it means it was a queued operation that shouldn't happen.
    }

    public override ProgressBarInfo? ProgressBar(Reducer reducer, Player player)
    {
        var duration = ParametersDesc.Values.RespawnSeconds;
        return new ProgressBarInfo { seconds = duration, description = "Knocked Out!" };
    }

    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {
        return (AnimatedPlayerAction.Death, 0f, null, null);
    }
}