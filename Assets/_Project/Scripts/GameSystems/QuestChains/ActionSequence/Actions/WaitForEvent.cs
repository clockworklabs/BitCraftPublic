using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class WaitForEvent : AtomicAction
    {
        [SerializeReference, LabelText("Event")]
        private OnboardingEvent _event;

        public OnboardingEvent Event => _event;

        public override string Description => "Waits for an event to trigger before proceeding.";
        public override void Execute()
        {
            _event.Activate();
            QuestChainManager.OnRegionChanged += OnRegionChanged;
        }

        private void OnRegionChanged()
        {
            _event.Deactivate();
            _event.Activate();
        }

        public override void Tick()
        {
            if (_event.HasTriggered && !IsComplete)
            {
                Done();
            }
        }

        public override void SkipState()
        {
        }

        public override void Cleanup()
        {
            _event.Deactivate();
            QuestChainManager.OnRegionChanged -= OnRegionChanged;
        }
    }
}