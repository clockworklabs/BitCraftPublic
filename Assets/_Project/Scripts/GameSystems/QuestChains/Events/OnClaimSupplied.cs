using BitCraft.Spacetime;
using SpacetimeDB;

namespace BitCraft.Onboarding.New
{
    public class OnClaimSupplied : OnboardingEvent
    {
        public override string Description => "Triggers when the player supplies any claim.";

        private ulong targetedClaim;

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.ClaimLocalState.OnUpdate += ClaimLocalStateOnOnUpdate;
            SpacetimeService.conn.Db.PlayerActionState.OnUpdate += PlayerActionStateOnOnUpdate;
        }

        public override void Deactivate()
        {
            SpacetimeService.conn.Db.ClaimLocalState.OnUpdate -= ClaimLocalStateOnOnUpdate;
            SpacetimeService.conn.Db.PlayerActionState.OnUpdate -= PlayerActionStateOnOnUpdate;
        }

        private void PlayerActionStateOnOnUpdate(EventContext dbEvent, PlayerActionState oldvalue, PlayerActionState newvalue)
        {
            if (oldvalue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            if (newvalue.ActionType != PlayerActionType.RepairBuilding)
            {
                return;
            }

            if (newvalue.Target.HasValue)
            {
                targetedClaim = newvalue.Target.Value;
            }
        }

        private void ClaimLocalStateOnOnUpdate(EventContext dbEvent, ClaimLocalState oldValue, ClaimLocalState newValue)
        {
            if (dbEvent.Event is Event<Reducer>.Reducer reducer && reducer.ReducerEvent.Reducer is not Reducer.ClaimResupply or Reducer.ClaimResupplyStart)
            {
                return;
            }

            if (ClaimState.Get(newValue.EntityId).OwnerBuildingEntityId != targetedClaim)
            {
                return;
            }

            // There's a chance we start a repair, cancel, then someone else then feeds the claim, which will trigger this.
            TriggerEvent();
        }
    }
}