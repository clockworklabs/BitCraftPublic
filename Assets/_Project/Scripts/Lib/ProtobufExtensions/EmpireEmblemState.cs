using UnityEngine;
using Region = BitCraft.Spacetime;

namespace BitCraft.Global
{
    public partial class EmpireEmblemState
    {
        public static EmpireEmblemState Get(ulong entityId) => SpacetimeService.global.Db.EmpireEmblemState.EntityId.Find(entityId);

        public static bool TryGet(ulong entityId, out EmpireEmblemState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}