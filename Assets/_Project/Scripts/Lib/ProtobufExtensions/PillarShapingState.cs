using System;
using System.Collections.Generic;
using Unity.Collections;
using System.Linq;
using SpacetimeDB;

namespace BitCraft.Spacetime
{
    public partial class PillarShapingState
    {
        // DAB Note: This is necessary since client coordinate hashcode is not the same as server coordinate hashcode
        // because of the dimension and the 64/128 bits discrepancy. #unhappy
        static private Dictionary<LargeHexTile, ulong> LocationHashToEntityId = new Dictionary<LargeHexTile, ulong>();

        static private Dictionary<LargeHexTile, int> LocationHashToOverride = new Dictionary<LargeHexTile, int>();
        public static event Action<LargeHexTile> OnLocationChanged;


        public static void RegisterHandlers()
        {
            SpacetimeService.conn.Db.PillarShapingState.OnInsert += PillarShapingState_OnInsert;
            SpacetimeService.conn.Db.PillarShapingState.OnBeforeDelete += PillarShapingState_OnBeforeDelete;
        }

        public static PillarShapingState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.PillarShapingState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out PillarShapingState result)
        {
            result = SpacetimeService.conn.Db.PillarShapingState.EntityId.Find(EntityId);
            return result != null;
        }

        public static PillarShapingState GetComponentAtLocation(LargeHexTile largeHexTile)
        {
            if (LocationHashToEntityId.TryGetValue(largeHexTile, out var entityId))
            {
                var PillarShaping = Get(entityId);
                if (PillarShaping != null)
                {
                    return PillarShaping;
                }
            }

            return null;
        }

        public static bool TryGetPillarIdAtLocation(LargeHexTile largeTile, out int pillarId)
        {
            if (LocationHashToOverride.TryGetValue(largeTile, out pillarId))
            {
                return true;
            }

            if (TryGetComponentAtLocation(largeTile, out var pillarState))
            {
                pillarId = pillarState.PillarTypeId;
                return true;
            }

            return false;
        }

        private static bool TryGetComponentAtLocation(LargeHexTile largeTile, out PillarShapingState component)
        {
            component = GetComponentAtLocation(largeTile);
            return component != null;
        }

        public static bool HasElementAtLocation(LargeHexTile largeHexTile)
        {
            return LocationHashToEntityId.ContainsKey(largeHexTile);
        }

        public static void RemoveElementAtLocation(LargeHexTile largeHexTile)
        {
            LocationHashToEntityId.Remove(largeHexTile);
        }

        public static void AddOverride(LargeHexTile largeHexTile, int pillarTypeId)
        {
            if (LocationHashToOverride.TryGetValue(largeHexTile, out var pillarOverride))
            {
                if (pillarOverride == pillarTypeId)
                {
                    return;
                }
            }

            ClearOverride();
            LocationHashToOverride[largeHexTile] = pillarTypeId;

            MainSceneController.Shared.HexTerrain.PlayModeHexTileTerrainBuilder.RefreshLargeHexTile(largeHexTile);
        }

        public static void ClearOverride()
        {
            var locations = LocationHashToOverride.Keys.ToList();
            LocationHashToOverride.Clear();
            foreach (var largeHexTile in locations)
            {
                MainSceneController.Shared.HexTerrain.PlayModeHexTileTerrainBuilder.RefreshLargeHexTile(largeHexTile);
            }
        }

        private static void PillarShapingState_OnInsert(EventContext dbEvent, PillarShapingState newPillarShapingState)
        {
            var coord = LocationState.Get(newPillarShapingState.EntityId).SmallHexTileCoordinates.ParentLargeTile;
            LocationHashToEntityId[coord] = newPillarShapingState.EntityId;
            OnLocationChanged?.Invoke(coord);
        }

        private static void PillarShapingState_OnBeforeDelete(EventContext dbEvent, PillarShapingState oldPillarShapingState)
        {
            var coord = LocationState.Get(oldPillarShapingState.EntityId).SmallHexTileCoordinates.ParentLargeTile;
            LocationHashToEntityId.Remove(coord);
            OnLocationChanged?.Invoke(coord);
        }
    }
}
