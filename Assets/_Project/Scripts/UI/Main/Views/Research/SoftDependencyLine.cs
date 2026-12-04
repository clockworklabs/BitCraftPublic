using RishUI;
using Roots;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class Research
    {
        public partial class SoftDependencyLine : RishElement<SoftDependencyLineProps>
        {
            protected override Element Render()
            {
                return Div.Create(
                    className: "absolute-fill",
                    children: new Children
                    {
                        MotionDiv.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "mx-nh1"
                            },
                            initial: new Initial { bottom = false },
                            animate: new Target
                            {
                                bottom = Length.Percent(Props.unlocked ? 0 : 100),
                            },
                            children: Image.Create(
                                className: new ClassName
                                {
                                    "dotted-line-stroke",
                                    "absolute-fill",
                                    "themed",
                                    "tint-white",
                                    "dm-tint-wine"
                                },
                                useBackground: true,
                                spriteAddress: "UI/dotted-line-stroke")),
                        MotionDiv.Create(
                            className: "absolute-fill",
                            initial: new Initial { bottom = false },
                            children: Image.Create(
                                className: new ClassName
                                {
                                    "dotted-line-fill",
                                    "absolute-fill",
                                    "themed",
                                    Props.researched
                                        ? new ClassName
                                        {
                                            "tint-azure",
                                            "dm-tint-gold"
                                        }
                                        : Props.accessible
                                            ? new ClassName
                                            {
                                                "tint-sand",
                                                "dm-tint-lavender"
                                            }
                                            : new ClassName
                                            {
                                                "tint-sand--50",
                                                "dm-tint-lavender--50"
                                            }
                                },
                                useBackground: true,
                                spriteAddress: "UI/dotted-line-fill"))
                    });
            }
        }

        [RishValueType]
        public struct SoftDependencyLineProps
        {
            public bool accessible;
            public bool researched;
            public bool unlocked;
        }
    }
}