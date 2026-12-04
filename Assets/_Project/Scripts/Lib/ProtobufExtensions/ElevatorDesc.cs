namespace BitCraft.Spacetime
{
    public partial class ElevatorDesc
    {
        public static ElevatorDesc Get(int buildingDescId) => SpacetimeService.conn.Db.ElevatorDesc.BuildingId.Find(buildingDescId);

        public static bool TryGet(int buildingDescId, out ElevatorDesc result)
        {
            result = Get(buildingDescId);
            return result != null;
        }
    }
}