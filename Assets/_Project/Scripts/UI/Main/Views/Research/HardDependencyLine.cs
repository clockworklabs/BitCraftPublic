using RishUI;
using Roots;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class Research
    {
        public partial class HardDependencyLine : RishElement<HardDependencyLineProps>
        {
            protected override Element Render() => Div.Create(
                className: new ClassName
                {
                    "absolute-fill",
                    "themed",
                    "bg-sand--50",
                    "dm-bg-lavender--50"
                },
                children: new Children
                {
                    MotionDiv.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "mx-nh1",
                            "themed",
                            "bg-white",
                            "dm-bg-wine"
                        },
                        initial: new Initial { bottom = false },
                        animate: new Target
                        {
                            bottom = Length.Percent(100 - Props.unlockedT * 100),
                        }),
                    MotionDiv.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "themed",
                            "bg-sand",
                            "dm-bg-lavender"
                        },
                        initial: new Initial { bottom = false },
                        animate: new Target
                        {
                            bottom = Length.Percent(100 - Props.accessibleT * 100),
                        }),
                    MotionDiv.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            Props.color.IsEmpty
                                ? new ClassName
                                {
                                    "themed",
                                    "bg-azure",
                                    "dm-bg-gold"
                                }
                                : $"bg-{Props.color}"
                        },
                        initial: new Initial { bottom = false },
                        animate: new Target
                        {
                            bottom = Length.Percent(100 - Props.researchedT * 100),
                        })
                });
        }

        [RishValueType]
        public struct HardDependencyLineProps
        {
            public float accessibleT;
            public float researchedT;
            public float unlockedT;
            public RishString color;
        }
    }
}