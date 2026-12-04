using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Global
{
    public partial class EmpireState
    {
        public static IEnumerable<EmpireState> Enumerator => SpacetimeService.global.Db.EmpireState.Iter();

        public EmpireEmblemState Emblem => SpacetimeService.global.Db.EmpireEmblemState.EntityId.Find(EntityId);
        public EmpireDirectiveState Directive => SpacetimeService.global.Db.EmpireDirectiveState.EntityId.Find(EntityId);

        public UnityEngine.Color Color1 => SpacetimeService.conn.Db.EmpireColorDesc.Id.Find(Emblem.Color1Id).ColorArgb.ToColorARGB();
        public UnityEngine.Color Color2 => SpacetimeService.conn.Db.EmpireColorDesc.Id.Find(Emblem.Color2Id).ColorArgb.ToColorARGB();
        public string CensoredName => UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(Name) : Name;
        public string CensoredDirectiveMessage => Directive.CensoredDirectiveMessage;

        public static EmpireState Get(ulong entityId) => SpacetimeService.global?.Db.EmpireState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out EmpireState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static EmpireState GetByCapitalBuildingEntityId(ulong entityId) => SpacetimeService.global.Db.EmpireState.CapitalBuildingEntityId.Find(entityId);
        public static bool TryGetByCapitalBuildingEntityId(ulong entityId, out EmpireState result)
        {
            result = GetByCapitalBuildingEntityId(entityId);
            return result != null;
        }

        public static EmpireState GetByName(string name)
        {
            var empire = SpacetimeService.global.Db.EmpireState.Name.Find(name);
            if (empire != null)
            {
                return empire;
            }

            name = name.ToLowerInvariant();
            return SpacetimeService.global.Db.EmpireState.Iter().FirstOrDefault(es => es.Name.ToLowerInvariant() == name);
        }
    }
}