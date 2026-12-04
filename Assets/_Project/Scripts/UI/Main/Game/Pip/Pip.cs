using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class Pip : RishElement<PipProps>
    {
        protected override Element Render() => Square.Create(
            radius: 2,
            className: Props.attributes.className + new ClassName
            {
                "pip",
                "tint-red"
            },
            style: Props.attributes.style,
            children: H6.Create(
                className: new ClassName
                {
                    "text-center",
                    "text-white"
                },
                text: $"{Props.counter}"));
    }

    [RishValueType]
    public struct PipProps
    {
        [Expand]
        public VisualAttributes attributes;

        public int counter;
    }
}