using System.Collections.Generic;

namespace BitCraft.Spacetime
{
    public partial class AbilityUnlockDesc
    {
        public static IEnumerable<AbilityUnlockDesc> Enumerator => SpacetimeService.conn.Db.AbilityUnlockDesc.Iter();

        public static AbilityUnlockDesc Get(int id) => SpacetimeService.conn.Db.AbilityUnlockDesc.Id.Find(id);
        public static bool TryGet(int id, out AbilityUnlockDesc result)
        {
            result = Get(id);
            return result != null;
        }
    }
}