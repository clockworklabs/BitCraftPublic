using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;
using System.Linq;

public class AbilityBuildingDeconstruct : AbilityBase
{
    public override string Title => "Deconstruct";

    private ulong BuildingEntityId { get; set; }

    protected override FloatHexTile Target => (FloatHexTile)LocationState.Get(BuildingEntityId).SmallHexTileCoordinates;

    private BuildingState BuildingState => BuildingState.Get(BuildingEntityId);

    protected override float ActivationRange => 1f;

    public AbilityBuildingDeconstruct(ulong buildingEntityId)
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

        var curDimension = Dimensions.CurrentDimension;
        if (curDimension.DimensionType != DimensionType.Overworld)
        {
            if (curDimension.DimensionType == DimensionType.AncientRuin || curDimension.DimensionType == DimensionType.Dungeon)
            {
                //Don't allow deconstructing anything inside ancient ruins. In future this will be solved with permissions
                return false;
            }

            if (PortalState.TryGet(BuildingEntityId, out var _))
            {
                //Don't allow deconstructing buildings with portals inside interiors. Currently we don't allow interiors inside interiors so the only portal building would be an exit, which should never be deconstructable
                return false;
            }
        }

        if (BuildingState.Description.NotDeconstructible)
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

        if (!ClaimState.CanInteractWithBuilding(BuildingState, ClaimPermission.Build))
        {
            errorMessage = "You do not have permission to deconstruct this building";
            return false;
        }

        if (BuildingState.Description.HasCategory(BuildingCategory.Watchtower))
        {
            // This should be validated through static data, this shouldn't be needed
            errorMessage = "Watchtowers can't be deconstructed - please fix static data";
            return false;
        }

        if (BuildingState.Description.HasCategory(BuildingCategory.PremiumBuilding))
        {
            if (ClaimState.TryGet(BuildingState.ClaimEntityId, out var claim))
            {
                var member = claim.GetMemberEntry(Player.LocalEntityId);
                var isCoOwner = claim.OwnerPlayerEntityId == Player.LocalEntityId ||
                                (member != null && member.CoOwnerPermission);
                if (!isCoOwner)
                {
                    errorMessage = "Premium buildings can only be deconstructed by the claim owner or co-owners";
                    return false;
                }
            }

            var permission = PermissionState.GetPermissionForEntity(BuildingState.EntityId, 0);
            if (permission != null && permission.Value != Permission.CoOwner && permission.Value != Permission.Owner)
            {
                errorMessage = "Premium buildings can only be deconstructed by the owner or co-owners";
                return false;
            }

        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        RequestManager.Shared.Deconstruct(BuildingEntityId);
    }

    protected override bool Pathfind(Action atDestination)
    {
        if (FloatingPlatformDesc.IsFloatingPlatform(BuildingState.BuildingDescriptionId) && Player.Local.Deployable == null)
        {
            var cellTiles = FloatingPlatformDesc.TilesOnCell(Target.ParentSmallTile.ParentLargeTile).ToHashSet();
            static bool Swims(SmallHexTile tile) => TerrainChunks.ShouldSwimOnTile(tile.ParentLargeTile);
            var playerTile = Player.Local.SmallHexTileCoordinates;
            var onPlatform = cellTiles.Contains(playerTile);
            if (!onPlatform && !Swims(playerTile) && cellTiles.Any(t => t.DistanceTo(playerTile) <= 1))
            {
                //Already on land (or a neighboring platform) next to it
                return false;
            }
            //Step off onto land or a neighboring platform, also when standing on the platform being deconstructed
            if (LocalPlayerAction.TryFollowPathToOneOfNeighbors(cellTiles, cellTiles, tile => Swims(tile.ParentSmallTile), atDestination))
            {
                return true;
            }

            //No land around, stand on the platform itself
            if (onPlatform)
            {
                return false;
            }
            if (LocalPlayerAction.FollowPathToOneOfTiles(cellTiles, null, atDestination))
            {
                return true;
            }
            UIState.ShowBannerNotification("Can't reach that location", NotificationSeverity.ActionDenied);
            return true;
        }
        return PathfindToFootprints(BuildingState.Footprint(Target.ParentSmallTile), atDestination);
    }

    public override ContextualEntry ToContextual()
    {
        // Not defaultable, but above all debug and cheat options
        return CreateContextual(priority: -900);
    }

}