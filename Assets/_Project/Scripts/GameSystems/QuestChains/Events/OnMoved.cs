using Sappy;

namespace BitCraft.Onboarding.New
{
    public partial class OnMoved : OnboardingEvent
    {
        public override string Description => "Triggers when the player moves.";

        public override void Activate()
        {
            base.Activate();
            Player.Local.PlayerMoved.Add(Sappy.OnMove);
        }

        public override void Deactivate()
        {
            base.Deactivate();
            Player.Local.PlayerMoved.Remove(Sappy.OnMove);
        }

        [SapTarget]
        private void OnMove()
        {
            TriggerEvent();
        }
    }
}