using BitCraft.Spacetime;
using UnityEngine;
using BitCraft.StaticData;

public class DeconstructAnimator : AbstractPlayerActionAnimator
{
    public override bool IsLoopingAnimator => true;

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.Deconstruct;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.BuildingDeconstructStart;
    }

    public override void OnEnd(Player player, Animator animator, bool completed)
    {
        base.OnEnd(player, animator, completed);

        if (player.Deployable != null)
        {
            player.Animator.SetDeployableAnimatorValues(player, player.Deployable);
            player.IKManager.EnableHandIK(true);
        }
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.Deconstruct.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }
        return !RequestManager.Shared.IsQueued(PlayerActionType.Deconstruct);
    }

    public override ProgressBarInfo? ProgressBar(Reducer reducer, Player player)
    {
        return new ProgressBarInfo { seconds = player.BaseActionState.DurationFloat, description = "Deconstructing" };
    }

    public override void EnableToolOverride(EventContext ev, Player player)
    {
        if (ev.Event is SpacetimeDB.Event<Reducer>.Reducer reducer)
        {
            EnableToolOverride(reducer.ReducerEvent.Reducer, player);
        }
    }

    public override void EnableToolOverride(Reducer reducer, Player player)
    {
        if (reducer is Reducer.BuildingDeconstructStart red)
        {
            BuildingState.TryGet(red.Request.BuildingEntityId, out var building);
            if (building != null)
            {
                var recipe = DeconstructionRecipeDesc.GetByBuildingId(building.BuildingDescriptionId);
                if (recipe != null)
                {
                    player.EnableToolOverride(recipe.ToolRequirements, recipe.ToolMeshIndex, GetLayer());
                }
                else
                {
                    player.EnableToolOverride(true, GetLayer(), null);
                }
            }
        }
    }


    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {
        ulong buildingEntityId = 0;
        var request = (reducer as Reducer.BuildingDeconstructStart).Request;
        buildingEntityId = request.BuildingEntityId;

        BuildingState.TryGet(buildingEntityId, out var building);
        if (building == null)
        {
            return default;
        }

        var coord = GameState.Coordinates(buildingEntityId);
        var recipe = DeconstructionRecipeDesc.GetByBuildingId(building.Description.Id);
        // todo: where to store default client values?
        var startAnimation = (recipe != null && RecipePerformance.TryGet(recipe.RecipePerformanceId, out var performance)) ?
            performance.animationSet.StartAnimation :
            "Item-Hammer-Table";

        return (GetActionForAnimationStateName(startAnimation), recipe?.TimeRequirement ?? 0f,
            coord.ToCenterPosition(), null);
    }
}