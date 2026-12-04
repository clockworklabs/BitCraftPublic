using BitCraft.Spacetime;
using BitCraft;

public static class Dimensions
{
    public const uint OVERWORLD = 1;

    public static uint CurrentDimensionId => CurrentDimension?.DimensionId ?? 0;
    public static DimensionDescriptionState CurrentDimension { get; private set; }
    public delegate void DimensionChangeHandler(DimensionDescriptionState sourceDimension, DimensionDescriptionState targetDimension);
    public static bool IsChangingDimensions { get; private set; }

    // For Mob Monitor
    public static void SetCurrentDimension(DimensionDescriptionState dim)
    {
        CurrentDimension = dim;
    }

    public static bool IsInBounds(DimensionDescriptionState dim, SmallHexTile coord)
    {
        if (dim == null || coord.Equals(default))
        {
            return false;
        }
        var chunkCoord = coord.ChunkCoordinates;
        var oc = coord.ToOffsetCoordinates();
        return oc.X > dim.DimensionPositionLargeX & oc.Z > dim.DimensionPositionLargeZ & chunkCoord.X < dim.DimensionPositionLargeX + dim.DimensionSizeLargeX & chunkCoord.Z < dim.DimensionPositionLargeZ + dim.DimensionSizeLargeZ;
    }

    public static bool IsInBounds(SmallHexTile coord)
    {
        return !coord.Equals(default) && IsInBounds(CurrentDimension, coord);
    }

    public static bool IsInBounds(DimensionDescriptionState dim, LargeHexTile coord)
    {
        if (dim == null || coord.Equals(default))
        {
            return false;
        }
        var chunkCoord = coord.ChunkCoordinates;
        var oc = coord.ToOffsetCoordinates();
        return oc.X >= dim.DimensionPositionLargeX && oc.Z >= dim.DimensionPositionLargeZ && chunkCoord.X < dim.DimensionPositionLargeX + dim.DimensionSizeLargeX && chunkCoord.Z < dim.DimensionPositionLargeZ + dim.DimensionSizeLargeZ;
    }

    public static bool IsInBounds(LargeHexTile coord)
    {
        return !coord.Equals(default) && IsInBounds(CurrentDimension, coord);
    }
}