using System.Collections;
using BitCraft.Spacetime;
using UnityEngine;

public class RepairBuildingAnimator : AbstractPlayerActionAnimator
{
    public override bool IsLoopingAnimator => true;


    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.RepairBuilding;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.BuildingRepairStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.RepairBuilding.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }
        return !RequestManager.Shared.IsQueued(PlayerActionType.RepairBuilding);
    }

    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {
        var request = ((Reducer.BuildingRepairStart)reducer).Request;
        var coord = GameState.Coordinates(request.BuildingEntityId);
        return (AnimatedPlayerAction.HammeringWall, 0f, coord.ToCenterPosition(), null);
    }
}