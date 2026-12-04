using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.VFX;
using BitCraft.UI.Randy;
using BitCraft;
using BitCraft.UI.Randy.WorldSpace;
using UnityEngine;
using SpacetimeDB;

public class ExtractStartHandler : TransactionHandler<PlayerExtractRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnExtractStart += Handle;
        SpacetimeService.conn.Db.ExtractStartEvent.OnInsert += ExtractStartEvent_OnInsert;
    }

    private static void ExtractStartEvent_OnInsert(EventContext _, ExtractStartEvent actionEvent)
    {
        if (!Player.IsLocal(actionEvent.ActorId))
        {
            ReactToStart(actionEvent.ActorId, actionEvent.Request, false);
        }
    }

    public override void Cancel(ReducerEventContext ev, ulong actorId, PlayerExtractRequest request)
    {
        if (ev.Event.Status is Status.Failed(var message))
        {
            var silent = message.Contains("Deposit already depleted.");
            OnTransactionError(actorId, ev, silent);
        }
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerExtractRequest request) => ReactToStart(actorId, request, true);

    private static void ReactToStart(ulong actorId, PlayerExtractRequest request, bool isReducerCaller)
    {
        // Early exit - action has already been cancelled at this point
        if (isReducerCaller && actorId == Player.LocalEntityId && !RequestManager.Shared.IsQueued(PlayerActionType.Extract))
        {
            return;
        }

        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Players.TryGetValue(actorId, out var player))
        {
            var recipe = ExtractionRecipeDesc.Get(request.RecipeId);
            ExtractHandler.ShowResourceProgress(player, request.TargetEntityId, recipe);
        }

        if (vem.ResourcesByEntityId.TryGetValue(request.TargetEntityId, out var resource))
        {
            ExtractList[request.TargetEntityId] = resource;
        }
    }

    public static Dictionary<ulong, Feature> ExtractList = new Dictionary<ulong, Feature>();

}

public class ExtractHandler : TransactionHandler<PlayerExtractRequest>
{
    public static System.Action OnExtractEnded;
    public static event System.Action<ExtractionRecipeDesc, SmallHexTile> OnExtractDepletion;

    public static void ShowResourceProgress(Player player, ulong resourceEntityId, ExtractionRecipeDesc recipe)
    {
        if (recipe.ResourceKey == 0)
        {
            return;
        }

        if (Player.IsLocal(player.EntityId))
        {
            var resource = ResourceState.Get(resourceEntityId);
            if (resource != null)
            {
                var resourceDesc = ResourceDesc.Get(resource.ResourceId);
                var resourceHealthState = SpacetimeService.conn.Db.ResourceHealthState.EntityId.Find(resource.EntityId);
                var tool = RecipeUtils.GetToolOverride(recipe.ToolRequirements, player);
                var levelRequirement = SpacetimeService.conn.Db.ExtractionRecipeDesc.ResourceId.Filter(resource.ResourceId).FirstOrDefault()?.LevelRequirements.FirstOrDefault();
                var stats = SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(Player.LocalEntityId);
                var skillSpeed = stats?.GetSkillSpeed(recipe.GetSkillType()) ?? 1f;
                var gatherSpeed = stats?.GetStat(CharacterStatType.GatheringSpeed) ?? 1f;
                var gatherTimeMultiplier = 1f / (skillSpeed + gatherSpeed - 1f);

                UIState.ShowActionProgress(new ActionProgress
                {
                    name = resourceDesc.Name,
                    total = resourceDesc.MaxHealth,
                    progress = resourceHealthState.Health,
                    toolPower = (tool?.Power ?? 1) + (int)CharacterStatsState.StatSkillPower(player.EntityId, recipe.GetSkillType()),
                    playerLevel = levelRequirement != null ? player.State.LevelInSkill(levelRequirement.SkillId) : 0,
                    requiredLevel = levelRequirement?.Level ?? 0,
                    skillId = levelRequirement?.SkillId ?? 0,
                    time = recipe.TimeRequirement * gatherTimeMultiplier
                });
            }
        }

    }

    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnExtract += Handle;
    }

    public override void Cancel(ReducerEventContext ev, ulong actorId, PlayerExtractRequest request)
    {
        if (ev.Event.Status is Status.Failed(var message))
        {
            var silent = message.Contains("Deposit already depleted.");
            OnTransactionError(actorId, ev, silent);
        }
        ExtractStartHandler.ExtractList.Remove(request.TargetEntityId);
        OnExtractEnded?.Invoke();
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerExtractRequest request)
    {
        var vem = MainSceneController.Shared.VisibleEntityManager;

        if (!ExtractionRecipeDesc.TryGet(request.RecipeId, out var recipe)) return;

        var isResource = recipe.ResourceKey != 0;

        var targetId = request.TargetEntityId;

        Feature resourceFeature = null;
        // Let's see if this resource was present in the player chunks when the extract started
        if (isResource)
        {
            if (ExtractStartHandler.ExtractList.TryGetValue(request.TargetEntityId, out resourceFeature))
            {
                ExtractStartHandler.ExtractList.Remove(request.TargetEntityId);
            }
            // Maybe that resource was off-chunk. Let's try to get it now.
            else
            {
                vem.ResourcesByEntityId.TryGetValue(request.TargetEntityId, out resourceFeature);
            }

            if (resourceFeature == null)
            {
                // The resource started being extracted off-chunk, and has been depleted by the time it's been loaded.
                // We have no way of getting a handle on it, so we will just ignore it.
                return;
            }
        }

        var updatedHealth = SpacetimeService.conn.Db.ResourceHealthState.EntityId.Find(request.TargetEntityId);

        var newHealth = updatedHealth?.Health ?? 0;
        if (resourceFeature != null)
        {
            resourceFeature.LastHealth = newHealth;
        }

        var isLocal = Player.IsLocal(actorId);

        if (PlayerState.TryGet(actorId, out _))
        {
            if (vem.Players.TryGetValue(actorId, out var player))
            {

                // Player ends his animation if the deposit runs out
                if (newHealth == 0)
                {
                    OnExtractDepletion?.Invoke(recipe, player.SmallHexTileCoordinates);
                }

                if (isLocal)
                {
                    if (isResource)
                    {
                        var earlyBreak = true;
                        var resource = SpacetimeService.conn.Db.ResourceState.EntityId.Find(targetId);
                        if (resource != null)
                        {
                            // We already notify the player if a tool breaks because it's out of durability and we know that the action won't be completed.
                            // We don't want to queue another error from the server so we prevent the action from repeating.
                            PlayerActionClientValidation.ValidateExtractResource(Player.Local.SmallHexTileCoordinates, resource, request.ClearFromClaim, out var error, out var _);
                            earlyBreak = !string.IsNullOrEmpty(error);
                            if (earlyBreak)
                            {
                                player.Animator.EndRequest(PlayerActionType.Extract);
                            }
                        }

                        ShowResourceProgress(player, request.TargetEntityId, recipe);
                        // Invoke even without enough stamina so the player can get the error message and the animation can stop
                        if (newHealth == 0 || earlyBreak)
                        {
                            OnExtractEnded?.Invoke();
                            UIState.HideActionProgress();
                        }
                        else
                        {
                            // Here we go again
                            RequestManager.Shared.Extract(request.TargetEntityId, recipe, request.ClearFromClaim, request.Timestamp);
                        }
                    }
                    else
                    {
                        OnExtractEnded?.Invoke();
                        UIState.HideActionProgress();
                    }
                }
            }
        }
    }
}