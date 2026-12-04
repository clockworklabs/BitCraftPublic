using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class TravelerLabels : RishElement<TravelerLabelsProps>, IMountingListener
    {
        private HashSet<ulong> Travelers { get; } = new();

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.NpcState.OnInsert += Sappy.NpcState_OnInsert;
            SpacetimeService.conn.Db.NpcState.OnDelete += Sappy.NpcState_OnDelete;

            Setup();
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.NpcState.OnInsert -= Sappy.NpcState_OnInsert;
            SpacetimeService.conn.Db.NpcState.OnDelete -= Sappy.NpcState_OnDelete;

            Travelers.Clear();
        }

        protected override Element Render()
        {
            var children = new Children();
            foreach (var entityId in Travelers)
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
            foreach (var state in SpacetimeService.conn.Db.NpcState.Iter())
            {
                Add(state.EntityId);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, NpcState>.RowEventHandler))]
        private void NpcState_OnInsert(EventContext context, NpcState row) => Add(row.EntityId);
        [SapTarget(typeof(RemoteTableHandle<EventContext, NpcState>.RowEventHandler))]
        private void NpcState_OnDelete(EventContext context, NpcState row) => Remove(row.EntityId);

        private void Add(ulong entityId)
        {
            if (Travelers.Add(entityId))
            {
                Dirty();
            }
        }

        private void Remove(ulong entityId)
        {
            if (Travelers.Remove(entityId))
            {
                Dirty();
            }
        }
    }

    [RishValueType]
    public struct TravelerLabelsProps
    {
        public bool showTooltips;
    }
}