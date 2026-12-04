using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class DroppedInventoryLabels : RishElement<DroppedInventoryLabelsProps>, IMountingListener
    {
        private HashSet<ulong> DroppedInventorys { get; } = new();

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.DroppedInventoryState.OnInsert += Sappy.DroppedInventory_OnInsert;
            SpacetimeService.conn.Db.DroppedInventoryState.OnUpdate += Sappy.DroppedInventory_OnUpdate;
            SpacetimeService.conn.Db.DroppedInventoryState.OnDelete += Sappy.DroppedInventory_OnDelete;

            Setup();
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.DroppedInventoryState.OnInsert -= Sappy.DroppedInventory_OnInsert;
            SpacetimeService.conn.Db.DroppedInventoryState.OnUpdate -= Sappy.DroppedInventory_OnUpdate;
            SpacetimeService.conn.Db.DroppedInventoryState.OnDelete -= Sappy.DroppedInventory_OnDelete;

            DroppedInventorys.Clear();
        }

        protected override Element Render()
        {
            var children = new Children();
            foreach (var entityId in DroppedInventorys)
            {
                children.Add(Label.Create(
                    key: entityId,
                    entityId: entityId,
                    show: Props.showTooltips));
            }

            return Div.Create(className: "absolute-fill", children: children);
        }

        private void Setup()
        {
            foreach (var state in SpacetimeService.conn.Db.DroppedInventoryState.Iter())
            {
                if (state.OwnerEntityId == 0 || state.OwnerEntityId == Player.LocalEntityId)
                {
                    Add(state.EntityId);
                }
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, DroppedInventoryState>.RowEventHandler))]
        private void DroppedInventory_OnInsert(EventContext context, DroppedInventoryState row)
        {
            if (row.OwnerEntityId == 0 || row.OwnerEntityId == Player.LocalEntityId)
            {
                Add(row.EntityId);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, DroppedInventoryState>.UpdateEventHandler))]
        private void DroppedInventory_OnUpdate(EventContext context, DroppedInventoryState oldRow, DroppedInventoryState newRow)
        {
            if (oldRow.OwnerEntityId != 0 && newRow.OwnerEntityId == 0)
            {
                Add(newRow.EntityId);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, DroppedInventoryState>.RowEventHandler))]
        private void DroppedInventory_OnDelete(EventContext context, DroppedInventoryState row) => Remove(row.EntityId);

        private void Add(ulong entityId)
        {
            if (DroppedInventorys.Add(entityId))
            {
                Dirty();
            }
        }

        private void Remove(ulong entityId)
        {
            if (DroppedInventorys.Remove(entityId))
            {
                Dirty();
            }
        }
    }

    [RishValueType]
    public struct DroppedInventoryLabelsProps
    {
        public bool showTooltips;
    }
}