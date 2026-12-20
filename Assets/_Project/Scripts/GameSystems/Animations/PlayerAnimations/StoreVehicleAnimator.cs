using BitCraft.Spacetime;
using UnityEngine;

public class StoreDeployableAnimator : AbstractPlayerActionAnimator
{
    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.StoreDeployable;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.DeployableStoreStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.StoreDeployable.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }
        return !RequestManager.Shared.IsQueued(PlayerActionType.StoreDeployable);
    }

    public override ProgressBarInfo? ProgressBar(Reducer reducer, Player player)
    {
        var request = ((Reducer.DeployableStoreStart)reducer).Request;
        var deployableName = DeployableCollectibleState.TryGet(request.DeployableEntityId, out var deployableState) &&
                             DeployableDesc.TryGet(deployableState.DeployableDescId, out var deployable)
            ? deployable.Name
            : "Deployable";

        return new ProgressBarInfo
        {
            seconds = player.BaseActionState.DurationFloat,
            description = $"{{0}} {{1}}|~{(request.Remotely ? "Recovering" : "Storing")}|~{deployableName}"
        };
    }

    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {
        if (player.IsSwimming)
        {
            return default;
        }

        var request = ((Reducer.DeployableStoreStart)reducer).Request;
        var deployableCoord = GameState.CoordinatesFloat(request.DeployableEntityId);

        return (request.Remotely ? AnimatedPlayerAction.None : AnimatedPlayerAction.Craft,
            player.BaseActionState.DurationFloat, request.Remotely ? null : deployableCoord.ToCenterPosition(), null);
    }
}