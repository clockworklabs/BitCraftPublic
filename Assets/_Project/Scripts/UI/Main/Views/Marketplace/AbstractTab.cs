using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceModal
    {
        public partial class AbstractTab : RishElement<AbstractTabProps>
        {
            protected override Element Render() => VStack.Create(
                className: "flex-grow-1",
                gap: 3,
                children: new Children
                {
                    TabsHeader.Create(index: Props.index, claimableCount: Props.claimableCount),
                    Props.content
                });
        }

        [RishValueType]
        public struct AbstractTabProps
        {
            public int index;
            public Element content;
            public int claimableCount;
        }
    }
}