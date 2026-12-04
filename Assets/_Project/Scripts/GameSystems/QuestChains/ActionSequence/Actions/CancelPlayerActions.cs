using BitCraft.Combat;

namespace BitCraft.Onboarding.New
{
    public class CancelPlayerActions : AtomicAction
    {
        public override string Description => "Cancels the player's current action and stops movement.";
        public override void Execute()
        {
            Player.Local.StopMove();
            RequestManager.Shared.DelayedPlayerCancel();
            CombatManager.Stop();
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