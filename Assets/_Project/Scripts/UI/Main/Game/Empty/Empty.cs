using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Empty : RishElement<EmptyProps>
    {
        protected override Element Render() => Div.Create(
            name: Props.attributes.name,
            className: Props.attributes.className,
            style: Props.attributes.style,
            children: Square.Create(
                className: new ClassName
                {
                    "absolute-fill",
                    "themed",
                    "text-azure--50",
                    "tint-wine--05",
                    "dm-tint-wine--30",
                    "justify-content-center",
                    "align-items-center",
                    "text-center"
                },
                radius: 1,
                children: P.Create(text: Props.text, enableRichText: true)));
    }

    [RishValueType]
    public struct EmptyProps
    {
        [Expand]
        public VisualAttributes attributes;

        public RishString text;
    }
}