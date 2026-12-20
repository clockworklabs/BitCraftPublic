using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class AbilitiesModal
    {
        public partial class AbilityItem : RishElement<AbilityItemProps, AbilityItemState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                Setup();
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => LocalizedSearch.Matches(State.name, Props.searchString)
                ? SimpleContextual.Create(
                    entries: new ContextualEntry
                    {
                        label = "Add",
                        action = Sappy.Add
                    },
                    content: Draggable<AbilityDesc>.Create(
                        info: Props.desc,
                        draggedElement: GameAction.Create(
                            visualState: GameAction.VisualState.Display,
                            desc: Props.desc,
                            interactable: false),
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
                                    GameAction.Create(
                                        visualState: GameAction.VisualState.Display,
                                        desc: Props.desc,
                                        interactable: true),
                                    H6.Create(text: State.name)
                                }))))
                : Element.Null;

            [SapTarget]
            private void Add() => RequestManager.Shared.AddAbilityToEmptySlot(Props.desc);

            private void Setup() => SetName(Props.desc.type switch
            {
                AbilityTypeEnum.AddToToolbelt => ItemDesc.Get(Props.desc.targetId)?.Name,
                AbilityTypeEnum.AutoAttack => "Auto Attack",
                AbilityTypeEnum.CombatAction => CombatActionDesc.Get(Props.desc.targetId)?.Name,
                AbilityTypeEnum.Eat => ItemDesc.Get(Props.desc.targetId)?.Name,
                AbilityTypeEnum.PlaceablePlace => $"Place {{0}}|~{ItemDesc.Get(Props.desc.targetId)?.Name}",
                AbilityTypeEnum.Equip => ItemDesc.Get(Props.desc.targetId)?.Name,
                AbilityTypeEnum.DeployableDeploy => $"Toggle {{0}}|~{DeployableDesc.GetFromCollectible(Props.desc.targetId)?.Name}", // now using toggle
                AbilityTypeEnum.Prospecting => SpacetimeService.conn.Db.ProspectingDesc.Id.Find(Props.desc.targetId).Name,
                AbilityTypeEnum.DeployableToggle => $"Toggle {{0}}|~{DeployableDesc.GetFromCollectible(Props.desc.targetId)?.Name}",
                AbilityTypeEnum.EquipPreset => $"Activate Equipment Preset {{0}}|~{Props.desc.targetId + 1}",
                AbilityTypeEnum.Emote => EmoteDesc.Get(Props.desc.targetId)?.Name,
                _ => "Unknown ability"
            });
        }

        [RishValueType]
        public struct AbilityItemProps
        {
            public AbilityDesc desc;
            public RishString searchString;
        }

        [RishValueType]
        public struct AbilityItemState
        {
            public RishString name;
        }
    }
}