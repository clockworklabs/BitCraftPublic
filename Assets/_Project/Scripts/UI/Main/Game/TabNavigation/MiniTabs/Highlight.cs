using Motion;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class MiniTabs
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
                    opacity = 1,
                    transition = new Transition
                    {
                        top = false,
                        right = Spring.Fast,
                        bottom = false,
                        left = Spring.Fast
                    }
                },
                children: Square.Create(
                    className: new ClassName
                    {
                        "absolute-fill",
                        Props.context == UIContext.Modal
                            ? new ClassName
                            {
                                "themed",
                                "tint-azure"
                            }
                            : "tint-white"
                    },
                    radius: 1));
        }

        [RishValueType]
        public struct HighlightProps
        {
            public UIContext context;
            public Margins margins;
        }
    }
}