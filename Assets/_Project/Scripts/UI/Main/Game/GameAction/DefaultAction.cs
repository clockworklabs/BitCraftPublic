using BitCraft.Spacetime;
using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class GameAction
    {
        public partial class DefaultAction : RishElement<DefaultActionProps>, IPropsListener<DefaultActionProps>
        {
            void IPropsListener<DefaultActionProps>.PropsDidChange(DefaultActionProps? prev)
            {
                if (prev.HasValue && prev.Value.abilityType == Props.abilityType && prev.Value.id == Props.id) return;
                // do we need to do anything>?
            }
            void IPropsListener<DefaultActionProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var content = Content.Create(
                    visualState: Props.visualState,
                    actionIcon: Props.actionIcon,
                    spriteAddress: Props.spriteAddress,
                    icon: Props.iconAddress,
                    blockRaycast: Props.interactable,
                    active: Props.active,
                    count: Props.count,
                    cooldown: Props.cooldown);

                return Props.interactable
                    ? ItemTooltip.Create(id: Props.id, hideOpenInCompendium: true, content: content)
                    : content;
            }
        }

        [RishValueType]
        public struct DefaultActionProps
        {
            public VisualState visualState;
            public AbilityTypeEnum abilityType;
            public int id;
            public bool interactable;
            public bool active;
            public int? count;
            public float cooldown;
            public RishString iconAddress;
            public RishString spriteAddress;
            public RishString actionIcon;
        }
    }
}