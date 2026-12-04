namespace BitCraft.Spacetime
{
    public partial class WallDesc
    {
        public static WallDesc Get(int buildingDescId) => SpacetimeService.conn.Db.WallDesc.BuildingId.Find(buildingDescId);

        public static bool TryGet(int buildingDescId, out WallDesc result)
        {
            result = Get(buildingDescId);
            return result != null;
        }
    }
}