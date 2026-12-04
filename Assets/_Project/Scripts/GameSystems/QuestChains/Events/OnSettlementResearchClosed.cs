using System.Linq;
using BitCraft.UI.Randy;

namespace BitCraft.Onboarding.New
{
    public class OnSettlementResearchClosed : OnboardingEvent
    {
        public override string Description =>
            "Triggers after closing the research screen of a settlement the player belongs to.";

        public override void Activate()
        {
            base.Activate();
            Research.OnResearchClosed += OnResearchClosed;
        }

        public override void Deactivate()
        {
            Research.OnResearchClosed -= OnResearchClosed;
            base.Deactivate();
        }

        private void OnResearchClosed(ulong claimEntityId)
        {
            if (HasTriggered || claimEntityId == 0 || Player.LocalEntityId == 0 || SpacetimeService.conn == null)
            {
                return;
            }

            if (SpacetimeService.conn.Db.ClaimMemberState.PlayerClaim
                .Filter((Player.LocalEntityId, claimEntityId)).Any())
            {
                TriggerEvent();
            }
        }
    }
}