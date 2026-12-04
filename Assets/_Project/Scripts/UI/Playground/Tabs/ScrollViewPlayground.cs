using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab ScrollViewTab => new Tab { title = "Scroll View", modalContent = ScrollViewPlayground.Create(context: UIContext.Modal), hudContent = ScrollViewPlayground.Create(context: UIContext.HUD) };

        public partial class ScrollViewPlayground : RishElement<ScrollViewPlaygroundProps>
        {
            protected override Element Render() => VScrollView.Create(className: "flex-grow-1", context: Props.context, gap: 3, children: new Children
            {
                H1.Create(text: "h1. Header"),
                P.Create(text: LoremIpsum),
                H2.Create(text: "h2. Header"),
                P.Create(text: LoremIpsum),
                H3.Create(text: "h3. Header"),
                P.Create(text: LoremIpsum),
                H4.Create(text: "h4. Header"),
                P.Create(text: LoremIpsum),
                H5.Create(text: "h5. Header"),
                P.Create(text: LoremIpsum),
                H6.Create(text: "h6. Header"),
                P.Create(text: LoremIpsum),
                H1.Create(text: "h1. Header"),
                P.Create(text: LoremIpsum),
                H2.Create(text: "h2. Header"),
                P.Create(text: LoremIpsum),
                H3.Create(text: "h3. Header"),
                P.Create(text: LoremIpsum),
                H4.Create(text: "h4. Header"),
                P.Create(text: LoremIpsum),
                H5.Create(text: "h5. Header"),
                P.Create(text: LoremIpsum),
                H6.Create(text: "h6. Header"),
                P.Create(text: LoremIpsum),
                H1.Create(text: "h1. Header"),
                P.Create(text: LoremIpsum),
                H2.Create(text: "h2. Header"),
                P.Create(text: LoremIpsum),
                H3.Create(text: "h3. Header"),
                P.Create(text: LoremIpsum),
                H4.Create(text: "h4. Header"),
                P.Create(text: LoremIpsum),
                H5.Create(text: "h5. Header"),
                P.Create(text: LoremIpsum),
                H6.Create(text: "h6. Header"),
                P.Create(text: LoremIpsum),
                H1.Create(text: "h1. Header"),
                P.Create(text: LoremIpsum),
                H2.Create(text: "h2. Header"),
                P.Create(text: LoremIpsum),
                H3.Create(text: "h3. Header"),
                P.Create(text: LoremIpsum),
                H4.Create(text: "h4. Header"),
                P.Create(text: LoremIpsum),
                H5.Create(text: "h5. Header"),
                P.Create(text: LoremIpsum),
                H6.Create(text: "h6. Header"),
                P.Create(text: LoremIpsum),
                // H1.Create(text: "h1. Header"),
                // P.Create(text: LoremIpsum),
                // H2.Create(text: "h2. Header"),
                // P.Create(text: LoremIpsum),
                // H3.Create(text: "h3. Header"),
                // P.Create(text: LoremIpsum),
                // H4.Create(text: "h4. Header"),
                // P.Create(text: LoremIpsum),
                // H5.Create(text: "h5. Header"),
                // P.Create(text: LoremIpsum),
                // H6.Create(text: "h6. Header"),
                // P.Create(text: LoremIpsum),
                // H1.Create(text: "h1. Header"),
                // P.Create(text: LoremIpsum),
                // H2.Create(text: "h2. Header"),
                // P.Create(text: LoremIpsum),
                // H3.Create(text: "h3. Header"),
                // P.Create(text: LoremIpsum),
                // H4.Create(text: "h4. Header"),
                // P.Create(text: LoremIpsum),
                // H5.Create(text: "h5. Header"),
                // P.Create(text: LoremIpsum),
                // H6.Create(text: "h6. Header"),
                // P.Create(text: LoremIpsum),
                // H1.Create(text: "h1. Header"),
                // P.Create(text: LoremIpsum),
                // H2.Create(text: "h2. Header"),
                // P.Create(text: LoremIpsum),
                // H3.Create(text: "h3. Header"),
                // P.Create(text: LoremIpsum),
                // H4.Create(text: "h4. Header"),
                // P.Create(text: LoremIpsum),
                // H5.Create(text: "h5. Header"),
                // P.Create(text: LoremIpsum),
                // H6.Create(text: "h6. Header"),
                // P.Create(text: LoremIpsum)
            });
        }

        [RishValueType]
        public struct ScrollViewPlaygroundProps
        {
            public UIContext context;
        }
    }
}