using System;
using BitCraft.Onboarding.New;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class OnboardingStuckDetectionModal : RishElement<NoProps, OnboardingStuckDetectionModalState>, IMountingListener
    {
        public const string Text = "It appears that you haven't progressed in the tutorial for quite a while. If you feel that " +
                                   "BitCraft has gotten into a state where you're stuck and are unable to progress, you can skip the tutorial now. " +
                                   "If you do wish to skip, then click 'Skip Tutorial' and be sure to head to the nearest ruined town, which you can see on your map.";

        void IMountingListener.ElementDidMount()
        {
            OnboardingStuckDetector.OnShowRequested += Show;
            OnboardingStuckDetector.OnHideRequested += HideRequested;
        }

        void IMountingListener.ElementWillUnmount()
        {
            OnboardingStuckDetector.OnShowRequested -= Show;
            OnboardingStuckDetector.OnHideRequested -= HideRequested;
        }

        protected override Element Render() => Modal.Create(
            name: "onboarding-stuck",
            size: Modal.Size.LG,
            guid: (ulong)ModalType.OnboardingStuckPopup,
            open: State.showing,
            title: "Tutorial",
            alwaysOnTop: true,
            content: Content.Create(CloseClicked),
            closeAction: CloseClicked);

        private void Show()
        {
            SetShowing(true);
        }

        private void CloseClicked()
        {
            SetShowing(false);
        }

        private void HideRequested()
        {
            SetShowing(false);
        }

        private partial class Content : RishElement<OnboardingControlSchemeModalProps>
        {
            protected override Element Render()
            {
                return VStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        P.Create(className: "text-center", text: Text, enableRichText: true),
                        LargeButton.Create(label: "Skip Tutorial", action: SkipClicked),
                        LargeButton.Create(label: "Resume Tutorial", action: () => Props.OnChoiceMade?.Invoke(), type: LargeButton.Type.Secondary),
                    });
            }

            private void SkipClicked()
            {
                SpacetimeService.conn.Reducers.SkipOnboarding();
                QuestChainManager.Instance.UnlockEverythingAndCleanUp();
                Props.OnChoiceMade?.Invoke();
            }
        }

        [RishValueType]
        public struct OnboardingControlSchemeModalProps
        {
            [IgnoreComparison]
            public Action OnChoiceMade;
        }
    }

    [RishValueType]
    public struct OnboardingStuckDetectionModalState
    {
        public bool showing;
    }
}