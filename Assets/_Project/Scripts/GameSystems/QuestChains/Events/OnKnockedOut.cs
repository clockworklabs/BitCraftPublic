using BitCraft.Spacetime;

namespace BitCraft.Onboarding.New
{
    public class OnKnockedOut : OnboardingEvent
    {
        public override string Description => "Triggers when the player's health hits 0.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.HealthState.OnUpdate += OnHealthChange;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.HealthState.OnUpdate -= OnHealthChange;
        }

        private void OnHealthChange(EventContext dbEvent, HealthState oldValue, HealthState newValue)
        {
            if (oldValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            if (oldValue.Health > 0 && newValue.Health <= 0)
            {
                TriggerEvent();
            }
        }
    }
}