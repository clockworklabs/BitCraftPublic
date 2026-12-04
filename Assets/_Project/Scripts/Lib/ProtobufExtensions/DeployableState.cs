using System;
using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class DeployableStateV2
    {
        public string CensoredNickname => UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(Nickname) : Nickname;

        public static DeployableStateV2 Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.DeployableStateV2.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out DeployableStateV2 result)
        {
            result = SpacetimeService.conn.Db.DeployableStateV2.EntityId.Find(EntityId);
            return result != null;
        }

        public DeployableDesc Description => SpacetimeService.conn.Db.DeployableDesc.Id.Find(DeployableDescriptionId);

        public DeployableAppearanceOverrideDesc AppearanceOverride => AppearanceOverrideId > 0
            ? SpacetimeService.conn.Db.DeployableAppearanceOverrideDesc.Id.Find(AppearanceOverrideId)
            : null;

        public string EffectiveModelAddress => AppearanceOverride?.ModelAddress ?? Description?.ModelAddress;

        public string EffectiveIconAssetName => AppearanceOverride?.IconAssetName ?? CollectibleDesc.Get(Description?.DeployFromCollectibleId ?? 0)?.IconAssetName;

        public static IEnumerable<DeployableStateV2> GetNearbyDeployables(ulong playerEntityId, Func<SmallHexTile, int> getDistanceFunc, int maxDistance)
        {
            foreach (var deployable in SpacetimeService.conn.Db.DeployableStateV2.OwnerId.Filter(playerEntityId))
            {
                if (deployable.Hidden || !MobileEntityState.TryGet(deployable.EntityId, out var mobileEntityState))
                {
                    continue;
                }

                var distance = getDistanceFunc(mobileEntityState.Location.ParentSmallTile);
                if (distance <= maxDistance)
                {
                    yield return deployable;
                }
            }
        }
    }
}