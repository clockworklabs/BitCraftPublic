
using BitCraft;

namespace WorldMapClientCommon.Source.WorldMap;

public class MegaHexTilePolygonArea
{
    public Dictionary<LargeHexTile, MegaHexTilePolygon> MegaHexTilePolygons = new();

    public void AddPolygon(MegaHexTilePolygon polygon)
    {
        MegaHexTilePolygons.TryAdd(polygon.LargeHexTile, polygon);
    }
}