using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ActionBar
    {
        public partial class LockButton : RishElement<LockButtonProps>
        {
            public enum InteractionStatus { Normal, Hovered, Pressed }

            protected override Element Render() => AbstractButton.Create(
                action: SappyProps.Action,
                normal: LockButtonContent.Create(locked: Props.locked, status: InteractionStatus.Normal),
                hovered: LockButtonContent.Create(locked: Props.locked, status: InteractionStatus.Hovered),
                pressed: LockButtonContent.Create(locked: Props.locked, status: InteractionStatus.Pressed));
        }

        [RishValueType]
        public struct LockButtonProps
        {
            public bool locked;
            public Action action;
        }
    }
}