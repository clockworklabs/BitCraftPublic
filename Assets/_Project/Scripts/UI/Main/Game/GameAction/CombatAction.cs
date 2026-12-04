using BitCraft.Spacetime;
using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class GameAction
    {
        public partial class CombatAction : RishElement<CombatActionProps, CombatActionState>, IPropsListener<CombatActionProps>
        {
            void IPropsListener<CombatActionProps>.PropsDidChange(CombatActionProps? prev)
            {
                if (prev.HasValue && prev.Value.id == Props.id) return;

                Setup();
            }
            void IPropsListener<CombatActionProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var content = Content.Create(
                    visualState: Props.visualState,
                    spriteAddress: State.spriteAddress,
                    blockRaycast: Props.interactable,
                    active: Props.active,
                    ongoing: Props.ongoing,
                    error: Props.error,
                    cooldown: Props.cooldown,
                    globalCooldown: Props.globalCooldown);

                if (Props.interactable)
                {
                    return CombatTooltip.Create(id: Props.id, showFinalValues: Props.visualState != VisualState.Display, content: content);
                }

                return content;
            }

            private void Setup()
            {
                var combatActionDesc = CombatActionDesc.Get(Props.id);
                SetSpriteAddress(combatActionDesc.IconAssetName);
            }
        }

        [RishValueType]
        public struct CombatActionProps
        {
            public VisualState visualState;
            public int id;
            public bool interactable;
            public bool active;
            public bool ongoing;
            public ErrorType error;
            public float cooldown;
            public float globalCooldown;
        }

        [RishValueType]
        public struct CombatActionState
        {
            public RishString spriteAddress;
        }
    }
}