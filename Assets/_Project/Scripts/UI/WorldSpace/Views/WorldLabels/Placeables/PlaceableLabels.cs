using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class PlaceableLabels : RishElement<PlaceableWorldLabelsProps>, IMountingListener
    {
        private HashSet<ulong> Placeables { get; } = new();

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.PlaceableState.OnInsert += Sappy.PlaceableState_OnInsert;
            SpacetimeService.conn.Db.PlaceableState.OnDelete += Sappy.PlaceableState_OnDelete;
            SpacetimeService.conn.Db.PlaceableState.OnUpdate += Sappy.PlaceableState_OnUpdate;

            Setup();
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.PlaceableState.OnInsert -= Sappy.PlaceableState_OnInsert;
            SpacetimeService.conn.Db.PlaceableState.OnDelete -= Sappy.PlaceableState_OnDelete;
            SpacetimeService.conn.Db.PlaceableState.OnUpdate -= Sappy.PlaceableState_OnUpdate;

            Placeables.Clear();
        }

        protected override Element Render()
        {
            if (!Props.showTooltips)
            {
                return Element.Null;
            }

            var children = new Children();
            foreach (var entityId in Placeables)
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
            foreach (var state in SpacetimeService.conn.Db.PlaceableState.Iter())
            {
                Add(state);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, PlaceableState>.RowEventHandler))]
        private void PlaceableState_OnInsert(EventContext context, PlaceableState row) => Add(row);

        [SapTarget(typeof(RemoteTableHandle<EventContext, PlaceableState>.RowEventHandler))]
        private void PlaceableState_OnDelete(EventContext context, PlaceableState row) => Remove(row.EntityId);

        [SapTarget(typeof(RemoteTableHandle<EventContext, PlaceableState>.UpdateEventHandler))]
        private void PlaceableState_OnUpdate(EventContext context, PlaceableState oldRow, PlaceableState newRow)
        {
            Remove(oldRow.EntityId);
            Add(newRow);
        }

        private void Add(PlaceableState placeable)
        {
            if (!IsVisible(placeable))
            {
                return;
            }

            if (Placeables.Add(placeable.EntityId))
            {
                Dirty();
            }
        }

        private bool IsVisible(PlaceableState placeable)
        {
            var desc = placeable == null ? null : SpacetimeService.conn.Db.PlaceableDesc.Id.Find(placeable.PlaceableId);
            if (desc == null)
            {
                return false;
            }

            return placeable.OwnerEntityId == Player.LocalEntityId || desc.VisibleToOthers;
        }

        private void Remove(ulong entityId)
        {
            if (Placeables.Remove(entityId))
            {
                Dirty();
            }
        }
    }

    [RishValueType]
    public struct PlaceableWorldLabelsProps
    {
        public bool showTooltips;
    }
}