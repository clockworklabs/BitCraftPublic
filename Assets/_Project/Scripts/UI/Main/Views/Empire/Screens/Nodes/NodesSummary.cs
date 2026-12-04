using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class NodesSummary : RishElement<NodesSummaryProps>
        {
            protected override Element Render() => SimpleContainer.Create(
                className: new ClassName
                {
                    Props.containerClassName,
                    "p-4"
                },
                content: VStack.Create(
                    className: "flex-grow-1",
                    gap: 4,
                    children: new Children
                    {
                        HStack.Create(
                            className: "align-items-center",
                            gap: 3,
                            children: new Children
                            {
                                Icon.Create(
                                    size: 3,
                                    symbol: Props.icon),
                                H4.Create(text: Props.title),
                                P.Create(text: Props.subtitle)
                            }),
                        Props.tableContent,
                        Props.footerContent,
                    })
            );
        }

        [RishValueType]
        public struct NodesSummaryProps
        {
            public ClassName containerClassName;
            public RishString icon;
            public RishString title;
            public RishString subtitle;
            public Element tableContent;
            public Element footerContent;
        }
    }
}