namespace BitCraft.Spacetime
{
    public partial class FootprintTileState
    {
        internal static HashSet<long> NativeBlockingFootprintIndex = new HashSet<long>(82944);

        //DAB Note: custom index
        // DAB NOTE: We need this for now because the location state can be removed before the footprint tile
        internal static Dictionary<ulong, SmallHexTile> FootprintLocationIndex = new Dictionary<ulong, SmallHexTile>(1024);
        private static Dictionary<SmallHexTile, List<FootprintTileState>> LocationToFootprintsIndex = new Dictionary<SmallHexTile, List<FootprintTileState>>(2048);
        private static Stack<List<FootprintTileState>> Pool = new Stack<List<FootprintTileState>>(256);
        private static Dictionary<ulong, int> RefCountByEntityId = new();

        public static void RegisterHandlers(DbConnection dbConnection)
        {
            dbConnection.Db.FootprintTileState.OnUpdate += (dbEvent, oldValue, newValue) =>
            {
                var location = dbConnection.Db.LocationState.EntityId.Find(oldValue.EntityId);
                if (location == null) return;
                
                var coords = location.SmallHexTileCoordinates;

                var locationHashcode = coords.GetLongHashCode();
                if (newValue.FootprintType == FootprintType.Hitbox || newValue.FootprintType == FootprintType.Walkable)
                {
                    NativeBlockingFootprintIndex.Add(locationHashcode);
                }
                else
                {
                    NativeBlockingFootprintIndex.Remove(locationHashcode);
                }

                if (LocationToFootprintsIndex.TryGetValue(coords, out var list))
                {
                    var index = list.FindIndex(a => a.EntityId == oldValue.EntityId);
                    if (index >= 0)
                    {
                        list[index] = newValue;
                    }
                }
            };
            dbConnection.Db.FootprintTileState.OnInsert += ((dbEvent, item) =>
            {
                //Maintain the same cache across multiple connections
                if (RefCountByEntityId.TryGetValue(item.EntityId, out var refCount))
                {
                    RefCountByEntityId[item.EntityId] = refCount + 1;
                    return;
                }
                RefCountByEntityId.Add(item.EntityId, 1);
                
                // This needs to be a slow EntityId.Find since we can't guarantee insert order and location might be added after the footprint
                var location = dbConnection.Db.LocationState.EntityId.Find(item.EntityId);
                if (location == null) return;
                
                var coords = location.SmallHexTileCoordinates;
                FootprintLocationIndex.Add(item.EntityId, coords);

                var locationHashcode = coords.GetLongHashCode();
                if (item.FootprintType == FootprintType.Hitbox || item.FootprintType == FootprintType.Walkable)
                {
                    NativeBlockingFootprintIndex.Add(locationHashcode);
                }

                if (!LocationToFootprintsIndex.TryGetValue(coords, out var list))
                {
                    list = Pool.Count > 0 ? Pool.Pop() : [];
                    LocationToFootprintsIndex.Add(coords, list);
                }
                list.Add(item);
            });
            dbConnection.Db.FootprintTileState.OnDelete += ((dbEvent, item) =>
            {
                //Maintain the same cache across multiple connections
                if (!RefCountByEntityId.TryGetValue(item.EntityId, out var refCount))
                {
                    return;
                }
                if (refCount > 1)
                {
                    RefCountByEntityId[item.EntityId] = refCount - 1;
                    return;
                }
                RefCountByEntityId.Remove(item.EntityId);
                
                var location = FootprintLocationIndex[item.EntityId];
                var hashcode = location.GetLongHashCode();

                bool stillBlocking = false;
                TryGetFootprintsOnLocation(location, out var footprints);
                foreach (var footprint in footprints)
                {
                    stillBlocking |= footprint.FootprintType == FootprintType.Hitbox || footprint.FootprintType == FootprintType.Walkable;
                }
                if (!stillBlocking)
                {
                    NativeBlockingFootprintIndex.Remove(hashcode);
                }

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
                        list.Remove(item);
                    }
                }

                FootprintLocationIndex.Remove(item.EntityId);
            });
        }


        public static FootprintTileState Get(ulong entityId)
        {
            return SpacetimeService.Connections.Select(a => a.Value?.Db.FootprintTileState.EntityId.Find(entityId))
                                   .FirstOrDefault(a=>a!=null);
        }

        public static bool TryGet(ulong entityId, out FootprintTileState result)
        {
            result = Get(entityId);
            return result != null;
        }


        public static bool TryGetFootprintsOnLocation(SmallHexTile coord, out List<FootprintTileState> footprints)
        {
            return LocationToFootprintsIndex.TryGetValue(coord, out footprints!);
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