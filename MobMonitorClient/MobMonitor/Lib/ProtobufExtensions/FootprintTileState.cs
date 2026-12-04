using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class FootprintTileState
    {
        private static Dictionary<SmallHexTile, List<FootprintTileState>> LocationToFootprintsIndex = new(2048);
        private static Stack<List<FootprintTileState>> Pool = new(256);

        public static void RegisterHandlers()
        {
            SpacetimeRegionService.Conn.Db.FootprintTileState.OnUpdate += (dbEvent, oldValue, newValue) =>
            {
                var location = SpacetimeRegionService.Conn.Db.LocationState.EntityId.Find(oldValue.EntityId).SmallHexTileCoordinates;
                if (LocationToFootprintsIndex.TryGetValue(location, out var list))
                {
                    var index = list.FindIndex(a => a.EntityId == oldValue.EntityId);
                    if (index >= 0)
                    {
                        list[index] = newValue;
                    }
                }
            };
            SpacetimeRegionService.Conn.Db.FootprintTileState.OnInsert += (dbEvent, item) =>
            {
                // This needs to be a slow FindByEntityId since we can't guarantee insert order and location might be added after the footprint
                var location = SpacetimeRegionService.Conn.Db.LocationState.EntityId.Find(item.EntityId).SmallHexTileCoordinates;
                if (!LocationToFootprintsIndex.TryGetValue(location, out var list))
                {
                    list = Pool.Count > 0 ? Pool.Pop() : new List<FootprintTileState>();
                    LocationToFootprintsIndex.Add(location, list);
                }
                list.Add(item);
            };
            SpacetimeRegionService.Conn.Db.FootprintTileState.OnBeforeDelete += (dbEvent, item) =>
            {
                var location = SpacetimeRegionService.Conn.Db.LocationState.EntityId.Find(item.EntityId).SmallHexTileCoordinates;
                if (LocationToFootprintsIndex.TryGetValue(location, out var list))
                {
                    if (list.Count == 1)
                    {
                        LocationToFootprintsIndex.Remove(location);
                        list.Clear();
                        Pool.Push(list);
                    }
                    else
                    {
                        //TODOn't: use `list.Remove(item);` after STDB 1.0
                        var id = item.EntityId;
                        list.RemoveAll(f => f.EntityId == id);
                    }
                }
            };
        }

        public static FootprintTileState Get(ulong EntityId)
        {
            return SpacetimeRegionService.Conn.Db.FootprintTileState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out FootprintTileState result)
        {
            result = Get(EntityId);
            return result != null;
        }


        public static bool TryGetFootprintsOnLocation(SmallHexTile coord, out List<FootprintTileState> footprints)
        {
            return LocationToFootprintsIndex.TryGetValue(coord, out footprints);
        }

        public static bool IsHitbox(SmallHexTile coord)
        {
            return HasFootprintType(coord, FootprintType.Hitbox);
        }

        public static bool HasFootprintType(SmallHexTile smallHexTile, FootprintType type)
        {
            if (TryGetFootprintsOnLocation(smallHexTile, out var footprintTiles))
            {
                foreach (var tile in footprintTiles)
                {
                    if (tile.FootprintType == type)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public static ulong GetOwnerEntityId(SmallHexTile coord)
        {
            if (TryGetFootprintsOnLocation(coord, out var footprints) && footprints.Count > 0)
            {
                return footprints[0].OwnerEntityId;
            }
            return 0;
        }
    }
}

