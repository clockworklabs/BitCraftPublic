using System.Collections.Generic;

namespace BitCraft.Spacetime
{
    public partial class LootChestState
    {
        //DAB Note: custom index
        // DAB NOTE: We need this for now because the location state can be removed before the footprint tile
        private static Dictionary<SmallHexTile, LootChestState> LocationToChestIndex = new Dictionary<SmallHexTile, LootChestState>(32);

        public static void RegisterHandlers()
        {
            SpacetimeService.conn.Db.LootChestState.OnInsert += (dbEvent, item) =>
            {
                var coord = SpacetimeService.conn.Db.LocationState.EntityId.Find(item.EntityId).SmallHexTileCoordinates;
                LocationToChestIndex.TryAdd(coord, item);
            };

            SpacetimeService.conn.Db.LootChestState.OnBeforeDelete += (dbEvent, item) =>
            {
                var coord = SpacetimeService.conn.Db.LocationState.EntityId.Find(item.EntityId).SmallHexTileCoordinates;
                LocationToChestIndex.Remove(coord);
            };
        }

        public static LootChestState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.LootChestState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out LootChestState result)
        {
            result = SpacetimeService.conn.Db.LootChestState.EntityId.Find(EntityId);
            return result != null;
        }

        public static LootChestState GetComponentAtLocation(SmallHexTile coords)
        {
            LocationToChestIndex.TryGetValue(coords, out var r);
            return r;
        }

        public HexDirection Direction => DirectionIndex > 0 ? (HexDirection)DirectionIndex : HexDirection.Ne;
    }
}