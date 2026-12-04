

namespace BitCraft.Spacetime
{
    public partial class DimensionDescriptionState
    {
        public static DimensionDescriptionState Get(uint EntityId)
        {
            return SpacetimeRegionService.Conn.Db.DimensionDescriptionState.DimensionId.Find(EntityId);
        }

        public static bool TryGet(uint EntityId, out DimensionDescriptionState result)
        {
            result = Get(EntityId);
            return result != null;
        }

        public static bool HasDimension(uint EntityId)
        {
            return TryGet(EntityId, out var _);
        }
    }
}

