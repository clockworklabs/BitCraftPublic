using System.Collections.Generic;

namespace BitCraft.Spacetime
{
    public partial class EnemyAiParamsDesc
    {
        public static IEnumerable<EnemyAiParamsDesc> Enumerator => SpacetimeService.conn.Db.EnemyAiParamsDesc.Iter();

        public static EnemyAiParamsDesc Get(int id) => SpacetimeService.conn.Db.EnemyAiParamsDesc.Id.Find(id);

        public static bool TryGet(int id, out EnemyAiParamsDesc result)
        {
            result = Get(id);
            return result != null;
        }
    }
}