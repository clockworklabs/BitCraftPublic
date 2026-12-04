using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ShopTradeView : RishElement<ShopTradeViewProps, ShopTradeViewState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            SetTradeOrderQuantity(1);
            SpacetimeService.conn.Db.TradeOrderState.OnUpdate += OnTradeUpdated;
            SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.TradeOrderState.OnUpdate -= OnTradeUpdated;
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdated;
        }

        protected override Element Render()
        {
            if (!TradeOrderState.TryGet(Props.orderEntityId, out var order)) return Element.Null;

            var countAffordable = ShopModalCommon.GetNumOrdersPlayerCanAfford(order, Props.treasury);

            // Don't allow multiple purchases of orders granting only auto-collect rewards
            var canPurchaseMultiple = countAffordable > 1 && order.OfferedItemStacks.All(stack => stack.ItemType == ItemType.Item && !ItemStack.IsAutoCollect(stack.ItemId));

            return VStack.Create(
                className: "shop-trade-view",
                gap: 3,
                children: new Children
                {
                    H4.Create(
                        className: new ClassName
                        {
                            "themed",
                            "text-azure",
                            "text-center"
                        },
                        text: "Trade"),
                    RTL.Create(size: RTL.Size.S600, details: RTLDetails.Simple()),

                    CreateTradeSummaryElement(order),
                    canPurchaseMultiple ? CreateTradeNumericInput(order, countAffordable) : Element.Null,
                    canPurchaseMultiple ? CreateTradeSlider(order, countAffordable) : Element.Null,
                    CreateTradeButtons(order, countAffordable),
                });
        }

        [RequiresManagedContext]
        private Element CreateTradeSummaryElement(TradeOrderState order)
        {
            var children = new Children();
            //add required items & cargo
            for (int i = 0; i < order.RequiredItemStacks.Count; i++)
            {
                var orderStack = order.RequiredItemStacks[i];
                var itemStack = new UIItemStack
                {
                    id = orderStack.ItemId,
                    isCargo = orderStack.ItemType == ItemType.Cargo,
                    quantity = orderStack.Quantity * State.tradeOrderQuantity,
                };
                children.Add(ShopModalCommon.CreateItemElement(itemStack));
            }

            //arrow
            if (order.OfferedItemStacks.Count > 0)
            {
                children.Add(Icon.Create(
                                 size: 3,
                                 symbol: BasicIcons.ArrowRight));
            }

            //add offers
            //note: in theory, there should only be 1 offer item XOR 1 cargo id
            for (int i = 0; i < order.OfferedItemStacks.Count; i++)
            {
                var orderStack = order.OfferedItemStacks[i];
                var itemStack = new UIItemStack
                {
                    id = orderStack.ItemId,
                    isCargo = orderStack.ItemType == ItemType.Cargo,
                    quantity = orderStack.Quantity * State.tradeOrderQuantity,
                };
                children.Add(ShopModalCommon.CreateItemElement(itemStack));
            }

            return HStack.Create(
                gap: 1,
                className: new ClassName
                {
                    "w-100",
                    "justify-content-center",
                    "align-items-center",
                    "themed",
                    "tint-azure"
                },
                children: children);
        }

        [RequiresManagedContext]
        private Element CreateTradeNumericInput(TradeOrderState order, int countAffordable)
        {
            var quantity = State.tradeOrderQuantity;
            return Div.Create(
                className: "w-100",
                children: NumericInput.Create(
                    step: 1,
                    context: UIContext.Modal,
                    value: quantity,
                    range: new Vector2Int(1, Math.Max(1, countAffordable)),
                    showRange: true,
                    showMax: true,
                    onChange: v => SetTradeOrderQuantity(Mathf.Clamp(v, 1, Math.Max(1, countAffordable)))));
        }

        [RequiresManagedContext]
        private Element CreateTradeSlider(TradeOrderState order, int countAffordable)
        {
            return Slider.Create(
                value: State.tradeOrderQuantity,
                range: new Vector2(1, Math.Max(1, countAffordable)),
                disabled: false,
                isInteger: true,
                action: (qty) => SetTradeOrderQuantity((int)qty));
        }

        [RequiresManagedContext]
        private Element CreateTradeButtons(TradeOrderState order, int countAffordable) => VStack.Create(
            gap: 2,
            className: "w-100",
            children: new Children
            {
                SmallButton.Create(
                    className: "w-100",
                    label: order.OfferedItemStacks.Count == 0 ? "Donate" : "Trade",
                    disabled: !CanAffordTradeOffer(countAffordable),
                    irreversible: order.OfferedItemStacks.Count == 0,
                    action: ConfirmTrade),

                SmallButton.Create(
                    className: "w-100",
                    label: "Cancel",
                    action: ()=>Props.returnAction.Invoke()),
            });

        private void ConfirmTrade()
        {
            RequestManager.Shared.AcceptTravelerTradeOrder(Props.orderEntityId, Props.shopEntityId, State.tradeOrderQuantity);
            Props.returnAction.Invoke();
        }

        private bool CanAffordTradeOffer(int countAffordable)
        {
            return State.tradeOrderQuantity > 0 &&
                   State.tradeOrderQuantity <= countAffordable;
        }

        private void OnInventoryUpdated(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            //update building or player inventory
            if (newValue.OwnerEntityId != Player.LocalEntityId &&
                newValue.OwnerEntityId != Props.shopEntityId)
            {
                return;
            }

            //update affordable count and if still in stock
            if (!TradeOrderState.TryGet(Props.orderEntityId, out var order)) return;

            //no longer available, cannot trade.
            var orderAvailable = order.AvailableStock(0);
            if (orderAvailable <= 0)
            {
                Props.returnAction.Invoke();
            }
            //check count afford against existing order quantity
            else
            {
                var countAffordable = ShopModalCommon.GetNumOrdersPlayerCanAfford(order, Props.treasury);
                if (countAffordable < State.tradeOrderQuantity)
                {
                    SetTradeOrderQuantity(countAffordable);
                }
                else
                {
                    Dirty();
                }
            }
        }

        private void OnTradeUpdated(EventContext dbEvent, TradeOrderState oldvalue, TradeOrderState newValue)
        {
            if (newValue.EntityId != Props.orderEntityId) return;

            Dirty();
        }
    }

    [RishValueType]
    public struct ShopTradeViewProps
    {
        public ulong shopEntityId;
        public uint treasury;
        public ulong orderEntityId;

        [IgnoreComparison]
        public System.Action tradeAction;

        [IgnoreComparison]
        public System.Action returnAction;
    }

    [RishValueType]
    public struct ShopTradeViewState
    {
        public int tradeOrderQuantity;
    }
}