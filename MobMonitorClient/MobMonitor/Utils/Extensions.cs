using BitCraft;
using BitCraft.Spacetime;
using System.Drawing;
using static WorldPathFinder;

public static class Extensions
{
    public static Vector2 xz(this Vector3 v)
    {
        return new Vector2(v.x, v.z);
    }

    public static Vector3 xyz(this Vector2 v, float y = 0)
    {
        return new Vector3(v.x, y, v.y);
    }
}

public static partial class WorldPathFinder
{

    public static PathfindingResult ShortestEnemyPath(FloatHexTile startTile, FloatHexTile targetTile, int pathfindingId, bool checkLightCache)
    {
        var settings = SpacetimeRegionService.Conn.Db.PathfindingDesc.Id.Find(pathfindingId);
        var result = PathfindInternal(startTile, targetTile, settings, checkLightCache, distanceFromTarget: 0);
        return result;
    }

    public static PathfindingResult ShortestEnemyPathToNeighbor(
      FloatHexTile startTile,
      SmallHexTile targetTile,
      int pathfindingId,
      bool checkLightCache,
      float maxCliffHeight = 1,
      int maxNodes = -1,
      HashSet<SmallHexTile> offLimits = null,
      float distanceFromTarget = 1
  )
    {
        var settings = SpacetimeRegionService.Conn.Db.PathfindingDesc.Id.Find(pathfindingId);
        var result = PathfindInternal(startTile, (FloatHexTile)targetTile, settings, checkLightCache, maxCliffHeight, maxNodes, distanceFromTarget, null, (_, cell) =>
        {
            return offLimits != null && offLimits.Contains(cell);
        });
        return result;
    }

}

