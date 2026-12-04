using BitCraft.Spacetime;
using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class GameAction
    {
        public partial class DeployableToggleAction : RishElement<DeployableToggleActionProps, DeployableToggleActionState>, IPropsListener<DeployableToggleActionProps>
        {
            void IPropsListener<DeployableToggleActionProps>.PropsDidChange(DeployableToggleActionProps? prev)
            {
                if (prev.HasValue && prev.Value.id == Props.id) return;

                Setup();
            }
            void IPropsListener<DeployableToggleActionProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var content = Content.Create(
                    visualState: Props.visualState,
                    actionIcon: BasicIcons.Equip,
                    spriteAddress: State.spriteAddress,
                    blockRaycast: Props.interactable,
                    active: Props.active,
                    count: Props.count,
                    cooldown: Props.cooldown,
                    globalCooldown: Props.globalCooldown);

                return Props.interactable
                    ? CollectibleTooltip.Create(id: Props.id, content: content)
                    : content;
            }

            private void Setup()
            {
                SetSpriteAddress(CollectibleDesc.Get(Props.id)?.IconAssetName);
            }
        }

        [RishValueType]
        public struct DeployableToggleActionProps
        {
            public VisualState visualState;
            public int id;
            public bool interactable;
            public bool active;
            public int? count;
            public float cooldown;
            public float globalCooldown;
        }

        [RishValueType]
        public struct DeployableToggleActionState
        {
            public RishString spriteAddress;
        }
    }
}