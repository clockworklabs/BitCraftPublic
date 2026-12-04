using MIConvexHull;
using WorldMapClient.Source.Lib.Utils;

namespace WorldMapClientCommon.Source.WorldMap.AreaLabels;

public class VoronoiCell : TriangulationCell<VoronoiVertex, VoronoiCell>
{
    public Vector2 Circumcenter
    {
        get
        {
            var cx = (Vertices[0].Position[0] + Vertices[1].Position[0] + Vertices[2].Position[0]) / 3;
            var cy = (Vertices[0].Position[1] + Vertices[1].Position[1] + Vertices[2].Position[1]) / 3;
            return new Vector2((float)cx, (float)cy);
        }
    }

    public Vector2 Centroid
    {
        get
        {
            if (Vertices.Length == 0) return Vector2.zero;

            float cx = 0, cy = 0;
            foreach (var vertex in Vertices)
            {
                cx += (float)vertex.Position[0];
                cy += (float)vertex.Position[1];
            }

            return new Vector2(cx / Vertices.Length, cy / Vertices.Length);
        }
    }
    
}