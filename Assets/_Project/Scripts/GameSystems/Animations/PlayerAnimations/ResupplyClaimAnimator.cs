
using BitCraft.Spacetime;
using UnityEngine;

public class ResupplyClaimAnimator : AbstractPlayerActionAnimator
{
    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.ResupplyClaim;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.ClaimResupplyStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.ResupplyClaim.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }
        return !RequestManager.Shared.IsQueued(PlayerActionType.ResupplyClaim);
    }

    public override ProgressBarInfo? ProgressBar(Reducer reducer, Player player)
    {
        return new ProgressBarInfo
        {
            seconds = player.BaseActionState.DurationFloat,
            description = "Resupplying"
        };
    }

    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {
        var request = ((Reducer.ClaimResupplyStart)reducer).Request;
        var coord = GameState.Coordinates(request.BuildingEntityId);
        float duration = SpacetimeService.conn.Db.ParametersDesc.Version.Find(0).RepairBuildingDuration - 0.5f; //-0.5f for exit animation
        return (AnimatedPlayerAction.Craft, duration, coord.ToCenterPosition(), null);
    }
}