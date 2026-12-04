using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        public partial class DiamondButtonContent : RishElement<DiamondButtonContentProps>
        {
            protected override Element Render() => Image.Create(
                spriteAddress: "UI/hud-button-pattern",
                className: new ClassName
                {
                    "diamond-button",
                    "justify-content-center",
                    "align-items-center",
                    "text-white",
                    "text-drop-shadow",
                    Props.visualState switch
                    {
                        DiamondButton.VisualState.Normal => "tint-white--2",
                        DiamondButton.VisualState.Hovered => "tint-white--4",
                        DiamondButton.VisualState.Pressed => "tint-white--4",
                        DiamondButton.VisualState.Disabled => "tint-white--0"
                    },
                    "pointer-detection"
                },
                children:
                new Children
                {
                    Icon.Create(
                        className: Props.visualState switch
                        {
                            DiamondButton.VisualState.Normal => "alpha-8",
                            DiamondButton.VisualState.Hovered => "alpha-8",
                            DiamondButton.VisualState.Pressed => "alpha-100",
                            DiamondButton.VisualState.Disabled => "alpha-5"
                        },
                        size: 5,
                        symbol: Props.icon),
                    Props.pipCounter > 0
                        ? Pip.Create(
                            className: new ClassName { "position-absolute", "top-0", "right-0" },
                            counter: Props.pipCounter)
                        : Element.Null
                });
        }

        [RishValueType]
        public struct DiamondButtonContentProps
        {
            public DiamondButton.VisualState visualState;
            public RishString icon;
            public int pipCounter;
        }
    }
}