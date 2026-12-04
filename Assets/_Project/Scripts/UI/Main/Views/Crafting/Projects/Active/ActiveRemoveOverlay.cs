using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class ActiveRemoveOverlay : RishElement<ActiveRemoveOverlayProps>
        {
            private Dictionary<int, int> ItemOutputs { get; } = new();
            private Dictionary<int, int> CargoOutputs { get; } = new();
            private Dictionary<int, int> ItemRefunds { get; } = new();
            private Dictionary<int, int> CargoRefunds { get; } = new();

            protected override Element Render()
            {
                // We're accessing GameState from within the Render function.
                // It's okay because this is an overlay that prevents interacting with the crafting window
                // and the inactive projects can't become active or change unless the user interacts with the window.
                // We can move it outside the Render function in the future.

                ItemOutputs.Clear();
                CargoOutputs.Clear();
                ItemRefunds.Clear();
                CargoRefunds.Clear();

                var outputs = new Children();
                var refunds = new Children();
                foreach (var entityId in Props.inactiveProjects)
                {
                    if (!ProgressiveActionState.TryGet(entityId, out var state) ||
                        !CraftingRecipeDesc.TryGet(state.RecipeId, out var recipe))
                    {
                        continue;
                    }

                    var craftedCount = state.Progress / recipe.ActionsRequired;
                    var notCraftedCount = state.CraftCount - craftedCount;

                    foreach (var itemStack in recipe.ConsumedItemStacks)
                    {
                        var id = itemStack.ItemId;
                        var quantity = itemStack.Quantity;

                        if (id <= 0 || quantity <= 0) continue;

                        quantity *= notCraftedCount;

                        switch (itemStack.ItemType)
                        {
                            case ItemType.Item:
                                ItemRefunds[id] = ItemRefunds.GetValueOrDefault(id, 0) + quantity;
                                break;
                            case ItemType.Cargo:
                                CargoRefunds[id] = CargoRefunds.GetValueOrDefault(id, 0) + quantity;
                                break;
                            default:
                                throw new ArgumentOutOfRangeException();
                        }
                    }

                    foreach (var (id, quantity) in ItemRefunds)
                    {
                        refunds.Add(ItemInstance.Create(id: id, quantity: quantity));
                    }
                    foreach (var (id, quantity) in CargoRefunds)
                    {
                        refunds.Add(CargoInstance.Create(id: id, quantity: quantity));
                    }

                    if (craftedCount > 0)
                    {
                        foreach (var itemStack in recipe.CraftedItemStacks)
                        {
                            var id = itemStack.ItemId;
                            var quantity = itemStack.Quantity;

                            if (id <= 0 || quantity <= 0) continue;

                            quantity *= craftedCount;

                            switch (itemStack.ItemType)
                            {
                                case ItemType.Item:
                                    ItemOutputs[id] = ItemOutputs.GetValueOrDefault(id, 0) + quantity;
                                    break;
                                case ItemType.Cargo:
                                    CargoOutputs[id] = CargoOutputs.GetValueOrDefault(id, 0) + quantity;
                                    break;
                                default:
                                    throw new ArgumentOutOfRangeException();
                            }
                        }

                        foreach (var (id, quantity) in ItemOutputs)
                        {
                            outputs.Add(ItemInstance.Create(id: id, quantity: quantity));
                        }
                        foreach (var (id, quantity) in CargoOutputs)
                        {
                            outputs.Add(CargoInstance.Create(id: id, quantity: quantity));
                        }
                    }
                }

                return VStack.Create(
                    className: new ClassName
                    {
                        "crafting-overlay",
                        "align-items-center",
                        "text-center"
                    },
                    gap: 3,
                    children: new Children
                    {
                        H4.Create(text: "Remove All Inactive"),
                        outputs.Count > 0
                            ? new Children {
                                P.Create(text: "You will receive the following output from the completed portion of the projects."),
                                HStack.Create(gap: 2, children: outputs)
                            }
                            : Element.Null,
                        P.Create(
                            text: outputs.Count > 0
                                ? "And you will be refunded the remaining unused materials."
                                : "You will be refunded the unused materials."),
                        HStack.Create(key: 1, gap: 2, children: refunds),
                        HStack.Create(
                            key: 2,
                            gap: 2,
                            children: new Children
                            {
                                SmallButton.Create(
                                    key: 1,
                                    className: "flex-basis-50",
                                    action: Sappy.RemoveAll,
                                    label: "Remove All"),
                                SmallButton.Create(
                                    key: 2,
                                    className: "flex-basis-50",
                                    action: SappyProps.BackAction,
                                    label: "Cancel",
                                    type: SmallButton.Type.Secondary)
                            })
                    });
            }

            [SapTarget]
            private void RemoveAll()
            {
                foreach (var entityId in Props.inactiveProjects)
                {
                    RequestManager.Shared.CancelCraft(entityId);
                }

                BackAction();
            }
        }

        [RishValueType]
        public struct ActiveRemoveOverlayProps
        {
            public RishList<ulong> inactiveProjects;

            public Action backAction;
        }
    }
}