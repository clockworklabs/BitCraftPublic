using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class EntityDetailPanel : RishElement<EntityDetailPanelProps>
        {
            protected override Element Render()
            {
                return Square.Create(
                    className: new ClassName
                    {
                        "themed",
                        "tint-wine--1",
                        "mb-2"
                    },
                    radius: 2,
                    outline: true,
                    children: new Children
                    {
                        VStack.Create(
                            className: "p-4",
                            gap: 4,
                            children: new Children
                            {
                                H5.Create(
                                    className: "text-center",
                                    text: Props.title),
                                Props.children
                            }
                        )
                    });
            }
        }

        [RishValueType]
        public struct EntityDetailPanelProps
        {
            public RishString title;
            public Children children;
        }
    }
}