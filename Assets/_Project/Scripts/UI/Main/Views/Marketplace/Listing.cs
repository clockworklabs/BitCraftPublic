using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceModal
    {
        public partial class Listing : RishElement<ListingProps, ListingState>, IPropsListener<ListingProps>
        {
            public enum InteractionType { Regular, Edit, Claim }
            public enum VisualState { Normal, Hovered, Pressed }

            void IPropsListener<ListingProps>.PropsDidChange(ListingProps? prev)
            {
                if (prev.HasValue)
                {
                    var prevValue = prev.Value;
                    if (prevValue.itemId == Props.itemId && prevValue.itemType == Props.itemType) return;
                }

                SetupStaticData();
            }

            void IPropsListener<ListingProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var content = AbstractButton.Create(
                    action: SappyProps.Action,
                    isDisabled: Props.disabled,
                    disabled: ListingContent.Create(
                        visualState: VisualState.Normal,
                        unitPrice: Props.unitPrice,
                        amount: Props.amount,
                        interaction: Props.interaction,
                        spriteAddress: State.spriteAddress,
                        tier: State.tier,
                        rarity: Props.rarity,
                        name: State.name,
                        disabled: true),
                    normal: ListingContent.Create(
                        visualState: VisualState.Normal,
                        unitPrice: Props.unitPrice,
                        amount: Props.amount,
                        interaction: Props.interaction,
                        spriteAddress: State.spriteAddress,
                        tier: State.tier,
                        rarity: Props.rarity,
                        name: State.name,
                        action: SappyProps.Action),
                    hovered: ListingContent.Create(
                        visualState: VisualState.Hovered,
                        unitPrice: Props.unitPrice,
                        amount: Props.amount,
                        interaction: Props.interaction,
                        spriteAddress: State.spriteAddress,
                        tier: State.tier,
                        rarity: Props.rarity,
                        name: State.name,
                        action: SappyProps.Action),
                    pressed: ListingContent.Create(
                        visualState: VisualState.Pressed,
                        unitPrice: Props.unitPrice,
                        amount: Props.amount,
                        interaction: Props.interaction,
                        spriteAddress: State.spriteAddress,
                        tier: State.tier,
                        rarity: Props.rarity,
                        name: State.name,
                        action: SappyProps.Action));

                if (Props.disabled && !Props.disabledTooltipText.IsEmpty)
                {
                    return SimpleTooltip.Create(
                        content: TooltipsContext.Create(
                            className: "pointer-detection",
                            hideTooltips: true,
                            children: content),
                        text: Props.disabledTooltipText,
                        showTip: true);
                }

                return Props.itemType switch
                {
                    ItemType.Item => ItemTooltip.Create(id: Props.itemId, content: content, showTip: false, hideOpenInCompendium: true),
                    ItemType.Cargo => CargoTooltip.Create(id: Props.itemId, content: content, showTip: false, hideOpenInCompendium: true)
                };
            }

            private void SetupStaticData()
            {
                string name, spriteAddress;
                int tier;
                switch (Props.itemType)
                {
                    case ItemType.Item:
                        var item = ItemDesc.Get(Props.itemId);
                        name = item.Name;
                        tier = item.Tier;
                        spriteAddress = item.GetSpriteAddress();
                        break;
                    case ItemType.Cargo:
                        var cargo = CargoDesc.Get(Props.itemId);
                        name = cargo.Name;
                        tier = cargo.Tier;
                        spriteAddress = cargo.IconAssetName;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }

                SetName(name);
                SetTier(tier);
                SetSpriteAddress(spriteAddress);
            }
        }

        [RishValueType]
        public struct ListingProps
        {
            public bool disabled;
            public RishString disabledTooltipText;
            public int itemId;
            public ItemType itemType;
            public Rarity? rarity;
            public int unitPrice;
            public int amount;
            public Listing.InteractionType interaction;

            [IgnoreComparison]
            public Action action;
        }

        [RishValueType]
        public struct ListingState
        {
            public RishString spriteAddress;
            public int tier;
            public RishString name;
        }
    }
}