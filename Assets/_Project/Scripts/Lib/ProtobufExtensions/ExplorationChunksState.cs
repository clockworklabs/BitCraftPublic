

using System.Linq;
using UnityEngine;
using System.Collections.Generic;

namespace BitCraft.Spacetime
{
    public partial class ExplorationChunksStateV2
    {
        private const int DefaultTotalChunks = 1;

        private static int _totalChunks;
        public static int TotalChunks
        {
            get
            {
                if (_totalChunks <= 0)
                {
                    var globals = SpacetimeService.conn.Db.WorldRegionState.Iter().FirstOrDefault();
                    if (globals != null)
                    {
                        _totalChunks = globals.WorldChunksCount;
                    }
                    else
                    {
                        Debug.LogError("Size of world not loaded properly");
                        _totalChunks = DefaultTotalChunks;
                    }
                }

                return _totalChunks;
            }
        }

        public static void SetTotalChunks(int totalChunks)
        {
            _totalChunks = totalChunks;
        }

        public static ExplorationChunksStateV2 Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.ExplorationChunksStateV2.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out ExplorationChunksStateV2 result)
        {
            result = SpacetimeService.conn.Db.ExplorationChunksStateV2.EntityId.Find(EntityId);
            return result != null;
        }

        public IEnumerable<ChunkCoordinates> ExploredChunks
        {
            get
            {
                int c = 0;
                int worldWidth = WorldRegionState.Region.WorldWidthChunks;
                for (int i = 0; i < Bitmap.Count; i++)
                {
                    ulong val = Bitmap[i];
                    if (val == 0)
                    {
                        continue;
                    }
                    for (int j = 0; j < 64; j++)
                    {
                        if ((val & (1UL << j)) != 0)
                        {
                            yield return CoordsFromIndex(i, j, worldWidth);
                            if (++c == ExploredChunksCount)
                            {
                                yield break;
                            }
                        }
                    }
                }
            }
        }

        public bool IsChunkExplored(ChunkCoordinates c)
        {
            var (listIndex, bitmask) = GetIndex(c);
            if (listIndex >= Bitmap.Count || listIndex < 0)
            {
                return false;
            }
            return (Bitmap[listIndex] & bitmask) != 0;
        }

        private (int listIndex, ulong bitmask) GetIndex(ChunkCoordinates c)
        {
            int coordIndex = c.Z * WorldRegionState.Region.WorldWidthChunks + c.X;
            int listIndex = coordIndex / 64;
            ulong bitmask = 1UL << (coordIndex % 64);
            return (listIndex, bitmask);
        }

        private ChunkCoordinates CoordsFromIndex(int index, int worldWidth)
        {
            int x = index % worldWidth;
            int z = index / worldWidth;
            return new ChunkCoordinates((short)x, (short)z, Dimensions.OVERWORLD);
        }

        private ChunkCoordinates CoordsFromIndex(int listIndex, int bitIndex, int worldWidth)
        {
            int index = listIndex * 64 + bitIndex;
            return CoordsFromIndex(index, worldWidth);
        }

        public IEnumerable<ChunkCoordinates> DiffNewChunks(ExplorationChunksStateV2 oldState)
        {
            if (ExploredChunksCount <= oldState.ExploredChunksCount)
            {
                yield break;
            }

            int worldWidth = WorldRegionState.Region.WorldWidthChunks;
            for (int i = 0; i < Bitmap.Count; i++)
            {
                var b1 = oldState.Bitmap[i];
                var b2 = Bitmap[i];
                if (b1 != b2)
                {
                    var diff = b1 ^ b2;
                    for (int j = 0; j < 64; j++)
                    {
                        if ((diff & (1UL << j)) != 0)
                        {
                            yield return CoordsFromIndex(i, j, worldWidth);
                        }
                    }
                }
            }
        }
    }
}