using System.Collections;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using SpacetimeDB;
using UnityEngine;

public class CraftAnimator : AbstractPlayerActionAnimator
{
    public override bool IsLoopingAnimator => true;

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.Craft;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.CraftContinueStart or Reducer.CraftInitiateStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.Craft.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }
        return !RequestManager.Shared.IsQueued(PlayerActionType.Craft);
    }

    private ProgressiveActionState GetProgressiveAction(EventContext ev, Player player)
    {
        if (ev.Event is Event<Reducer>.Reducer reducer)
        {
            return GetProgressiveAction(reducer.ReducerEvent.Reducer, player);
        }
        return null;
    }

    private ProgressiveActionState GetProgressiveAction(Reducer reducer, Player player)
    {
        var request = reducer switch
        {
            Reducer.CraftInitiateStart or Reducer.CraftInitiate => CraftHandlerHelper.GetProgressiveAction(player),
            Reducer.CraftContinueStart red => ProgressiveActionState.Get(red.Request.ProgressiveActionEntityId),
            Reducer.CraftContinue red => ProgressiveActionState.Get(red.Request.ProgressiveActionEntityId),
            _ => throw new System.ArgumentOutOfRangeException(),
        };
        return request;
    }


    public override void EnableToolOverride(EventContext ev, Player player)
    {
        var recipeId = GetProgressiveAction(ev, player).RecipeId;
        var recipe = CraftingRecipeDesc.Get(recipeId);
        player.EnableToolOverride(recipe.ToolRequirements, recipe.ToolMeshIndex, GetLayer());
    }

    public override void EnableToolOverride(Reducer reducer, Player player)
    {
        if (reducer is Reducer.CraftInitiateStart or Reducer.CraftContinueStart)
        {
            var action = GetProgressiveAction(reducer, player);
            if (action == null) return;
            var recipeId = action.RecipeId;
            var recipe = CraftingRecipeDesc.Get(recipeId);
            player.EnableToolOverride(recipe.ToolRequirements, recipe.ToolMeshIndex, GetLayer());
        }
    }

    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {
        var progressiveAction = GetProgressiveAction(reducer, player);
        if (progressiveAction != null)
        {
            var buildingId = progressiveAction.BuildingEntityId;
            var craftLocation = buildingId == 0 ? player.SmallHexTileCoordinates : GameState.Coordinates(buildingId);

            var recipe = CraftingRecipeDesc.Get(progressiveAction.RecipeId);
            var recipePerformance = RecipePerformance.GetWithDefault(recipe.RecipePerformanceId);
            var startAnimation = recipePerformance.animationSet.StartAnimation;

            return (GetActionForAnimationStateName(startAnimation), 0f, craftLocation.ToCenterPosition(), null);
        }

        return default;
    }
}