using System.Linq;
using BitCraft.Spacetime;
using BitCraft;
using System.Collections.Generic;

public class PseudoResource : IPseudoEntity
{
    public ulong ResourceEntityId;
    public ulong MovedResourceEntityId;
    public ResourceState State;
    public ResourcePlacementRecipeDesc Recipe;

    public SmallHexTile Location { get; set; }
    public ulong EntityId => ResourceEntityId;
    public BuildingState BuildingState => null;
    public ResourceState ResourceState => State;
    public ulong MovedEntityId => MovedResourceEntityId;
    public int FootprintCount => ResourceDesc.Get(State.ResourceId).Footprint.Count;
    public bool SnapToLargeTile => false;
    public int RotationSteps => 1;
    public bool UseWaterLevel => false;

    public void CreateFeature(SmallHexTile buildPosition, System.Action<Feature> onComplete)
    {
        onComplete.Invoke(VisibleEntityManager.CreateResourceFeature(State, buildPosition));
    }

    public int RequiredInteriorTier() => Recipe.RequiredInteriorTier;
    public void SetDirection(HexDirection direction) => State.DirectionIndex = (int)direction;
    public void RenderFootprints()
    {
        FootprintRenderer.AddResource(EntityId, MovedResourceEntityId);
    }

    public List<(SmallHexTile, FootprintType)> GetFootprint(SmallHexTile center) => State.Footprint(center);

    public string IsValidPlacement(SmallHexTile buildPosition, List<(SmallHexTile, FootprintType)> footprint, out bool destroyResourcesWarning)
    {
        destroyResourcesWarning = false;

        if (!FootprintRenderer.IsValidBiome(buildPosition))
        {
            return "Can't place in this biome";
        }

        if (Recipe.RequiredBiomes.All(x => !TerrainChunks.TryGetBiomePercentage(buildPosition.ParentLargeTile, x, out var biomePercentage) || biomePercentage == 0f))
        {
            return "Can't place in this biome";
        }

        return FootprintRenderer.IsValidPlacement(footprint, buildPosition, out destroyResourcesWarning, MovedResourceEntityId);
    }

    public string IsValidTilePlacement(SmallHexTile coord, FootprintType type)
    {
        return FootprintRenderer.CanPlaceFootprintTile(coord, type, MovedResourceEntityId, false, false, false);
    }

    public void OnComplete(SmallHexTile coord, HexDirection dir) { }


}