using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using RishUI.MemoryManagement;
using System;
using System.Linq;

public class AbilityBuildingUpgrade : AbilityBase
{
    public override string Title => "Upgrade";

    private ulong BuildingEntityId { get; set; }

    protected override FloatHexTile Target => (FloatHexTile)LocationState.Get(BuildingEntityId).SmallHexTileCoordinates;

    private BuildingState BuildingState => BuildingState.Get(BuildingEntityId);

    protected override float ActivationRange => 1f;

    public AbilityBuildingUpgrade(ulong buildingEntityId)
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
        if (claim == null)
        {
            // Only buildings on claims have the potential to be upgraded
            return false;
        }

        if (!claim.Neutral && claim.Members.FirstOrDefault(x => x.PlayerEntityId == Player.LocalEntityId) != null)
        {
            // Not a claim member
            return false;
        }

        var hasUpgrades = ConstructionRecipeDesc.Enumerator.Any(recipe =>
            recipe.ConsumedBuilding != 0 && BuildingDesc.Get(recipe.ConsumedBuilding).Id == BuildingState.Description.Id);
        if (!hasUpgrades)
        {
            // Not an upgradable building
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

        if (!ClaimState.CanInteractWithBuilding(BuildingState, ClaimPermission.Usage))
        {
            // ?? Usage permission ?? That's the previous code.
            errorMessage = "You do not have permission to interact with this building";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        Log.Error("Not implemented in new UI yet");
    }

    protected override bool Pathfind(Action atDestination)
    {
        return PathfindToFootprints(BuildingState.Footprint(Target.ParentSmallTile), atDestination);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(priority: -920);
    }

}