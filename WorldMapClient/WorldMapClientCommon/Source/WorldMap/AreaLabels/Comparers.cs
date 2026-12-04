
using WorldMapClient.Source.Lib.Utils;

namespace WorldMapClientCommon.Source.WorldMap.AreaLabels;

public class Vector2EqualityComparer : IEqualityComparer<Vector2>
{
    private const float Tolerance = 1e-3f;

    public bool Equals(Vector2 v1, Vector2 v2)
    {
        return MathF.Abs((float)(v1.x - v2.x)) < Tolerance && MathF.Abs((float)(v1.y - v2.y)) < Tolerance;
    }

    public int GetHashCode(Vector2 v)
    {
        return HashCode.Combine(MathF.Round((float)v.x, 6), MathF.Round((float)v.x, 6));
    }
}