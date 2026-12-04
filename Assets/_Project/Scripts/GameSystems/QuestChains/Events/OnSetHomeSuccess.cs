using BitCraft.Spacetime;

namespace BitCraft.Onboarding.New
{
    public class OnSetHomeSuccess : OnboardingEvent
    {
        public override string Description =>
            "Triggers when the player successfully sets home location.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.PlayerActionState.OnUpdate +=  PlayerActionStateOnOnUpdate;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.PlayerActionState.OnUpdate -= PlayerActionStateOnOnUpdate;
        }

        private void PlayerActionStateOnOnUpdate(EventContext dbEvent, PlayerActionState oldValue, PlayerActionState newValue)
        {
            if (!Player.IsLocal(newValue.EntityId) ||
                newValue.ActionType != PlayerActionType.SetHome ||
                newValue.LastActionResult != PlayerActionResult.Success)
            {
                return;
            }
            
            TriggerEvent();
        }
    }
}