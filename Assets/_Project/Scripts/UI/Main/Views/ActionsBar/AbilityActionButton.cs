using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class ActionBar
    {
        public partial class AbilityActionButton : RishElement<AbilityActionButtonProps, AbilityActionButtonState>, IMountingListener, IPropsListener<AbilityActionButtonProps>
        {
            private AbilityBase ability { get; set; }


            void IMountingListener.ElementDidMount()
            {
            }

            void IMountingListener.ElementWillUnmount()
            {
                if (ability != null)
                {
                    ability.UnregisterEvents();
                    ability.UnregisterUICallbacks();
                    ability = null;
                }
            }

            void IPropsListener<AbilityActionButtonProps>.PropsDidChange(AbilityActionButtonProps? prev)
            {
                if (prev.HasValue && prev.Value.desc.type == Props.desc.type && prev.Value.desc.targetId == Props.desc.targetId) return;

                Setup();
            }

            void IPropsListener<AbilityActionButtonProps>.PropsWillChange() { }

            protected override Element Render() => AbstractButton.Create(
                action: SappyProps.Action,
                isDisabled: Props.cooldown > 0 || !ability.Evaluate(out var _),
                normal: CreateContent(GameAction.VisualState.Normal),
                hovered: CreateContent(GameAction.VisualState.Hovered),
                pressed: CreateContent(GameAction.VisualState.Pressed),
                disabled: CreateContent(GameAction.VisualState.Disabled));

            [RequiresManagedContext]
            private Element CreateContent(GameAction.VisualState visualState) => ability.ActionButtonContent(visualState, false/*?*/, Props.cooldown);

            private void Setup()
            {
                if (ability != null)
                {
                    ability.UnregisterEvents();
                    ability.UnregisterUICallbacks();
                }
                ability = AbilityBase.FromServerType(Props.desc.ToAbilityType());
                ability.RegisterEvents();
                ability.RegisterUICallbacks(() => Dirty());
            }
        }

        [RishValueType]
        public struct AbilityActionButtonProps
        {
            public AbilityDesc desc;
            public float cooldown;
            public Action action;
        }

        [RishValueType]
        public struct AbilityActionButtonState
        {
        }
    }
}