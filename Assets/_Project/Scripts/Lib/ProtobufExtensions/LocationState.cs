using System.Collections.Generic;
using System.Linq;


namespace BitCraft.Global
{
    public partial class LocationState
    {
        public static LocationState Get(ulong entityId) => SpacetimeService.global.Db.LocationState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out LocationState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public HexCoordinates Coordinates
        {
            get => HexCoordinates.FromOffsetCoordinates(X, Z, Dimension);
            set
            {
                var coordinates = value.ToOffsetCoordinates();
                X = coordinates.X;
                Z = coordinates.Z;
                Dimension = coordinates.Dimension;
            }
        }

        public SmallHexTile SmallHexTileCoordinates
        {
            get => (SmallHexTile)Coordinates;
            set { Coordinates = value.Coordinates; }
        }
    }
}

namespace BitCraft.Spacetime
{
    public partial class LocationState
    {
        private static Dictionary<LargeHexTile, List<(ulong, SmallHexTile)>> LargeTileToEntities = new Dictionary<LargeHexTile, List<(ulong, SmallHexTile)>>(1024);
        private static Stack<List<(ulong, SmallHexTile)>> Pool = new Stack<List<(ulong, SmallHexTile)>>(256);

        public static void RegisterHandlers()
        {
            SpacetimeService.conn.Db.LocationState.OnInsert += LocationState_OnInsert;
            SpacetimeService.conn.Db.LocationState.OnDelete += LocationState_OnDelete;
            SpacetimeService.conn.Db.LocationState.OnUpdate += LocationState_OnUpdate;
        }

        private static void LocationState_OnInsert(EventContext dbEvent, LocationState item)
        {
            var coord = item.SmallHexTileCoordinates;
            if (!LargeTileToEntities.TryGetValue(coord.ParentLargeTile, out var largeList))
            {
                largeList = Pool.Count > 0 ? Pool.Pop() : new List<(ulong, SmallHexTile)>();
                LargeTileToEntities.Add(coord.ParentLargeTile, largeList);
            }
            largeList.Add((item.EntityId, coord));
        }

        private static void LocationState_OnDelete(EventContext dbEvent, LocationState item)
        {
            var coord = new SmallHexTile(item.Coordinates);
            var largeCoord = coord.ParentLargeTile;
            if (!LargeTileToEntities.TryGetValue(largeCoord, out var largeList))
            {
                return;
            }
            if (dbEvent == null)
            {
                //OnDelete is fired as part of subscription update being applied. We can delete the entire large tile instead of deleting entities from it one by one
                LargeTileToEntities.Remove(largeCoord);
                largeList.Clear();
                Pool.Push(largeList);
                return;
            }

            for (int i = 0; i < largeList.Count; i++)
            {
                if (largeList[i].Item1 == item.EntityId)
                {
                    largeList.RemoveAt(i);
                    break;
                }
            }
            if (largeList.Count == 0)
            {
                LargeTileToEntities.Remove(largeCoord);
                Pool.Push(largeList);
            }
        }

        private static void LocationState_OnUpdate(EventContext dbEvent, LocationState oldVal, LocationState newVal)
        {
            if (oldVal.SmallHexTileCoordinates.ParentLargeTile != newVal.SmallHexTileCoordinates.ParentLargeTile)
            {
                LocationState_OnDelete(dbEvent, oldVal);
                LocationState_OnInsert(dbEvent, newVal);
            }
        }

        public static LocationState Get(ulong entityId) => SpacetimeService.conn.Db.LocationState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out LocationState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static IEnumerable<ulong> EntityIdsOnTile(SmallHexTile tile)
        {
            // DAB Note: Fix when we get multi-column index support
            if (LargeTileToEntities.TryGetValue(tile.ParentLargeTile, out var largeList))
            {
                for (var i = 0; i < largeList.Count; i++)
                {
                    var (entityId, t) = largeList[i];
                    if (t == tile)
                    {
                        yield return entityId;
                    }
                }
            }
        }

        public static bool TryGetEntitiesOnLargeTile(LargeHexTile tile, out List<(ulong, SmallHexTile)> entities)
        {
            return LargeTileToEntities.TryGetValue(tile, out entities);
        }

        public HexCoordinates Coordinates
        {
            get => HexCoordinates.FromOffsetCoordinates(X, Z, Dimension);
            set
            {
                var coordinates = value.ToOffsetCoordinates();
                X = coordinates.X;
                Z = coordinates.Z;
                Dimension = coordinates.Dimension;
            }
        }

        public SmallHexTile SmallHexTileCoordinates
        {
            get => (SmallHexTile)Coordinates;
            set { Coordinates = value.Coordinates; }
        }
    }
}