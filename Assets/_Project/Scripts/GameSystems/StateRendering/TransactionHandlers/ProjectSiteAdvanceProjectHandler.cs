using System.Linq;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using UnityEngine;

public class ProjectSiteAdvanceProjectStartHandler : TransactionHandler<PlayerProjectSiteAdvanceProjectRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnProjectSiteAdvanceProjectStart += Handle;
        SpacetimeService.conn.Db.ProjectSiteAdvanceProjectStartEvent.OnInsert += ProjectSiteAdvanceProjectStartEvent_OnInsert;
    }

    private static void ProjectSiteAdvanceProjectStartEvent_OnInsert(EventContext _, ProjectSiteAdvanceProjectStartEvent actionEvent)
    {
        if (!Player.IsLocal(actionEvent.ActorId))
        {
            ReactToStart(actionEvent.ActorId, actionEvent.Request, false);
        }
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerProjectSiteAdvanceProjectRequest request) => ReactToStart(actorId, request, true);

    private static void ReactToStart(ulong actorId, PlayerProjectSiteAdvanceProjectRequest request, bool isReducerCaller)
    {
        // Early exit - action has already been cancelled at this point
        if (isReducerCaller && actorId == Player.LocalEntityId && !RequestManager.Shared.IsQueued(PlayerActionType.Build))
        {
            return;
        }

        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (!vem.Players.TryGetValue(actorId, out var player))
        {
            return;
        }

        var entityId = request.OwnerEntityId;
        ProjectSiteAdvanceProjectHandler.ShowBuildProgress(player, entityId);
    }
}

public class ProjectSiteAdvanceProjectHandler : TransactionHandler<PlayerProjectSiteAdvanceProjectRequest>
{
    public static void ShowBuildProgress(Player player, ulong buildingEntityId)
    {
        if (!ProjectSiteState.TryGet(buildingEntityId, out var projectSite))
        {
            return;
        }

        if (Player.IsLocal(player.EntityId))
        {
            var name = projectSite.CurrentProject.Name;
            var tool = RecipeUtils.GetToolOverride(projectSite.CurrentProject.ToolRequirements, player);
            var levelRequirement = projectSite.ResourcePlacementRecipeId != 0 ? SpacetimeService.conn.Db.ResourcePlacementRecipeDesc.Id.Find(projectSite.ResourcePlacementRecipeId)?.LevelRequirements.FirstOrDefault() : null;
            var stats = SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(Player.LocalEntityId);
            var skillSpeed = stats?.GetSkillSpeed(projectSite.CurrentProject.GetSkillType()) ?? 1f;
            var buildingSpeed = stats?.GetStat(CharacterStatType.BuildingSpeed) ?? 1f;
            var buildingTimeMultiplier = 1f / (skillSpeed + buildingSpeed - 1f);

            UIState.ShowActionProgress(new ActionProgress
            {
                name = name,
                total = projectSite.CurrentProject.ActionsRequired,
                progress = projectSite.Progress,
                toolPower = (tool?.Power ?? 1) + (int)CharacterStatsState.StatSkillPower(player.EntityId, projectSite.CurrentProject.GetSkillType()),
                playerLevel = levelRequirement != null ? player.State.LevelInSkill(levelRequirement.SkillId) : 0,
                requiredLevel = levelRequirement?.Level ?? 0,
                skillId = levelRequirement?.SkillId ?? 0,
                time = projectSite.CurrentProject.TimeRequirement * buildingTimeMultiplier,
            });
        }
    }

    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnProjectSiteAdvanceProject += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerProjectSiteAdvanceProjectRequest request)
    {
        var vem = MainSceneController.Shared.VisibleEntityManager;

        if (!vem.Players.TryGetValue(actorId, out var player))
        {
            return;
        }

        if (!Player.IsLocal(player.EntityId))
        {
            return;
        }

        var entityId = request.OwnerEntityId;
        var finished = !ProjectSiteState.TryGet(entityId, out var projectSite);
        if (finished)
        {
            UIState.HideActionProgress();
            UIEvents.RaiseEvent(UIEventType.BuildComplete);
        }
        else
        {
            ShowBuildProgress(player, entityId);
            // Here we go again
            RequestManager.Shared.AdvanceProject(entityId, request.Timestamp);
        }
    }
}