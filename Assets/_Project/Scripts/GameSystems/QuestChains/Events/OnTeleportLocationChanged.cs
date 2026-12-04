using BitCraft.Spacetime;

namespace BitCraft.Onboarding.New
{
    public class OnTeleportLocationChanged : OnboardingEvent
    {
        public override string Description =>
            "Triggers when the player's teleport location changes. This is usually an indicator that they've chosen a place to sleep.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.PlayerState.OnUpdate +=  PlayersTable_OnUpdate;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.PlayerState.OnUpdate -= PlayersTable_OnUpdate;
        }

        private void PlayersTable_OnUpdate(EventContext dbEvent, PlayerState oldValue, PlayerState newValue)
        {
            if (!Player.IsLocal(newValue.EntityId))
            {
                return;
            }

            if (oldValue.TeleportLocation.Location.Coordinates.Equals(newValue.TeleportLocation.Location.Coordinates))
            {
                return;
            }

            TriggerEvent();
        }
    }
}
