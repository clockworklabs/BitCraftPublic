using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddTravelerTradePanels()
            {
                var db = connection.Db;
                foreach (var trade in db.TravelerTradeOrderDesc.Iter())
                {
                    yield return null;
                    var traveler = NpcDesc.Get(trade.Traveler);
                    Add("Traveler trade", Stacks(trade.RequiredItems), Stacks(trade.OfferItems),
                        restrictions: Restrictions(trade.LevelRequirements, knowledge: trade.RequiredKnowledges)
                            .Concat(AchievementRequirements(trade.AchievementRequirements)),
                        label: traveler?.Name, order: 35,
                        visible: () => CompendiumModalExtensions.IsRecipeVisible(Discovery.DiscoveredNpc(trade.Traveler), trade.RequiredKnowledges));
                }
            }
        }
    }
}