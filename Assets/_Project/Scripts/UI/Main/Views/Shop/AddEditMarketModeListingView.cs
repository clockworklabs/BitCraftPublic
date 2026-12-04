using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class AddEditMarketModeListingView : RishElement<AddEditMarketModeListingViewProps, AddEditMarketModeListingViewState>, IPropsListener
    {
        private const int CurrencyId = 1; //Hex Coins

        void IPropsListener.PropsDidChange()
        {
            InitState();
        }

        void IPropsListener.PropsWillChange()
        {
        }

        protected override Element Render() => VStack.Create(
            className: "edit-add-listing-panel",
            gap: 4,
            children: new Children
            {
                HStack.Create(
                    key: 1,
                    className: "align-items-center",
                    gap: 3,
                    children: new Children
                    {
                        SmallButton.Create(
                            icon: BasicIcons.ChevronLeft,
                            action: Props.returnAction),
                        H4.Create(
                            className: "flex-grow-1",
                            text: Props.buyTradeOrderEntityId != 0 || Props.sellTradeOrderEntityId != 0 ? "Edit Listing" : "Add Listing"),
                        Props.buyTradeOrderEntityId != 0 || Props.sellTradeOrderEntityId != 0
                            ? SmallButton.Create(
                                label: "Delete Listing",
                                action: OnDeleteListingClicked)
                            : Element.Null
                    }),
                VStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        SmallButton.Create(
                            className: "align-self-end",
                            label: "Add Item",
                            action: OnAddOfferButtonClicked),
                        State.itemId != 0
                            ? SimpleContainer.Create(
                                className: new ClassName("flex-grow-1"),
                                content: HStack.Create(
                                    className: new ClassName
                                    {
                                        "w-100",
                                        "align-items-center",
                                        "p-2",
                                    },
                                    gap: 2,
                                    children: new Children
                                    {
                                        Div.Create(
                                            className: "listing-offer-entity",
                                            children: ShopModalCommon.CreateItemElement(new ItemStack(State.itemId, State.quantity, State.itemType))),
                                        P.Create(
                                            className: new ClassName
                                            {
                                                "flex-grow-1",
                                                "themed",
                                                "text-azure",
                                                "text-middle-left"
                                            },
                                            text: State.itemName),
                                        SmallButton.Create(
                                            icon: BasicIcons.Cross,
                                            action: OnRemoveOfferButtonClicked),
                                        Div.Create(
                                            className: "listing-numeric-input",
                                            children: NumericInput.Create(
                                                step: 1,
                                                value: State.quantity,
                                                range: new Vector2Int(1, int.MaxValue),
                                                disabled: State.itemType == ItemType.Cargo,
                                                onChange: SetQuantity))
                                    }))
                            : SimpleContainer.Create(
                                className: new ClassName("flex-grow-1"),
                                content: P.Create(
                                    className: new ClassName
                                    {
                                        "offer-item",
                                        "themed",
                                        "text-azure--6",
                                        "text-middle-center",
                                    },
                                    text: "Item required to add listing.")),
                        HStack.Create(
                            key: 1,
                            className: new ClassName
                            {
                                "w-100",
                                "align-items-center",
                                "p-2",
                            },
                            gap: 2,
                            children: new Children
                            {
                                ItemInstance.Create(
                                    id: CurrencyId,
                                    quantity: State.buyPrice,
                                    disabled: !State.isBuying),
                                H6.Create(
                                    className: "flex-grow-1",
                                    text: "Buy"),
                                Toggle.Create(
                                    on: State.isBuying,
                                    action: SetIsBuying),
                                Div.Create(
                                    className: "listing-numeric-input",
                                    children: NumericInput.Create(
                                        step: 1,
                                        value: State.buyPrice,
                                        range: new Vector2Int(0, int.MaxValue),
                                        disabled: !State.isBuying,
                                        onChange: SetBuyPrice))
                            }),
                        HStack.Create(
                            key: 2,
                            className: new ClassName
                            {
                                "w-100",
                                "align-items-center",
                                "p-2",
                            },
                            gap: 2,
                            children: new Children
                            {
                                ItemInstance.Create(
                                    id: CurrencyId,
                                    quantity: State.sellPrice,
                                    disabled: !State.isSelling),
                                H6.Create(
                                    className: "flex-grow-1",
                                    text: "Sell"),
                                Toggle.Create(
                                    on: State.isSelling,
                                    action: SetIsSelling),
                                Div.Create(
                                    className: "listing-numeric-input",
                                    children: NumericInput.Create(
                                        step: 1,
                                        value: State.sellPrice,
                                        range: new Vector2Int(0, int.MaxValue),
                                        disabled: !State.isSelling,
                                        onChange: SetSellPrice))
                            })
                    }),
                HStack.Create(
                    key: 2,
                    className: new ClassName
                    {
                        "flex-grow-1",
                        "align-items-end"
                    },
                    gap: 2,
                    children: new Children
                    {
                        LargeButton.Create(
                            className: "flex-basis-50",
                            label: "Save",
                            disabled: State.itemId == 0 || (!State.isBuying && !State.isSelling),
                            action: OnSaveButtonClicked),
                        LargeButton.Create(className: "flex-basis-50",
                            label: "Cancel",
                            action: Props.returnAction)
                    }),
                State.showAddOverlay
                    ? ShopInventoryOverlay.Create(
                        context: ShopInventoryContext.Offer,
                        addActionItem: OnItemAdded,
                        addActionCargo: OnCargoAdded,
                        cancelAction: OnAddOfferCancelled)
                    : Element.Null
            }
        );

        private void InitState()
        {
            if (Props.buyTradeOrderEntityId != 0 && TradeOrderState.TryGet(Props.buyTradeOrderEntityId, out var buyTradeOrder))
            {
                var offeredCurrency = buyTradeOrder.GetOfferedItemStacks().FirstOrDefault();
                var requiredItem = buyTradeOrder.GetRequiredItemStacks().FirstOrDefault();

                if (offeredCurrency != null)
                {
                    SetIsBuying(true);
                    SetBuyPrice(offeredCurrency.Quantity);
                }

                if (requiredItem != null)
                {
                    SetItemId(requiredItem.ItemId);
                    SetQuantity(requiredItem.Quantity);
                    SetItemType(requiredItem.ItemType);
                    SetItemName(requiredItem.GetName());
                }
            }

            if (Props.sellTradeOrderEntityId != 0 && TradeOrderState.TryGet(Props.sellTradeOrderEntityId, out var sellTradeOrder))
            {
                var offeredItem = sellTradeOrder.GetOfferedItemStacks().FirstOrDefault();
                var requiredCurrency = sellTradeOrder.GetRequiredItemStacks().FirstOrDefault();

                if (offeredItem != null)
                {
                    SetItemId(offeredItem.ItemId);
                    SetQuantity(offeredItem.Quantity);
                    SetItemType(offeredItem.ItemType);
                    SetItemName(offeredItem.GetName());
                }

                if (requiredCurrency != null)
                {
                    SetIsSelling(true);
                    SetSellPrice(requiredCurrency.Quantity);
                }
            }
        }

        private void OnDeleteListingClicked()
        {
            if (Props.buyTradeOrderEntityId != 0)
            {
                RequestManager.Shared.DeleteTradeOrder(Props.buyTradeOrderEntityId, Props.shopEntityId);
            }

            if (Props.sellTradeOrderEntityId != 0)
            {
                RequestManager.Shared.DeleteTradeOrder(Props.sellTradeOrderEntityId, Props.shopEntityId);
            }

            Props.returnAction?.Invoke();
        }

        private void OnAddOfferButtonClicked() => SetShowAddOverlay(true);

        private void OnItemAdded(int itemId)
        {
            SetItemId(itemId);
            SetQuantity(1);
            SetItemType(ItemType.Item);
            SetItemName(ItemDesc.Get(itemId)?.Name);
            SetShowAddOverlay(false);
        }

        private void OnCargoAdded(int cargoId)
        {
            SetItemId(cargoId);
            SetQuantity(1);
            SetItemType(ItemType.Cargo);
            SetItemName(CargoDesc.Get(cargoId)?.Name);
            SetShowAddOverlay(false);
        }

        private void OnAddOfferCancelled() => SetShowAddOverlay(false);

        private void OnRemoveOfferButtonClicked()
        {
            SetItemId(0);
            SetQuantity(1);
            SetItemType(ItemType.Item);
            SetItemName(string.Empty);
        }

        private void OnSaveButtonClicked()
        {
            if (Props.buyTradeOrderEntityId != 0)
            {
                RequestManager.Shared.DeleteTradeOrder(Props.buyTradeOrderEntityId, Props.shopEntityId);
            }

            if (Props.sellTradeOrderEntityId != 0)
            {
                RequestManager.Shared.DeleteTradeOrder(Props.sellTradeOrderEntityId, Props.shopEntityId);
            }

            if (State.isBuying)
            {
                RequestManager.Shared.CreateTradeOrder(
                    Props.shopEntityId,
                    new List<ItemStack> { new ItemStack(CurrencyId, State.buyPrice, State.itemType) },
                    int.MaxValue,
                    new List<ItemStack> { new(State.itemId, State.quantity, State.itemType) });
            }

            if (State.isSelling)
            {
                RequestManager.Shared.CreateTradeOrder(
                    Props.shopEntityId,
                    State.itemType == ItemType.Item ? new List<ItemStack> { new ItemStack(State.itemId, State.quantity, State.itemType) } : null,
                    int.MaxValue,
                    new List<ItemStack> { new(CurrencyId, State.sellPrice, State.itemType) });
            }

            Props.returnAction?.Invoke();
        }
    }

    [RishValueType]
    public struct AddEditMarketModeListingViewProps
    {
        public ulong shopEntityId;
        public ulong buyTradeOrderEntityId;
        public ulong sellTradeOrderEntityId;

        [IgnoreComparison]
        public Action returnAction;
    }

    [RishValueType]
    public struct AddEditMarketModeListingViewState
    {
        public int itemId;
        public int quantity;
        public ItemType itemType;
        public RishString itemName;
        public bool isBuying;
        public bool isSelling;
        public int buyPrice;
        public int sellPrice;
        public bool showAddOverlay;
    }
}