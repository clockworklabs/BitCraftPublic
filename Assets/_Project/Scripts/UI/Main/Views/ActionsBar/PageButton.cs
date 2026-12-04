using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ActionBar
    {
        public partial class PageButton : RishElement<PageButtonProps>
        {
            public enum InteractionStatus { Normal, Hovered, Pressed, Disabled }
            public enum Direction { Up, Down }

            protected override Element Render() => AbstractButton.Create(
                action: SappyProps.Action,
                isDisabled: Props.disabled,
                normal: PageButtonContent.Create(direction: Props.direction, status: InteractionStatus.Normal),
                hovered: PageButtonContent.Create(direction: Props.direction, status: InteractionStatus.Hovered),
                pressed: PageButtonContent.Create(direction: Props.direction, status: InteractionStatus.Pressed),
                disabled: PageButtonContent.Create(direction: Props.direction, status: InteractionStatus.Disabled));
        }

        [RishValueType]
        public struct PageButtonProps
        {
            public PageButton.Direction direction;
            public bool disabled;
            public Action action;
        }
    }
}