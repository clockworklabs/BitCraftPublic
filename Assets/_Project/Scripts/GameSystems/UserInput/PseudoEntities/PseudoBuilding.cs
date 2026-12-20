using BitCraft.Spacetime;
using BitCraft;
using BitCraft.GameSystems.AssetManagement;
using System.Collections.Generic;

public class PseudoBuilding : IPseudoEntity
{
    public ulong BuildingEntityId;
    public ulong MovedBuildingEntityId;
    public BuildingState State;
    public ConstructionRecipeDesc Recipe;

    private bool? AllowPartiallySubmerged;

    public SmallHexTile Location { get; set; }
    public ulong EntityId => BuildingEntityId;
    public BuildingState BuildingState => State;
    public ResourceState ResourceState => null;
    public ulong MovedEntityId => MovedBuildingEntityId;
    public int FootprintCount => BuildingDesc.Get(State.BuildingDescriptionId).Footprint.Count;
    public bool UseWaterLevel => IsFloatingPlatform;
    public bool IsFloatingPlatform => FloatingPlatformDesc.IsFloatingPlatform(State.BuildingDescriptionId);

    public bool SnapToLargeTile
    {
        get
        {
            var desc = BuildingDesc.Get(State.BuildingDescriptionId);
            return desc.HasCategory(BuildingCategory.TerrraformingBase) ||
                desc.HasCategory(BuildingCategory.Watchtower) ||
                FloatingPlatformDesc.IsFloatingPlatform(desc.Id);
        }
    }

    public int RotationSteps => BuildingDesc.Get(State.BuildingDescriptionId).HasCategory(BuildingCategory.Wall) ? 3 : 1;

    public void CreateFeature(SmallHexTile buildPosition, System.Action<Feature> onComplete)
    {
        // Building models load on demand, so the placement preview may need to load its model first.
        var state = State;
        BuildingAssetManager.LoadModel(state.BuildingDescriptionId,
            _ => onComplete.Invoke(VisibleEntityManager.CreateBuildingFeature(state, buildPosition)));
    }

    public int RequiredInteriorTier() => Recipe?.RequiredInteriorTier ?? 0; //Recipe is null when moving an existing building

    public void SetDirection(HexDirection direction) => State.DirectionIndex = (int)direction;

    public void RenderFootprints()
    {
        var allowPartiallySubmerged = BuildingState.Description.FulfillsFunction(BuildingCategory.TerrraformingBase, 1);
        FootprintRenderer.AddPseudoFootprint(this, allowPartiallySubmerged);
    }

    public List<(SmallHexTile, FootprintType)> GetFootprint(SmallHexTile center) => State.Footprint(center);

    public string IsValidPlacement(SmallHexTile buildPosition, List<(SmallHexTile, FootprintType)> footprint, out bool destroyResourcesWarning)
    {
        destroyResourcesWarning = false;

        if (!BuildingDesc.TryGet(State.BuildingDescriptionId, out var buildingDesc))
        {
            return "Invalid building description";
        }

        if (buildingDesc.HasCategory(BuildingCategory.TerrraformingBase) && FloatingPlatforms.IsPlatformCell(buildPosition.ParentLargeTile))
        {
            return "Can't terraform on a floating platform";
        }

        if (buildingDesc.HasCategory(BuildingCategory.Elevator) && !FootprintRenderer.IsValidElevator(buildPosition, State.Direction))
        {
            return "Elevators must be built facing a climbable cliff";
        }

        if (!FootprintRenderer.IsValidBiome(buildPosition))
        {
            return "Can't build in this biome";
        }

        if (FloatingPlatformDesc.TryGet(buildingDesc.Id, out var floatingPlatform))
        {
            //Floating platforms skip the flat-ground check (the seabed doesn't matter) and validate the water instead
            return floatingPlatform.ValidatePlacement(footprint, buildPosition);
        }

        if (buildingDesc.HasCategory(BuildingCategory.ClaimTotem)) //Prevent building claims that overlap starter biome
        {
            var claim = BuildingClaimDesc.Get(buildingDesc.Id);
            if (claim != null)
            {
                foreach (var tile in SmallHexTile.CoordinatesInRadius(buildPosition, claim.Radius))
                {
                    if (!FootprintRenderer.IsValidBiome(tile))
                    {
                        return "Claimed land is in a prohibited area";
                    }
                }
            }
        }

        return FootprintRenderer.IsValidPlacement(footprint, buildPosition, out destroyResourcesWarning, MovedBuildingEntityId);
    }

    public string IsValidTilePlacement(SmallHexTile coord, FootprintType type)
    {
        if (FloatingPlatformDesc.TryGet(State.BuildingDescriptionId, out var floatingPlatform))
        {
            var error = FootprintRenderer.CanPlaceFootprintTile(coord, type, MovedBuildingEntityId, false, true, false);
            if (error == null && type != FootprintType.Perimeter && !coord.IsCorner)
            {
                error = floatingPlatform.ValidateCell(coord.ParentLargeTile);
            }
            return error;
        }
        var allowPartiallySubmerged = AllowPartiallySubmerged ??= BuildingState.Description.FulfillsFunction(BuildingCategory.TerrraformingBase, 1);
        return FootprintRenderer.CanPlaceFootprintTile(coord, type, MovedBuildingEntityId, allowPartiallySubmerged, false, false);
    }

    public void OnComplete(SmallHexTile coord, HexDirection dir) { }

}