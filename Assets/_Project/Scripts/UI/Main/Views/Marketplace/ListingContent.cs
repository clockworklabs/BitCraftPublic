using System;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceModal
    {
        public partial class ListingContent : RishElement<ListingContentProps>
        {
            protected override Element Render()
            {
                var claimable = Props.interaction == Listing.InteractionType.Claim;

                return InteractableSimpleContainer.Create(
                    action: SappyProps.Action,
                    disabled: Props.disabled,
                    type: InteractableSimpleContainer.Type.Outline,
                    highlighted: claimable,
                    content: HStack.Create(
                        className: new ClassName
                        {
                            "marketplace-listing",
                            "p-1",
                            "align-items-center"
                        },
                        gap: 3,
                        reversed: true,
                        children: new Children
                        {
                            HStack.Create(
                                className: "align-items-center",
                                children: new Children
                                {
                                    claimable
                                        ? H6.Create(className: new ClassName
                                            {
                                                "marketplace-listing-amount",
                                                "text-right",
                                                "pr-2"
                                            },
                                            text: $"{{0}} claimable|~{Props.amount}")
                                        : P.Create(
                                            className: new ClassName
                                            {
                                                "marketplace-listing-amount",
                                                "text-right",
                                                "pr-2"
                                            },
                                            text: Props.interaction == Listing.InteractionType.Edit
                                                ? $"{{0}} left|~{Props.amount}"
                                                : Props.amount > 0 ? $"{Props.amount}" : "-"),
                                    Props.interaction != Listing.InteractionType.Regular
                                        ? StopPointerDownPropagation.Create(
                                            content: Div.Create(
                                                className: new ClassName
                                                {
                                                    "marketplace-listing-button",
                                                    "align-items-end"
                                                },
                                                children: SmallButton.Create(
                                                    disabled: Props.disabled,
                                                    label: claimable ? "Collect" : "Edit",
                                                    type: claimable ? SmallButton.Type.Primary : SmallButton.Type.Secondary,
                                                    defaultVisualState: Props.visualState switch
                                                    {
                                                        Listing.VisualState.Normal => SmallButton.VisualState.Normal,
                                                        Listing.VisualState.Hovered => SmallButton.VisualState.Hovered,
                                                        Listing.VisualState.Pressed => SmallButton.VisualState.Pressed
                                                    },
                                                    action: SappyProps.Action)))
                                        : Element.Null
                                }),
                            claimable
                                ? Element.Null
                                : Div.Create(
                                    className: "marketplace-listing-unit-price",
                                    children: Props.unitPrice > 0
                                        ? HexcoinLabel.Create(value: Props.unitPrice)
                                        : P.Create(text: "-")),
                            HStack.Create(
                                className: new ClassName {
                                    "flex-grow-1",
                                    "align-items-center"
                                },
                                gap: 3,
                                children: new Children
                                {
                                    Image.Create(
                                        className: "marketplace-listing-sprite",
                                        spriteAddress: Props.spriteAddress,
                                        scaleMode: ScaleMode.ScaleToFit),
                                    TierBadge.Create(tier: Props.tier),
                                    H6.Create(
                                        className: new ClassName
                                        {
                                            "flex-grow-1",
                                            "text-ellipsis",
                                            Props.rarity.HasValue ? $"text-{Props.rarity.Value}" : null
                                        },
                                        text: Props.name)
                                })
                        }));
            }
        }

        [RishValueType]
        public struct ListingContentProps
        {
            public bool disabled;
            public Listing.VisualState visualState;
            public int unitPrice;
            public int amount;
            public Listing.InteractionType interaction;
            public RishString spriteAddress;
            public int tier;
            public RishString name;
            public Rarity? rarity;

            [IgnoreComparison]
            public Action action;
        }
    }
}