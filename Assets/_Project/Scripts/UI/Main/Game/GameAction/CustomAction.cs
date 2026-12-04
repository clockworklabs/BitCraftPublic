using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class GameAction
    {
        public partial class CustomAction : RishElement<CustomActionProps, CustomActionState>, IPropsListener<CustomActionProps>
        {
            void IPropsListener<CustomActionProps>.PropsDidChange(CustomActionProps? prev)
            {
                if (prev.HasValue && prev.Value.id == Props.id) return;

                Setup();
            }
            void IPropsListener<CustomActionProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var content = Content.Create(
                    visualState: Props.visualState,
                    spriteAddress: State.spriteAddress,
                    blockRaycast: Props.interactable,
                    active: Props.active,
                    count: Props.count,
                    cooldown: Props.cooldown,
                    globalCooldown: Props.globalCooldown);

                return Props.interactable
                    ? CustomActionTooltip.Create(id: Props.id, content: content)
                    : content;
            }

            private void Setup()
            {
                var desc = SpacetimeService.conn.Db.AbilityCustomDesc.Id.Find(Props.id);
                if (desc != null)
                {
                    SetSpriteAddress(desc.IconPath);
                }
            }
        }

        [RishValueType]
        public struct CustomActionProps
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
        public struct CustomActionState
        {
            public RishString spriteAddress;
        }
    }
}