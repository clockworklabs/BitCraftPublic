using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class LegacyWorldOverlay : RishElement<LegacyWorldOverlayProps>
        {
            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "title-screen-overlay",
                    "text-center",
                    "text-paper",
                    "p-4"
                },
                gap: 4,
                children: new Children
                {
                    H4.Create(
                        className: "text-sand",
                        text: "Early Access World"),
                    Image.Create(
                        className: new ClassName
                        {
                            "title-screen-legacy-world-overlay-divider",
                            "tint-white--2"
                        },
                        spriteAddress: "UI/title-overlay-divider"),
                    P.Create(text: "You are about to enter the Early Access (beta) world. While you can play here as well, if you are a new player we recommend choosing the new world instead, where everyone is starting with a new character."),
                    SimpleContainer.Create(
                        color: SimpleContainer.Color.Yellow,
                        content: VStack.Create(
                            className: "p-4",
                            gap: 2,
                            children: new Children
                            {
                                H4.Create(text: "Important"),
                                H5.Create(
                                    enableRichText: true,
                                    text: "Progress is <b>not shared</b> and <b>can't be transferred</b> between worlds. Each world has separate characters."),
                            })),
                    Image.Create(
                        className: new ClassName
                        {
                            "title-screen-legacy-world-overlay-divider",
                            "tint-white--2"
                        },
                        spriteAddress: "UI/title-overlay-divider"),
                    HStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            Props.newWorldAction != null
                                ? SmallButton.Create(
                                    className: "flex-basis-50",
                                    label: "Choose New World",
                                    action: OnNewWorldButtonClicked)
                                : Element.Null,
                            SmallButton.Create(
                                type: SmallButton.Type.Secondary,
                                className: "flex-basis-50",
                                label: "Continue to Early Access",
                                action: OnConfirmButtonClicked),
                        })
                });

            private void OnNewWorldButtonClicked() => Props.newWorldAction?.Invoke();

            private void OnConfirmButtonClicked() => Props.confirmAction?.Invoke();
        }

        [RishValueType]
        public struct LegacyWorldOverlayProps
        {
            [IgnoreComparison]
            public Action confirmAction;

            [IgnoreComparison]
            public Action newWorldAction;
        }
    }
}
