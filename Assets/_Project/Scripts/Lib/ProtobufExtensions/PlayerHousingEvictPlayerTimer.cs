using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class PlayerHousingEvictPlayerTimer
    {
        public static IEnumerable<PlayerHousingEvictPlayerTimer> Enumerator => SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.Iter();

        public static PlayerHousingEvictPlayerTimer GetByPlayer(ulong playerEntityId) => SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.PlayerEntityId.Filter(playerEntityId).FirstOrDefault();
        public static bool TryGetByPlayer(ulong playerEntityId, out PlayerHousingEvictPlayerTimer result)
        {
            result = GetByPlayer(playerEntityId);
            return result != null;
        }
    }
}