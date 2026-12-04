using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using RishUI.MemoryManagement;
using System;
using System.Linq;

public class AbilityBuildingRepair : AbilityBase
{
    public override string Title => "Repair";

    private ulong BuildingEntityId { get; set; }

    protected override FloatHexTile Target => (FloatHexTile)LocationState.Get(BuildingEntityId).SmallHexTileCoordinates;

    private BuildingState BuildingState => BuildingState.Get(BuildingEntityId);

    protected override float ActivationRange => 1f;

    public AbilityBuildingRepair(ulong buildingEntityId)
    {
        BuildingEntityId = buildingEntityId;
    }

    public override bool IsEnabled()
    {
        if (BuildingState == null)
        {
            // Not a building
            return false;
        }

        var claim = ClaimState.Get(BuildingState.ClaimEntityId);
        bool isClaimMember = claim != null && !claim.Neutral && claim.Members.FirstOrDefault(x => x.PlayerEntityId == Player.LocalEntityId) != null;

        if (claim != null && !isClaimMember)
        {
            // Building from a different claim
            return false;
        }

        if (Dimensions.CurrentDimension.DimensionType == DimensionType.AncientRuin || Dimensions.CurrentDimension.DimensionType == DimensionType.Dungeon)
        {
            // Ruins
            return false;
        }

        if (BuildingState.Description.MaxHealth < 0)
        {
            // Indestructible building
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

        if (HealthState.GetHealth(BuildingEntityId) / BuildingState.Description.MaxHealth >=
            ParametersDesc.Values.RepairBuildingMaxRepairPercent)
        {
            errorMessage = "This building doesn't require repairs.";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        RequestManager.Shared.RepairBuilding(BuildingEntityId);
    }

    protected override bool Pathfind(Action atDestination)
    {
        return PathfindToFootprints(BuildingState.Footprint(Target.ParentSmallTile), atDestination);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(priority: -910);
    }

}