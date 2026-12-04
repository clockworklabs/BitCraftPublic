using System.Collections.Generic;
using System.Linq;
using Unity.Collections;

namespace BitCraft.Spacetime
{
    public partial class FootprintTileState
    {
        private static Dictionary<SmallHexTile, List<FootprintTileState>> LocationToFootprintsIndex = new Dictionary<SmallHexTile, List<FootprintTileState>>(2048);
        private static Stack<List<FootprintTileState>> Pool = new Stack<List<FootprintTileState>>(256);

        public static void RegisterHandlers()
        {
            SpacetimeService.conn.Db.FootprintTileState.OnUpdate += (dbEvent, oldValue, newValue) =>
            {
                //Should not happen. See the note in the insert handler below.
                var locationRow = SpacetimeService.conn.Db.LocationState.EntityId.Find(oldValue.EntityId);
                if (locationRow == null)
                {
                    Log.Warning($"FootprintTileState {oldValue.EntityId} updated with no LocationState in cache; location index not updated.");
                    return;
                }
                var location = locationRow.SmallHexTileCoordinates;
                if (LocationToFootprintsIndex.TryGetValue(location, out var list))
                {
                    var index = list.FindIndex(a => a.EntityId == oldValue.EntityId);
                    if (index >= 0)
                    {
                        list[index] = newValue;
                    }
                }
            };
            SpacetimeService.conn.Db.FootprintTileState.OnInsert += (dbEvent, item) =>
            {
                // This needs to be a slow FindByEntityId since we can't guarantee insert order and location might be added after the footprint
                var locationRow = SpacetimeService.conn.Db.LocationState.EntityId.Find(item.EntityId);

                // This should never be null. In principle the footprint state is inserted in the same 
                // transaction as its location and we should be receiving the two updates together.
                // By the time this insert is called the location should also be in the local cache.
                if (locationRow == null)
                {
                    Log.Warning($"FootprintTileState {item.EntityId} inserted with no LocationState in cache; not indexed by location.");
                    return;
                }
                var location = locationRow.SmallHexTileCoordinates;
                if (!LocationToFootprintsIndex.TryGetValue(location, out var list))
                {
                    list = Pool.Count > 0 ? Pool.Pop() : new List<FootprintTileState>();
                    LocationToFootprintsIndex.Add(location, list);
                }
                list.Add(item);
            };
            SpacetimeService.conn.Db.FootprintTileState.OnBeforeDelete += (dbEvent, item) =>
            {
                var locationRow = SpacetimeService.conn.Db.LocationState.EntityId.Find(item.EntityId);

                //Also should not happen, we always expect location and footprint states
                // to be present together in our local cache as they are created and deleted
                // in the same transaction.
                if (locationRow == null)
                {
                    Log.Warning($"FootprintTileState {item.EntityId} deleted with no LocationState in cache; location index may keep a stale entry.");
                    return;
                }
                var location = locationRow.SmallHexTileCoordinates;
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
            return SpacetimeService.conn.Db.FootprintTileState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out FootprintTileState result)
        {
            result = SpacetimeService.conn.Db.FootprintTileState.EntityId.Find(EntityId);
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