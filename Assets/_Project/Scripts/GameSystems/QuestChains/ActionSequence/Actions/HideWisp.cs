namespace BitCraft.Onboarding.New
{
    public class HideWisp : AtomicAction
    {
        public override string Description => "Hides Wisp immediately.";
        public override void Execute()
        {
            Companion.Hide();
            Done();
        }

        public override void Tick()
        {
        }

        public override void SkipState()
        {
        }

        public override void Cleanup()
        {
        }
    }
}