using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceModal
    {
        public partial class InspectionNumbers : RishElement<InspectionNumbersProps>
        {
            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "flex-grow-1",
                    "text-center",
                    "themed",
                    "text-sand"
                },
                gap: 3,
                children: new Children
                {
                    H5.Create(text: Props.title),
                    Square.Create(
                        className: new ClassName
                        {
                            "marketplace-inspection-numbers",
                            "align-items-center",
                            "justify-content-center",
                            "themed",
                            "tint-sand--20",
                            "text-azure"
                        },
                        radius: 2,
                        children: HexcoinLabel.Create(value: Props.value))
                });
        }

        [RishValueType]
        public struct InspectionNumbersProps
        {
            public RishString title;
            public int value;
        }
    }
}