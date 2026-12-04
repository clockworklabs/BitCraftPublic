using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class EmpireTerritoryDesc
    {
        public static EmpireTerritoryDesc Get(int territorySize) => SpacetimeService.conn.Db.EmpireTerritoryDesc.Iter().OrderBy(x => x.Chunks).LastOrDefault(x => x.Chunks <= territorySize);

        public static IEnumerable<EmpireTerritoryDesc> GetDistinctRankCounts(byte rank)
        {
            var lastRankCount = -1;

            foreach (var empireTerritoryDesc in SpacetimeService.conn.Db.EmpireTerritoryDesc.Iter())
            {
                var rankCount = empireTerritoryDesc.Ranks[rank];

                if (rankCount == lastRankCount)
                {
                    continue;
                }

                lastRankCount = rankCount;

                yield return empireTerritoryDesc;
            }
        }
    }
}