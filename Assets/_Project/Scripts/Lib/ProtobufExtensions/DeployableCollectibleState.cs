using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class DeployableCollectibleState
    {
        public static DeployableCollectibleState Get(ulong entityId) => SpacetimeService.conn.Db.DeployableCollectibleState.DeployableEntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out DeployableCollectibleState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static List<OffsetCoordinatesSmallMessage> UnmannedDeployableCoords
        {
            get
            {
                // In other words, all deployables collectibles with a location that aren't mounted.
                return SpacetimeService.conn.Db.DeployableCollectibleState.OwnerEntityId.Filter(Player.LocalEntityId)
                    .Where(vc => vc.Location != null && SpacetimeService.conn.Db.MountingState.EntityId.Find(vc.DeployableEntityId) == null)
                    .Select(vc => vc.Location).ToList();
            }
        }
    }
}