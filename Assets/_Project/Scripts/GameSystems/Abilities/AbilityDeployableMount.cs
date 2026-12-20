using BitCraft.Combat;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;
using System.Linq;

public class AbilityDeployableMount : AbilityBase
{
    public override string Title
    {
        get
        {
            var isDriver = DeployableDesc.GetFreeSlot(Player.LocalEntityId, DeployableEntityId) == 0;
            var verb = DeployableStateV2.Description.DeployableType switch
            {
                DeployableType.Boat => isDriver ? "Steer" : "Board",
                DeployableType.Mount => "Mount",
                _ => isDriver ? "Pull" : "Board"
            };

            var text = $"{{0}} {{1}}|~{verb}|~{DeployableStateV2.Description.Name}";
            if (!isDriver)
            {
                text = $"{{0}} as passenger|~{text}";
            }
            return text;
        }
    }

    private ulong DeployableEntityId { get; set; }
    private DeployableStateV2 DeployableStateV2 => DeployableStateV2.Get(DeployableEntityId);

    protected override float ActivationRange => 1;

    public AbilityDeployableMount(ulong deployableEntityId)
    {
        DeployableEntityId = deployableEntityId;
    }

    public override bool IsEnabled()
    {
        if (Player.Local.Deployable != null)
        {
            // Already on a deployable
            return false;
        }
        if (DeployableStateV2 == null)
        {
            // Not a deployable
            return false;
        }
        if (DeployableStateV2.Description.MovementType == MovementType.None)
        {
            // Cannot mount that kind of deployable
            return false;
        }
        if (DeployableStateV2.Description.Capacity < 1)
        {
            // This deployable has no seat (the previous condition should probably trap this, but let's be sure)
            return false;
        }
        if (DeployableStateV2.Description.Capacity == 1 && DeployableStateV2.OwnerId != Player.Local.EntityId)
        {
            // Only 1 driver slot, and this player is not the owner
            return false;
        }

        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (!vem.Deployables.TryGetValue(DeployableEntityId, out var _))
        {
            // Deployable is not visible?
            return false;
        }
        return true;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "You can't do that";
            return false;
        }

        int boardingSlot = DeployableDesc.GetFreeSlot(Player.LocalEntityId, DeployableEntityId);
        if (boardingSlot < 0)
        {
            errorMessage = "No seat available";
            return false;
        }

        var deployable = DeployableStateV2;
        var deployableCoord = MobileEntityState.Get(DeployableEntityId).Location.ParentLargeTile;

        if (deployable.Description.MovementType == MovementType.Water && !TerrainChunks.IsCellSubmerged(deployableCoord))
        {
            errorMessage = "You can't board this deployable while it's grounded";
            return false;
        }

        if (deployable.Description.MovementType == MovementType.Ground && TerrainChunks.GetWaterDepthInt(deployableCoord) >= Player.MIN_SWIM_DEPTH)
        {
            errorMessage = "You can't board this deployable while it's submerged";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        CombatManager.Stop();
        PlayerActionController.Shared.CancelMoveInstant();
        RequestManager.Shared.MountDeployable(DeployableEntityId);
        PlayerActionController.Shared.SelectCell(null);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: 1000);
    }

    protected override bool Pathfind(Action atDestination)
    {
        PlayerActionController.Shared.CancelMoveInstant();
        PlayerActionController.Shared.SelectCell(null);

        var start = Player.Local.LocalFloatCoordinates;
        var startTile = start.ParentSmallTile;

        var deployable = MainSceneController.Shared.VisibleEntityManager.Deployables[DeployableEntityId];
        var accessTiles = deployable.GetEntrancePoints(start.ToCenterPosition());

        if (accessTiles.Count == 0)
        {
            // Will Error without pathfinding
            return false;
        }
        var coord = accessTiles[0];

        WorldPathFinder.PathfindingResult path;

        var deployableDesc = deployable.Description;

        if (startTile == coord.ParentSmallTile)
        {
            path = new WorldPathFinder.PathfindingResult()
            {
                FoundPathToTarget = true
            };
        }

        path = WorldPathFinder.ShortestPathToOneOfNeighbors(start, deployable.Coordinates.ParentSmallTile, accessTiles.Select(t => t.ParentSmallTile).ToHashSet(), distanceFromTarget: 0);

        LocalPlayerAction.FollowPath(path, atDestination);
        return true;
    }
}