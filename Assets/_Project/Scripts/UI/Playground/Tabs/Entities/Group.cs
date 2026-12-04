using RishUI;


namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        public partial class EntitiesPlayground
        {
            private partial class Group : RishElement<GroupProps>
            {
                protected override Element Render() => VStack.Create(
                    gap: 3,
                    className: "flex-grow-0",
                    children: new Children
                    {
                        H2.Create(text: Props.title),
                        HScrollView.Create(
                            gap: 5,
                            className: "align-items-stretch",
                            style: new Style { height = Props.height },
                            children: Props.elements)
                    });
            }

            [RishValueType]
            public struct GroupProps
            {
                public RishString title;
                public float height;
                public Children elements;
            }
        }
    }
}