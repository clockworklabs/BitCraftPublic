using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BitCraft.Spacetime;

namespace BitCraft
{
    //Current assumptions:
    //  - Chunk cannot be un-explored
    //  - Only Overworld chunks can be explored
    public class PlayerCachedExplorationMap
    {
        private ulong PlayerId;
        private bool[,] ExplorationMap;

        public PlayerCachedExplorationMap(ulong playerId)
        {
            PlayerId = playerId;
            var globals = WorldRegionState.Region;
            ExplorationMap = new bool[globals.WorldWidthChunks, globals.WorldHeightChunks];
            SpacetimeService.conn.Db.ExplorationChunksStateV2.OnUpdate += ExplorationChunksState_OnUpdate;
            UpdateMap(SpacetimeService.conn.Db.ExplorationChunksStateV2.EntityId.Find(playerId));
        }

        ~PlayerCachedExplorationMap()
        {
            SpacetimeService.conn.Db.ExplorationChunksStateV2.OnUpdate -= ExplorationChunksState_OnUpdate;
        }

        private void ExplorationChunksState_OnUpdate(EventContext dbEvent, ExplorationChunksStateV2 oldValue, ExplorationChunksStateV2 newValue)
        {
            if (newValue.EntityId == PlayerId)
            {
                UpdateMap(newValue);
            }
        }

        private void UpdateMap(ExplorationChunksStateV2 state)
        {
            if (state == null)
            {
                return;
            }

            var globals = WorldRegionState.Region;
            foreach (var c in state.ExploredChunks)
            {
                // It has happened that players had an out-of-bounds exploration chunk in this vec
                // Checking for that case here to avoid an exception
                if (c.X < 0 || c.X >= globals.WorldWidthChunks || c.Z < 0 || c.Z >= globals.WorldHeightChunks)
                {
                    continue;
                }
                ExplorationMap[c.X, c.Z] = true;
            }
        }

        public bool IsExplored(ChunkCoordinates c)
        {
            return ExplorationMap[c.X, c.Z];
        }
    }
}