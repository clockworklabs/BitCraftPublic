using System.Collections;
using BitCraft.Spacetime;
using UnityEngine;
using static BitCraft.Spacetime.Reducer;

public class ProjectSiteAdvanceProjectAnimator : AbstractPlayerActionAnimator
{
    public override bool IsLoopingAnimator => true;

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.Build;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.ProjectSiteAdvanceProjectStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.Build.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }
        return !RequestManager.Shared.IsQueued(PlayerActionType.Build);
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
        var request = ((ProjectSiteAdvanceProjectStart)reducer).Request;
        var entityId = request.OwnerEntityId;
        var projectSite = ProjectSiteState.Get(entityId);
        player.EnableToolOverride(projectSite.CurrentProject.ToolRequirements,
            projectSite.CurrentProject.ToolMeshIndex, GetLayer());
    }

    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {
        var request = ((ProjectSiteAdvanceProjectStart)reducer).Request;
        var entityId = request.OwnerEntityId;

        if (!ProjectSiteState.TryGet(entityId, out var projectSite))
        {
            return default;
        }

        var location = GameState.Coordinates(entityId);

        return (GetActionForAnimationStateName(projectSite.CurrentProject.AnimationStart), 0f,
            location.ToCenterPosition(), null);
    }
}