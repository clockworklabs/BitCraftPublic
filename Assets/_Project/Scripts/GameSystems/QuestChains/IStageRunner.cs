namespace BitCraft.Onboarding.New
{
    public interface IStageRunner
    {
        public bool IsComplete { get; }
        public void Tick();
        public void Cleanup();
        public void OnChainTracked(bool tracked);
    }
}