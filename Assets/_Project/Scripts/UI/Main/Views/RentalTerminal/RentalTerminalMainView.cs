using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    // TODO: We need to revisit this element and separate in smaller elements (instead of functions)
    public partial class RentalTerminalMainView : RishElement<RentalTerminalRentMainViewProps, RentalTerminalMainViewState>
    {
        protected override Element Render()
        {
            var view = VStack.Create(
                gap: 5,
                children: new Children
                {
                    CreateCostPerDayElement(),
                    CreateRentDetailsElement(),
                    CreateActionButtonsElement()
                });

            if (State.context != RentalTerminalMainViewContextCode.SetRentPrice)
            {
                return view;
            }

            var overlay = ItemAmountInputOverlay.Create(
                overlayClassName: "m-n4",
                viewClassName: "rental-rent-price-view",
                title: "Rent Price",
                numericInputStep: 1,
                itemId: 1,
                maxAmount: 10000,
                rtlDetails: RTLDetails.Simple(),
                confirmLabel: "Set Price",
                cancelLabel: "Cancel",
                hideSlider: true,
                hideItem: true,
                confirmAmountAction: value =>
                {
                    RequestManager.Shared.RentSetDailyRate(Props.rentEntityId, (uint)value);
                    SetContext(RentalTerminalMainViewContextCode.Main);
                },
                cancelAmountAction: () => SetContext(RentalTerminalMainViewContextCode.Main)
            );

            return Div.Create(children: new Children
            {
                view,
                overlay
            });
        }

        [RequiresManagedContext]
        private Element CreateCostPerDayElement()
        {
            return VStack.Create(
                gap: 3,
                className: new ClassName()
                {
                    "pt-4",
                    "align-items-center"
                },
                children: new Children
                {
                    //cost per day
                    HStack.Create(
                        gap: 2,
                        className: "align-content-center",
                        children: new Children
                        {
                            //hex coin
                            Image.Create(
                                spriteAddress: "Items/HexCoin",
                                width: 80,
                                height: 80),
                            H1.Create(text: $"{Props.dailyRent}")
                        }),

                    //per day title
                    H5.Create(text: "Per Day"),

                    //edit button
                    (Props.isCoOwner ?
                        SmallButton.Create(
                            type: SmallButton.Type.Primary,
                            label: "Edit",
                            disabled: Props.isListed || Props.isRented,
                            action: ()=>SetContext(RentalTerminalMainViewContextCode.SetRentPrice))
                        : Element.Null)
                });
        }

        [RequiresManagedContext]
        private Element CreateRentDetailsElement()
        {
            var statusActionLabel = BadgeLabel.Create(
                badge: Props.isListed
                    ? SmallBadgeProps.Equipped
                    : SmallBadgeProps.Insufficient,
                label: Props.isRented ? Props.tenantName : Props.isListed ? "Listed" : "Unlisted",
                skipI18N: Props.isRented,
                bold: true);

            return VStack.Create(
                gap: 2,
                children: new Children
                {
                    CreateDetailsLabel("Initial Required Deposit", "Items/HexCoin", $"{Props.coinDeposit}", Element.Null),
                    CreateDetailsLabel("Time to Vacate if Evicted", string.Empty, $"{TimeFormat.Long(Props.timeToVacate)}", Element.Null),
                    CreateDetailsLabel("Status", string.Empty, Props.isRented ? "Rented by" : string.Empty, statusActionLabel),
                });
        }

        [RequiresManagedContext]
        private Element CreateDetailsLabel(string text, string spriteAddress, string value, Element actionLabel)
        {
            //initial required deposit
            return HStack.Create(
                className: new ClassName()
                {
                    "align-items-center",
                    "text-middle-left",
                },
                gap: 2,
                children: new Children
                {
                    P.Create(text: text),
                    FlexibleRTL.Create(className: "flex-grow-1"),

                    //optional icon
                    string.IsNullOrWhiteSpace(spriteAddress)
                        ? Element.Null
                        :
                        //hex coin
                        Image.Create(
                            spriteAddress: spriteAddress,
                            width: 40,
                            height: 40),

                    //value
                    string.IsNullOrWhiteSpace(value) ? Element.Null : H6.Create(text: value),
                    actionLabel
                });
        }

        [RequiresManagedContext]
        private Element CreateActionButtonsElement()
        {
            var buttonChildren = new Children();

            //rented
            if (Props.isCoOwner)
            {
                if (Props.isRented)
                {
                    //todo if being evicted, don't show?

                    buttonChildren.Add(LargeButton.Create(label: "Evict Renter", action: EvictRenter));
                }
                //listed
                else
                {
                    if (Props.isListed)
                    {
                        buttonChildren.Add(LargeButton.Create(label: "Unlist Rental", action: UnlistRental));
                    }
                    //unlisted
                    else
                    {
                        buttonChildren.Add(LargeButton.Create(label: "List Rental", action: ListRental));
                    }
                    buttonChildren.Add(LargeButton.Create(label: "Rent", action: RentRental));
                }
            }
            else
            {
                if (Props.isListed)
                {
                    buttonChildren.Add(LargeButton.Create(label: "Rent", action: RentRental));
                }
            }

            return VStack.Create(
                gap: 2,
                children: buttonChildren);
        }

        private void ListRental()
        {
            RequestManager.Shared.RentAddListing(Props.rentEntityId);
        }

        private void UnlistRental()
        {
            RequestManager.Shared.RentUnlist(Props.rentEntityId);
        }

        private void RentRental()
        {
            RequestManager.Shared.RentPurchase(Props.rentEntityId);
        }

        private void EvictRenter()
        {
            RequestManager.Shared.RentEvict(Props.rentEntityId);
        }
    }

    [RishValueType]
    public struct RentalTerminalRentMainViewProps
    {
        public RishString tenantName;
        public uint dailyRent;
        public bool isRented;
        public bool isListed;
        public int coinDeposit;
        public ulong timeToVacate;
        public bool isCoOwner;
        public ulong rentEntityId;
    }


    [RishValueType]
    public struct RentalTerminalMainViewState
    {
        public RentalTerminalMainViewContextCode context;
    }

    public enum RentalTerminalMainViewContextCode
    {
        Main = 0,
        SetRentPrice = 1,
    }
}