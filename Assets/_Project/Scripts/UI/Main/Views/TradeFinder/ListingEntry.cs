using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TradeFinderModal
    {
        public partial class ListingEntry : RishElement<ListingEntryProps, ListingEntryState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitialSetup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var content = InteractableSimpleContainer.Create(
                    content: HStack.Create(
                        className: new ClassName
                        {
                            "align-items-center",
                            "pt-1",
                            "pl-1",
                            "pb-1",
                            "pr-2"
                        },
                        gap: 3,
                        children: new Children
                        {
                            HStack.Create(
                                className: new ClassName { "flex-grow-1", "align-items-center" },
                                gap: 2,
                                children: new Children
                                {
                                    Image.Create(className: "trade-finder-listing-sprite", spriteAddress: State.spriteAddress, scaleMode: ScaleMode.ScaleToFit),
                                    TierBadge.Create(tier: State.tier),
                                    H6.Create(className: $"text-{State.rarity}", text: State.name)
                                }),
                            P.Create(
                                className: "trade-finder-count-column",
                                text: State.buyOrders > 0
                                    ? $"{State.buyOrders}"
                                    : null,
                                forceIfEmpty: true),
                            Div.Create(
                                className: "trade-finder-price-column",
                                children: State.buyOrders > 0
                                    ? HexcoinLabel.Create(value: State.maxBuyPrice)
                                    : Element.Null),
                            P.Create(
                                className: "trade-finder-count-column",
                                text: State.sellOrders > 0
                                    ? $"{State.sellOrders}"
                                    : null,
                                forceIfEmpty: true),
                            Div.Create(
                                className: "trade-finder-price-column",
                                children: State.sellOrders > 0
                                    ? HexcoinLabel.Create(value: State.minSellPrice)
                                    : Element.Null),
                        }));


                return Props.data.isCargo
                    ? CargoTooltip.Create(id: Props.data.id, content: content, showTip: false, hideOpenInCompendium: true)
                    : ItemTooltip.Create(id: Props.data.id, content: content, showTip: false, hideOpenInCompendium: true);
            }

            private void InitialSetup()
            {
                SetName(Props.data.GetName());
                SetSpriteAddress(Props.data.GetSpriteAddress());
                SetTier(Props.data.GetTier());
                SetRarity(Props.data.GetRarity());

                var buyCount = 0;
                var maxBuyPrice = int.MinValue;
                foreach (var entityId in Props.buyOrders)
                {
                    var state = SharedState.GetBuyOrder(entityId);
                    buyCount += state.Quantity;
                    maxBuyPrice = Mathf.Max(state.PriceThreshold, maxBuyPrice);
                }

                SetBuyOrders(buyCount);
                SetMaxBuyPrice(maxBuyPrice);

                var sellCount = 0;
                var sellMinPrice = int.MaxValue;
                foreach (var entityId in Props.sellOrders)
                {
                    var state = SharedState.GetSellOrder(entityId);
                    sellCount += state.Quantity;
                    sellMinPrice = Mathf.Min(state.PriceThreshold, sellMinPrice);
                }

                SetSellOrders(sellCount);
                SetMinSellPrice(sellMinPrice);
            }
        }

        [RishValueType]
        public struct ListingEntryProps
        {
            public EntityData data;

            public RishList<ulong> buyOrders;
            public RishList<ulong> sellOrders;
        }

        [RishValueType]
        public struct ListingEntryState
        {
            public RishString name;
            public RishString spriteAddress;
            public Tier tier;
            public Rarity rarity;

            public int buyOrders;
            public int maxBuyPrice;
            public int sellOrders;
            public int minSellPrice;
        }
    }
}