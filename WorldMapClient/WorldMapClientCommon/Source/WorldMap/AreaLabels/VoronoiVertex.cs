using MIConvexHull;
using WorldMapClient.Source.Lib.Utils;

namespace WorldMapClientCommon.Source.WorldMap.AreaLabels;

public class VoronoiVertex(double x, double y) : IVertex
{
    public double[] Position { get; } = [x, y];

    public Vector2 ToVector2()
    {
        return new Vector2((float)Position[0], (float)Position[1]);
    }
}