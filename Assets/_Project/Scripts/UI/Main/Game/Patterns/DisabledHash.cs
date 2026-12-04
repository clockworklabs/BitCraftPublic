using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class DisabledHash : RishElement<DisabledHashProps>
    {
        protected override Element Render() => Image.Create(
            name: Props.attributes.name,
            className: Props.attributes.className + new ClassName
            {
                "patterns-disabled-hash",
                "themed",
                "tint-sand--70"
            },
            style: Props.attributes.style,
            useBackground: true,
            spriteAddress: "UI/patterns-disabled-hash",
            children: Props.children);
    }

    [RishValueType]
    public struct DisabledHashProps
    {
        [Expand]
        public VisualAttributes attributes;

        public Children children;
    }
}