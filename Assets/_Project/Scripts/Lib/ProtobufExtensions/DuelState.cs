using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class DuelState
    {
        public static DuelState Get()
        {
            return SpacetimeService.conn.Db.DuelState.Iter().FirstOrDefault();
        }

        public static bool CanAttackPlayer(ulong playerEntityId)
        {
            var duel = Get();
            return duel != null && playerEntityId != Player.LocalEntityId && duel.PlayerEntityIds.Contains(playerEntityId);
        }

        public ulong GetOpponent()
        {
            return PlayerEntityIds.FirstOrDefault(p => p != Player.LocalEntityId);
        }
    }
}