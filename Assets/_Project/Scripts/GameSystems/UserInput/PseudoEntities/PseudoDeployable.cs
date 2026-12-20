using BitCraft.Spacetime;
using BitCraft;
using System.Collections.Generic;
using UnityEngine;

public class PseudoDeployable : IPseudoEntity
{
    public DeployableDesc Desc;

    private int direction;

    public ulong DeployableEntityId;

    public SmallHexTile Center { get; set; }
    public Vector2Int MinMaxRange { get; set; }
    public SmallHexTile Location { get; set; }
    public ulong EntityId => DeployableEntityId;
    public BuildingState BuildingState => null;
    public ResourceState ResourceState => null;

    public ulong MovedEntityId => 0; // Cannot move existing deployables via this interface
    public int FootprintCount => 1;

    public bool SnapToLargeTile => false;
    public bool UseWaterLevel => Desc.PlaceableInWater;

    public int RotationSteps => 1;

    public System.Action<SmallHexTile, HexDirection, int> OnCompleteAction;

    public void CreateFeature(SmallHexTile buildPosition, System.Action<Feature> onComplete)
    {
        VisibleEntityManager.CreateCustomFeature(Desc.GetEffectiveModelAddress(Player.LocalEntityId), buildPosition, (HexDirection)direction, (f) => onComplete.Invoke(f));
    }

    public int RequiredInteriorTier() => 0;

    public void SetDirection(HexDirection dir) => direction = (int)dir;

    public void RenderFootprints()
    {
    }

    public List<(SmallHexTile, FootprintType)> GetFootprint(SmallHexTile center) =>
        new List<(SmallHexTile, FootprintType)>(1) { (center, FootprintType.Hitbox) };

    public string IsValidPlacement(SmallHexTile buildPosition, List<(SmallHexTile, FootprintType)> footprint, out bool destroyResourcesWarning)
    {
        destroyResourcesWarning = false;

        var allowGround = Desc.PlaceableOnLand;
        var allowSubmerged = Desc.PlaceableInWater;

        if (allowSubmerged)
        {
            var pathfinding = SpacetimeService.conn.Db.PathfindingDesc.Id.Find(Desc.PathfindingId);
            var targetWaterDepth = buildPosition.GetWaterDepth();

            if (targetWaterDepth < pathfinding.MinWaterDepth)
            {
                return targetWaterDepth == 0 ? "Cannot deploy this on the ground" : "Cannot deploy this in shallow water";
            }
            if (targetWaterDepth > pathfinding.MaxWaterDepth)
            {
                return "Cannot deploy this in deep water";
            }
        }

        var isSubmerged = TerrainChunks.IsCellSubmerged(buildPosition.ParentLargeTile);
        if (isSubmerged && !allowSubmerged)
        {
            return "Cannot deploy this in water";
        }
        if (!isSubmerged && !allowGround)
        {
            return "Cannot deploy this on ground";
        }

        if (MinMaxRange.x != 0 || MinMaxRange.y != 0)
        {
            var d = buildPosition.DistanceTo(Center);
            if (d < MinMaxRange.x || d > MinMaxRange.y)
            {
                return $"You need to locate this deployable within {{0}} and {{1}} tiles from the target|~{MinMaxRange.x}|~{MinMaxRange.y}";
            }
        }

        return FootprintRenderer.IsValidPlacement(footprint, buildPosition, out _, 0);
    }

    public string IsValidTilePlacement(SmallHexTile coord, FootprintType type)
    {
        var allowSubmerged = Desc.PlaceableInWater;
        return FootprintRenderer.CanPlaceFootprintTile(coord, FootprintType.Perimeter, 0, true, allowSubmerged, true);
    }

    public void OnComplete(SmallHexTile coord, HexDirection dir)
    {
        /*
        var id = Desc.DeployFromCollectibleId;
        if (id == 0)
        {
            LocalPlayerAction.DeployStandaloneDeployable(coord, dir, Desc.Id);
        }
        else
        {
            var vaultIndex = SpacetimeService.conn.Db.VaultState.EntityId.Find(Player.LocalEntityId).Collectibles.FindIndex(c => c.Id == id);
            LocalPlayerAction.DeployDeployable(coord, dir, vaultIndex);
        }
        */
        var id = Desc.DeployFromCollectibleId;
        OnCompleteAction.Invoke(coord, dir, id);
        FootprintRenderer.RemoveFootprint(EntityId);
        ConstructionController.ExitConstructionMode();
    }

}