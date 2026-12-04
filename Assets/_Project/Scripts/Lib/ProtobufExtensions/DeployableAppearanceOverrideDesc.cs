using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class DeployableAppearanceOverrideDesc
    {
        public static IEnumerable<DeployableAppearanceOverrideDesc> Enumerator => SpacetimeService.conn.Db.DeployableAppearanceOverrideDesc.Iter();

        public int PrimaryKey => Id;

        public static DeployableAppearanceOverrideDesc Get(int id) => SpacetimeService.conn.Db.DeployableAppearanceOverrideDesc.Id.Find(id);

        public static bool TryGet(int id, out DeployableAppearanceOverrideDesc desc)
        {
            desc = Get(id);
            return desc != null;
        }

        public static DeployableAppearanceOverrideDesc GetFromCollectible(int collectibleId) =>
            SpacetimeService.conn.Db.DeployableAppearanceOverrideDesc.CollectibleId.Find(collectibleId);

        public static bool TryGetFromCollectible(int collectibleId, out DeployableAppearanceOverrideDesc desc)
        {
            desc = GetFromCollectible(collectibleId);
            return desc != null;
        }

        public IReadOnlyList<string> AffectedModels =>
            AffectedModelAddresses != null && AffectedModelAddresses.Count > 0
                ? AffectedModelAddresses
                : new[] { AffectedModelAddress };

        public bool AffectsModel(string modelAddress) => AffectedModels.Contains(modelAddress);

        public static DeployableAppearanceOverrideDesc GetEquippedForOwner(ulong ownerEntityId, string modelAddress)
        {
            if (string.IsNullOrWhiteSpace(modelAddress))
            {
                return null;
            }

            var vault = SpacetimeService.conn.Db.VaultState.EntityId.Find(ownerEntityId);
            if (vault == null)
            {
                return null;
            }

            foreach (var collectible in vault.Collectibles.Where(collectible => collectible.Activated))
            {
                if (!CollectibleDesc.TryGet(collectible.Id, out var collectibleDesc)
                    || collectibleDesc.CollectibleType != CollectibleType.DeployableAppearanceOverride)
                {
                    continue;
                }

                var appearanceOverride = GetFromCollectible(collectible.Id);
                if (appearanceOverride != null && appearanceOverride.AffectsModel(modelAddress))
                {
                    return appearanceOverride;
                }
            }

            return null;
        }
    }
}