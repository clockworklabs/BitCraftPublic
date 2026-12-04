using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class DeployableDesc
    {
        public static IEnumerable<DeployableDesc> Enumerator => SpacetimeService.conn.Db.DeployableDesc.Iter();

        public int PrimaryKey => Id;

        public PathfindingDesc Pathfinding => SpacetimeService.conn.Db.PathfindingDesc.Id.Find(PathfindingId);

        public static DeployableDesc Get(int id) => SpacetimeService.conn.Db.DeployableDesc.Id.Find(id);
        public static bool TryGet(int id, out DeployableDesc desc)
        {
            desc = Get(id);
            return desc != null;
        }

        public static DeployableDesc GetFromCollectible(int collectibleId) => SpacetimeService.conn.Db.DeployableDesc.DeployFromCollectibleId.Find(collectibleId);
        public static bool TryGetFromCollectible(int collectibleId, out DeployableDesc desc)
        {
            desc = GetFromCollectible(collectibleId);
            return desc != null;
        }

        public DeployableAppearanceOverrideDesc GetEquippedAppearanceOverride(ulong ownerEntityId)
        {
            return DeployableAppearanceOverrideDesc.GetEquippedForOwner(ownerEntityId, ModelAddress);
        }

        public string GetEffectiveModelAddress(ulong ownerEntityId)
        {
            return GetEquippedAppearanceOverride(ownerEntityId)?.ModelAddress ?? ModelAddress;
        }

        public static int GetFreeSlot(ulong playerEntityId, ulong deployableEntityId)
        {
            if (!DeployableStateV2.TryGet(deployableEntityId, out var deployable))
            {
                return -1;
            }
            var deployableDescription = Get(deployable.DeployableDescriptionId);
            if (deployableDescription.Capacity == 0)
            {
                return -1; // not a deployable.
            }

            // Driver seat for the owner. It should always be available.
            if (deployable.OwnerId == playerEntityId)
            {
                return 0;
            }
            var allUsedSlots = SpacetimeService.conn.Db.MountingState.DeployableEntityId.Filter(deployableEntityId).Select(mt => mt.DeployableSlot);
            var deployableSlots = new bool[deployableDescription.Capacity];
            foreach (var slot in allUsedSlots)
            {
                deployableSlots[slot] = true;
            }
            for (int i = 1; i < deployableSlots.Length; i++)
            {
                if (!deployableSlots[i])
                {
                    // Found a free passenger slot
                    return i;
                }
            }
            // No free passenger slot
            return -1;
        }

    }
}