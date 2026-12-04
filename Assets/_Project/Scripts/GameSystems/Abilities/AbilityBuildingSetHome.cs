using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using RishUI.MemoryManagement;
using System;

public class AbilityBuildingSetHome : AbilityBase
{
    // Note: "Set Home" action has been removed from the Residential building type.
    // It's handled explicitely for all Residential buildings.
    public override string Title => "Set Quick Teleport";

    private ulong BuildingEntityId { get; set; }

    protected override FloatHexTile Target => (FloatHexTile)LocationState.Get(BuildingEntityId).SmallHexTileCoordinates;

    private BuildingState BuildingState => BuildingState.Get(BuildingEntityId);

    protected override float ActivationRange => 1f;

    public AbilityBuildingSetHome(ulong buildingEntityId)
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

        if (BuildingState.Description.InteractPermission == BuildingInteractionLevel.None)
        {
            // Not an interactive building
            return false;
        }

        if (!BuildingState.Description.HasCategory(BuildingCategory.Residential))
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

        if (!ClaimState.CanInteractWithBuilding(BuildingState, ClaimPermission.Usage) && !BuildingState.IsPortalToWhiteListedInteriorOrOverworld())
        {
            errorMessage = "You do not have permission to interact with this building";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        PlayerActionController.Shared.CancelMoveInstant();

        using (ManagedContext.New())
        {
            UIState.ShowTakeover(new SimpleTakeover
            {
                title = "Set Quick Teleport",
                message = "Are you sure you want to change your Quick Teleport location?",
                submitText = "Yes",
                submitAction = () => RequestManager.Shared.SetHome(BuildingEntityId),
                showCancel = true
            });
        }
    }
    protected override bool Pathfind(Action atDestination)
    {
        return PathfindToFootprints(BuildingState.Footprint(Target.ParentSmallTile), atDestination);
    }
    public override ContextualEntry ToContextual()
    {
        return CreateContextual(priority: 105);
    }
}