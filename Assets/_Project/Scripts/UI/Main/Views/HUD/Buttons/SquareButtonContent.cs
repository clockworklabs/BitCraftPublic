using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        public partial class SquareButtonContent : RishElement<SquareButtonContentProps>
        {
            protected override Element Render() => Image.Create(
                spriteAddress: "UI/hud-button-square-fill",
                className: new ClassName
                {
                    "square-button",
                    "mx-1",
                    "justify-content-center",
                    "align-items-center",
                    "text-white",
                    "text-drop-shadow",
                    "tint-wine--30",
                    "pointer-detection"
                },
                children:
                new Children
                {
                    Icon.Create(
                        className: Props.visualState switch
                        {
                            SquareButton.VisualState.Normal => "alpha-100",
                            SquareButton.VisualState.Hovered => "alpha-100",
                            SquareButton.VisualState.Pressed => "alpha-100",
                            SquareButton.VisualState.Disabled => "alpha-30"
                        },
                        size: 4,
                        symbol: Props.icon),
                    Square.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "m-h1",
                            Props.visualState switch
                            {
                                SquareButton.VisualState.Normal => "tint-white--20",
                                SquareButton.VisualState.Hovered => "tint-white--50",
                                SquareButton.VisualState.Pressed => "tint-white--100",
                                SquareButton.VisualState.Disabled => "tint-white--20"
                            }
                        },
                        radius: 2,
                        outline: true),
                    Props.pipCounter > 0
                        ? Pip.Create(
                            className: new ClassName
                            {
                                "position-absolute",
                                "top-0",
                                "right-0",
                                "mt-n2",
                                "mr-n2"
                            },
                            counter: Props.pipCounter)
                        : Element.Null
                });
        }

        [RishValueType]
        public struct SquareButtonContentProps
        {
            public SquareButton.VisualState visualState;
            public RishString icon;
            public int pipCounter;
        }
    }
}