using BitCraft.Spacetime;
using UnityEngine;
using BitCraft;
using BitCraft.StaticData;

public class TerraformAnimator : AbstractPlayerActionAnimator
{
    public override bool IsLoopingAnimator => true;

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.Terraform;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.TerraformStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.Terraform.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }
        return !RequestManager.Shared.IsQueued(PlayerActionType.Terraform);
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
        var request = ((Reducer.TerraformStart)reducer).Request;
        {
            var coordinates = (LargeHexTile)request.Coordinates;
            var recipe = TerraformHandler.GetTerraformRecipe(coordinates);
            var tool = RecipeUtils.GetToolOverride(recipe.ToolRequirement, player);
            player.EnableToolOverride(true, GetLayer(), tool, recipe.ToolMeshIndex);
        }
    }

    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {
        var coordinates = default(LargeHexTile);
        var request = ((Reducer.TerraformStart)reducer).Request;
        coordinates = (LargeHexTile)request.Coordinates;
        TerrainChunks.TryGetElevation(coordinates, out var elevation);

        var recipe = TerraformHandler.GetTerraformRecipe(coordinates);
        var tool = ToolTypeDesc.Get(recipe.ToolRequirement.ToolType);
        player.EquipmentRendering.HandEquipmentSetActive(tool != null);

        var recipePerformance = RecipePerformance.GetWithDefault(recipe.RecipePerformanceId);
        var startAnimation = recipePerformance.animationSet.StartAnimation;
        return (GetActionForAnimationStateName(startAnimation), 0f, coordinates.ToCenterPosition(elevation), null);
    }
}