using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private const string StartingCollectionTitle = "Starting collection";
        private const string WithdrawFromVaultTitle = "Withdraw from Vault";
        private const string LockedCollectibleTitle = "Untradeable - locked to your account";

        private sealed partial class InteractionIndex
        {
            private bool CanIndexCollectionPanel(int id, EntityDetailTab tab, string title)
            {
                if (tab == EntityDetailTab.Use) return title is WithdrawFromVaultTitle or LockedCollectibleTitle;
                return title == StartingCollectionTitle || connection.Db.CollectibleDesc.Id.Find(id)?.StartingLoadout == false;
            }

            private IEnumerable<object> AddCollectionPanels()
            {
                var db = connection.Db;
                foreach (var collectible in db.CollectibleDesc.Iter())
                {
                    yield return null;
                    var entry = One(Collectible(collectible.Id));
                    if (collectible.StartingLoadout)
                        Add(StartingCollectionTitle, outputs: entry, order: 10);

                    if (collectible.Locked)
                    {
                        Add(LockedCollectibleTitle, entry, order: 80);
                        continue;
                    }

                    if (!ItemDesc.TryGet(collectible.ItemDeedId, out var deed)) continue;
                    var deedLink = One(new RelatedEntity(EntityType.Item, deed.Id, allowHiddenReference: !deed.CompendiumEntry));
                    Add(WithdrawFromVaultTitle, entry, deedLink, order: 80);

                    // Shared placeholder deeds do not identify a collectible to add back.
                    if (!collectible.StartingLoadout && !db.CollectibleDesc.ItemDeedId.Filter(deed.Id).Any(other => other.Id != collectible.Id))
                        Add("Add to Vault", deedLink, entry,
                            restrictions: collectible.AutoCollect ? null : Restrictions(knowledge: collectible.RequiredKnowledgesToConvert),
                            order: 10);
                }
            }
        }
    }
}