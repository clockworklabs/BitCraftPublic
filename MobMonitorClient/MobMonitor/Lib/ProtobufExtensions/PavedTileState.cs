

using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class PavedTileState
    {
        static internal HashSet<long> NativePavementIndex = new(82944);

        // DAB Note: This is necessary since client coordinate hashcode is not the same as server coordinate hashcode
        // because of the dimension and the 64/128 bits discrepancy. #unhappy
        static private Dictionary<ulong, long> EntityIdToLocationHash = [];
        static private Dictionary<long, ulong> LocationHashToEntityId = [];

        public static void RegisterHandlers()
        {
            SpacetimeRegionService.Conn.Db.PavedTileState.OnInsert += (dbEvent, newPavedTileState) =>
            {
                // This needs to be a slow EntityId.Find since we can't guarantee insert order and location might be added after the pavedtile
                var hash = SpacetimeRegionService.Conn.Db.LocationState.EntityId.Find(newPavedTileState.EntityId).SmallHexTileCoordinates.GetLongHashCode();
                NativePavementIndex.Add(hash);
                EntityIdToLocationHash[newPavedTileState.EntityId] = hash;
                LocationHashToEntityId[hash] = newPavedTileState.EntityId;
            };

            SpacetimeRegionService.Conn.Db.PavedTileState.OnDelete += (dbEvent, oldPavedTileState) =>
            {
                var hash = EntityIdToLocationHash[oldPavedTileState.EntityId];
                NativePavementIndex.Remove(hash);
                EntityIdToLocationHash.Remove(oldPavedTileState.EntityId);
                LocationHashToEntityId.Remove(hash);
            };
        }

        public static PavedTileState Get(ulong EntityId)
        {
            return SpacetimeRegionService.Conn.Db.PavedTileState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out PavedTileState result)
        {
            result = Get(EntityId);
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

