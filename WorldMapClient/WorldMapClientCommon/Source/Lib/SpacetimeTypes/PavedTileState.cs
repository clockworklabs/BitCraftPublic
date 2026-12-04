namespace BitCraft.Spacetime
{
    public partial class PavedTileState
    {
        static internal HashSet<long> NativePavementIndex = new HashSet<long>(82944);

        // DAB Note: This is necessary since client coordinate hashcode is not the same as server coordinate hashcode
        // because of the dimension and the 64/128 bits discrepancy. #unhappy
        static private Dictionary<ulong, long> EntityIdToLocationHash = new Dictionary<ulong, long>();
        static private Dictionary<long, ulong> LocationHashToEntityId = new Dictionary<long, ulong>();
        private static Dictionary<ulong, int> RefCountByEntityId = new();

        public static void RegisterHandlers(DbConnection dbConnection)
        {
            dbConnection.Db.PavedTileState.OnInsert += (dbEvent, newPavedTileState) =>
            {
                //Maintain the same cache across multiple connections
                if (RefCountByEntityId.TryGetValue(newPavedTileState.EntityId, out var refCount))
                {
                    RefCountByEntityId[newPavedTileState.EntityId] = refCount + 1;
                    return;
                }
                RefCountByEntityId.Add(newPavedTileState.EntityId, 1);

                var pavedTileState = dbConnection.Db.LocationState.EntityId.Find(newPavedTileState.EntityId);
                if (pavedTileState == null) return;
                
                // This needs to be a slow EntityId.Find since we can't guarantee insert order and location might be added after the pavedtile
                var hash = pavedTileState.SmallHexTileCoordinates.GetLongHashCode();
                NativePavementIndex.Add(hash);
                EntityIdToLocationHash[newPavedTileState.EntityId] = hash;
                LocationHashToEntityId[hash] = newPavedTileState.EntityId;
            };

            dbConnection.Db.PavedTileState.OnDelete += (dbEvent, oldPavedTileState) =>
            {
                //Maintain the same cache across multiple connections
                if (!RefCountByEntityId.TryGetValue(oldPavedTileState.EntityId, out var refCount))
                {
                    return;
                }
                if (refCount > 1)
                {
                    RefCountByEntityId[oldPavedTileState.EntityId] = refCount - 1;
                    return;
                }
                RefCountByEntityId.Remove(oldPavedTileState.EntityId);
                
                var hash = EntityIdToLocationHash[oldPavedTileState.EntityId];
                NativePavementIndex.Remove(hash);
                EntityIdToLocationHash.Remove(oldPavedTileState.EntityId);
                LocationHashToEntityId.Remove(hash);
            };
        }

        public static PavedTileState Get(ulong entityId)
        {
            return SpacetimeService.Connections.Values.Select(a => a?.Db.PavedTileState.EntityId.Find(entityId))
                                   .FirstOrDefault(a => a != null);
        }

        public static bool TryGet(ulong entityId, out PavedTileState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static PavedTileState GetComponentAtLocation(SmallHexTile coords)
        {
            var hash = coords.GetLongHashCode();
            if (NativePavementIndex.Contains(hash))
            {
                LocationHashToEntityId.TryGetValue(hash, out var entityId);
                var pavedTile = Get(entityId);
                if (pavedTile != null)
                {
                    return pavedTile;
                }
            }
            return default;
        }

        public static bool TryGetComponentAtLocation(SmallHexTile coords, out PavedTileState component)
        {
            component = GetComponentAtLocation(coords);
            return component != null;
        }

        public static bool HasElementAtLocation(SmallHexTile coords)
        {
            return NativePavementIndex.Contains(coords.GetLongHashCode());
        }
    }
}