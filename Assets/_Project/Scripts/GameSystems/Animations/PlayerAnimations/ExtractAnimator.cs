using System.Collections;
using BitCraft;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using BitCraft.VFX;
using SpacetimeDB;
using UnityEngine;

public class ExtractAnimator : AbstractPlayerActionAnimator
{
    public override bool IsLoopingAnimator => true;

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.Extract;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.ExtractStart;
    }

    public override void OnEnd(Player player, Animator animator, bool completed)
    {
        base.OnEnd(player, animator, completed);
        VfxEvents.OnExtractAnimationEnded.RaiseEvent(player.EntityId);

        // If we're on a boat and fishing, re-enter our deployable animation
        if (player.Deployable != null)
        {
            player.Animator.SetDeployableAnimatorValues(player, player.Deployable);
            player.IKManager.EnableHandIK(true);
        }
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.Extract.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }
        return !RequestManager.Shared.IsQueued(PlayerActionType.Extract);
    }

    public override void EnableToolOverride(EventContext ev, Player player)
    {
        if (ev.Event is Event<Reducer>.Reducer reducer)
        {
            EnableToolOverride(reducer.ReducerEvent.Reducer, player);
        }
    }

    private List<ToolRequirement> GetToolRequirements(ExtractionRecipeDesc recipe, bool clearFromClaim)
    {
        var toolRequirements = recipe.ToolRequirements.ToList();
        if (clearFromClaim)
        {
            foreach (var tr in toolRequirements)
            {
                tr.Level = 1;
            }
        }
        return toolRequirements;
    }

    public override void EnableToolOverride(Reducer reducer, Player player)
    {
        var request = ((Reducer.ExtractStart)reducer).Request;
        var recipe = ExtractionRecipeDesc.Get(request.RecipeId);
        var toolRequirements = GetToolRequirements(recipe, request.ClearFromClaim);
        player.EnableToolOverride(toolRequirements, recipe.ToolMeshIndex, GetLayer());
    }


    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {
        var request = ((Reducer.ExtractStart)reducer).Request;
        var recipeId = request.RecipeId;
        var targetEntityId = request.TargetEntityId;

        var recipe = ExtractionRecipeDesc.Get(recipeId);
        var toolRequirements = GetToolRequirements(recipe, request.ClearFromClaim);

        var coords = GameState.Coordinates(targetEntityId);
        var tool = toolRequirements.Count > 0
            ? ToolTypeDesc.Get(toolRequirements[0].ToolType).Name
            : null;

        var recipePerformance = RecipePerformance.GetWithDefault(recipe.RecipePerformanceId);
        var startAnimation = recipePerformance.animationSet.StartAnimation;

        player.EquipmentRendering.HandEquipmentSetActive(tool != null);

        if (tool != null && !RecipeUtils.MeetsToolRequirement(toolRequirements[0], player.State))
        {
            startAnimation = "Gather-Start";
            player.EquipmentRendering.HandEquipmentSetActive(false);
        }

        Vector3? vehicleFaceDirection = null;
        if (player.Deployable != null)
        {
            player.IKManager.EnableHandIK(false);

            if (player.Deployable.Description.DeployableType != DeployableType.Boat)
            {
                // TODO: Possibly add a check in static data if the deployable needs to rotate towards the extraction target
                // (right now, mounts and carts always do, and boats don't, so we go with this condition instead)
                if (FloatHexTile.FromPosition(player.transform.position, coords.Dimension).DistanceTo(coords) > 1.6f) // 1.6f looks better than 1.0f, it's still in margin of animating properly
                {
                    vehicleFaceDirection = coords.ToCenterPosition();
                }
            }
        }
        var animation = GetActionForAnimationStateName(startAnimation);
        if (player.IsLocalPlayer)
        {
            TreeTopVisibility.SetChoppingTarget(animation == AnimatedPlayerAction.Chopping ? targetEntityId : 0);
        }

        return (animation, 0f, coords.ToCenterPosition(), vehicleFaceDirection);
    }
}