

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
                    var regionState = SpacetimeService.conn.Db.WorldRegionState.Iter().FirstOrDefault();
                    if (regionState != null)
                    {
                        _totalChunks = regionState.WorldChunksCount;
                    }
                    else
                    {
                        Console.WriteLine("Size of world not loaded properly");
                        _totalChunks = DefaultTotalChunks;
                    }
                }

                return _totalChunks;
            }
        }
    }
}