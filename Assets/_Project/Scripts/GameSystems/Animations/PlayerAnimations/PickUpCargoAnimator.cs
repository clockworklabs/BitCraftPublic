using System.Collections;
using BitCraft.Spacetime;
using UnityEngine;

public class PickUpCargoAnimator : AbstractPlayerActionAnimator
{
    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.CargoPickUp;
    }

    public override bool Animates(Reducer reducer)
    {
        // This could be repurposed for ItemPickup
        return false;
        //        return reducer is Reducer.CargoPickUpStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.CargoPickUp.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }
        return !RequestManager.Shared.IsQueued(PlayerActionType.CargoPickUp);
    }

    public override ProgressBarInfo? ProgressBar(Reducer reducer, Player player)
    {
        return new ProgressBarInfo { seconds = player.BaseActionState.DurationFloat, description = "Picking Up Cargo" };
    }

    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {
        // This could be repurposed for ItemPickup
        /*
        if (player.IsSwimming)
        {
            return default;
        }

        var request = ((Reducer.CargoPickUpStart)reducer).Request;
        var cargoEntityId = request.CargoEntityId;
        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Cargos.ContainsKey(cargoEntityId))
        {
            var cargoState = CargoState.Get(cargoEntityId);
            var cargoDesc = CargoDesc.Get(cargoState.DescriptionId);

            var cargoCoordinates = CargoState.Coordinates(cargoEntityId);

            var startAnimation = cargoDesc.PickUpAnimationStart;

            return (GetActionForAnimationStateName(startAnimation), cargoDesc.PickUpTime,
                cargoCoordinates.ToCenterPosition());
        }
        */
        return default;
    }
}