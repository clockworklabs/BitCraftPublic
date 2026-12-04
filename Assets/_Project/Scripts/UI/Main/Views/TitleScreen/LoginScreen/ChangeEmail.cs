using System;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using UnityEngine.UIElements.Experimental;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class ChangeEmail : RishElement<ChangeEmailProps, ChangeEmailState>, IPropsListener
        {
            public ChangeEmail()
            {
                RegisterCallback<PointerDownLinkTagEvent>(OnLinkClicked);
            }

            void IPropsListener.PropsDidChange()
            {
                var steamId = SteamManager.GetSteamId();
                SetShowAccountLinking(steamId != 0 && Props.email == steamId.ToString());
            }

            void IPropsListener.PropsWillChange()
            {
            }

            protected override Element Render() => SteamManager.IsInitialized
                ? VStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        HStack.Create(
                            className: "align-items-center",
                            gap: 2,
                            children: new Children
                            {
                                H5.Create(
                                    className: "text-sand",
                                    text: State.showAccountLinking ? "Link to the bitcraftonline hub" : "Change your email"), 
                                FlexibleRTL.Create(
                                    className: new ClassName
                                    {
                                        "flex-grow-1",
                                        "tint-white--10"
                                    },
                                    customColor: true)
                            }),
                        P.Create(
                            className: "pointer-detection",
                            text: State.showAccountLinking ? "To access promotional rewards like twitch drops, or to view your premium items, special rewards like star fragments you need to <link=change-email><style=link>link your account</style></link> to an email." : "<link=change-email><style=link>Change your email</style></link> used to log into your BitCraft Online account.",
                            enableRichText: true),
                    })
                : Element.Null;

            private void OnLinkClicked(PointerDownLinkTagEvent evt)
            {
                if (evt.button != 0 || evt.linkID != "change-email")
                {
                    return;
                }

                using (ManagedContext.New())
                {
                    ShowOverlay(new ModalOverlay
                    {
                        border = RTLDetails.Simple(),
                        content = ChangeEmailOverlay.Create(
                            successAction: Sappy.OnChangeEmailSuccess,
                            cancelAction: HideOverlay
                        )
                    });
                }
                evt.StopPropagation();
            }

            [SapTarget]
            private void OnChangeEmailSuccess(RishString value)
            {
                SuccessAction(value);
                HideOverlay();
            }

            private void ShowOverlay(ModalOverlay modalOverlay) => Props.overlayAction?.Invoke(modalOverlay);

            private void HideOverlay() => ShowOverlay(default);
        }

        [RishValueType]
        public struct ChangeEmailProps
        {
            public RishString email;

            [IgnoreComparison]
            public Action<RishString> successAction;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayAction;
        }

        [RishValueType]
        public struct ChangeEmailState
        {
            public bool showAccountLinking;
        }
    }
}
