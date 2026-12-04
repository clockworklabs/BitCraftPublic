using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class EmoteTooltip : RishElement<EmoteTooltipProps, EmoteTooltipState>, IPropsListener<EmoteTooltipProps>
    {
        void IPropsListener<EmoteTooltipProps>.PropsDidChange(EmoteTooltipProps? prev)
        {
            if (prev.HasValue && prev.Value.id == Props.id) return;

            SetupStaticData(SpacetimeService.conn.Db.EmoteDesc.Id.Find(Props.id));
        }
        void IPropsListener<EmoteTooltipProps>.PropsWillChange() { }

        protected override Element Render()
        {
            return EntityTooltip.Create(
                anchor: Props.anchor,
                content: Props.content,
                tooltip: Props.id > 0
                    ? VStack.Create(
                        gap: 3,
                        children: new Children
                        {
                            H4.Create(className: "text-center", text: State.name),
                            VStack.Create(
                                gap: 2,
                                children: new Children
                                {
                                    State.shortcut.IsEmpty
                                        ? Element.Null
                                        : P.Create(
                                            className: "text-center",
                                            text: State.shortcut,
                                            enableRichText: true,
                                            parseEscapeSequences: true),
                                })
                        })
                    : Element.Null);
        }

        private void SetupStaticData(EmoteDesc desc)
        {
            if (desc == null)
            {
                ResetState();
                return;
            }

            SetName(desc.Name);
            SetShortcut(desc.CommandLine);

            var unlock = SpacetimeService.conn.Db.AbilityUnlockDesc.AbilityTypeEnum.Filter((int)AbilityTypeEnum.Emote).FirstOrDefault(unlock => unlock.AbilityData is AbilityType.Emote ability && ability.Emote_ == desc.Id);
        }
    }

    [RishValueType]
    public struct EmoteTooltipProps
    {
        public int id;
        public Element content;

        public TooltipAnchor? anchor;
    }

    [RishValueType]
    public struct EmoteTooltipState
    {
        public RishString name;
        public RishString shortcut;
    }
}