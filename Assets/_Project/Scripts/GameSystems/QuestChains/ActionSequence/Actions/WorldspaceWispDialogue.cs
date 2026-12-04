using Motion;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class WorldspaceWispDialogue : AtomicAction
    {
        public override string Description =>
            "Displays text over Wisp's head in the world. Will spawn Wisp and make him follow the player. Waits until the duration is over.";

        [SerializeField]
        private float duration;

        [SerializeField, InlineProperty]
        private OnboardingRichTextbox dialogue;

        [SerializeField, LabelWidth(250)]
        private bool immediatelyGoToNextStep;

        public override void Execute()
        {
            Companion.SetMessage(dialogue.GetParsedText(), duration);

            if (immediatelyGoToNextStep)
            {
                Done();
            }
            else
            {
                DoMotion.Countdown(duration, Done);
            }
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