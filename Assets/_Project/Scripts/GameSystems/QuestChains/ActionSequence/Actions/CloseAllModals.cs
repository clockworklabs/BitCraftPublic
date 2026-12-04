using BitCraft.UI.Randy;

namespace BitCraft.Onboarding.New
{
    public class CloseAllModals : AtomicAction
    {
        public override string Description => "Closes all open modal windows.";
        public override void Execute()
        {
            UIState.CloseAllModals();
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