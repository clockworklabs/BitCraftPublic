using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class SetActionSequenceDescription : AtomicAction
    {
        [SerializeField, InlineProperty]
        private OnboardingRichTextbox description;

        public override string Description => "Changes the description of this action sequence.";

        public override void Execute()
        {
            Runner.SetDescription(description.GetRawText());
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