using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class Details
        {
            public partial class Overview : RishElement<CraftingOverviewProps>
            {
                protected override Element Render()
                {
                    var content = VStack.Create(
                        className: "flex-grow-1",
                        gap: 2,
                        children: new Children
                        {
                            Materials.Create(Props),
                            HStack.Create(
                                className: "align-items-center",
                                gap: 3,
                                children: new Children
                                {
                                    FlexibleRTL.Create(className: "flex-grow-1"),
                                    Icon.Create(size: 3, symbol: BasicIcons.ArrowDown),
                                    FlexibleRTL.Create(className: "flex-grow-1")
                                }),
                            Outputs.Create(Props)
                        });

                    if (Props.status != Status.Unstarted)
                    {
                        if (Props.status == Status.Completed)
                        {
                            var pattern = Image.Create(
                                spriteAddress: "UI/crafting-pattern-complete",
                                className: new ClassName
                                {
                                    "position-absolute",
                                    "top-50",
                                    "left-50",
                                    "translate-middle",
                                    "tint-green--2"
                                });

                            return SimpleContainer.Create(
                                className: new ClassName
                                {
                                    "p-4",
                                    "align-self-stretch",
                                    "flex-shrink-0",
                                    "recipe-overview"
                                },
                                color: SimpleContainer.Color.Green,
                                content: Div.Create(
                                    className: "flex-grow-1",
                                    children: new Children
                                    {
                                        pattern,
                                        content
                                    }));
                        }

                        var isPassive = CraftingRecipeDesc.Get(Props.recipeId).IsPassive;

                        var animatedPattern = Element.Null; // TODO: Use AnimatedPattern

                        return SimpleContainer.Create(
                            className: new ClassName
                            {
                                "align-self-stretch",
                                "flex-shrink-0",
                                "recipe-overview",
                                "p-4"
                            },
                            color: isPassive
                                ? SimpleContainer.Color.Yellow
                                : SimpleContainer.Color.Blue,
                            content: Div.Create(
                                className: "flex-grow-1",
                                children: new Children
                                {
                                    animatedPattern,
                                    content
                                }));
                    }

                    return Square.Create(
                        className: new ClassName
                        {
                            "p-4",
                            "themed",
                            "tint-wine--2",
                            "align-self-stretch",
                            "flex-shrink-0",
                            "recipe-overview"
                        },
                        radius: 2,
                        outline: true,
                        children: content);
                }

                private partial class Outputs : RishElement<CraftingOverviewProps>
                {
                    private static List<ItemListOutput> CachedOutputs { get; } = new();

                    protected override Element Render()
                    {
                        var recipe = CraftingRecipeDesc.Get(Props.recipeId);

                        var items = new RishList<ItemListOutput>();
                        foreach (var stack in recipe.CraftedItemStacks)
                        {
                            if(stack.ItemType is ItemType.Item && ItemDesc.TryGet(stack.ItemId, out var itemDesc) && ItemListDesc.TryReduceList(itemDesc.ItemListId, true, CachedOutputs))
                            {
                                foreach (var output in CachedOutputs)
                                {
                                    items.Add(new ItemListOutput
                                    {
                                        id = output.id,
                                        type = output.type,
                                        quantity = output.quantity * Props.multiplier,
                                    });
                                }
                            }
                            else
                            {
                                items.Add(new ItemListOutput
                                {
                                    id = stack.ItemId,
                                    type = stack.ItemType,
                                    quantity = stack.Quantity * Props.multiplier,
                                });
                            }
                        }

                        return VStack.Create(
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "justify-content-center",
                                "align-items-center"
                            },
                            gap: 5,
                            children: new Children
                            {
                                H5.Create(text: "Outputs"),
                                ItemListGrid.Create(colsCount: 6, items: items),
                            });
                    }
                }
            }

            [RishValueType]
            public struct CraftingOverviewProps
            {
                public ulong entityId;
                public int recipeId;
                public int multiplier;

                public Status status;
            }
        }
    }
}