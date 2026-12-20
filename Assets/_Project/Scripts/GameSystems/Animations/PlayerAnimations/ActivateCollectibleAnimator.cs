using System.Collections;
using BitCraft.Spacetime;
using SpacetimeDB;
using UnityEngine;

public class ActivateCollectibleAnimator : AbstractPlayerActionAnimator
{
    public override bool IsLoopingAnimator => true;

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.DeployDeployable;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.DeployableDeployStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.DeployDeployable.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }
        return !RequestManager.Shared.IsQueued(PlayerActionType.DeployDeployable);
    }

    public override ProgressBarInfo? ProgressBar(Reducer reducer, Player player)
    {
        if (!(reducer is Reducer.DeployableDeployStart))
        {
            return null;
        }

        var request = ((Reducer.DeployableDeployStart)reducer).Request;
        var collectibleIndex = request.VaultIndex;
        var collectible = VaultState.Get(player.EntityId).Collectibles[collectibleIndex];
        if (collectible.CollectibleDefinition.CollectibleType == CollectibleType.Deployable)
        {
            return new ProgressBarInfo
            {
                seconds = player.BaseActionState.DurationFloat,
                description = $"Deploying {{0}}|~{collectible.CollectibleDefinition.Name}"
            };
        }
        return null;
    }

    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {
        if (player.IsSwimming)
        {
            return default;
        }
        if (!(reducer is Reducer.DeployableDeployStart))
        {
            return default;
        }

        var request = ((Reducer.DeployableDeployStart)reducer).Request;
        var collectibleIndex = request.VaultIndex;
        var collectible = VaultState.Get(player.EntityId).Collectibles[collectibleIndex];
        if (collectible.CollectibleDefinition.CollectibleType == CollectibleType.Deployable)
        {
            return (AnimatedPlayerAction.Craft, 0f, null, null);
        }
        return default;
    }
}