using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class ActionBar
    {
        public partial class ProspectActionButton : RishElement<ProspectActionButtonProps, ProspectActionButtonState>, IMountingListener, IPropsListener<ProspectActionButtonProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryState_OnUpdate;
            }

            void IPropsListener<ProspectActionButtonProps>.PropsDidChange(ProspectActionButtonProps? prev)
            {
                if (prev.HasValue && prev.Value.desc.targetId == Props.desc.targetId) return;

                Setup(InventoryState.GetByOwner(Player.LocalEntityId, Player.MainInventoryIndex));
            }
            void IPropsListener<ProspectActionButtonProps>.PropsWillChange() { }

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

            private void Setup(InventoryState state)
            {
                int? count = null;
                var prospectingDesc = SpacetimeService.conn.Db.ProspectingDesc.Id.Find(Props.desc.targetId);
                if (prospectingDesc != null)
                {
                    if (prospectingDesc.ConsumedItemsByAbilityTrigger != null && prospectingDesc.ConsumedItemsByAbilityTrigger.Count > 0)
                    {
                        count = 0;
                        var clonedInventory = Player.Local.Inventory.Clone();
                        while (true)
                        {
                            if (!clonedInventory.Remove(prospectingDesc.ConsumedItemsByAbilityTrigger))
                            {
                                break;
                            }
                            count++;
                        }
                    }
                }
                SetCount(count);
            }
        }

        [RishValueType]
        public struct ProspectActionButtonProps
        {
            public AbilityDesc desc;
            public float cooldown;
            public Action action;
        }

        [RishValueType]
        public struct ProspectActionButtonState
        {
            public int? count;
        }
    }
}