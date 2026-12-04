using BitCraft.Spacetime;
using BitCraft;
using System.Collections.Generic;

public interface IPseudoEntity
{
    SmallHexTile Location { get; set; }
    BuildingState BuildingState { get; }
    ResourceState ResourceState { get; }

    ulong EntityId { get; }
    ulong MovedEntityId { get; }
    int FootprintCount { get; }
    bool SnapToLargeTile { get; }
    int RotationSteps { get; }
    bool UseWaterLevel { get; }

    void CreateFeature(SmallHexTile buildPosition, System.Action<Feature> onComplete);
    int RequiredInteriorTier();
    void SetDirection(HexDirection direction);
    void RenderFootprints();
    List<(SmallHexTile, FootprintType)> GetFootprint(SmallHexTile center);
    string IsValidPlacement(SmallHexTile buildPosition, List<(SmallHexTile, FootprintType)> footprint, out bool destroyResourcesWarning);
    string IsValidTilePlacement(SmallHexTile coord, FootprintType type);

    void OnComplete(SmallHexTile coord, HexDirection dir);
}