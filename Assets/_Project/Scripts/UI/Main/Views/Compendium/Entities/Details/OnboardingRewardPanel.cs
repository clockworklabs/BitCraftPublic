using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddOnboardingRewardPanels()
            {
                var db = connection.Db;
                foreach (var reward in db.OnboardingRewardDesc.Iter())
                {
                    yield return null;
                    Add("Onboarding reward", outputs: Outputs(reward.ItemStackRewards), order: 45);
                }
            }
        }
    }
}