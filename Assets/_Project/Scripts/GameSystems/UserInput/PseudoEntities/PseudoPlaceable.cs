using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft;
using BitCraft.GameSystems.AssetManagement;
using BitCraft.Spacetime;
using UnityEngine;

public class PseudoPlaceable : IPseudoEntity
{
    public ulong PlaceableEntityId;
    public PlaceablePlacementDesc Recipe;

    private int _directionIndex = (int)HexDirection.Ne;

    private PlaceableDesc PlaceableDesc => SpacetimeService.conn.Db.PlaceableDesc.Id.Find(Recipe.PlacedPlaceableId);

    public SmallHexTile Location { get; set; }
    public BuildingState BuildingState => null;
    public ResourceState ResourceState => null;
    public ulong EntityId => PlaceableEntityId;
    public ulong MovedEntityId => 0;
    public int FootprintCount => 1;
    public bool SnapToLargeTile => false;
    public int RotationSteps => 1;
    public bool UseWaterLevel => PlaceableDesc?.SpawnsInWater ?? false;

    public Action<SmallHexTile, HexDirection> OnCompleteAction;

    public void CreateFeature(SmallHexTile buildPosition, Action<Feature> onComplete)
    {
        var placeableDesc = PlaceableDesc;
        if (placeableDesc == null)
        {
            onComplete?.Invoke(null);
            return;
        }

        var rootPosition = buildPosition.ToCenterPosition(elevation: TerrainChunks.GetElevation(buildPosition));
        AddressableAssetsManager.LoadPrefab(placeableDesc.ModelAssetName, prefab =>
        {
            var chosenModel = prefab ?? BuildingAssetManager.DefaultModelPrefab;
            if (chosenModel == null)
            {
                Debug.LogError($"No prefab for placeable preview {placeableDesc.ModelAssetName}");
                onComplete?.Invoke(null);
                return;
            }

            var feature = new Feature();
            feature.SetPrefab(rootPosition, chosenModel, false, false);
            feature.EntityId = 0;
            feature.Model.transform.forward = ((HexDirection)_directionIndex).Forward();
            feature.FeatureEntity.EntityId = 0;
            onComplete?.Invoke(feature);
        });
    }

    public int RequiredInteriorTier() => Recipe.RequiredInteriorTier;

    public void SetDirection(HexDirection direction) => _directionIndex = (int)direction;

    public void RenderFootprints()
    {
    }

    public List<(SmallHexTile, FootprintType)> GetFootprint(SmallHexTile center) =>
        new(1) { (center, FootprintType.Hitbox) };

    public string IsValidPlacement(SmallHexTile buildPosition, List<(SmallHexTile, FootprintType)> footprint, out bool destroyResourcesWarning)
    {
        destroyResourcesWarning = false;

        if (Recipe.RequiredBiomes.Count > 0 &&
            Recipe.RequiredBiomes.All(x => !TerrainChunks.TryGetBiomePercentage(buildPosition.ParentLargeTile, x, out var biomePercentage) || biomePercentage == 0f))
        {
            return "Can't place in this biome";
        }

        var placeableDesc = PlaceableDesc;
        if (placeableDesc == null)
        {
            return "Unknown placeable";
        }

        var isSubmerged = TerrainChunks.IsCellSubmerged(buildPosition.ParentLargeTile);
        if (isSubmerged)
        {
            if (!placeableDesc.SpawnsInWater)
            {
                return "This placeable must be placed on land";
            }

            var waterDepth = buildPosition.GetWaterDepth();
            if (waterDepth < placeableDesc.WaterDepthMin)
            {
                return "The water level is too shallow.";
            }

            if (waterDepth > placeableDesc.WaterDepthMax)
            {
                return "The water level is too deep.";
            }
        }
        else
        {
            if (!placeableDesc.SpawnsOnLand)
            {
                return "This placeable must be placed in water";
            }

            var elevation = TerrainChunks.GetElevation(buildPosition);
            if (elevation < placeableDesc.LandElevationMin)
            {
                return "This placeable can't be placed that low";
            }

            if (elevation > placeableDesc.LandElevationMax)
            {
                return "This placeable can't be placed that high";
            }
        }

        if (Recipe.AcceptablePavements is { Count: > 0 } &&
            (!PavedTileState.TryGetComponentAtLocation(buildPosition, out var acceptablePavedTile) ||
             !Recipe.AcceptablePavements.Contains(acceptablePavedTile.TileTypeId)))
        {
            return $"Requires pavement: {string.Join(", ", Recipe.AcceptablePavements.Select(id => PavingTileDesc.Get(id)?.Name ?? $"Pavement {id}"))}";
        }

        if (Recipe.RequiredPavingTier >= 0)
        {
            var validPaving = PavedTileState.TryGetComponentAtLocation(buildPosition, out var pavedTile) &&
                              SpacetimeService.conn.Db.PavingTileDesc.Id.Find(pavedTile.TileTypeId)?.Tier >= Recipe.RequiredPavingTier;
            if (!validPaving)
            {
                return Recipe.RequiredPavingTier == 0
                    ? "This placeable requires paving!"
                    : $"This placeable requires tier {Recipe.RequiredPavingTier} paving!";
            }
        }

        var curDimension = Dimensions.CurrentDimension;
        if (Recipe.RequiredInteriorTier == -1)
        {
            if (curDimension.InteriorInstanceId != 0)
            {
                return "Can only be built in Overworld";
            }
        }
        else if (Recipe.RequiredInteriorTier > 0)
        {
            if (curDimension.DimensionType == DimensionType.AncientRuin || curDimension.DimensionType == DimensionType.Dungeon)
            {
                return "Can't build inside Ancient Ruins";
            }

            if (curDimension.InteriorInstanceId == 0)
            {
                return $"Requires Tier {Recipe.RequiredInteriorTier} interior";
            }

            var interior = InteriorInstanceDesc.Get(curDimension.InteriorInstanceId);
            if (interior.Tier < Recipe.RequiredInteriorTier)
            {
                return $"Requires Tier {Recipe.RequiredInteriorTier} interior";
            }
        }

        foreach (var (coord, type) in footprint)
        {
            var tileError = IsValidTilePlacement(coord, type);
            if (tileError != null)
            {
                return tileError;
            }
        }

        var otherPlaceableDistanceError = ValidateOtherPlaceables(buildPosition);
        if (otherPlaceableDistanceError != null)
        {
            return otherPlaceableDistanceError;
        }

        var buildingDistanceError = ValidateRequiredBuildings(buildPosition);
        if (buildingDistanceError != null)
        {
            return buildingDistanceError;
        }

        return FootprintRenderer.IsValidPlacement(footprint, buildPosition, out destroyResourcesWarning, 0);
    }

    public string IsValidTilePlacement(SmallHexTile coord, FootprintType type)
    {
        var placeableDesc = PlaceableDesc;
        return FootprintRenderer.CanPlaceFootprintTile(
            coord,
            type,
            0,
            false,
            placeableDesc?.SpawnsInWater ?? false,
            true
        );
    }

    private string ValidateOtherPlaceables(SmallHexTile buildPosition)
    {
        if (Recipe.MinDistanceToOtherPlaceables <= 0 || Player.LocalEntityId == 0)
        {
            return null;
        }

        var hasOwnedPlaceableTooClose = SpacetimeService.conn.Db.PlaceableState.Iter().Any(placeable =>
        {
            if (placeable.OwnerEntityId != Player.LocalEntityId)
            {
                return false;
            }

            var placeableCoordinates = GameState.Coordinates(placeable.EntityId);
            return placeableCoordinates.Dimension == buildPosition.Dimension
                   && placeableCoordinates.DistanceTo(buildPosition) < Recipe.MinDistanceToOtherPlaceables;
        });

        return hasOwnedPlaceableTooClose ? "Too close to another one of your placeables" : null;
    }

    private string ValidateRequiredBuildings(SmallHexTile buildPosition)
    {
        if (Recipe.Buildings.Count == 0 || Recipe.MaxDistanceToBuildings <= 0)
        {
            return null;
        }

        var hasMatchingBuildingInRange = SpacetimeService.conn.Db.BuildingState.Iter().Any(building =>
        {
            if (!Recipe.Buildings.Contains(building.BuildingDescriptionId))
            {
                return false;
            }

            var buildingCoordinates = GameState.Coordinates(building.EntityId);
            return buildingCoordinates.Dimension == buildPosition.Dimension
                   && buildingCoordinates.DistanceTo(buildPosition) <= Recipe.MaxDistanceToBuildings;
        });

        return hasMatchingBuildingInRange ? null : $"Must be placed near {RequiredBuildingNames()}";
    }

    private string RequiredBuildingNames()
    {
        return string.Join("/ ", Recipe.Buildings
            .Select(id => BuildingDesc.Get(id)?.Name ?? $"Building {id}")
            .Distinct());
    }

    public void OnComplete(SmallHexTile coord, HexDirection dir)
    {
        OnCompleteAction?.Invoke(coord, dir);
    }
}
