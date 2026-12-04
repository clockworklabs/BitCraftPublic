using BitCraft.Spacetime;
using System.Linq;

namespace BitCraft.Onboarding.New
{
    public class OnClaimJoined : OnboardingEvent
    {
        public override string Description =>
            "Triggers when the player becomes a member of any claim.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.ClaimMemberState.OnInsert += ClaimMemberState_OnInsert;

            if (SpacetimeService.conn.Db.ClaimMemberState.PlayerEntityId.Filter(Player.LocalEntityId).Any())
            {
                TriggerEvent();
            }
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.ClaimMemberState.OnInsert -= ClaimMemberState_OnInsert;
        }

        private void ClaimMemberState_OnInsert(EventContext dbEvent, ClaimMemberState insertedValue)
        {
            if (insertedValue.PlayerEntityId == Player.LocalEntityId)
            {
                TriggerEvent();
            }
        }
    }
}