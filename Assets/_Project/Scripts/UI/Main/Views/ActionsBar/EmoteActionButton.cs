using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class ActionBar
    {
        public partial class EmoteActionButton : RishElement<EmoteActionButtonProps>
        {
            protected override Element Render() => AbstractButton.Create(
                action: SappyProps.Action,
                isDisabled: Props.cooldown > 0,
                normal: CreateContent(GameAction.VisualState.Normal),
                hovered: CreateContent(GameAction.VisualState.Hovered),
                pressed: CreateContent(GameAction.VisualState.Pressed),
                disabled: CreateContent(GameAction.VisualState.Disabled));

            [RequiresManagedContext]
            private Element CreateContent(GameAction.VisualState visualState) => GameAction.Create(
                    visualState: visualState,
                    interactable: true,
                    desc: Props.desc,
                    cooldown: Props.cooldown
                    );
        }

        [RishValueType]
        public struct EmoteActionButtonProps
        {
            public AbilityDesc desc;
            public float cooldown;
            public Action action;
        }
    }
}