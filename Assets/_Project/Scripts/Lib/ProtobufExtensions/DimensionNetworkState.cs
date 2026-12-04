
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class DimensionNetworkState
    {
        public static DimensionNetworkState Get(uint dimension)
        {
            var dimensionNetworkId = SpacetimeService.conn.Db.DimensionDescriptionState.DimensionId.Find(dimension)?.DimensionNetworkEntityId ?? 0;
            return SpacetimeService.conn.Db.DimensionNetworkState.EntityId.Find(dimensionNetworkId);
        }

        public static bool CanDeployDeployables()
        {
            var buildingId = Get(Dimensions.CurrentDimensionId).BuildingId;
            return SpacetimeService.conn.Db.PortalState.TargetBuildingEntityId.Filter(buildingId).Any(ps => ps.AllowDeployables) ||
                   SpacetimeService.conn.Db.PlayerHousingState.NetworkEntityId.Find(buildingId) != null;
        }

    }
}