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
    public bool MassPlace;
    private int _previewFrame = -1;
    private SmallHexTile _previewCenter;
    private List<(SmallHexTile Tile, string Error)> _massPreview;

    private int _directionIndex = (int)HexDirection.Ne;

    private PlaceableDesc PlaceableDesc => SpacetimeService.conn.Db.PlaceableDesc.Id.Find(Recipe.PlacedPlaceableId);

    public SmallHexTile Location { get; set; }
    public BuildingState BuildingState => null;
    public ResourceState ResourceState => null;
    public ulong EntityId => PlaceableEntityId;
    public ulong MovedEntityId => 0;
    public int FootprintCount => MassPlace ? 7 : 1;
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

    public static IEnumerable<SmallHexTile> PlacementTiles(SmallHexTile center)
    {
        yield return center;
        foreach (var neighbor in center.ImmediateNeighbors)
        {
            yield return neighbor;
        }
    }

    public List<(SmallHexTile, FootprintType)> GetFootprint(SmallHexTile center) => MassPlace
        ? PlacementTiles(center).Select(tile => (tile, FootprintType.Hitbox)).ToList()
        : new(1) { (center, FootprintType.Hitbox) };

    public string IsValidPlacement(SmallHexTile buildPosition, List<(SmallHexTile, FootprintType)> footprint, out bool destroyResourcesWarning)
    {
        if (!MassPlace)
        {
            return ValidateSinglePlacement(buildPosition, footprint, out destroyResourcesWarning);
        }
        destroyResourcesWarning = false;
        var preview = GetMassPlacementPreview(buildPosition);
        return preview.Any(tile => tile.Error == null) ? null : preview[0].Error;
    }

    public List<(SmallHexTile Tile, string Error)> GetMassPlacementPreview(SmallHexTile center)
    {
        if (_previewFrame == Time.frameCount && _previewCenter == center)
        {
            return _massPreview;
        }
        _previewFrame = Time.frameCount;
        _previewCenter = center;
        _massPreview = new(7);
        var accepted = new List<SmallHexTile>(7);
        var inventories = InventoryState.GetNearbyPlayerInventories(Player.Local,
            InventoryState.GetNearbyDeployableInventories(Player.Local, center));
        var remaining = inventories.Sum(inventory => (long)inventory.QuantityOf(Recipe.InputItem));
        foreach (var tile in PlacementTiles(center))
        {
            var error = ValidateSinglePlacement(tile, new(1) { (tile, FootprintType.Hitbox) }, out _);
            error ??= ValidateMassTile(tile, accepted);
            if (error == null && (Recipe.InputItem.Quantity <= 0 || remaining < Recipe.InputItem.Quantity))
            {
                error = "Not enough materials to mass place";
            }
            if (error == null)
            {
                remaining -= Recipe.InputItem.Quantity;
                accepted.Add(tile);
            }
            _massPreview.Add((tile, error));
        }
        return _massPreview;
    }

    private string ValidateMassTile(SmallHexTile tile, List<SmallHexTile> accepted)
    {
        if (PlaceableState.TryGetAtLocation(tile, out _))
        {
            return "This tile is occupied";
        }
        if (accepted.Any(other => other.DistanceTo(tile) < Recipe.MinDistanceToOtherPlaceables))
        {
            return "Too close to another one of your placeables";
        }
        if (Recipe.MinDistanceToExistingFootprints > 0)
        {
            foreach (var nearby in SmallHexTile.CoordinatesInRadius(tile, Recipe.MinDistanceToExistingFootprints - 1))
            {
                if (FootprintTileState.TryGetFootprintsOnLocation(nearby, out var footprints) &&
                    footprints.Any(footprint => !BuildingState.TryGet(footprint.OwnerEntityId, out var building) ||
                        !FloatingPlatformDesc.IsFloatingPlatform(building.BuildingDescriptionId)))
                {
                    return "Too close to another structure";
                }
            }
        }
        foreach (var group in SpacetimeService.conn.Db.PlaceableGroupDesc.Iter().Where(group => group.PlaceableIds.Contains(Recipe.PlacedPlaceableId)))
        {
            var owned = SpacetimeService.conn.Db.PlaceableState.OwnerEntityId.Filter(Player.LocalEntityId)
                .Where(placeable => group.PlaceableIds.Contains(placeable.PlaceableId)).ToList();
            if (owned.Count + accepted.Count >= group.PlacementLimit)
            {
                return $"You can only place {{0}} {{1}}|~{group.PlacementLimit}|~{group.Name}";
            }
            if (Recipe.MinDistanceToGroup > 0 &&
                (owned.Any(placeable => GameState.Coordinates(placeable.EntityId).DistanceTo(tile) < Recipe.MinDistanceToGroup) ||
                 accepted.Any(other => other.DistanceTo(tile) < Recipe.MinDistanceToGroup)))
            {
                return "Too close to another one of your placeables";
            }
        }
        return null;
    }

    private string ValidateSinglePlacement(SmallHexTile buildPosition, List<(SmallHexTile, FootprintType)> footprint, out bool destroyResourcesWarning)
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

        var surfaceError = ValidateSurface(buildPosition);
        if (surfaceError != null)
        {
            return surfaceError;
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
                return $"Requires Tier {{0}} interior|~{Recipe.RequiredInteriorTier}";
            }

            var interior = InteriorInstanceDesc.Get(curDimension.InteriorInstanceId);
            if (interior.Tier < Recipe.RequiredInteriorTier)
            {
                return $"Requires Tier {{0}} interior|~{Recipe.RequiredInteriorTier}";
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
            true,
            requiresBuildingSupport: false
        );
    }

    private string ValidateSurface(SmallHexTile buildPosition)
    {
        var platforms = Recipe.AcceptableRiverPlatforms;
        var requiresPlatform = platforms is { Count: > 0 };
        var (a, b, c) = buildPosition.TerrainCoordinates();
        bool HasAcceptablePlatform(LargeHexTile cell) =>
            FloatingPlatformDesc.TryGetPlatformAt(cell.CenterTile, out var platform) &&
            platforms.Contains(platform.BuildingDescriptionId);

        if (requiresPlatform && HasAcceptablePlatform(a) && HasAcceptablePlatform(b) && HasAcceptablePlatform(c))
        {
            return null;
        }

        var pavingError = ValidatePaving(buildPosition);
        if (!requiresPlatform)
        {
            return pavingError;
        }

        var requiresPaving = Recipe.RequiredPavingTier >= 0 || Recipe.AcceptablePavements is { Count: > 0 };
        if (requiresPaving && pavingError == null)
        {
            return null;
        }

        var platformNames = string.Join(", ", platforms.Select(id => BuildingDesc.Get(id)?.Name ?? $"River platform {{0}}|~{id}"));
        if (pavingError != null)
        {
            var pavementNames = Recipe.AcceptablePavements is { Count: > 0 }
                ? string.Join(", ", Recipe.AcceptablePavements.Select(id => PavingTileDesc.Get(id)?.Name ?? $"Pavement {{0}}|~{id}"))
                : "Any";
            if (Recipe.RequiredPavingTier > 0)
            {
                pavementNames += $" (Tier {{0}}+)|~{Recipe.RequiredPavingTier}";
            }
            return $"Requires Pavement: {{0}} or Platform: {{1}}|~{pavementNames}|~{platformNames}";
        }
        return $"This placeable requires a river platform: {{0}}.|~{platformNames}";
    }

    private string ValidatePaving(SmallHexTile buildPosition)
    {
        if (Recipe.AcceptablePavements is { Count: > 0 } &&
            (!PavedTileState.TryGetComponentAtLocation(buildPosition, out var acceptablePavedTile) ||
             !Recipe.AcceptablePavements.Contains(acceptablePavedTile.TileTypeId)))
        {
            return $"Requires pavement: {{0}}|~{string.Join(", ", Recipe.AcceptablePavements.Select(id => PavingTileDesc.Get(id)?.Name ?? $"Pavement {{0}}|~{id}"))}";
        }

        if (Recipe.RequiredPavingTier >= 0)
        {
            var validPaving = PavedTileState.TryGetComponentAtLocation(buildPosition, out var pavedTile) &&
                              SpacetimeService.conn.Db.PavingTileDesc.Id.Find(pavedTile.TileTypeId)?.Tier >= Recipe.RequiredPavingTier;
            if (!validPaving)
            {
                return Recipe.RequiredPavingTier == 0
                    ? "This placeable requires paving!"
                    : $"This placeable requires tier {{0}} paving!|~{Recipe.RequiredPavingTier}";
            }
        }

        return null;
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

        return hasMatchingBuildingInRange ? null : $"Must be placed near {{0}}|~{RequiredBuildingNames()}";
    }

    private string RequiredBuildingNames()
    {
        return string.Join("/ ", Recipe.Buildings
            .Select(id => BuildingDesc.Get(id)?.Name ?? $"Building {{0}}|~{id}")
            .Distinct());
    }

    public void OnComplete(SmallHexTile coord, HexDirection dir)
    {
        OnCompleteAction?.Invoke(coord, dir);
    }
}