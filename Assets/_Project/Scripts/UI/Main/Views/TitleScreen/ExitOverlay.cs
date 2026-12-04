using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class ExitOverlay : RishElement<ExitOverlayProps>
        {
            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "text-center",
                    "text-white",
                    "p-4"
                },
                gap: 4,
                children: new Children
                {
                    H4.Create(text: "Exit"),
                    Image.Create(
                        className: "tint-white--2",
                        spriteAddress: "UI/title-overlay-divider"),
                    P.Create(text: "Are you sure you want to exit BitCraft?"),
                    Image.Create(
                        className: "tint-white--2",
                        spriteAddress: "UI/title-overlay-divider"),
                    VStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                label: "Exit BitCraft",
                                action: OnConfirmButtonClicked),
                            SmallButton.Create(
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: OnCancelButtonClicked),
                        })
                }
            );

            private static void OnConfirmButtonClicked() => GameInitializer.Shared.Quit();

            private void OnCancelButtonClicked() => Props.cancelAction?.Invoke();
        }

        [RishValueType]
        public struct ExitOverlayProps
        {
            [IgnoreComparison]
            public Action cancelAction;
        }
    }
}