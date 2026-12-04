using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class Alerts : RishElement, IMountingListener
    {
        private HashSet<ulong> Set { get; } = new();

        private List<ulong> List { get; } = new();

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.AlertState.OnInsert += AlertState_OnInsert;
            SpacetimeService.conn.Db.AlertState.OnDelete += AlertState_OnDelete;

            Setup();
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.AlertState.OnInsert -= AlertState_OnInsert;
            SpacetimeService.conn.Db.AlertState.OnDelete -= AlertState_OnDelete;
        }

        protected override Element Render()
        {
            if (List.Count <= 0)
            {
                return Element.Null;
            }

            var children = new Children();
            foreach (var alertId in List)
            {
                children.Add(AlertModal.Create(
                    key: alertId,
                    entityId: alertId,
                    dismissAction: Sappy.Remove,
                    dismissForeverAction: Sappy.Dismiss));
            }

            return Div.Create(
                name: "alerts",
                className: "absolute-fill",
                children: children);
        }

        private void AlertState_OnInsert(EventContext ctx, AlertState row) => Add(row.EntityId);

        private void AlertState_OnDelete(EventContext ctx, AlertState row) => Remove(row.EntityId);

        private void Setup()
        {
            Set.Clear();
            List.Clear();

            foreach (var alert in AlertState.Enumerator)
            {
                Add(alert.EntityId);
            }
        }

        private void Add(ulong entityId)
        {
            if (!Set.Add(entityId))
            {
                return;
            }

            List.Add(entityId);

            Dirty();
        }

        [SapTarget]
        private void Remove(ulong entityId)
        {
            if (!Set.Remove(entityId))
            {
                return;
            }

            List.Remove(entityId);

            Dirty();
        }

        [SapTarget]
        private void Dismiss(ulong entityId)
        {
            RequestManager.Shared.PlayerDismissAlert(entityId);
            Remove(entityId);
        }
    }
}