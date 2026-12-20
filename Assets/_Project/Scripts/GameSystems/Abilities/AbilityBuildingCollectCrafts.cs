using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using RishUI.MemoryManagement;
using System;
using System.Linq;

public class AbilityBuildingCollectCrafts : AbilityBase
{
    public override string Title
    {
        get
        {
            var count = CountCraftsToCollect(BuildingEntityId);
            if (count == 1)
                return "Collect 1 craft";
            else
                return $"Collect {{0}} crafts|~{count}";
        }
    }

    private ulong BuildingEntityId { get; set; }

    protected override FloatHexTile Target => (FloatHexTile)LocationState.Get(BuildingEntityId).SmallHexTileCoordinates;

    private BuildingState BuildingState => BuildingState.Get(BuildingEntityId);

    protected override float ActivationRange => 1f;

    public AbilityBuildingCollectCrafts(ulong buildingEntityId)
    {
        BuildingEntityId = buildingEntityId;
    }

    private static int CountCraftsToCollect(ulong buildingEntityId)
    {
        var playerId = Player.LocalEntityId;
        int count = SpacetimeService.conn.Db.ProgressiveActionState.BuildingEntityId.Filter(buildingEntityId).Count(p => p.OwnerEntityId == playerId);
        count += SpacetimeService.conn.Db.PassiveCraftState.BuildingEntityId.Filter(buildingEntityId).Count(p => p.OwnerEntityId == playerId);
        return count;
    }

    public override bool IsEnabled()
    {
        if (BuildingState == null)
        {
            // Not a building
            return false;
        }

        if (CountCraftsToCollect(BuildingEntityId) == 0)
        {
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

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        var playerId = Player.LocalEntityId;
        if (SpacetimeService.conn.Db.ProgressiveActionState.BuildingEntityId.Filter(BuildingEntityId).Any(p => p.OwnerEntityId == playerId))
        {
            RequestManager.Shared.CollectCraftAll(BuildingEntityId);
        }
        else
        {
            RequestManager.Shared.PlayerPassiveCraftCollectAll(BuildingEntityId);
        }
    }

    protected override bool Pathfind(Action atDestination)
    {
        return PathfindToFootprints(BuildingState.Footprint(Target.ParentSmallTile), atDestination);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(priority: -150);
    }

}