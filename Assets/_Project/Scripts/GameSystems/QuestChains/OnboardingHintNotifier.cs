using System;

namespace BitCraft.Onboarding.New
{
    public static class OnboardingHintNotifier
    {
        public delegate void HintHandler(string title, string text, string spriteAddress);

        public static event HintHandler OnShowHintRequest;
        public static event Action OnHideHintRequest;
        public static event Action OnHintClosed;

        public static void ShowHint(string title, string text, string spriteAddress)
        {
            OnShowHintRequest?.Invoke(title, text, spriteAddress);
        }

        public static void HideHint()
        {
            OnHideHintRequest?.Invoke();
        }

        public static void NotifyClosed()
        {
            OnHintClosed?.Invoke();
        }
    }
}