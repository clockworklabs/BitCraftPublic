using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class DigSiteModal
    {
        public partial class HeightLabel : RishElement<DigSiteHeightLabelProps>
        {
            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "dig-site-height-label",
                    "themed",
                    "azure--6",
                    Props.isSemiTransparent ? "alpha-8" : string.Empty
                },
                gap: 1,
                children: new Children
                {
                    H6.Create(text: Props.title),
                    P.Create(text: $"{{0}} height|~{Props.height}")
                });
        }

        [RishValueType]
        public struct DigSiteHeightLabelProps
        {
            public RishString title;
            public int height;
            public bool isSemiTransparent;
        }
    }
}