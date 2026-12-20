using BitCraft;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;

public class PlaceablePlaceAnimator : AbstractPlayerActionAnimator
{
    public override bool IsLoopingAnimator => true;

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.PlacePlaceable;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.PlaceablePlaceStart or Reducer.PlaceableMassPlaceStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.PlacePlaceable.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }

        return !RequestManager.Shared.IsQueued(PlayerActionType.PlacePlaceable);
    }

    public override ProgressBarInfo? ProgressBar(Reducer reducer, Player player)
    {
        return new ProgressBarInfo
        {
            seconds = player.BaseActionState.DurationFloat,
            description = "Placing"
        };
    }

    public override void EnableToolOverride(Reducer reducer, Player player)
    {
        var request = GetRequest(reducer);
        var recipe = SpacetimeService.conn.Db.PlaceablePlacementDesc.Id.Find(request.PlaceablePlacementId);
        if (recipe == null || recipe.ToolRequirements.Count == 0)
        {
            player.EnableToolOverride(false, GetLayer());
            return;
        }

        player.EnableToolOverride(recipe.ToolRequirements, 0, GetLayer());
    }

    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {
        var request = GetRequest(reducer);
        var recipe = SpacetimeService.conn.Db.PlaceablePlacementDesc.Id.Find(request.PlaceablePlacementId);
        if (recipe == null)
        {
            return default;
        }

        SmallHexTile coords = request.Coordinates;
        var startAnimation = RecipePerformance.GetWithDefault(recipe.RecipePerformanceId).animationSet.StartAnimation;

        player.EquipmentRendering.HandEquipmentSetActive(recipe.ToolRequirements.Count > 0);

        if (player.Deployable != null)
        {
            player.IKManager.EnableHandIK(false);
        }

        return (GetActionForAnimationStateName(startAnimation), 0f, coords.ToCenterPosition(), null);
    }

    private static PlayerPlaceablePlaceRequest GetRequest(Reducer reducer) => reducer switch
    {
        Reducer.PlaceableMassPlaceStart massPlace => massPlace.Request,
        Reducer.PlaceablePlaceStart place => place.Request,
        _ => null
    };

    public override void OnEnd(Player player, Animator animator, bool completed)
    {
        base.OnEnd(player, animator, completed);

        if (player.Deployable != null)
        {
            player.Animator.SetDeployableAnimatorValues(player, player.Deployable);
            player.IKManager.EnableHandIK(true);
        }
    }
}