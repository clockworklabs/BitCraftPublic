using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Linq;

internal class CraftHandlerHelper
{
    public static System.Action<bool> OnLocalPlayerCraftStateChange;

    public static ProgressiveActionState GetProgressiveAction(Player player)
    {
        // There should always be a maximum of a single action started by a player
        ProgressiveActionState mostRecentAction = null;
        ulong mostRecentTimestamp = 0;
        foreach (var action in SpacetimeService.conn.Db.ProgressiveActionState.OwnerEntityId.Filter(player.EntityId))
        {
            if ((ulong)action.LockExpiration.MicrosecondsSinceUnixEpoch > mostRecentTimestamp)
            {
                mostRecentAction = action;
                mostRecentTimestamp = (ulong)action.LockExpiration.MicrosecondsSinceUnixEpoch;
            }
        }
        return mostRecentAction;
    }

    public static void ShowCraftProgress(Player player, PlayerCraftInitiateRequest request)
    {
        var action = GetProgressiveAction(player);
        ShowCraftProgress(player, action.EntityId);
    }

    public static void ShowCraftProgress(Player player, ulong progressiveActionEntityId)
    {
        if (Player.IsLocal(player.EntityId))
        {
            if (!ProgressiveActionState.TryGet(progressiveActionEntityId, out var pocket))
            {
                return;
            }
            var recipe = CraftingRecipeDesc.Get(pocket.RecipeId);

            // Don't show progress if the craft building is open
            if (UIState.IsInteriorOpen(pocket.BuildingEntityId))
            {
                UIState.HideActionProgress();
                return;
            }

            var output = recipe.CraftedItemStacks[0];
            var outputName = output.ItemType == ItemType.Item ? ItemDesc.Get(output.ItemId).Name : CargoDesc.Get(output.ItemId).Name;
            var levelRequirement = recipe.LevelRequirements.FirstOrDefault();
            var stats = SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(Player.LocalEntityId);
            var skillSpeed = stats?.GetSkillSpeed(recipe.GetSkillType()) ?? 1f;
            var craftingSpeed = stats?.GetStat(CharacterStatType.CraftingSpeed) ?? 1f;
            var craftingTimeMultiplier = 1f / (skillSpeed + craftingSpeed - 1f);

            var tool = RecipeUtils.GetToolOverride(recipe.ToolRequirements, player);
            UIState.ShowActionProgress(new ActionProgress
            {
                name = outputName,
                total = recipe.ActionsRequired * pocket.CraftCount,
                progress = pocket.Progress,
                toolPower = (tool?.Power ?? 1) + (int)CharacterStatsState.StatSkillPower(Player.LocalEntityId, recipe.GetSkillType()),
                playerLevel = levelRequirement != null ? player.State.LevelInSkill(levelRequirement.SkillId) : 0,
                requiredLevel = levelRequirement?.Level ?? 0,
                skillId = levelRequirement?.SkillId ?? 0,
                time = recipe.TimeRequirement * craftingTimeMultiplier
            });
        }
    }

    public static void CraftEndReact(ulong actorId, ulong progressiveActionEntityId, ulong requestTimestamp)
    {
        //Reducer events keep arriving while the main scene is not up, e.g. during login
        if (MainSceneController.Shared == null)
        {
            return;
        }

        var vem = MainSceneController.Shared.VisibleEntityManager;

        if (!vem.Players.TryGetValue(actorId, out var player))
        {
            return;
        }

        var action = ProgressiveActionState.Get(progressiveActionEntityId);
        var recipe = CraftingRecipeDesc.Get(action.RecipeId);

        ShowCraftProgress(player, progressiveActionEntityId);

        // Either completed or interrupted craft
        if (Player.IsLocal(player.EntityId))
        {
            var earlyBreak = false;
            if (!recipe.AllowUseHands)
            {
                // We already notify the player if a tool breaks because it's out of durability and we know that the action won't be completed.
                // We don't want to queue another error from the server so we prevent the action from repeating.
                foreach (var requirement in recipe.ToolRequirements)
                {
                    earlyBreak |= !player.State.HasToolLevel(ToolTypeDesc.Get(requirement.ToolType), requirement.Level);
                }
            }
            if (earlyBreak)
            {
                player.Animator.EndRequest(PlayerActionType.Craft);
                UIEvents.RaiseEvent(UIEventType.CraftComplete);
                UIState.HideActionProgress();
                OnLocalPlayerCraftStateChange?.Invoke(false);
                return;
            }

            var completed = action.Progress >= recipe.ActionsRequired * action.CraftCount;
            if (completed)
            {
                //open craft window on complete
                if (!UIState.IsInteriorOpen(action.BuildingEntityId)) UIState.OpenInterior(action.BuildingEntityId);

                UIEvents.RaiseEvent(UIEventType.CraftComplete);
                UIState.HideActionProgress();
                OnLocalPlayerCraftStateChange?.Invoke(false);
            }
            else
            {
                // Here we go again
                RequestManager.Shared.ContinueCraft(progressiveActionEntityId, requestTimestamp);
            }
        }
    }

}

public class CraftInitiateStartHandler : TransactionHandler<PlayerCraftInitiateRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnCraftInitiateStart += Handle;
        SpacetimeService.conn.Db.CraftInitiateStartEvent.OnInsert += CraftInitiateStartEvent_OnInsert;
    }

    private static void CraftInitiateStartEvent_OnInsert(EventContext _, CraftInitiateStartEvent actionEvent)
    {
        if (!Player.IsLocal(actionEvent.ActorId))
        {
            ReactToStart(actionEvent.ActorId, actionEvent.Request, false);
        }
    }

    public override void Cancel(ReducerEventContext ev, ulong actorId, PlayerCraftInitiateRequest request)
    {
        OnTransactionError(actorId, ev);
        CraftHandlerHelper.OnLocalPlayerCraftStateChange?.Invoke(false);
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerCraftInitiateRequest request) => ReactToStart(actorId, request, true);

    private static void ReactToStart(ulong actorId, PlayerCraftInitiateRequest request, bool isReducerCaller)
    {
        // Early exit - action has already been cancelled at this point 
        if (isReducerCaller && actorId == Player.LocalEntityId && !RequestManager.Shared.IsQueued(PlayerActionType.Craft))
        {
            return;
        }

        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (!vem.Players.TryGetValue(actorId, out var player))
        {
            return;
        }

        if (Player.IsLocal(actorId))
        {
            CraftHandlerHelper.OnLocalPlayerCraftStateChange?.Invoke(true);
            CraftHandlerHelper.ShowCraftProgress(player, request);
        }
    }
}

public class CraftContinueStartHandler : TransactionHandler<PlayerCraftContinueRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnCraftContinueStart += Handle;
        SpacetimeService.conn.Db.CraftContinueStartEvent.OnInsert += CraftContinueStartEvent_OnInsert;
    }

    private static void CraftContinueStartEvent_OnInsert(EventContext _, CraftContinueStartEvent actionEvent)
    {
        if (!Player.IsLocal(actionEvent.ActorId))
        {
            ReactToStart(actionEvent.ActorId, actionEvent.Request, false);
        }
    }

    public override void Cancel(ReducerEventContext ev, ulong actorId, PlayerCraftContinueRequest request)
    {
        OnTransactionError(actorId, ev);
        CraftHandlerHelper.OnLocalPlayerCraftStateChange?.Invoke(false);
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerCraftContinueRequest request) => ReactToStart(actorId, request, true);

    private static void ReactToStart(ulong actorId, PlayerCraftContinueRequest request, bool isReducerCaller)
    {
        // Early exit - action has already been cancelled at this point
        if (isReducerCaller && actorId == Player.LocalEntityId && !RequestManager.Shared.IsQueued(PlayerActionType.Craft))
        {
            return;
        }

        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (!vem.Players.TryGetValue(actorId, out var player))
        {
            return;
        }

        if (Player.IsLocal(actorId))
        {
            CraftHandlerHelper.OnLocalPlayerCraftStateChange?.Invoke(true);
            CraftHandlerHelper.ShowCraftProgress(player, request.ProgressiveActionEntityId);
        }
    }
}


internal class CraftInitiateHandler : TransactionHandler<PlayerCraftInitiateRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnCraftInitiate += Handle;
    }

    public override void Cancel(ReducerEventContext ev, ulong actorId, PlayerCraftInitiateRequest request)
    {
        OnTransactionError(actorId, ev);
        CraftHandlerHelper.OnLocalPlayerCraftStateChange?.Invoke(false);
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerCraftInitiateRequest request)
    {
        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (!vem.Players.TryGetValue(actorId, out var player))
        {
            return;
        }

        var action = CraftHandlerHelper.GetProgressiveAction(player);
        CraftHandlerHelper.CraftEndReact(actorId, action.EntityId, request.Timestamp);
    }
}


internal class CraftContinueHandler : TransactionHandler<PlayerCraftContinueRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnCraftContinue += Handle;
    }

    public override void Cancel(ReducerEventContext ev, ulong actorId, PlayerCraftContinueRequest request)
    {
        OnTransactionError(actorId, ev);
        CraftHandlerHelper.OnLocalPlayerCraftStateChange?.Invoke(false);
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerCraftContinueRequest request)
    {
        CraftHandlerHelper.CraftEndReact(actorId, request.ProgressiveActionEntityId, request.Timestamp);
    }
}