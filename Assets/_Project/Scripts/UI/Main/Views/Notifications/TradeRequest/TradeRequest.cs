using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using SpacetimeDB;

using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TradeRequests
    {
        public partial class TradeRequest : RishElement<TradeRequestProps, TradeRequestState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                PopupEvents.RaiseOpenEvent(PopupType.TradeOfferNotification);
            }
            void IMountingListener.ElementWillUnmount()
            {
                PopupEvents.RaiseCloseEvent(PopupType.TradeOfferNotification);
            }

            void IPropsListener.PropsDidChange()
            {
                if (!TradeSessionState.TryGet(Props.entityId, out var tradeSession) || !PlayerState.TryGet(tradeSession.InitiatorEntityId, out var initiator))
                {
                    return;
                }

                SetInitiatorEntityId(tradeSession.InitiatorEntityId);
                SetInitiatorUsername(initiator.CensoredUsername);
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => Div.Create(
                className: new ClassName
                {
                    "trade-request",
                    "position-absolute",
                    "themed",
                    "text-azure"
                },
                children: new Children
                {
                    ComplexContainer.Create(
                        context: UIContext.HUD,
                        borderDetails: 3,
                        content: HStack.Create(
                            className: new ClassName
                            {
                                "m-4",
                                "align-items-center"
                            },
                            gap: 2,
                            children: new Children
                            {
                                PortraitImage.Create(
                                    className: "trade-request-portrait",
                                    entityId: State.initiatorEntityId),
                                VStack.Create(
                                    className: "flex-grow-1",
                                    gap: 1,
                                    children: new Children
                                    {
                                        H6.Create(text: State.initiatorUsername, skipI18N: true),
                                        TradeRequestCountdown.Create()
                                    }),
                                SmallButton.Create(action: Accept, label: "Accept"),
                                SmallButton.Create(action: Deny, label: "Deny")
                            })),
                    Square.Create(
                        className: new ClassName
                        {
                            "trade-request-tag",
                            "position-absolute",
                            "tint-yellow",
                            "text-white"
                        },
                        radius: 1,
                        children: HStack.Create(
                            className: new ClassName
                            {
                                "my-1",
                                "mx-2"
                            },
                            gap: 2,
                            children: new Children
                            {
                                Icon.Create(size: 2, symbol: BasicIcons.Swap),
                                H6.Create(text: "Trade Request")
                            }))
                });

            private void Accept() => RequestManager.Shared.PlayerAcceptTradeSession(Props.entityId);
            private void Deny() => RequestManager.Shared.PlayerDeclineTradeSession(Props.entityId);
        }

        [RishValueType]
        public struct TradeRequestProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct TradeRequestState
        {
            public ulong initiatorEntityId;
            public RishString initiatorUsername;
        }
    }
}