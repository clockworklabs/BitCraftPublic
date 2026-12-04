

using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class ExplorationChunksState
    {
        private const int DefaultTotalChunks = 1;

        private static int _totalChunks;
        public static int TotalChunks
        {
            get
            {
                if (_totalChunks <= 0)
                {
                    var regionState = SpacetimeRegionService.Conn.Db.WorldRegionState.Iter().FirstOrDefault();
                    if (regionState != null)
                    {
                        _totalChunks = regionState.WorldChunksCount;
                    }
                    else
                    {
                        Log.Error("Size of world not loaded properly");
                        _totalChunks = DefaultTotalChunks;
                    }
                }

                return _totalChunks;
            }
        }

        public static ExplorationChunksState Get(ulong EntityId)
        {
            return SpacetimeRegionService.Conn.Db.ExplorationChunksState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out ExplorationChunksState result)
        {
            result = Get(EntityId);
            return result != null;
        }
    }
}

