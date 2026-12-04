using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ClaimRentalsTab
    {
        public partial class Treasury : RishElement<TreasuryProps, TreasuryState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ClaimLocalState.OnUpdate += ClaimLocalState_OnUpdate;
                SpacetimeService.conn.Db.RentState.OnInsert += RentState_OnInsert;
                SpacetimeService.conn.Db.RentState.OnDelete += RentState_OnDelete;
                SpacetimeService.conn.Db.RentState.OnUpdate += RentState_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ClaimLocalState.OnUpdate -= ClaimLocalState_OnUpdate;
                SpacetimeService.conn.Db.RentState.OnInsert -= RentState_OnInsert;
                SpacetimeService.conn.Db.RentState.OnDelete -= RentState_OnDelete;
                SpacetimeService.conn.Db.RentState.OnUpdate -= RentState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupTreasury(ClaimLocalState.Get(Props.claimEntityId));
                SetupDailyIncome(SpacetimeService.conn.Db.RentState.ClaimEntityId.Filter(Props.claimEntityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VStack.Create(
                gap: 2,
                children: new Children
                {
                    //withdraw
                    HStack.Create(
                        gap: 3,
                        children: new Children
                        {
                            H5.Create(className: new ClassName
                                {
                                    "flex-grow-1",
                                    "text-middle-left"
                                },
                                text: "Claim Treasury"),
                            SmallButton.Create(
                                action: StartDeposit,
                                label: "Deposit"),
                            SmallButton.Create(
                                action: StartWithdraw,
                                label: "Withdraw",
                                disabled: State.treasury <= 0)
                        }),

                    //available
                    Div.Create(
                        className: new ClassName
                        {
                            "claim-rentals-treasury",
                            "align-items-center"
                        },
                        children: new Children
                        {
                            ComplexContainer.Create(
                                className: "w-100",
                                borderDetails: RTLDetails.Balanced(),
                                content: VStack.Create(
                                    className: new ClassName
                                    {
                                        "align-items-center",
                                        "claim-treasury-content",
                                        "p-4",
                                        "pt-0"
                                    },
                                    gap: 3,
                                    children: new Children
                                    {
                                        H1.Create(className: "claim-treasury-heading", text: $"{State.treasury}"),
                                        H5.Create(text: "Available to Withdraw"),

                                        //rate
                                        //Uncomment when we re-enable rentals
                                        // HStack.Create(
                                        //     gap: 2,
                                        //     className: "align-items-center",
                                        //     children: new Children
                                        //     {
                                        //         Image.Create(className: "claim-rentals-rate-coin", spriteAddress: "Items/HexCoin"),
                                        //         H6.Create(className: "text-middle-center", text: $"{State.dailyIncome} / Day")
                                        //     })
                                    }
                                )),
                                Image.Create(
                                    className: new ClassName
                                    {
                                        "position-absolute",
                                        "left-50",
                                        "translate-middle",
                                        "claim-rentals-header-coin"
                                    },
                                    spriteAddress: "Items/HexCoin"),
                        }
                    )
                });

            private void StartWithdraw()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(ItemAmountInputOverlay.Create(
                        maxAmount: State.treasury,
                        title: "Withdraw",
                        submitAction: amount => RequestManager.Shared.ClaimWithdrawFromTreasury(Props.claimEntityId, (uint)amount),
                        cancelAction: Cancel));
                }
            }

            private void StartDeposit()
            {
                var playerCoins = InventoryState.QuantityOfItem_Player(Player.LocalEntityId, ItemStack.HEX_COIN_ID);
                var deployableCoins = InventoryState.GetNearbyDeployableInventories(Player.Local, Player.Local.SmallHexTileCoordinates).Sum(i => i.QuantityOfItem(ItemStack.HEX_COIN_ID));

                using (ManagedContext.New())
                {
                    OnOverlay(ItemAmountInputOverlay.Create(
                        maxAmount: playerCoins + deployableCoins,
                        title: "Deposit",
                        submitAction: amount => RequestManager.Shared.ClaimTreasuryDeposit(Props.claimEntityId, (uint)amount),
                        cancelAction: Cancel));
                }
            }

            private void Cancel() => OnOverlay(Element.Null);

            private void ClaimLocalState_OnUpdate(EventContext dbEvent, ClaimLocalState oldValue, ClaimLocalState newValue)
            {
                if (newValue.EntityId != Props.claimEntityId) return;

                SetupTreasury(newValue);
            }

            private void RentState_OnInsert(EventContext dbEvent, RentState insertedValue)
            {
                if (insertedValue.ClaimEntityId != Props.claimEntityId) return;

                var rent = GetDailyRent(insertedValue);
                SetDailyIncome(State.dailyIncome + rent);
            }

            private void RentState_OnDelete(EventContext dbEvent, RentState deletedValue)
            {
                if (deletedValue.ClaimEntityId != Props.claimEntityId) return;

                var rent = GetDailyRent(deletedValue);
                SetDailyIncome(State.dailyIncome - rent);
            }

            private void RentState_OnUpdate(EventContext dbEvent, RentState oldValue, RentState newValue)
            {
                if (newValue.ClaimEntityId != Props.claimEntityId) return;

                var newRent = GetDailyRent(newValue);
                var oldRent = GetDailyRent(oldValue);
                var delta = newRent - oldRent;
                SetDailyIncome(State.dailyIncome + delta);
            }

            private void SetupTreasury(ClaimLocalState state) => SetTreasury((int)(state?.Treasury ?? 0));

            private void SetupDailyIncome(IEnumerable<RentState> states) => SetDailyIncome(states.Sum(GetDailyRent));

            private static int GetDailyRent(RentState state) => state.WhiteList.Count > 0 ? (int)state.DailyRent : 0;
        }

        [RishValueType]
        public struct TreasuryProps
        {
            public ulong claimEntityId;

            [IgnoreComparison]
            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct TreasuryState
        {
            public int treasury;
            public int dailyIncome;
        }
    }
}