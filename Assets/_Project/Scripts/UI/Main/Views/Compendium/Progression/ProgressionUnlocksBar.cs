using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        public partial class ProgressionUnlocksBar : RishElement<ProgressionUnlocksBarProps>
        {
            protected override Element Render()
            {
                var className = new ClassName
                {
                    "position-absolute",
                    "compendium-progression-lv-bar",
                    "themed",
                    "bg-azure",
                    "left-0",
                    "pointer-none"
                };

                if (Props.animate)
                {
                    return MotionDiv.Create(
                        className: className,
                        initial: new Initial
                        {
                            height = false,
                            minHeight = false,
                            maxHeight = false,
                            top = false
                        },
                        animate: new Target
                        {
                            height = Props.height,
                            minHeight = Props.height,
                            maxHeight = Props.height,
                            top = Props.offset,
                        });
                }

                return Div.Create(
                    className: className,
                    style: new Style
                    {
                        height = Props.height,
                        minHeight = Props.height,
                        maxHeight = Props.height,
                        top = Props.offset,
                    });
            }
        }

        [RishValueType]
        public struct ProgressionUnlocksBarProps
        {
            public float offset;
            public float height;
            public bool animate;
        }
    }
}