using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class FlexibleRTL : RishElement<FlexibleRTLProps>
    {
        protected override Element Render() => Image.Create(
            attributes: Props.attributes + new ClassName
            {
                "rtl-5",
                Props.vertical ? "rtl-vertical" : null,
                Props.customColor
                    ? string.Empty
                    : Props.context == UIContext.Modal
                        ? new ClassName
                        {
                            "themed",
                            "tint-wine--10",
                            "dm-tint-jasmine--05"
                        }
                        : "tint-white"
            },
            spriteAddress: Props.vertical
                ? "UI/rtl-lines-verysimple-vertical"
                : "UI/rtl-lines-verysimple");
    }

    [RishValueType]
    public struct FlexibleRTLProps
    {
        public UIContext context;

        [Expand]
        public VisualAttributes attributes;

        public bool customColor;
        public bool vertical;
    }
}