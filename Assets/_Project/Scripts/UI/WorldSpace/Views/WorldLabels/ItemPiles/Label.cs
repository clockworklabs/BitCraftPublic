using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class DroppedInventoryLabels
    {
        public partial class Label : RishElement<LabelProps, LabelState>, IMountingListener, IPropsListener<LabelProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.DroppedInventoryState.OnUpdate += Sappy.DroppedInventoryState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.DroppedInventoryState.OnUpdate -= Sappy.DroppedInventoryState_OnUpdate;
            }

            void IPropsListener<LabelProps>.PropsDidChange(LabelProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                Setup(DroppedInventoryState.Get(Props.entityId));
            }
            void IPropsListener<LabelProps>.PropsWillChange() { }

            protected override Element Render() => WorldLabel.Create(
                entityId: Props.entityId,
                show: Props.show,
                collapsedContent: State.contents.Count > 1
                    ? new WorldLabelContent
                    {
                        spriteAddress = "UI/item-bag",
                        title = $"Item Bag ({{0}})|~{State.totalCount}"
                    }
                    : RishList<WorldLabelContent>.Null,
                content: State.contents,
                yOffset: 4,
                color: WorldLabel.Color.Paper);

            [SapTarget(typeof(RemoteTableHandle<EventContext, DroppedInventoryState>.UpdateEventHandler))]
            private void DroppedInventoryState_OnUpdate(EventContext context, DroppedInventoryState oldRow, DroppedInventoryState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            private void Setup(DroppedInventoryState state)
            {
                using (ManagedContext.New())
                {
                    var totalCount = 0;
                    var contents = new RishList<WorldLabelContent>();

                    if (state != null && InventoryState.TryGet(state.EntityId, out var inventory))
                    {
                        const int maxRows = 5;
                        var extraCount = 0;
                        int count = 0;
                        for (int i = 0, n = inventory.Pockets.Count; i < n; i++)
                        {
                            var stack = inventory.Pockets[i].Contents;
                            if (stack == null || stack.Quantity == 0)
                            {
                                continue;
                            }
                            var quantity = stack.Quantity;
                            totalCount += quantity;
                            if (count++ < maxRows)
                            {
                                string spriteAddress, name;
                                switch (stack.ItemType)
                                {
                                    case ItemType.Item:
                                        var item = ItemDesc.Get(stack.ItemId);
                                        spriteAddress = item.IconAssetName;
                                        name = quantity > 1 ? $"{{0}} ({{1}})|~{item.Name}|~{quantity}" : item.Name;
                                        break;
                                    case ItemType.Cargo:
                                        var cargo = CargoDesc.Get(stack.ItemId);
                                        spriteAddress = cargo.IconAssetName;
                                        name = quantity > 1 ? $"{{0}} ({{1}})|~{cargo.Name}|~{quantity}" : cargo.Name;
                                        break;
                                    default:
                                        throw new ArgumentOutOfRangeException();
                                }

                                contents.Add(new WorldLabelContent
                                {
                                    spriteAddress = spriteAddress,
                                    title = name,
                                    grow = true
                                });
                            }
                            else
                            {
                                extraCount += quantity;
                            }
                        }

                        if (extraCount > 0)
                        {
                            contents.Add(new WorldLabelContent
                            {
                                detail1 = $"And {{0}} more items|~{extraCount}"
                            });
                        }
                    }

                    SetTotalCount(totalCount);
                    SetContents(contents);
                }
            }
        }

        [RishValueType]
        public struct LabelProps
        {
            public ulong entityId;
            public bool show;
        }

        [RishValueType]
        public struct LabelState
        {
            public int totalCount;
            public RishList<WorldLabelContent> contents;
        }
    }
}