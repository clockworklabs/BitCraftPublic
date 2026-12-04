using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CustomSmallTabs
    {
        public partial class Highlight : RishElement<HighlightProps>
        {
            protected override Element Render() => MotionDiv.Create(
                className: "position-absolute",
                initial: new Initial
                {
                    top = false,
                    right = false,
                    bottom = false,
                    left = false,
                    opacity = false
                },
                animate: new Target
                {
                    top = Props.margins.top,
                    right = Props.margins.right,
                    bottom = Props.margins.bottom,
                    left = Props.margins.left,
                    opacity = 1
                },
                children: Image.Create(
                    spriteAddress: "UI/tab-small-button",
                    className: new ClassName
                    {
                        "absolute-fill",
                        Props.context == UIContext.Modal ? new ClassName
                        {
                            "themed",
                            "tint-azure"
                        } : "tint-white"
                    }));
        }

        [RishValueType]
        public struct HighlightProps
        {
            public UIContext context;
            public Margins margins;
        }
    }
}