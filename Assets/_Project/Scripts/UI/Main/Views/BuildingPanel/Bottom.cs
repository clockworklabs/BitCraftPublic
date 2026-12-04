using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class BuildingHUD
    {
        public partial class Bottom : RishElement<BadgesProps>
        {
            protected override Element Render()
            {
                var rotationDisabled = Props.tab is Tabs.Paving or Tabs.Claim or Tabs.PillarShaping;
                var chainDisabled = Props.tab == Tabs.Paving ||
                                    Props.tab == Tabs.PillarShaping ||
                                    Props.buildMode == BuildModeCode.MoveBuilding ||
                                    Props.buildMode == BuildModeCode.Deploy;
                var chaining = !chainDisabled && Props.chaining;

                return MotionDiv.Create(
                    key: 2,
                    className: new ClassName
                    {
                        "position-absolute",
                        "bottom-0",
                        "mb-3",
                        "left-50",
                        "translate-x"
                    },
                    initial: new Initial { opacity = 0 },
                    animate: new Target { opacity = 1 },
                    exit: new Target { opacity = 0 },
                    children: SimpleContainer.Create(
                        className: "p-3",
                        context: UIContext.HUD,
                        content: HStack.Create(
                            className: new ClassName { "align-items-center", "themed", "text-azure" },
                            gap: 3,
                            children: new Children
                            {
                                BadgeLabel.Create(badge: BasicIcons.WASD, label: "Pan Camera", bold: true),
                                BadgeLabel.Create(badge: BasicIcons.LeftClick, label: "Place", bold: true),
                                HStack.Create(gap: 1,
                                    className: new ClassName
                                    {
                                        "align-items-center", rotationDisabled ? "alpha-2" : string.Empty
                                    },
                                    children: new Children
                                    {
                                        KeyBadge.Create(keyCode: KeyCode.Q),
                                        H6.Create(text: "/"),
                                        KeyBadge.Create(keyCode: KeyCode.E),
                                        H6.Create(text: "Rotate")
                                    }),
                                HStack.Create(className: "align-items-center", gap: 1,
                                    children: new Children
                                    {
                                        KeyBadge.Create(keyCode: KeyCode.Escape),
                                        H6.Create(text: GetExitBuildModeText(Props.buildMode))
                                    }),
                                HStack.Create(gap: 1,
                                    className: new ClassName
                                    {
                                        "align-items-center", chainDisabled ? "alpha-2" : string.Empty
                                    },
                                    children: new Children
                                    {
                                        KeyBadge.Create(keyCode: KeyCode.LeftShift),
                                        H6.Create(text: "Chaining"),
                                        chaining ? SmallBadge.Sufficient : SmallBadge.Insufficient
                                    })
                            })));
            }

            private static string GetExitBuildModeText(BuildModeCode buildModeCode) => buildModeCode switch
            {
                BuildModeCode.None => "End Construction",
                BuildModeCode.Construction => "End Construction",
                BuildModeCode.MoveBuilding => "Cancel Move",
                BuildModeCode.Deploy => "Cancel Deploy",
                BuildModeCode.Placing => "Cancel Place"
            };
        }

        [RishValueType]
        public struct BadgesProps
        {
            public Tabs tab;
            public BuildModeCode buildMode;
            public bool chaining;
        }
    }
}