using System.Collections;
using BitCraft.Spacetime;
using UnityEngine;
using BitCraft;

// Keeping this file alive for now in case we want to do something with cargos.
// This could be refitted into ItemDropAnimator.

public class SpawnCargoAnimator : AbstractPlayerActionAnimator
{
    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.SpawnCargo;
    }

    public override bool Animates(Reducer reducer)
    {
        return false;// reducer is Reducer.CargoSpawnStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.SpawnCargo.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }
        return !RequestManager.Shared.IsQueued(PlayerActionType.SpawnCargo);
    }

    public override ProgressBarInfo? ProgressBar(Reducer reducer, Player player)
    {
        return new ProgressBarInfo
        {
            seconds = player.BaseActionState.DurationFloat,
            description = "Placing Cargo"
        };
    }

    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {
        /*
        if (player.IsSwimming)
        {
            return default;
        }

        var request = ((Reducer.CargoSpawnStart)reducer).Request;
        var coordinates = (SmallHexTile)request.Coordinates;

        if (MainSceneController.Shared.EntityIsVisible(coordinates))
        {
            var cargoDesc = CargoDesc.Get(player.State.CargoId);
            var startAnimation = cargoDesc.DropAnimationStart;

            return (GetActionForAnimationStateName(startAnimation), cargoDesc.PlaceTime, coordinates.ToCenterPosition());
        }
        */
        return default;
    }
}