using System.Collections;
using BitCraft.Spacetime;
using UnityEngine;
using BitCraft;

public class PavingAnimator : AbstractPlayerActionAnimator
{
    public override bool IsLoopingAnimator => true;

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType is PlayerActionType.PaveTile
            or PlayerActionType.DestroyPaving;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.PavingPlaceTileStart or Reducer.PavingDestroyTileStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.PaveTile.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }
        return !RequestManager.Shared.IsQueued(PlayerActionType.PaveTile) &&
               !RequestManager.Shared.IsQueued(PlayerActionType.DestroyPaving);
    }

    public override ProgressBarInfo? ProgressBar(Reducer reducer, Player player)
    {
        return new ProgressBarInfo { seconds = player.BaseActionState.DurationFloat, description = "Paving" };
    }

    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {
        var coordinates = reducer switch
        {
            Reducer.PavingPlaceTileStart red => red.Request.Coordinates,
            Reducer.PavingDestroyTileStart red => red.Request.Coordinates,
            _ => throw new System.ArgumentOutOfRangeException()
        };

        return (AnimatedPlayerAction.GatherKneeling, 0f, ((SmallHexTile)coordinates).ToCenterPosition(), null);
    }
}