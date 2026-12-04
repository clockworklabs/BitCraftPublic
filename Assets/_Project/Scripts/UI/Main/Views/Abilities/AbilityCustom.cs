using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class AbilitiesModal
    {
        public partial class AbilityCustom : RishElement<AbilityCustomProps, AbilityCustomState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => LocalizedSearch.Matches(State.name, Props.searchString)
                ? SimpleContextual.Create(
                entries: new ContextualEntry { label = "Add", action = Sappy.Add },
                content: Draggable<AbilityDesc>.Create(
                    info: Props.desc,
                    draggedElement: GameAction.Create(visualState: GameAction.VisualState.Display, desc: Props.desc, interactable: false),
                    content: InteractableSimpleContainer.Create(
                        className: new ClassName
                        {
                            "ability-item",
                            "p-3"
                        },
                        action: Sappy.Add,
                        content: HStack.Create(
                            className: "align-items-center",
                            gap: 2,
                            children: new Children
                            {
                                GameAction.Create(visualState: GameAction.VisualState.Display, desc: Props.desc, interactable: true),
                                H6.Create(text: State.name)
                            }))))
                : Element.Null;

            [SapTarget]
            private void Add() => RequestManager.Shared.AddAbilityToEmptySlot(Props.desc);

            private void Setup()
            {
                var desc = SpacetimeService.conn.Db.AbilityCustomDesc.Id.Find(Props.desc.targetId);
                SetName(desc.AbilityName);
            }
        }

        [RishValueType]
        public struct AbilityCustomProps
        {
            public AbilityDesc desc;
            public RishString searchString;
        }

        [RishValueType]
        public struct AbilityCustomState
        {
            public RishString name;
        }
    }
}