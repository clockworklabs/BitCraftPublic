using System.Collections.Generic;

namespace BitCraft.Spacetime
{
    public partial class AbilityCustomDesc
    {
        public static IEnumerable<AbilityCustomDesc> Enumerator => SpacetimeService.conn.Db.AbilityCustomDesc.Iter();

        public static AbilityCustomDesc Get(int id) => SpacetimeService.conn.Db.AbilityCustomDesc.Id.Find(id);
        public static bool TryGet(int id, out AbilityCustomDesc result)
        {
            result = Get(id);
            return result != null;
        }
    }
}