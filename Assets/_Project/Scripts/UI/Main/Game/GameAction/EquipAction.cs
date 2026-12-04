using BitCraft.Spacetime;
using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class GameAction
    {
        public partial class EquipAction : RishElement<EquipActionProps, EquipActionState>, IPropsListener<EquipActionProps>
        {
            void IPropsListener<EquipActionProps>.PropsDidChange(EquipActionProps? prev)
            {
                if (prev.HasValue && prev.Value.id == Props.id) return;

                Setup();
            }
            void IPropsListener<EquipActionProps>.PropsWillChange() { }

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
                    ? ItemTooltip.Create(id: Props.id, hideOpenInCompendium: true, content: content)
                    : content;
            }

            private void Setup()
            {
                SetSpriteAddress(ItemDesc.Get(Props.id)?.IconAssetName);
            }
        }

        [RishValueType]
        public struct EquipActionProps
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
        public struct EquipActionState
        {
            public RishString spriteAddress;
        }
    }
}