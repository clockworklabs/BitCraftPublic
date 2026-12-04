using System.Linq;

namespace BitCraft.Global
{
    public partial class EmpireRankState
    {

        public string CensoredTitle => UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(Title) : Title;

        public bool IsEmperor => IsEmperorRank(Rank);
        public bool IsNoble => IsNobleRank(Rank);
        public bool IsCitizen => IsCitizenRank(Rank);

        /// Any rank with permissions is considered an Authority
        public bool IsAuthority => IsAuthorityRank(Rank);

        public bool HasPermission(EmpirePermission permission)
        {
            var i = (int)permission;
            if (i < 0 || i >= Permissions.Count) return false;
            return Permissions[i];
        }

        public static bool IsEmperorRank(byte rank) => rank == 0;

        public static bool IsNobleRank(byte rank) => rank == 8;

        public static bool IsCitizenRank(byte rank) => rank == 9;

        /// Any rank with permissions is considered an Authority
        public static bool IsAuthorityRank(byte rank) => !IsNobleRank(rank) && !IsCitizenRank(rank); //Nobles and Citizens do not have any permissions

        public static EmpireRankState Get(ulong entityId) => SpacetimeService.global.Db.EmpireRankState.EntityId.Find(entityId);

        public static bool TryGet(ulong entityId, out EmpireRankState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static EmpireRankState Get(ulong empireEntityId, byte rank) => SpacetimeService.global.Db.EmpireRankState.EmpireEntityId.Filter(empireEntityId).FirstOrDefault(x => x.Rank == rank);
        public static bool TryGet(ulong empireEntityId, byte rank, out EmpireRankState result)
        {
            result = Get(empireEntityId, rank);
            return result != null;
        }
    }
}