

namespace BitCraft.Spacetime
{
    public partial class StaminaState
    {
        public static StaminaState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.StaminaState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out StaminaState result)
        {
            result = SpacetimeService.conn.Db.StaminaState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}


