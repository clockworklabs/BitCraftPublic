using BitCraft.Spacetime;
using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class GameAction
    {
        public partial class ProspectAction : RishElement<ProspectActionProps, ProspectActionState>, IPropsListener<ProspectActionProps>
        {
            void IPropsListener<ProspectActionProps>.PropsDidChange(ProspectActionProps? prev)
            {
                if (prev.HasValue && prev.Value.id == Props.id) return;

                Setup();
            }
            void IPropsListener<ProspectActionProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var content = Content.Create(
                    visualState: Props.visualState,
                    actionIcon: SimplifiedIcons.Mining,
                    icon: State.spriteAddress,
                    blockRaycast: Props.interactable,
                    active: Props.active,
                    count: Props.count,
                    cooldown: Props.cooldown,
                    globalCooldown: Props.globalCooldown);

                return Props.interactable
                    ? ProspectingTooltip.Create(id: Props.id, content: content)
                    : content;
            }

            private void Setup()
            {
                SetSpriteAddress(SpacetimeService.conn.Db.ProspectingDesc.Id.Find(Props.id)?.IconAssetPath);
            }
        }

        [RishValueType]
        public struct ProspectActionProps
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
        public struct ProspectActionState
        {
            public RishString spriteAddress;
        }
    }
}