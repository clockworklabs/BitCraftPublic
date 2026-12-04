using Google.Protobuf.Collections;
using System.Collections.Generic;
using System.Linq;


namespace BitCraft.Spacetime
{
    public partial class MobileEntityState
    {
        private static Dictionary<long, List<(ulong, FloatHexTile)>> LargeTileToEntities = [];

        static MobileEntityState()
        {
            // DAB Note: This should be refactored when we get index / fancy query support in spacetimedb client sdk
            SpacetimeRegionService.Conn.Db.MobileEntityState.OnInsert += InsertToLargeTileEntities;

            SpacetimeRegionService.Conn.Db.MobileEntityState.OnUpdate += (dbEvent, oldValue, newValue) =>
            {
                DeleteFromLargeTileEntities(dbEvent, oldValue);
                InsertToLargeTileEntities(dbEvent, newValue);
            };

            SpacetimeRegionService.Conn.Db.MobileEntityState.OnDelete += DeleteFromLargeTileEntities;
        }

        private static void InsertToLargeTileEntities(EventContext dbEvent, MobileEntityState insertedValue)
        {
            var hash = insertedValue.Location.ParentLargeTile.GetLongHashCodeWithDimension();
            if (!LargeTileToEntities.TryGetValue(hash, out var largeList))
            {
                largeList = [];
                LargeTileToEntities.Add(hash, largeList);
            }
            largeList.Add((insertedValue.EntityId, insertedValue.Location));
        }

        private static void DeleteFromLargeTileEntities(EventContext dbEvent, MobileEntityState deletedValue)
        {
            var hash = deletedValue.Location.ParentLargeTile.GetLongHashCodeWithDimension();
            if (LargeTileToEntities.TryGetValue(hash, out var largeList))
            {
                for (int i = 0; i < largeList.Count; i++)
                {
                    if (largeList[i].Item1 == deletedValue.EntityId)
                    {
                        largeList.RemoveAt(i);
                        break;
                    }
                }
                if (largeList.Count == 0)
                {
                    LargeTileToEntities.Remove(hash);
                }
            }
        }

        public static MobileEntityState Get(ulong EntityId)
        {
            return SpacetimeRegionService.Conn.Db.MobileEntityState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out MobileEntityState result)
        {
            result = Get(EntityId);
            return result != null;
        }

        public static bool TryGetEntitiesOnLargeTile(LargeHexTile tile, out List<(ulong, FloatHexTile)> entities)
        {
            var enemies = LargeTileToEntities.TryGetValue(tile.GetLongHashCodeWithDimension(), out entities);
            return enemies;
        }

        public static bool HasComponent(ulong EntityId)
        {
            return TryGet(EntityId, out var _);
        }

        public FloatHexTile Location => new(LocationX, LocationZ, Dimension);
        public FloatHexTile Destination => new(DestinationX, DestinationZ, Dimension);
    }
}

