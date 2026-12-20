using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private const string UnavailablePremiumShopTitle = "Premium Shop, not currently available";

        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddPremiumShopPanels()
            {
                var products = connection.Db.PremiumItemDesc.Iter().ToArray();
                var availableCollectibles = products.Where(product => product.IsEnabled)
                    .SelectMany(product => product.CollectibleIds).ToHashSet();
                var unavailableCollectibles = new HashSet<int>();
                foreach (var product in products)
                {
                    yield return null;
                    if (!product.IsEnabled)
                    {
                        foreach (var id in product.CollectibleIds)
                            if (!availableCollectibles.Contains(id) && unavailableCollectibles.Add(id))
                                Add(UnavailablePremiumShopTitle, outputs: One(Collectible(id)), order: 40);
                        continue;
                    }

                    Add("Premium shop", outputs: product.CollectibleIds.Select(Collectible), label: product.Name,
                        restrictions: product.Price > 0 ? new[] { $"{{0}} Hexite Shards|~{product.Price}" } : null, order: 40);
                }
            }
        }
    }
}