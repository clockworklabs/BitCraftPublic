using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public partial class Strikethrough : RishElement<StrikethroughProps>
        {
            protected override Element Render() => Sprite.Create(
                attributes: Props.attributes + new ClassName
                {
                    "hexite-exchange-strikethrough",
                    "position-absolute",
                    "top-50",
                    "translate-y",
                    "w-100"
                },
                address: "UI/fill");
        }

        [RishValueType]
        public struct StrikethroughProps
        {
            [Expand]
            public VisualAttributes attributes;
        }
    }
}