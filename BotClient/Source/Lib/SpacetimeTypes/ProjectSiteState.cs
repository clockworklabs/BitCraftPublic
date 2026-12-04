namespace BitCraft.Spacetime;

public partial class ProjectSiteState
{
    private (int x, int z, int direction, bool inited) _position = (0, 0, 0, false);
    private List<(SmallHexTile, FootprintType)> _footprint;

    public List<(SmallHexTile, FootprintType)> Footprint(DbConnection regionConnection, SmallHexTile center)
    {
        if (_position.inited)
        {
            return _footprint;
        }

        List<FootprintTile> footprint = new List<FootprintTile>();
        if (ConstructionRecipeId != 0)
        {
            var constructionRecipeDesc = regionConnection.Db.ConstructionRecipeDesc.Id.Find(ConstructionRecipeId);
            if (constructionRecipeDesc != null)
            {
                var buildingDesc =
                    regionConnection.Db.BuildingDesc.Id.Find(constructionRecipeDesc.BuildingDescriptionId);
                footprint = buildingDesc?.Footprint;
            }
        }
        else
        {
            var resourcePlacementDesc = regionConnection.Db.ResourcePlacementRecipeDesc.Id.Find(ResourcePlacementRecipeId);
            if (resourcePlacementDesc != null)
            {
                var resourceDesc =
                    regionConnection.Db.ResourceDesc.Id.Find(resourcePlacementDesc.ResourceDescriptionId);
                footprint = resourceDesc?.Footprint;
            }
        }

        var coordinates = center.ToOffsetCoordinates();
        var x = coordinates.X;
        var z = coordinates.Z;
        _position = (x, z, Direction, true);
        _footprint = footprint?.Select(
                footprintTile => (new SmallHexTile(center.Coordinates.X + footprintTile.X, center.Coordinates.Z + footprintTile.Z, center.Dimension)
                                      .RotateAround(center, Direction / 2), footprintTile.FootprintType))
            .Select(a => (a.Item1, (FootprintType)a.FootprintType)) // DAB Note: //TODOn't
            .ToList();

        return _footprint;
    }
}