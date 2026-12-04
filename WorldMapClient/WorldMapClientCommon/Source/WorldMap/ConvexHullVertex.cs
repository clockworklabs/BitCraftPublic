using BitCraft;
using MIConvexHull;

namespace WorldMapClientCommon.Source.WorldMap;

public class ConvexHullVertex : IVertex2D
{
    public LargeHexTile OriginalCoordinates { get; }
    
    public double X { get; }
    public double Y { get; }

    public ConvexHullVertex(LargeHexTile coordinates)
    {
        var offsetCoords = coordinates.ToOffsetCoordinates();
        X = offsetCoords.X;
        Y = offsetCoords.Z;
        OriginalCoordinates = coordinates;
    }

    public ConvexHullVertex()
    {
        
    }
}