using BitCraft.Spacetime;
using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class GameAction
    {
        public partial class EmoteAction : RishElement<EmoteActionProps, EmoteActionState>, IPropsListener<EmoteActionProps>
        {
            void IPropsListener<EmoteActionProps>.PropsDidChange(EmoteActionProps? prev)
            {
                if (prev.HasValue && prev.Value.id == Props.id) return;

                Setup();
            }
            void IPropsListener<EmoteActionProps>.PropsWillChange() { }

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
                    ? EmoteTooltip.Create(id: Props.id, content: content)
                    : content;
            }

            private void Setup()
            {
                var emoteDesc = SpacetimeService.conn.Db.EmoteDesc.Id.Find(Props.id);
                if (emoteDesc != null)
                {
                    if (CollectibleDesc.TryGet(emoteDesc.EnabledByCollectibleId, out var collectible))
                    {
                        SetSpriteAddress(collectible.IconAssetName);
                    }
                }
            }
        }

        [RishValueType]
        public struct EmoteActionProps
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
        public struct EmoteActionState
        {
            public RishString spriteAddress;
        }
    }
}