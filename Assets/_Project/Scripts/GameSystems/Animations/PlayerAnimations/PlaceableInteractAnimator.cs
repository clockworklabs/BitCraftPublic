using System.Linq;
using BitCraft;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;

public class PlaceableInteractAnimator : AbstractPlayerActionAnimator
{
    public override bool IsLoopingAnimator => true;

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.InteractPlaceable;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.PlaceableInteractStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.InteractPlaceable.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }

        return !RequestManager.Shared.IsQueued(PlayerActionType.InteractPlaceable);
    }

    public override ProgressBarInfo? ProgressBar(Reducer reducer, Player player)
    {
        var request = ((Reducer.PlaceableInteractStart)reducer).Request;
        var recipe = PlaceableInteractionDesc.Get(request.InteractionId);
        return new ProgressBarInfo
        {
            seconds = player.BaseActionState.DurationFloat,
            description = recipe?.VerbPhrase ?? "Interacting"
        };
    }

    public override void EnableToolOverride(Reducer reducer, Player player)
    {
        var request = ((Reducer.PlaceableInteractStart)reducer).Request;
        var recipe = PlaceableInteractionDesc.Get(request.InteractionId);
        if (recipe == null || recipe.ToolRequirements.Count == 0)
        {
            player.EnableToolOverride(false, GetLayer());
            return;
        }

        var toolRequirement = recipe.ToolRequirements.FirstOrDefault();
        if (toolRequirement == null || (recipe.AllowUseHands && !RecipeUtils.MeetsToolRequirement(toolRequirement, player.State)))
        {
            player.EnableToolOverride(false, GetLayer());
            return;
        }

        player.EnableToolOverride(recipe.ToolRequirements.ToList(), recipe.ToolMeshIndex, GetLayer());
    }

    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {
        var request = ((Reducer.PlaceableInteractStart)reducer).Request;
        var recipe = PlaceableInteractionDesc.Get(request.InteractionId);
        if (recipe == null)
        {
            return default;
        }

        var coords = GameState.Coordinates(request.TargetEntityId);
        var toolRequirement = recipe.ToolRequirements.FirstOrDefault();
        var hasToolRequirement = toolRequirement != null;
        var meetsToolRequirement = hasToolRequirement && RecipeUtils.MeetsToolRequirement(toolRequirement, player.State);

        var startAnimation = RecipePerformance.GetWithDefault(recipe.RecipePerformanceId).animationSet.StartAnimation;
        player.EquipmentRendering.HandEquipmentSetActive(hasToolRequirement && meetsToolRequirement);

        if (hasToolRequirement && !meetsToolRequirement && recipe.AllowUseHands)
        {
            startAnimation = "Gather-Start";
            player.EquipmentRendering.HandEquipmentSetActive(false);
        }
        else if (!hasToolRequirement)
        {
            player.EquipmentRendering.HandEquipmentSetActive(false);
        }

        if (player.Deployable != null)
        {
            player.IKManager.EnableHandIK(false);
        }

        return (GetActionForAnimationStateName(startAnimation), 0f, coords.ToCenterPosition(), null);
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
}
