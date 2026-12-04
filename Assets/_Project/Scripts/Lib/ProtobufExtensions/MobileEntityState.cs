using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class MobileEntityState
    {
        private static Dictionary<LargeHexTile, List<(ulong, FloatHexTile)>> LargeTileToEntities = new();
        private static Dictionary<ulong, LargeHexTile> EntityToLargeTile = new();

        public static void RegisterHandlers()
        {
            LargeTileToEntities.Clear();
            EntityToLargeTile.Clear();

            // DAB Note: This should be refactored when we get index / fancy query support in spacetimedb client sdk
            SpacetimeService.conn.Db.MobileEntityState.OnInsert += InsertToLargeTileEntities;

            SpacetimeService.conn.Db.MobileEntityState.OnUpdate += (dbEvent, oldValue, newValue) =>
            {
                DeleteFromLargeTileEntities(dbEvent, oldValue);
                InsertToLargeTileEntities(dbEvent, newValue);
            };

            SpacetimeService.conn.Db.MobileEntityState.OnDelete += DeleteFromLargeTileEntities;
        }

        private static void InsertToLargeTileEntities(EventContext dbEvent, MobileEntityState insertedValue)
        {
            if (EntityToLargeTile.TryGetValue(insertedValue.EntityId, out var oldLocation))
            {
                Debug.LogError($"Removing duplicate MobileEntityState {insertedValue.EntityId} - this should never happen");
                RemoveEntity(oldLocation, insertedValue.EntityId);
            }

            var coord = insertedValue.Location.ParentLargeTile;
            if (!LargeTileToEntities.TryGetValue(coord, out var largeList))
            {
                largeList = new List<(ulong, FloatHexTile)>();
                LargeTileToEntities.Add(coord, largeList);
            }

            largeList.Add((insertedValue.EntityId, insertedValue.Location));
            EntityToLargeTile[insertedValue.EntityId] = coord;
        }

        private static void DeleteFromLargeTileEntities(EventContext dbEvent, MobileEntityState deletedValue)
        {
            if (!EntityToLargeTile.TryGetValue(deletedValue.EntityId, out var largeHexTile))
            {
                return;
            }

            RemoveEntity(largeHexTile, deletedValue.EntityId);
            EntityToLargeTile.Remove(deletedValue.EntityId);
        }

        private static void RemoveEntity(LargeHexTile coord, ulong entityId)
        {
            if (!LargeTileToEntities.TryGetValue(coord, out var entities))
            {
                return;
            }

            for (var i = entities.Count - 1; i >= 0; i--)
            {
                if (entities[i].Item1 == entityId)
                {
                    entities.RemoveAt(i);
                    break;
                }
            }

            if (entities.Count == 0)
            {
                LargeTileToEntities.Remove(coord);
            }
        }

        public static MobileEntityState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.MobileEntityState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out MobileEntityState result)
        {
            result = SpacetimeService.conn.Db.MobileEntityState.EntityId.Find(EntityId);
            return result != null;
        }

        public static IEnumerable<ulong> EntityIdsOnTile(SmallHexTile tile)
        {
            if (LargeTileToEntities.TryGetValue(tile.ParentLargeTile, out var largeList))
            {
                for (var i = 0; i < largeList.Count; i++)
                {
                    var (entityId, t) = largeList[i];
                    if (t.ParentSmallTile == tile)
                    {
                        yield return entityId;
                    }
                }
            }
        }

        public static bool TryGetEntitiesOnLargeTile(LargeHexTile tile, out List<(ulong, FloatHexTile)> entities)
        {
            var enemies = LargeTileToEntities.TryGetValue(tile, out entities);
            return enemies;
        }

        public static bool HasComponent(ulong EntityId)
        {
            return TryGet(EntityId, out var _);
        }

        public FloatHexTile Location => new FloatHexTile(LocationX, LocationZ, Dimension);
        public FloatHexTile Destination => new FloatHexTile(DestinationX, DestinationZ, Dimension);
    }
}