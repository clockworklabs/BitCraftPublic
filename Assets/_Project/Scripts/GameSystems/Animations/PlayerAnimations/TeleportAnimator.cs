using System.Collections;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.VFX;
using UnityEngine;

public class TeleportAnimator : AbstractPlayerActionAnimator
{
    private const float TeleportEndClipLength = 1.708f;
    private const float ExtraWaitTime = 1.0f;

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.Teleport;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.PlayerTeleportHomeStart or Reducer.PlayerTeleportWaystoneStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.Teleport.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }
        return !RequestManager.Shared.IsQueued(PlayerActionType.Teleport);
    }

    public override void OnEnd(Player player, Animator animator, bool completed)
    {
        VfxEvents.RaiseTeleportCancelEvent(player.EntityId);
    }

    public override ProgressBarInfo? ProgressBar(Reducer reducer, Player player)
    {
        var teleportLocation = reducer switch
        {
            Reducer.PlayerTeleportHomeStart => " Home",
            Reducer.PlayerTeleportWaystoneStart => " to Waystone",
            _ => "",
        };

        return new ProgressBarInfo
        {
            seconds = player.BaseActionState.DurationFloat,
            description = $"Teleporting{{0}}|~{teleportLocation}"
        };
    }

    public override IEnumerator Animate(Reducer reducer, Player player, Animator animator)
    {
        player.UpdateSpeed();

        var toHome = reducer is Reducer.PlayerTeleportHome;
        var totalTime = toHome
            ? ParametersDesc.Values.TeleportChannelTimeHome
            : ParametersDesc.Values.TeleportChannelTimeWaystone;
        var timeToEndClip = totalTime - TeleportEndClipLength - ExtraWaitTime;

        VfxEvents.RaiseTeleportStartEvent(player.EntityId);
        if (!player.IsSwimming)
        {
            player.Animator.PlayActionAnimation(AnimatedPlayerAction.Teleport, Layer);
        }
        yield return new WaitForSeconds(timeToEndClip);

        VfxEvents.RaiseTeleportEndEvent(player.EntityId);
        if (!player.IsSwimming)
        {
            player.Animator.TriggerActionEnd(Layer);
        }
        yield return new WaitForSeconds(TeleportEndClipLength + ExtraWaitTime);
    }
}