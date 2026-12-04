using System.Collections.Generic;

namespace BitCraft.Global
{
    public partial class EmpireSiegeEngineState
    {
        public static IEnumerable<EmpireSiegeEngineState> Enumerator => SpacetimeService.global.Db.EmpireSiegeEngineState.Iter();

        public static EmpireSiegeEngineState Get(ulong entityId) => SpacetimeService.global.Db.EmpireSiegeEngineState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out EmpireSiegeEngineState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}