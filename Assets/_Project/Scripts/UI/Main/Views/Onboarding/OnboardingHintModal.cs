using System;
using BitCraft.Onboarding.New;
using RishUI;
using Roots;
using Sappy;


namespace BitCraft.UI.Randy
{
    public partial class OnboardingHintModal : RishElement<NoProps, OnboardingHintModalState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            OnboardingHintNotifier.OnShowHintRequest += ShowHint;
            OnboardingHintNotifier.OnHideHintRequest += Close;
        }

        void IMountingListener.ElementWillUnmount()
        {
            OnboardingHintNotifier.OnShowHintRequest -= ShowHint;
            OnboardingHintNotifier.OnHideHintRequest -= Close;
        }

        protected override Element Render() => Modal.Create(
            name: "onboarding-hint",
            size: Modal.Size.LG,
            guid: (ulong)ModalType.OnboardingHint,
            open: State.showing,
            title: State.title,
            alwaysOnTop: true,
            content: OnboardingHintContent.Create(text: State.text,
                spriteAddress: State.spriteAddress,
                buttonAction: Sappy.Close),
            closeAction: Sappy.Close);

        private void ShowHint(string title, string text, string spriteAddress)
        {
            SetShowing(true);
            SetTitle(title);
            SetText(text);
            SetSpriteAddress(spriteAddress);
        }

        [SapTarget]
        private void Close()
        {
            SetShowing(false);

            OnboardingHintNotifier.NotifyClosed();
        }

        private partial class OnboardingHintContent : RishElement<OnboardingHintProps>
        {
            protected override Element Render()
            {
                return VStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        Props.spriteAddress.IsEmpty ? Element.Null : Image.Create(className: "align-self-center", spriteAddress: Props.spriteAddress),
                        P.Create(className: "text-center", text: Props.text, enableRichText: true),
                        LargeButton.Create(label: "OK", action:Props.buttonAction)
                    });
            }
        }

        [RishValueType]
        public struct OnboardingHintProps
        {
            public RishString text;
            public RishString spriteAddress;
            public Action buttonAction;
        }
    }

    [RishValueType]
    public struct OnboardingHintModalState
    {
        public bool showing;
        public RishString title;
        public RishString text;
        public RishString spriteAddress;
    }
}