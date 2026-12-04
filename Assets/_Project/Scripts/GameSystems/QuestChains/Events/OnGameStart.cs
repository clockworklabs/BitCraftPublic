namespace BitCraft.Onboarding.New
{
    public class OnGameStart : OnboardingEvent
    {
        public override string Description => "Triggers when the game starts and the player has loaded in.";

        public override void Activate()
        {
            base.Activate();
            TriggerEvent();
        }
    }
}