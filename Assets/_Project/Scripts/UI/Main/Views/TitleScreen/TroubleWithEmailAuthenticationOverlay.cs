using System;
using System.Collections;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class TroubleWithEmailAuthenticationOverlay : RishElement<TroubleWithEmailAuthenticationOverlayProps>
        {
            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "title-screen-overlay",
                    "p-4"
                },
                gap: 4,
                children: new Children
                {
                    H4.Create(
                        className: "text-center",
                        text: "Trouble with email authentication"),
                    RTL.Create(
                        details: RTLDetails.VeryComplex(),
                        size: RTL.Size.S600),
                    P.Create(
                        className: "text-center",
                        text: "If you are having trouble receiving an access code verify your email or consider using a different one. You can continue without linking your email. We will authenticate your account using Steam only. <b>You will be able to link your account to an email at a later time.</b>",
                        enableRichText: true),
                    SimpleContainer.Create(
                        color: SimpleContainer.Color.Yellow,
                        content: VStack.Create(
                            className: new ClassName
                            {
                                "p-4",
                            },
                            gap: 4,
                            children: new Children
                            {
                                H4.Create(
                                    className: "text-center",
                                    text: "Important"),
                                P.Create(text: "Your player account will not be linked to a bitcraftonline.com hub account, which means:"),
                                HStack.Create(
                                    className: "justify-content-start",
                                    gap: 2,
                                    children: new Children
                                    {
                                        Icon.Create(
                                            size: 1,
                                            symbol: BasicIcons.Cross),
                                        P.Create(text: "You won't be able to receive rewards from certain promotional events like twitch drops or discord promo codes."),
                                    }),
                                HStack.Create(
                                    className: "justify-content-start",
                                    gap: 2,
                                    children: new Children
                                    {
                                        Icon.Create(
                                            size: 1,
                                            symbol: BasicIcons.Cross),
                                        P.Create(text: "You will not have access to the hub inventory displaying all your premium items purchased in game."),
                                    }),
                                H5.Create(
                                    className: "text-center",
                                    enableRichText: true,
                                    text: "You can link your email at a later time. Your experience and progress will <b>not be lost</b>."),
                                P.Create(
                                    className: "text-center",
                                    enableRichText: true,
                                    text: "Click and <b>hold</b> your choice to confirm"),
                            })
                    ),
                    HStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "flex-basis-50",
                                label: "Continue without email",
                                irreversible: true,
                                action: OnConfirmButtonClicked),
                            SmallButton.Create(
                                type: SmallButton.Type.Secondary,
                                className: "flex-basis-50",
                                label: "Try again",
                                action: OnCancelButtonClicked),
                        })
                }
            );

            private void OnConfirmButtonClicked() => Props.confirmAction?.Invoke();

            private void OnCancelButtonClicked() => Props.cancelAction?.Invoke();
        }

        [RishValueType]
        public struct TroubleWithEmailAuthenticationOverlayProps
        {
            [IgnoreComparison]
            public Action confirmAction;

            [IgnoreComparison]
            public Action cancelAction;
        }
    }
}