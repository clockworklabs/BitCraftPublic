

namespace BitCraft.Spacetime
{
    public partial class KnowledgeBattleActionState
    {
        public static KnowledgeBattleActionState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.KnowledgeBattleActionState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out KnowledgeBattleActionState result)
        {
            result = SpacetimeService.conn.Db.KnowledgeBattleActionState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}


