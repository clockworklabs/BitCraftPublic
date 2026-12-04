using BitCraft;
using SkiaSharp;
using WorldMapClient.Source.Lib.Utils;

namespace WorldMapClientCommon.Source.WorldMap;

public class MegaHexTilePolygon(Vector2Int gridPosition, LargeHexTile largeHexTile, SKPath polygon, int megaHexTileSize) : IDisposable
{
    public Vector2Int GridPosition = gridPosition;
    
    public LargeHexTile LargeHexTile = largeHexTile;

    public readonly SKPath Polygon = polygon;
    
    public readonly int MegaHexTileSize = megaHexTileSize;

    public IEnumerable<Vector2Int> AllNeighbors =>
        new List<Vector2Int>
        {
            GridPosition + new Vector2Int(-1, -1), GridPosition + new Vector2Int(0, -1), GridPosition + new Vector2Int(1, -1),
            GridPosition + new Vector2Int(-1,  0),                                      GridPosition + new Vector2Int(1,  0),
            GridPosition + new Vector2Int(-1,  1), GridPosition + new Vector2Int(0,  1), GridPosition + new Vector2Int(1,  1)
        };

    public void Dispose()
    {
        Polygon?.Dispose();
    }
}