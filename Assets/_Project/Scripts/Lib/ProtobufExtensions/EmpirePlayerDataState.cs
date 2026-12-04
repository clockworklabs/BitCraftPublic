namespace BitCraft.Global
{
    public partial class EmpirePlayerDataState
    {
        public bool IsEmperor => EmpireRankState.IsEmperorRank(Rank);
        public bool IsAuthority => EmpireRankState.IsAuthorityRank(Rank);

        public static EmpirePlayerDataState Get(ulong entityId) => SpacetimeService.global.Db.EmpirePlayerDataState.EntityId.Find(entityId);

        public static bool TryGet(ulong entityId, out EmpirePlayerDataState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public bool HasPermission(EmpirePermission permission) => EmpireRankState.TryGet(EmpireEntityId, Rank, out var empireRankState) && empireRankState.HasPermission(permission);
    }
}