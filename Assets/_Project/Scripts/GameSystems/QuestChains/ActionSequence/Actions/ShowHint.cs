using System;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.Onboarding.New
{
    [Serializable]
    public class ShowHint : AtomicAction
    {
        [SerializeField]
        private bool waitForClose = true;

        [SerializeField]
        private string windowTitle;

        [SerializeField, InlineProperty]
        private OnboardingRichTextbox text;

        [SerializeField]
        private string spriteAddress;

        public override string Description => "Shows a window with an optional image and some text explaining a concept to the player. Can optionally wait until the player closes the window.";

        public override void Execute()
        {
            OnboardingHintNotifier.ShowHint(windowTitle, text.GetParsedText(), spriteAddress);

            if (!waitForClose)
            {
                Done();
            }
            else
            {
                OnboardingHintNotifier.OnHintClosed += OnClosed;
            }
        }

        public void ShowHintOnly()
        {
            OnboardingHintNotifier.ShowHint(windowTitle, text.GetParsedText(), spriteAddress);
            Done();
        }

        public override void Tick()
        {
        }

        public override void SkipState()
        {
            OnboardingHintNotifier.HideHint();
        }

        public override void Cleanup()
        {
            OnboardingHintNotifier.OnHintClosed -= OnClosed;
        }

        private void OnClosed()
        {
            Done();
        }
    }
}