using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ShopModal
    {
        // TODO: We should revisit this element, split into smaller elements (instead of all the functions) and use OnOverlay property
        public partial class AddEditListingView : RishElement<AddEditListingOverlayProps, AddEditListingOverlayState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                UpdateStateOrder();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (!TradeOrderState.TryGet(Props.orderEntityId, out _) &&
                    Props.context == ShopSellerViewContextCode.Editing) return Element.Null;

                //get overlay
                var overlay = Element.Null;
                switch (State.overlayContext)
                {
                    case EditListingOverlayContext.AddToOffer:
                    case EditListingOverlayContext.AddToRequired:
                        {
                            overlay = ShopInventoryOverlay.Create(
                                orderEntityId: Props.orderEntityId,
                                context: State.overlayContext == EditListingOverlayContext.AddToOffer
                                    ? ShopInventoryContext.Offer
                                    : ShopInventoryContext.Required,
                                addActionItem: (itemId) => OnAddToOfferRequired(itemId, false),
                                addActionCargo: (itemId) => OnAddToOfferRequired(itemId, true),
                                cancelAction: () =>
                                {
                                    //refresh state order from data
                                    // UpdateStateOrder();
                                    SetOverlayContext(EditListingOverlayContext.None);
                                });
                            break;
                        }
                }

                return Div.Create(
                    className: new ClassName
                    {
                        "edit-add-listing-panel",
                    },
                    children: new Children
                    {
                        VStack.Create(
                            gap: 4,
                            children: new Children
                            {
                                CreateHeading(),
                                CreateOfferContainer(),
                                CreateRequiredContainer(),
                                CreateNumberOrders(),
                            }),
                        CreateButtons(),
                        overlay
                    });
            }

            [RequiresManagedContext]
            private Element CreateHeading()
            {
                return HStack.Create(
                    className: new ClassName()
                    {
                        "align-items-center",
                        "flex-grow-1"
                    },
                    gap: 3,
                    children: new Children
                    {
                        //return button
                        SmallButton.Create(
                            icon: BasicIcons.ChevronLeft,
                            action: Props.returnAction),
                        
                        //title
                        H4.Create(
                            className:"flex-grow-1",
                            text: Props.context == ShopSellerViewContextCode.Editing ? "Edit Listing" : "Add Listing"),
                        
                        //delete listing (in edit mode)
                        (Props.context == ShopSellerViewContextCode.Editing
                            ? SmallButton.Create(
                                label: "Delete Listing",
                                action: OnDeleteListing)
                            : Element.Null)
                    });
            }

            [RequiresManagedContext]
            private Element CreateOfferContainer()
            {
                var order = State.updatedOrder;

                var offerCount = ShopModalCommon.GetOfferCount(order);
                var maxOfferCount = 3;

                Element offerContent;
                if (order.GetOffer(out var offerItemStacks))
                {
                    var children = new Children();
                    for (var i = 0; i < offerItemStacks.Count; i++)
                    {
                        var requiredItem = offerItemStacks[i];
                        children.Add(CreateEntry(requiredItem, true));
                    }

                    offerContent = VStack.Create(
                        className: new ClassName { "flex-grow-1" },
                        gap: 2,
                        children: children);
                }
                else
                {
                    offerContent = SimpleContainer.Create(
                        className: new ClassName()
                        {
                            "flex-grow-1"
                        },
                        content: P.Create(className: new ClassName()
                            {
                                "offer-item",
                                "themed",
                                "text-azure--6",
                                "text-middle-center",
                            },
                            text: "Offer required to add listing."));
                }

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 2,
                    children: new Children
                    {
                        //header
                        HStack.Create(
                            className: new ClassName()
                            {
                                "align-items-center",
                                "flex-grow-1"
                            },
                            gap: 2,
                            children: new Children
                            {
                                H5.Create(
                                    className:"flex-grow-1",
                                    text: $"Offer ({{0}}/{{1}})|~{offerCount}|~{maxOfferCount}"),
                                SmallButton.Create(
                                    label:"Add Offer",
                                    action: AddOffer)
                            }),
                        
                        //container
                        offerContent
                    });
            }

            [RequiresManagedContext]
            private Element CreateRequiredContainer()
            {
                var order = State.updatedOrder;
                var requiredCount = order.GetRequiredCount();
                var maxRequiredCount = 3;

                //create offer content
                Element requiredContent;
                if (order.GetRequired(out var requiredItemStack))
                {
                    var children = new Children();
                    for (var i = 0; i < requiredItemStack.Count; i++)
                    {
                        var requiredItem = requiredItemStack[i];
                        children.Add(CreateEntry(requiredItem, false));
                    }

                    requiredContent = VStack.Create(
                        className: new ClassName { "flex-grow-1" },
                        gap: 2,
                        children: children);
                }
                else
                {
                    requiredContent = SimpleContainer.Create(
                        className: new ClassName { "p-2", "flex-grow-1" },
                        content: P.Create(className: new ClassName
                            {
                                "offer-item",
                                "themed",
                                "text-azure--6",
                                "text-middle-center",
                            },
                            text: "Request required to add listing."));
                }

                return VStack.Create(
                    gap: 2,
                    className: "flex-grow-1",
                    children: new Children
                    {
                        //header
                        HStack.Create(
                            className: new ClassName()
                            {
                                "align-items-center",
                                "flex-grow-1"
                            },
                            gap: 2,
                            children: new Children
                            {
                                H5.Create(
                                    className:"flex-grow-1",
                                    text: $"Requests ({{0}}/{{1}})|~{requiredCount}|~{maxRequiredCount}"),
                                SmallButton.Create(
                                    label:"Add Request",
                                    disabled: requiredCount >= maxRequiredCount,
                                    action: OnAddRequired)
                            }),

                        requiredContent
                    });
            }

            [RequiresManagedContext]
            private Element CreateEntry(ItemStack entry, bool isOffer)
            {
                var itemName = entry.GetName();
                var isCargo = entry.ItemType == ItemType.Cargo;

                return SimpleContainer.Create(
                    className: new ClassName() { "flex-grow-1" },
                    content: HStack.Create(
                        className: new ClassName()
                        {
                            "w-100",
                            "align-items-center",
                            "p-2",
                        },
                        gap: 2,
                        children: new Children
                        {
                            //required entity
                            Div.Create(
                                className: new ClassName() { "listing-offer-entity" },
                                children: ShopModalCommon.CreateItemElement(entry)
                            ),

                            //name of entity
                            P.Create(
                                className: new ClassName()
                                {
                                    "flex-grow-1",
                                    "themed",
                                    "text-azure",
                                    "text-middle-left",
                                },
                                text: itemName),
                            
                            //delete button
                            SmallButton.Create(
                                icon: BasicIcons.Cross,
                                action: () => RemoveEntry(entry.ItemId, isCargo, isOffer)),

                            //required
                            Div.Create(className: "listing-numeric-input",
                                children: NumericInput.Create(
                                    context: UIContext.Modal,
                                    value: entry.Quantity,
                                    range: new Vector2Int(0, int.MaxValue),
                                    step: 1,
                                    disabled: isCargo,
                                    onChange: i => AddOrUpdateEntry(entry.ItemId, i, isCargo, isOffer))
                            )
                        }
                    ));
            }

            [RequiresManagedContext]
            private Element CreateNumberOrders()
            {
                var order = State.updatedOrder;

                return HStack.Create(
                    gap: 2,
                    className: new ClassName()
                    {
                        "flex-grow-1",
                        "align-items-center"
                    },
                    children: new Children
                    {
                        //title
                        H5.Create(className:new ClassName()
                        {
                            "flex-grow-1",
                            "themed",
                            "text-azure",
                        },
                        text:"Number of Orders"),
                        
                        //infinite button
                        SmallButton.Create(
                            icon: BasicIcons.Infinite,
                            action: ToggleInfiniteOrders),
                        
                        //offer stock
                        Div.Create(className: "listing-numeric-input",
                            children: NumericInput.Create(
                                step: 1,
                                context: UIContext.Modal,
                                value: order.RemainingStock,
                                disabled: State.updatedOrder.RemainingStock == int.MaxValue,
                                onChange: OnChangeOrderQuantity))
                    });
            }

            [RequiresManagedContext]
            private Element CreateButtons()
            {
                var order = State.updatedOrder;

                return VStack.Create(
                    gap: 4,
                    className: new ClassName()
                    {
                        "w-100",
                        "bottom-0",
                        "position-absolute",
                    },
                    children: HStack.Create(
                        className: "flex-fill",
                        gap: 2,
                        children: new Children
                        {
                            LargeButton.Create(
                                className: "flex-fill",
                                label: "Save",
                                disabled: !order.GetRequired(out _),
                                action: ConfirmUpdatedTrade),
                            LargeButton.Create(
                                className: "flex-fill",
                                label: "Cancel",
                                action: Props.returnAction)
                        }));
            }

            private void OnDeleteListing()
            {
                if (Props.orderEntityId == 0) return;

                // Delete existing and create new one. There is no functionality to modify a trade currently
                RequestManager.Shared.DeleteTradeOrder(Props.orderEntityId, Props.shopEntityId);

                //todo some kind of callback here in case there's lag?

                //return to listings
                Props.returnAction.Invoke();
            }

            private void AddOffer()
            {
                SetOverlayContext(EditListingOverlayContext.AddToOffer);
            }

            private void RemoveOffer(ItemStack offer)
            {
                var updatedOrder = State.updatedOrder.Clone();
                updatedOrder.OfferItems.Remove(offer);
                SetUpdatedOrder(updatedOrder);
            }

            private void UpdateOfferQuantity(ItemStack offer, int quantity)
            {
                if (quantity <= 0)
                {
                    RemoveOffer(offer);
                    return;
                }

                var updatedOrder = State.updatedOrder.Clone();
                updatedOrder.OfferItems[0].Quantity = quantity;

                SetUpdatedOrder(updatedOrder);
            }

            private void ToggleInfiniteOrders()
            {
                OnChangeOrderQuantity(State.updatedOrder.RemainingStock == int.MaxValue ? 1 : int.MaxValue);
            }

            private void OnChangeOrderQuantity(int quantity)
            {
                //always at least one order
                if (quantity < 1) return;

                var updatedOrder = State.updatedOrder.Clone();
                updatedOrder.RemainingStock = quantity;

                SetUpdatedOrder(updatedOrder);
            }

            private void OnAddRequired()
            {
                SetOverlayContext(EditListingOverlayContext.AddToRequired);
            }

            private void ConfirmUpdatedTrade()
            {
                var order = State.updatedOrder;

                RequestManager.Shared.CreateTradeOrder(
                    Props.shopEntityId,
                    order.OfferItems,
                    order.RemainingStock,
                    order.RequiredItemStacks
                );

                if (Props.orderEntityId != 0)
                {
                    // Delete existing and create new one. There is no functionality to modify a trade currently
                    RequestManager.Shared.DeleteTradeOrder(Props.orderEntityId, Props.shopEntityId);
                }

                //return to listings
                Props.returnAction.Invoke();
            }

            private void AddOrUpdateEntry(int itemId, int quantity, bool isCargo, bool isOffer)
            {
                if (quantity <= 0)
                {
                    RemoveEntry(itemId, isCargo, isOffer);
                    return;
                }

                var updatedOrder = State.updatedOrder.Clone();
                if (updatedOrder.OfferedItemStacks.Count == 0 && updatedOrder.RequiredItems.Count == 0)
                {
                    updatedOrder.RemainingStock = 1;
                }
                var itemStacks = isOffer ? updatedOrder.OfferItems : updatedOrder.RequiredItems;

                var index = -1;
                for (var i = 0; i < itemStacks.Count; ++i)
                {
                    if (itemStacks[i].ItemId == itemId && isCargo == (itemStacks[i].ItemType == ItemType.Cargo))
                    {
                        index = i;
                        break;
                    }
                }

                if (index >= 0)
                {
                    itemStacks[index].Quantity = quantity;
                }
                else
                {
                    itemStacks.Add(new ItemStack
                    {
                        ItemId = itemId,
                        Quantity = quantity,
                        ItemType = isCargo ? ItemType.Cargo : ItemType.Item,
                    });
                }

                SetUpdatedOrder(updatedOrder);
            }

            private void RemoveEntry(int itemId, bool isCargo, bool isOffer)
            {
                var updatedOrder = State.updatedOrder.Clone();
                var index = -1;
                var itemStacks = isOffer ? updatedOrder.OfferItems : updatedOrder.RequiredItems;

                for (var i = 0; i < itemStacks.Count; ++i)
                {
                    if (itemStacks[i].ItemId == itemId && isCargo == (itemStacks[i].ItemType == ItemType.Cargo))
                    {
                        index = i;
                        break;
                    }
                }

                if (index >= 0)
                {
                    itemStacks.RemoveAt(index);
                }
                SetUpdatedOrder(updatedOrder);
            }

            private void OnAddToOfferRequired(int itemId, bool isCargo)
            {
                if (State.overlayContext == EditListingOverlayContext.AddToOffer)
                {
                    AddOrUpdateEntry(itemId, 1, isCargo, true);
                }
                else
                {
                    AddOrUpdateEntry(itemId, 1, isCargo, false);
                }

                SetOverlayContext(EditListingOverlayContext.None);
            }

            private void UpdateStateOrder()
            {
                TradeOrderState updatedOrder;
                if (TradeOrderState.TryGet(Props.orderEntityId, out var order))
                {
                    updatedOrder = order.Clone();
                }
                else if (Props.context == ShopSellerViewContextCode.AddNewListing)
                {
                    switch (State.overlayContext)
                    {
                        case EditListingOverlayContext.AddToOffer:
                            {
                                updatedOrder = new TradeOrderState()
                                {
                                    OfferItems = new List<ItemStack>(),
                                    ShopEntityId = Props.shopEntityId,
                                    RequiredItems = State.updatedOrder != null
                                        ? State.updatedOrder.RequiredItems
                                        : new List<ItemStack>(),
                                };
                                break;
                            }
                        case EditListingOverlayContext.AddToRequired:
                            {
                                updatedOrder = new TradeOrderState()
                                {
                                    OfferItems =
                                        State.updatedOrder != null ? State.updatedOrder.OfferItems : new List<ItemStack>(),
                                    ShopEntityId = Props.shopEntityId,
                                    RequiredItems = new List<ItemStack>(),
                                };
                                break;
                            }
                        default:
                            {
                                updatedOrder = new TradeOrderState()
                                {
                                    OfferCargoId = new List<int>(),
                                    OfferItems = new List<ItemStack>(),
                                    ShopEntityId = Props.shopEntityId,
                                    RequiredCargoId = new List<int>(),
                                    RequiredItems = new List<ItemStack>(),
                                };
                                break;
                            }
                    }
                }
                else
                {
                    updatedOrder = new TradeOrderState()
                    {
                        OfferCargoId = new List<int>(),
                        OfferItems = new List<ItemStack>(),
                        ShopEntityId = Props.shopEntityId,
                        RequiredCargoId = new List<int>(),
                        RequiredItems = new List<ItemStack>(),
                    };
                }

                SetUpdatedOrder(updatedOrder);
            }
        }

        [RishValueType]
        public struct AddEditListingOverlayProps
        {
            public ShopSellerViewContextCode context;
            public ulong shopEntityId;
            public ulong orderEntityId;

            [IgnoreComparison] public Action returnAction;
            [IgnoreComparison] public Action deleteListingConfirmAction;
        }


        [RishValueType]
        public struct AddEditListingOverlayState
        {
            public EditListingOverlayContext overlayContext;
            // TODO: Not great to have this reference type here
            public TradeOrderState updatedOrder;
        }

        public enum EditListingOverlayContext
        {
            None = 0,
            AddToOffer = 1,
            AddToRequired = 2,
        }
    }
}