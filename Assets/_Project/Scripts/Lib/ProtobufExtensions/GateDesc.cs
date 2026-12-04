namespace BitCraft.Spacetime
{
    public partial class GateDesc
    {
        public static GateDesc Get(int buildingDescId) => SpacetimeService.conn.Db.GateDesc.BuildingId.Find(buildingDescId);

        public static bool TryGet(int buildingDescId, out GateDesc result)
        {
            result = Get(buildingDescId);
            return result != null;
        }
    }
}