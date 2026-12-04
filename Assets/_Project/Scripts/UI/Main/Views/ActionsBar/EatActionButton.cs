using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class ActionBar
    {
        public partial class EatActionButton : RishElement<EatActionButtonProps, EatActionButtonState>, IMountingListener, IPropsListener<EatActionButtonProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryState_OnUpdate;
            }

            void IPropsListener<EatActionButtonProps>.PropsDidChange(EatActionButtonProps? prev)
            {
                if (prev.HasValue && prev.Value.desc.targetId == Props.desc.targetId) return;

                Setup(InventoryState.GetByOwner(Player.LocalEntityId, Player.MainInventoryIndex));
            }
            void IPropsListener<EatActionButtonProps>.PropsWillChange() { }

            protected override Element Render() => AbstractButton.Create(
                action: SappyProps.Action,
                isDisabled: Props.cooldown > 0 || State.count <= 0,
                normal: CreateContent(GameAction.VisualState.Normal),
                hovered: CreateContent(GameAction.VisualState.Hovered),
                pressed: CreateContent(GameAction.VisualState.Pressed),
                disabled: CreateContent(GameAction.VisualState.Disabled));

            [RequiresManagedContext]
            private Element CreateContent(GameAction.VisualState visualState) => GameAction.Create(
                visualState: visualState,
                interactable: true,
                desc: Props.desc,
                cooldown: Props.cooldown,
                count: State.count);

            private void InventoryState_OnUpdate(EventContext context, InventoryState oldRow, InventoryState newRow)
            {
                if (newRow.OwnerEntityId != Player.LocalEntityId || newRow.InventoryIndex != Player.MainInventoryIndex) return;

                Setup(newRow);
            }

            private void Setup(InventoryState state) => SetCount(state?.QuantityOfItem(Props.desc.targetId) ?? 0);
        }

        [RishValueType]
        public struct EatActionButtonProps
        {
            public AbilityDesc desc;
            public float cooldown;
            public Action action;
        }

        [RishValueType]
        public struct EatActionButtonState
        {
            public int count;
        }
    }
}