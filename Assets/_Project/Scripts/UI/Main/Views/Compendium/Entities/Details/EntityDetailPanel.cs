using RishUI;
using RishUI.MemoryManagement;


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

        [RequiresManagedContext]
        private static Element CreateRecipeSection(RishString title, Children children, bool stretchContent = false) =>
            VStack.Create(
                gap: 3,
                children: new Children
                {
                    H6.Create(className: "text-center", text: title),
                    VStack.Create(
                        className: stretchContent ? null : "align-items-center",
                        gap: 2,
                        children: children)
                });

        [RequiresManagedContext]
        private static Element CreateRecipeArrow() => HStack.Create(
            gap: 3,
            children: new Children
            {
                FlexibleRTL.Create(className: "flex-grow-1"),
                Icon.Create(size: 3, symbol: BasicIcons.ArrowDown),
                FlexibleRTL.Create(className: "flex-grow-1")
            });

        [RishValueType]
        public struct EntityDetailPanelProps
        {
            public RishString title;
            public Children children;
        }
    }
}