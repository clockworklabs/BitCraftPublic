using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ActionBar
    {
        public partial class PageButtonContent : RishElement<PageButtonContentProps>
        {
            protected override Element Render() => Image.Create(
                className: new ClassName
                {
                    "action-bar-page-btn",
                    "justify-content-center",
                    "align-items-center",
                    Props.status == PageButton.InteractionStatus.Disabled ? "text-white--40" : "text-white",
                    Props.status switch
                    {
                        PageButton.InteractionStatus.Normal or PageButton.InteractionStatus.Disabled => "tint-wine--30",
                        PageButton.InteractionStatus.Hovered => "tint-wine--50",
                        PageButton.InteractionStatus.Pressed => "tint-wine--80"
                    },
                    Props.direction == PageButton.Direction.Down
                        ? "mirror-y"
                        : null,
                    "pointer-detection"
                },
                spriteAddress: "UI/action-bar-page-container",
                children: Icon.Create(
                    size: 3,
                    symbol: BasicIcons.ArrowUp));
        }

        [RishValueType]
        public struct PageButtonContentProps
        {
            public PageButton.InteractionStatus status;
            public PageButton.Direction direction;
        }
    }
}