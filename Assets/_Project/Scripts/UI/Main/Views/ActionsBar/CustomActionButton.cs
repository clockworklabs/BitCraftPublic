using System;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class ActionBar
    {
        public partial class CustomActionButton : RishElement<CustomActionButtonProps>
        {
            protected override Element Render() => AbstractButton.Create(
                action: SappyProps.Action,
                normal: CreateContent(GameAction.VisualState.Normal),
                hovered: CreateContent(GameAction.VisualState.Hovered),
                pressed: CreateContent(GameAction.VisualState.Pressed),
                disabled: CreateContent(GameAction.VisualState.Disabled));

            [RequiresManagedContext]
            private Element CreateContent(GameAction.VisualState visualState) => GameAction.Create(
                visualState: visualState,
                interactable: true,
                desc: Props.desc,
                cooldown: Props.cooldown);
        }

        [RishValueType]
        public struct CustomActionButtonProps
        {
            public AbilityDesc desc;
            public float cooldown;
            public Action action;
        }
    }
}