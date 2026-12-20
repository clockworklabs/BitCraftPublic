using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;


namespace BitCraft.UI.Randy
{
    public partial class RentalTerminalRentedView : RishElement<RentalTerminalRentedViewProps, RentalTerminalRentedViewState>
    {
        protected override Element Render()
        {
            var rent = SpacetimeService.conn.Db.RentState.EntityId.Find(Props.rentEntityId);
            var nextTick = ServerTime.NextTickFromSeconds(86400) / 1000;

            var scrollView = Div.Create(
                className: "rental-rented-view",
                children: VScrollView.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        ComplexDropContainer.Create(
                            title: "Rent Payment",
                            spriteAddress: "Items/HexCoin",
                            containerClassName: "rental-drop-container",
                            imageClassName: "rental-drop-coin",
                            value: (int)Props.paidRent,
                            maxValue: (int)Props.dailyRent,
                            decay: (int)Props.dailyRent,
                            decayTickInSeconds: 86400,
                            startTime: ServerTime.CurrentTime,
                            nextTickInSeconds: nextTick,
                            remainingInfoText: "remaining before rent is depleted",
                            dropInstructions: "<b>Drag and drop Hexcoins here</b> to supply your rent and prevent eviction.",
                            canDrop: CanDropItemToPayRent,
                            onDrop: OnDropRentPayment),
                        CreateMemberList(rent),
                    }));

            switch (State.context)
            {
                case RentalTerminalRentedContextCode.ConfirmTerminate:
                    {
                        var overlay = TerminateRentalConfirmationOverlay.Create(
                            overlayClassName: "m-n4",
                            rentEntityId: Props.rentEntityId,
                            cancelTerminateRentalAction: () => SetContext(RentalTerminalRentedContextCode.Default),
                            confirmTerminateRentalAction: (id) =>
                            {
                                RequestManager.Shared.RentTerminate(id);
                                SetContext(RentalTerminalRentedContextCode.Default);
                            });
                        return Div.Create(children: new Children
                        {
                            scrollView,
                            overlay,
                        });
                    }
                case RentalTerminalRentedContextCode.PayRent:
                    {
                        var hexCoinAvailable =
                            Player.Local.Inventory.GetItemStacks().Where(a => a.IsHexCoin).Sum(a => a.Quantity);
                        var maxRent = rent.DailyRent * ParametersDesc.Values.MaxRentalDepositDays;
                        var maxDeposit = (int)UnityEngine.Mathf.Max(0f, UnityEngine.Mathf.Min(maxRent - rent.PaidRent, hexCoinAvailable));
                        var overlay = ItemAmountInputOverlay.Create(
                            overlayClassName: "m-n4",
                            viewClassName: "rental-add-rent-view",
                            title: "How Much?",
                            numericInputStep: rent.DailyRent,
                            itemId: 1,
                            maxAmount: maxDeposit,
                            rtlDetails: RTLDetails.Simple(),
                            confirmLabel: "Deposit Rent",
                            cancelLabel: "Cancel",
                            confirmAmountAction: OnRentPaymentSubmitted,
                            cancelAmountAction: () => SetContext(RentalTerminalRentedContextCode.Default)
                        );
                        return Div.Create(children: new Children
                        {
                            scrollView,
                            overlay,
                        });
                    }
                case RentalTerminalRentedContextCode.AddTrustedGuest:
                    {
                        var overlay = AddMemberOverlay.Create(
                            claimEntityId: rent.ClaimEntityId,
                            overlayClassName: "m-n4",
                            viewClassName: "rental-add-guest-view",
                            title: "Add Trusted Guest",
                            instruction: "Search for a player by name.",
                            subTitle: "All trusted guests will have inventory and building permissions.",
                            confirmAddMemberAction: ConfirmAddGuest,
                            members: Props.tenants,
                            cancelAddMemberAction: () => SetContext(RentalTerminalRentedContextCode.Default));

                        return Div.Create(children: new Children
                        {
                            scrollView,
                            overlay,
                        });
                    }
                case RentalTerminalRentedContextCode.RemoveTrustedGuest:
                    {
                        var overlay = RemoveMemberOverlay.Create(
                            overlayClassName: "m-n4",
                            claimEntityId: rent.ClaimEntityId,
                            memberData: State.removeTrustedGuestData,
                            viewClassName: "rental-remove-guest-view",
                            title: "Remove Trusted Guest",
                            confirmRemoveMemberAction: ConfirmRemoveGuest,
                            cancelRemoveMemberAction: () => SetContext(RentalTerminalRentedContextCode.Default));
                        return Div.Create(children: new Children
                        {
                            scrollView,
                            overlay,
                        });
                    }
                case RentalTerminalRentedContextCode.Default:
                default:
                    {
                        return scrollView;
                    }
            }
        }

        [RequiresManagedContext]
        private Element CreateMemberList(RentState rent)
        {
            var claim = ClaimState.Get(rent.ClaimEntityId);
            if (claim == null)
            {
                return Element.Null;
            }

            var playerPermissions = claim.GetClaimMemberPermissions(Player.LocalEntityId);
            var canAddTrustedGuest = rent.WhiteList[0] == Player.LocalEntityId;
            var canTerminateRental = canAddTrustedGuest;

            var memberCount = Props.tenants.Count;

            var memberElements = new Children();

            //create member list
            for (int i = 0; i < memberCount; i++)
            {
                if (i >= Props.tenantNames.Count)
                {
                    // Leave some time for the async query to complete
                    continue;
                }
                var tenantEntityId = Props.tenants[i];
                var playerName = Props.tenantNames[i].value;
                var playerTitle = Props.tenantTitles[i].value;
                var guestData = new MemberData(tenantEntityId, playerName, playerTitle)
                {
                    Permissions = claim.GetClaimMemberPermissions(tenantEntityId)
                };

                memberElements.Add(RentalTerminalMemberListItem.Create(
                    trustedGuestData: guestData,
                    playerPermissions: playerPermissions,
                    removeMemberAction: tenantEntityId != rent.WhiteList[0] && canAddTrustedGuest ? RemoveMember : null));
            }

            return VStack.Create(
                className: new ClassName
                {
                    "w-100",
                    "text-middle-left"
                },
                gap: 2,
                children: new Children
                {
                    //heading
                    HStack.Create(
                        gap: 0,
                        children: new Children
                        {
                            H5.Create(className: new ClassName()
                            {
                                "text-azure",
                                "themed",
                                "flex-grow-1"
                            }, text: $"Members {{0}}/10|~{memberCount}"), // right now max tenants is hard-coded to 10

                            (canAddTrustedGuest ? SmallButton.Create(type: SmallButton.Type.Primary,
                                label: "Add Trusted Guest",
                                action: AddTrustedGuest) : Element.Null)
                        }),

                    memberElements,

                    //terminate rental
                    (canTerminateRental ? HStack.Create(
                        gap: 0,
                        children: new Children
                        {
                            H5.Create(className: "flex-grow-1", text: "Terminate Rental"),
                            SmallButton.Create(label: "Terminate", action: TerminateRental)
                        }) : Element.Null)
                });
        }

        private void TerminateRental()
        {
            SetContext(RentalTerminalRentedContextCode.ConfirmTerminate);
        }


        private void AddTrustedGuest()
        {
            SetContext(RentalTerminalRentedContextCode.AddTrustedGuest);
        }

        private void RemoveMember(MemberData memberData)
        {
            SetRemoveTrustedGuestData(memberData);
            SetContext(RentalTerminalRentedContextCode.RemoveTrustedGuest);
        }

        private void ConfirmAddGuest(MemberData memberData)
        {
            RequestManager.Shared.RentAddTenant(Props.rentEntityId, memberData.EntityId);
            SetContext(RentalTerminalRentedContextCode.Default);
        }

        private void ConfirmRemoveGuest(MemberData trustedGuestData)
        {
            RequestManager.Shared.RentRemoveTenant(Props.rentEntityId, trustedGuestData.EntityId);
            SetContext(RentalTerminalRentedContextCode.Default);
        }

        private void OnDropRentPayment(UIPocketKey pocketKey)
        {
            SetContext(RentalTerminalRentedContextCode.PayRent);
        }

        private void OnRentPaymentSubmitted(int amount)
        {
            RequestManager.Shared.RentDepositCoins(Props.rentEntityId, (uint)amount);
            SetContext(RentalTerminalRentedContextCode.Default);
        }

        private bool CanDropItemToPayRent(UIPocketKey pocket)
        {
            if (pocket.IsCargo) return false;

            var itemId = pocket.GetContentsItemId();
            return pocket.IsHexCoin; // HexCoin
        }
    }

    [RishValueType]
    public struct RentalTerminalRentedViewProps
    {
        public ulong rentEntityId;
        public ulong tenantEntityId;
        public ulong evictionEnd;
        public RishList<RishString> tenantNames;
        public RishList<RishString> tenantTitles;
        public RishList<ulong> tenants;
        public uint dailyRent;
        public uint paidRent;
    }

    [RishValueType]
    public struct RentalTerminalRentedViewState
    {
        public RentalTerminalRentedContextCode context;
        public MemberData removeTrustedGuestData;
    }

    public enum RentalTerminalRentedContextCode
    {
        Default = 0,
        ConfirmTerminate = 1,
        PayRent = 2,
        AddTrustedGuest = 3,
        RemoveTrustedGuest = 4,
    }
}