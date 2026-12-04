using System.Collections.Generic;

namespace BitCraft.Global
{
    public partial class EmpireSettlementState
    {
        public static IEnumerable<EmpireSettlementState> Enumerator => SpacetimeService.global.Db.EmpireSettlementState.Iter();

        public static EmpireSettlementState Get(ulong entityId) => SpacetimeService.global.Db.EmpireSettlementState.BuildingEntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out EmpireSettlementState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}