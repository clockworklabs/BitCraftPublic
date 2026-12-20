using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using UnityEngine;


public class RepairBuildingStartHandler : TransactionHandler<PlayerBuildingRepairRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnBuildingRepairStart += Handle;
        SpacetimeService.conn.Db.BuildingRepairStartEvent.OnInsert += BuildingRepairStartEvent_OnInsert;
    }

    private static void BuildingRepairStartEvent_OnInsert(EventContext _, BuildingRepairStartEvent actionEvent)
    {
        if (!Player.IsLocal(actionEvent.ActorId))
        {
            ReactToStart(actionEvent.ActorId, actionEvent.Request);
        }
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerBuildingRepairRequest request) => ReactToStart(actorId, request);

    private static void ReactToStart(ulong actorId, PlayerBuildingRepairRequest request)
    {
        var vem = MainSceneController.Shared.VisibleEntityManager;

        if (!vem.Players.TryGetValue(actorId, out var player))
        {
            UIState.HideActionProgress();
            return;
        }

        RepairBuildingHandler.ShowRepairProgress(actorId, request.BuildingEntityId);
    }
}

public class RepairBuildingHandler : TransactionHandler<PlayerBuildingRepairRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnBuildingRepair += Handle;
    }


    public static void ShowRepairProgress(ulong playerEntityId, ulong buildingEntityId)
    {
        if (Player.IsLocal(playerEntityId))
        {
            if (!HealthState.TryGet(buildingEntityId, out var health))
            {
                return;
            }

            if (!BuildingState.TryGet(buildingEntityId, out var building))
            {
                return;
            }

            if (!ToolDesc.TryGetEquippedMallet(out var tool))
            {
                return;
            }

            UIState.ShowActionProgress(new ActionProgress
            {
                name = $"Repairing {{0}}|~{building.Description.Name}",
                total = building.Description.MaxHealth,
                progress = (int)health.Health,
                toolPower = tool.Power,
                playerLevel = 0,
                requiredLevel = 0,
                skillId = 0,
                time = 0,
            });
        }
    }

    public override void Cancel(ReducerEventContext ev, ulong actorId, PlayerBuildingRepairRequest args)
    {
        if (actorId == Player.LocalEntityId)
        {
            UIState.HideActionProgress();
        }
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerBuildingRepairRequest request)
    {
        var vem = MainSceneController.Shared.VisibleEntityManager;

        if (!vem.Players.TryGetValue(actorId, out var player))
        {
            UIState.HideActionProgress();
            return;
        }

        ShowRepairProgress(actorId, request.BuildingEntityId);

        // Either completed or interrupted craft
        if (Player.IsLocal(player.EntityId))
        {
            var building = SpacetimeService.conn.Db.BuildingState.EntityId.Find(request.BuildingEntityId);
            var buildingHealth = SpacetimeService.conn.Db.HealthState.EntityId.Find(request.BuildingEntityId);

            var completed = buildingHealth.Health >= building.Description.MaxHealth;
            if (completed)
            {
                UIState.HideActionProgress();
            }
            else
            {
                // Here we go again
                RequestManager.Shared.RepairBuilding(request.BuildingEntityId, request.Timestamp);
            }
        }
    }
}