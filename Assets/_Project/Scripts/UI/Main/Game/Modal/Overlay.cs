using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Modal
    {
        // TODO: We should probably refactor how this works
        public partial class Overlay : RishElement<OverlayProps>
        {
            protected override Element Render()
            {
                if (!Props.content.IsValid) return Element.Null;

                return Image.Create(
                    spriteAddress: "UI/modal-overlay-shape",
                    attributes: Props.attributes + new ClassName
                    {
                        "absolute-fill",
                        "tint-wine--8",
                        "justify-content-center",
                        "align-items-center"
                    },
                    children: ComplexContainer.Create(
                        className: "text-azure",
                        style: new Style { minHeight = Props.minHeight },
                        context: UIContext.HUD,
                        borderDetails: Props.border,
                        content: Div.Create(className: $"p-{Props.padding}", children: Props.content)));
            }
        }

        [RishValueType]
        public struct OverlayProps
        {
            [Expand]
            public VisualAttributes attributes;

            public RTLDetails border;
            [DefaultCode("4")]
            public Spacer padding;
            public Element content;
            public int minHeight;
        }
    }
}