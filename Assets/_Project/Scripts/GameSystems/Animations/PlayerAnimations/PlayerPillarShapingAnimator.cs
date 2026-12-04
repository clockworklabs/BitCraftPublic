using BitCraft;
using BitCraft.Spacetime;
using UnityEngine;

public class PlayerPillarShapingAnimator : AbstractPlayerActionAnimator
{
    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.PlacePillarShaping ||
            playerActionType == PlayerActionType.DestroyPillarShaping;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.PillarShapingPlacePillarStart or Reducer.PillarShapingDestroyStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.PlacePillarShaping.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }
        return !RequestManager.Shared.IsQueued(PlayerActionType.PlacePillarShaping) &&
            !RequestManager.Shared.IsQueued(PlayerActionType.DestroyPillarShaping);
    }

    public override ProgressBarInfo? ProgressBar(Reducer reducer, Player player)
    {
        if (reducer is Reducer.PillarShapingPlacePillarStart)
        {
            var placeRequest = ((Reducer.PillarShapingPlacePillarStart)reducer).Request;
            return new ProgressBarInfo
            {
                seconds = player.BaseActionState.DurationFloat,
                description = $"Placing Pillar Decorations"
            };
        }
        var destroyRequest = ((Reducer.PillarShapingDestroyStart)reducer).Request;
        return new ProgressBarInfo
        {
            seconds = player.BaseActionState.DurationFloat,
            description = $"Destroying Pillar Decorations"
        };
    }

    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {
        SmallHexTile coord;
        if (reducer is Reducer.PillarShapingPlacePillarStart)
        {
            var placeRequest = ((Reducer.PillarShapingPlacePillarStart)reducer).Request;
            coord = ((LargeHexTile)placeRequest.Coordinates).CenterTile;
        }
        else
        {
            var destroyRequest = ((Reducer.PillarShapingDestroyStart)reducer).Request;
            coord = ((LargeHexTile)destroyRequest.Coordinates).CenterTile;
        }
        return (AnimatedPlayerAction.Craft, player.BaseActionState.DurationFloat, coord.ToCenterPosition(), null);
    }
}