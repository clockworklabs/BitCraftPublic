using System.Collections.Generic;

namespace BitCraft.Global
{
    public partial class EmpireFoundryState
    {
        public static IEnumerable<EmpireFoundryState> Enumerator => SpacetimeService.global.Db.EmpireFoundryState.Iter();

        public static EmpireFoundryState Get(ulong entityId) => SpacetimeService.global.Db.EmpireFoundryState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out EmpireFoundryState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}