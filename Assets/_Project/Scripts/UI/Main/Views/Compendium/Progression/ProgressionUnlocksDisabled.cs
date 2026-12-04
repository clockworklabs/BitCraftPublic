using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        public partial class ProgressionUnlocksDisabled : RishElement<ProgressionUnlocksDisabledProps>
        {
            protected override Element Render()
            {
                var className = new ClassName
                {
                    "position-absolute",
                    "left-0",
                    "right-0",
                    "bottom-0",
                    "overflow-hidden",
                    "pointer-none"
                };

                var disabledPattern = DisabledHash.Create(
                    className: new ClassName
                    {
                        "position-absolute",
                        "left-0",
                        "right-0",
                        "bottom-0"
                    },
                    style: new Style
                    {
                        height = Props.totalHeight,
                        minHeight = Props.totalHeight,
                        maxHeight = Props.totalHeight,
                    });

                var height = Props.totalHeight - Props.unlockedHeight;
                var offset = Props.offset + Props.unlockedHeight;

                if (Props.animate)
                {
                    return MotionDiv.Create(
                        className: className,
                        initial: new Initial
                        {
                            height = false,
                            minHeight = false,
                            maxHeight = false,
                            top = false,
                        },
                        animate: new Target
                        {
                            height = height,
                            minHeight = height,
                            maxHeight = height,
                            top = offset,
                        },
                        children: disabledPattern);
                }

                return Div.Create(
                    className: className,
                    style: new Style
                    {
                        height = height,
                        minHeight = height,
                        maxHeight = height,
                        top = offset,
                    },
                    children: disabledPattern);
            }
        }

        [RishValueType]
        public struct ProgressionUnlocksDisabledProps
        {
            public float offset;
            public float unlockedHeight;
            public float totalHeight;
            public bool animate;
        }
    }
}