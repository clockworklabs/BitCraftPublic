using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class AbilitiesModal
    {
        public partial class Group : RishElement<GroupProps>
        {
            protected override Element Render() => VStack.Create(
                className: "abilities-group",
                gap: 3,
                children: new Children
                {
                    HStack.Create(
                        children: new Children
                        {
                            FlexibleRTL.Create(className: "flex-grow-1"),
                            H5.Create(
                                className: new ClassName
                                {
                                    "themed",
                                    "text-gold"
                                },
                                text: Props.title),
                            FlexibleRTL.Create(className: "flex-grow-1")
                        }),
                    Props.children.Count > 0
                        ? Grid.Create(alignment: Grid.Alignment.Left, gap: 2, children: Props.children)
                        : Empty.Create(className: "flex-grow-1", text: "You have no abilities in this group")
                });
        }

        [RishValueType]
        public struct GroupProps
        {
            public RishString title;
            public Children children;
        }
    }
}