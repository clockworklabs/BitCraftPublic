using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab TypographyTab => new Tab { title = "Typography", modalContent = TypographyPlayground.Create() };

        public partial class TypographyPlayground : RishElement
        {
            protected override Element Render() => VStack.Create(
                gap: 4,
                children: new Children {
                    H1.Create(text: "h1. Heading"),
                    H1.Create(className: new ClassName { "themed", "text-white" }, text: "h1. Heading", outlineClassName: new ClassName { "themed", "text-azure" }, showOutline: true),
                    H2.Create(text: "h2. Heading"),
                    H2.Create(className: new ClassName { "themed", "text-white" }, text: "h2. Heading", outlineClassName: new ClassName { "themed", "text-azure" }, showOutline: true),
                    H3.Create(text: "h3. Heading"),
                    H3.Create(className: new ClassName { "themed", "text-white" }, text: "h3. Heading", outlineClassName: new ClassName { "themed", "text-azure" }, showOutline: true),
                    H4.Create(text: "h4. Heading"),
                    H4.Create(className: new ClassName { "themed", "text-white" }, text: "h4. Heading", outlineClassName: new ClassName { "themed", "text-azure" }, showOutline: true),
                    H5.Create(text: "h5. Heading"),
                    H5.Create(className: new ClassName { "themed", "text-white" }, text: "h5. Heading", outlineClassName: new ClassName { "themed", "text-azure" }, showOutline: true),
                    H6.Create(text: "h6. Heading"),
                    H6.Create(className: new ClassName { "themed", "text-white" }, text: "h6. Heading", outlineClassName: new ClassName { "themed", "text-azure" }, showOutline: true),
                    P.Create(text: "p. Paragraph"),
                    P.Create(className: new ClassName { "themed", "text-white" }, text: "p. Paragraph", outlineClassName: new ClassName { "themed", "text-azure" }, showOutline: true)
                });
        }
    }
}