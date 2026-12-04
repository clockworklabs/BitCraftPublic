using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using UnityEngine;
using BitCraft;

public class TerraformStartHandler : TransactionHandler<PlayerTerraformRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnTerraformStart += Handle;
        SpacetimeService.conn.Db.TerraformStartEvent.OnInsert += TerraformStartEvent_OnInsert;
    }

    private static void TerraformStartEvent_OnInsert(EventContext _, TerraformStartEvent actionEvent)
    {
        if (!Player.IsLocal(actionEvent.ActorId))
        {
            ReactToStart(actionEvent.ActorId, actionEvent.Request, false);
        }
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerTerraformRequest request) => ReactToStart(actorId, request, true);

    private static void ReactToStart(ulong actorId, PlayerTerraformRequest request, bool isReducerCaller)
    {
        // Early exit - action has already been cancelled at this point
        if (isReducerCaller && actorId == Player.LocalEntityId && !RequestManager.Shared.IsQueued(PlayerActionType.Terraform))
        {
            return;
        }

        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Players.TryGetValue(actorId, out var player))
        {
            var coordinates = (LargeHexTile)request.Coordinates;
            if (Player.IsLocal(actorId))
            {
                TerraformHandler.RefreshTerraformProgressStateUI(player, coordinates);
            }
        }
    }
}

public class TerraformHandler : TransactionHandler<PlayerTerraformRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnTerraform += Handle;
        SpacetimeService.conn.Db.TerraformProgressState.OnUpdate += OnTerraformProgressUpdate;
    }

    private void OnTerraformProgressUpdate(EventContext _, TerraformProgressState oldValue, TerraformProgressState newValue)
    {
        if (newValue.FinalHeightTarget == short.MaxValue ||
            oldValue.FinalHeightTarget != newValue.FinalHeightTarget ||
            oldValue.NextHeightTarget != newValue.FinalHeightTarget ||
            oldValue.NextHeightTarget == newValue.NextHeightTarget ||
            newValue.Progress != 0)
        {
            return;
        }

        foreach (var player in MainSceneController.Shared.VisibleEntityManager.Players.Values)
        {
            var action = player.BaseActionState;
            if (action == null || action.ActionType != PlayerActionType.Terraform ||
                action.LastActionResult != PlayerActionResult.Success || action.Target != newValue.EntityId)
            {
                continue;
            }

            if (player.IsLocalPlayer)
            {
                RequestManager.Shared.PlayerCancel();
            }
            else
            {
                player.CancelAnimationOnLayer(action.Layer);
            }
        }
    }

    public static TerraformRecipeDesc GetTerraformRecipe(LargeHexTile coordinates)
    {
        TerrainChunks.TryGetElevation(coordinates, out var elevation);
        TerrainChunks.TryGetOriginalElevation(coordinates, out var originalElevation);

        var buildingId = BuildingState.GetBuildingState(coordinates.CenterTile).EntityId;
        var terraformProgressState = SpacetimeService.conn.Db.TerraformProgressState.EntityId.Find(buildingId);

        var finalNextDelta = terraformProgressState.FinalHeightTarget - terraformProgressState.NextHeightTarget;
        var delta = finalNextDelta > 0 ? 1 : finalNextDelta == 0 ? 0 : -1;
        var target = elevation + delta;

        return TerraformRecipeDesc.GetRecipeByDistance((short)(target - originalElevation));
    }

    public static TerraformRecipeDesc GetTerraformRecipe(LargeHexTile coordinates, int delta)
    {
        TerrainChunks.TryGetElevation(coordinates, out var elevation);
        TerrainChunks.TryGetOriginalElevation(coordinates, out var originalElevation);
        var target = elevation + delta;
        var recipe = TerraformRecipeDesc.GetRecipeByDistance((short)(target - originalElevation));
        return recipe;
    }

    public static void RefreshTerraformProgressStateUI(Player player, LargeHexTile coordinates)
    {
        var buildingId = BuildingState.GetBuildingState(coordinates.CenterTile).EntityId;
        var terraformProgressState = SpacetimeService.conn.Db.TerraformProgressState.EntityId.Find(buildingId);
        var delta = terraformProgressState.GetDigDirection(coordinates);

        var recipe = GetTerraformRecipe(coordinates, delta);

        var total = recipe.ActionsCount;
        var name = delta > 0 ? "Raise Terrain" : "Lower Terrain";

        var tool = RecipeUtils.GetToolOverride(recipe.ToolRequirement, player);
        var progress = terraformProgressState.GetProgress();

        UIState.ShowActionProgress(new ActionProgress
        {
            name = name,
            total = total,
            progress = progress,
            toolPower = tool?.Power ?? 1,
            playerLevel = 0,
            requiredLevel = 0,
            skillId = 0,
            time = recipe.TimePerAction
        });
    }

    private int GetDamagePerCycle()
    {
        var recipe = TerraformRecipeDesc.GetRecipeByDistance(1);
        var tool = RecipeUtils.GetToolOverride(recipe.ToolRequirement, Player.Local);
        return tool?.Power ?? 1;
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerTerraformRequest request)
    {
        var terrainCoordinates = (LargeHexTile)request.Coordinates;

        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (!vem.Players.TryGetValue(actorId, out var player))
        {
            return;
        }

        if (!Player.IsLocal(actorId))
        {
            return;
        }

        var buildingId = BuildingState.GetBuildingState(terrainCoordinates.CenterTile).EntityId;
        var terraformProgressState = SpacetimeService.conn.Db.TerraformProgressState.EntityId.Find(buildingId);
        var largeHexTile = (LargeHexTile)request.Coordinates;
        RefreshTerraformProgressStateUI(player, largeHexTile);

        // Continue crafting until recipe is finished
        var completed = terraformProgressState.Completed(largeHexTile);
        if (completed)
        {
            UIState.HideActionProgress();
            Player.Local.RefreshPosition();
        }
        else
        {
            // Here we go again
            var sign = terraformProgressState.GetDigDirection(largeHexTile);
            RequestManager.Shared.Terraform(largeHexTile, sign, false, request.Timestamp);
        }
    }
}