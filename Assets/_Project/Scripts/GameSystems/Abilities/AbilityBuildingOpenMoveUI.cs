using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityBuildingOpenMoveUI : AbilityBase
{
    public override string Title => "Move Building";

    private ulong BuildingEntityId { get; set; }

    protected override FloatHexTile Target => (FloatHexTile)LocationState.Get(BuildingEntityId).SmallHexTileCoordinates;

    private BuildingState BuildingState => BuildingState.Get(BuildingEntityId);

    public AbilityBuildingOpenMoveUI(ulong buildingEntityId)
    {
        if (NpcState.TryGet(buildingEntityId, out var npc))
        {
            BuildingEntityId = npc.BuildingEntityId;
        }
        else
        {
            BuildingEntityId = buildingEntityId;
        }
    }

    public override bool IsEnabled()
    {
        if (BuildingState == null)
        {
            // Not a building
            return false;
        }

        var hasClaim = ClaimState.TryGet(BuildingState.ClaimEntityId, out var claim);
        if (Dimensions.CurrentDimension.DimensionType == DimensionType.BuildingInterior)
        {
            var network = DimensionNetworkState.Get(Dimensions.CurrentDimensionId);
            hasClaim = ClaimState.TryGet(network?.ClaimEntityId ?? 0, out claim);
        }
        var member = claim?.GetMemberEntry(Player.LocalEntityId);
        if (member == null && claim != null)
        {
            // Not a member or not on a claim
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

        if (BuildingState.Description.HasCategory(BuildingCategory.ClaimTotem) ||
            BuildingState.Description.HasCategory(BuildingCategory.TerrraformingBase))
        {
            errorMessage = "This building type can't be moved";
            return false;
        }

        if (BuildingState.ClaimEntityId == 0 && Dimensions.CurrentDimension.DimensionType != DimensionType.BuildingInterior)
        {
            errorMessage = "This building needs to be fully inside a claim";
            return false;
        }

        if (!ClaimState.CanInteractWithBuilding(BuildingState, ClaimPermission.Build))
        {
            errorMessage = "You do not have permission to move this building";
            return false;
        }

        if (BuildingState.Description.HasCategory(BuildingCategory.Watchtower))
        {
            errorMessage = "Watchtowers cannot be moved";
            return false;
        }

        //if interior is rented, move only if user is whitelisted
        if (Player.Local.Dimension != (uint)DimensionType.Overworld)
        {
            var network = DimensionNetworkState.Get(Player.Local.Dimension);
            if (network != null &&
                network.RentEntityId != 0)
            {
                var rent = SpacetimeService.conn.Db.RentState.EntityId.Find(network.RentEntityId);
                if (rent != null)
                {
                    if (!rent.WhiteList.Contains(Player.LocalEntityId))
                    {
                        errorMessage = "You do not have permission to move this building";
                        return false;
                    }
                }
            }

            if (BuildingState.Description.HasCategory(BuildingCategory.Portal))
            {
                errorMessage = "Interior portals cannot be moved.";
                return false;
            }
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        ConstructionController.EnterMoveBuildingMode(Target.ParentSmallTile, BuildingEntityId);
    }

    public override ContextualEntry ToContextual()
    {
        // Not defaultable, but above all debug and cheat options
        return CreateContextual(priority: -910);
    }
}