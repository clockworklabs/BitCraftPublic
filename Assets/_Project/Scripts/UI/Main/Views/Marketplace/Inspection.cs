using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceModal
    {
        public enum OrderType { Buy, Sell }

        public partial class Inspection : RishElement<InspectionProps>
        {
            protected override Element Render()
            {
                var currentBuyers = OrdersTable.Create(
                    key: 1,
                    ordersType: OrderType.Buy,
                    claimEntityId: Props.claimEntityId,
                    itemId: Props.itemId,
                    itemType: Props.itemType,
                    data: Props.buyOrders);
                var currentSellers = OrdersTable.Create(
                    key: 2,
                    ordersType: OrderType.Sell,
                    claimEntityId: Props.claimEntityId,
                    itemId: Props.itemId,
                    itemType: Props.itemType,
                    data: Props.sellOrders);

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        HStack.Create(
                            className: "align-items-center",
                            gap: 2,
                            children: new Children
                            {
                                HStack.Create(
                                    className: new ClassName
                                    {
                                        "flex-grow-1",
                                        "align-items-center"
                                    },
                                    gap: 3,
                                    children: new Children
                                    {
                                        SmallButton.Create(action: SappyProps.GoBackAction, icon: BasicIcons.ChevronLeft),
                                        H4.Create(text: Props.title)
                                    }),
                                Wallet.Create()
                            }),
                        HStack.Create(
                            className: "flex-grow-1",
                            gap: 2,
                            children: new Children
                            {
                                InspectionDetails.Create(
                                    itemId: Props.itemId,
                                    itemType: Props.itemType,
                                    quantity: Props.quantity,
                                    extraElement: Props.extraMessage.IsEmpty
                                        ? Element.Null
                                        : Square.Create(
                                            className: new ClassName
                                            {
                                                "py-2",
                                                "pr-2",
                                                "pl-3",
                                                "themed",
                                                "tint-sand--20"
                                            },
                                            radius: 2,
                                            children: HStack.Create(
                                                className: "align-items-center",
                                                children: new Children
                                                {
                                                    P.Create(
                                                        className: "flex-grow-1",
                                                        text: Props.extraMessage),
                                                    Props.extraActionLabel.IsEmpty
                                                        ? Element.Null
                                                        : SmallButton.Create(action: SappyProps.ExtraAction, type: Props.isExtraActionPrimary ? SmallButton.Type.Primary : SmallButton.Type.Secondary, label: Props.extraActionLabel)
                                                })),
                                    buttons: new Children
                                    {
                                        Props.secondaryActionLabel.IsEmpty
                                            ? Element.Null
                                            : Div.Create(className: "flex-basis-50", children: LargeButton.Create(
                                                action: SappyProps.SecondaryAction,
                                                type: LargeButton.Type.Secondary,
                                                label: Props.secondaryActionLabel,
                                                disabled: Props.secondaryActionDisabled)),
                                        Div.Create(
                                            className: Props.secondaryActionLabel.IsEmpty ? "flex-grow-1" : "flex-basis-50",
                                            children: LargeButton.Create(
                                                action: SappyProps.MainAction,
                                                label: Props.mainActionLabel,
                                                hexCoins: Props.mainActionHexCoins,
                                                disabled: Props.mainActionDisabled))
                                    }),
                                VStack.Create(
                                    className: "marketplace-orders-table",
                                    gap: 2,
                                    children: Props.type switch
                                    {
                                        OrderType.Buy => new Children
                                        {
                                            currentSellers,
                                            currentBuyers
                                        },
                                        OrderType.Sell => new Children
                                        {
                                            currentBuyers,
                                            currentSellers,
                                        }
                                    })
                            })
                    });
            }
        }

        [RishValueType]
        public struct InspectionProps
        {
            public ulong claimEntityId;

            // Header
            public RishString title;
            public OrderType type;
            public Action goBackAction;

            // Details
            public int itemId;
            public ItemType itemType;
            public Children quantity;
            public RishString extraMessage;
            public RishString extraActionLabel;
            public bool isExtraActionPrimary;
            public Action extraAction;
            public RishString mainActionLabel;
            public int? mainActionHexCoins;
            public bool mainActionDisabled;
            public Action mainAction;
            public RishString secondaryActionLabel;
            public bool secondaryActionDisabled;
            public Action secondaryAction;

            // Orders
            public OrdersData buyOrders;
            public OrdersData sellOrders;
        }
    }
}