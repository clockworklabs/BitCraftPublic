using System.Collections.Generic;

namespace BitCraft.Global
{
    public partial class EmpireDirectiveState
    {
        public string CensoredDirectiveMessage => UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(DirectiveMessage) : DirectiveMessage;

        public static EmpireDirectiveState Get(ulong entityId) => SpacetimeService.global.Db.EmpireDirectiveState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out EmpireDirectiveState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}