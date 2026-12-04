using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class Research
    {
        public partial class AvailableSupplies : RishElement<AvailableSuppliesProps>
        {
            protected override Element Render() => SimpleTooltip.Create(
                text: "Supplies - Security Threshold = Available Supplies",
                content: Square.Create(
                    className: new ClassName
                    {
                        "research-inspection",
                        "mr-4",
                        "align-self-start",
                        "themed",
                        "tint-paper"
                    },
                    radius: 3,
                    children: new Children
                    {
                        ComplexContainer.Create(
                            borderDetails: 3,
                            content: VStack.Create(
                                className: new ClassName
                                {
                                    "p-5",
                                    "align-items-center"
                                },
                                gap: 3,
                                children: new Children
                                {
                                    H5.Create(text:"Available Supplies"),
                                    HStack.Create(
                                        className: "text-gold",
                                        gap: 3,
                                        children: new Children
                                        {
                                            Icon.Create(size: 4, symbol: BasicIcons.Supplies),
                                            H3.Create(text: $"{Props.value}"),
                                        })
                                }))
                    }));
        }

        [RishValueType]
        public struct AvailableSuppliesProps
        {
            public int value;
        }
    }
}