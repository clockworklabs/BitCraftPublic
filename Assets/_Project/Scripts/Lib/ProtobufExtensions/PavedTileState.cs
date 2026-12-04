

using System.Collections.Generic;
using Unity.Collections;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class PavedTileState
    {
        // DAB Note: This is necessary since client coordinate hashcode is not the same as server coordinate hashcode
        // because of the dimension and the 64/128 bits discrepancy. #unhappy
        static private Dictionary<SmallHexTile, ulong> LocationHashToEntityId = new Dictionary<SmallHexTile, ulong>();

        public static void RegisterHandlers()
        {
            SpacetimeService.conn.Db.PavedTileState.OnInsert += (dbEvent, newPavedTileState) =>
            {
                // This needs to be a slow FindByEntityId since we can't guarantee insert order and location might be added after the pavedtile
                var coord = SpacetimeService.conn.Db.LocationState.EntityId.Find(newPavedTileState.EntityId).SmallHexTileCoordinates;
                LocationHashToEntityId[coord] = newPavedTileState.EntityId;
            };

            SpacetimeService.conn.Db.PavedTileState.OnBeforeDelete += (dbEvent, oldPavedTileState) =>
            {
                var coord = SpacetimeService.conn.Db.LocationState.EntityId.Find(oldPavedTileState.EntityId).SmallHexTileCoordinates;
                LocationHashToEntityId.Remove(coord);
            };
        }

        public static PavedTileState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.PavedTileState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out PavedTileState result)
        {
            result = SpacetimeService.conn.Db.PavedTileState.EntityId.Find(EntityId);
            return result != null;
        }

        public static PavedTileState GetComponentAtLocation(SmallHexTile coords)
        {
            if (LocationHashToEntityId.TryGetValue(coords, out var entityId))
            {
                var pavedTile = Get(entityId);
                if (pavedTile != null)
                {
                    return pavedTile;
                }
            }
            return null;
        }

        public static bool TryGetComponentAtLocation(SmallHexTile coords, out PavedTileState component)
        {
            component = GetComponentAtLocation(coords);
            return component != null;
        }

        public static bool HasElementAtLocation(SmallHexTile coords)
        {
            return LocationHashToEntityId.ContainsKey(coords);
        }
    }
}



