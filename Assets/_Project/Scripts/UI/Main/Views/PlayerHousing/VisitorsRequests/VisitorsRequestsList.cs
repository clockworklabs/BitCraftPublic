using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class VisitorRequestsList : RishElement<NoProps, VisitorRequestsListState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PermissionState.OnInsert += PermissionState_OnInsert;
                SpacetimeService.conn.Db.PermissionState.OnDelete += PermissionState_OnDelete;
                SpacetimeService.conn.Db.PermissionState.OnUpdate += PermissionState_OnUpdate;

                Setup();
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PermissionState.OnInsert -= PermissionState_OnInsert;
                SpacetimeService.conn.Db.PermissionState.OnDelete -= PermissionState_OnDelete;
                SpacetimeService.conn.Db.PermissionState.OnUpdate -= PermissionState_OnUpdate;
            }

            protected override Element Render()
            {
                var children = new Children();
                foreach (var entityId in State.requests)
                {
                    children.Add(VisitorRequestTile.Create(key: entityId, entityId: entityId));
                }

                if (children.Count <= 0)
                {
                    return Empty.Create(className: "flex-grow-1", text: "No pending requests to review.");
                }

                return VScrollView.Create(className: "flex-grow-1", gap: 1, children: children);
            }

            private void PermissionState_OnInsert(EventContext context, PermissionState row)
            {
                if (row.OrdainedEntityId != Player.LocalEntityId || row.Rank != (int)Permission.PendingVisitor) return;

                AddRequest(row.AllowedEntityId);
            }
            private void PermissionState_OnDelete(EventContext context, PermissionState row)
            {
                if (row.OrdainedEntityId != Player.LocalEntityId || row.Rank != (int)Permission.PendingVisitor) return;

                RemoveRequest(row.AllowedEntityId);
            }
            private void PermissionState_OnUpdate(EventContext context, PermissionState oldRow, PermissionState newRow)
            {
                if (newRow.OrdainedEntityId != Player.LocalEntityId || oldRow.Rank == newRow.Rank) return;

                if (oldRow.Rank == (int)Permission.PendingVisitor)
                {
                    RemoveRequest(oldRow.AllowedEntityId);
                }
                if (newRow.Rank == (int)Permission.PendingVisitor)
                {
                    AddRequest(newRow.AllowedEntityId);
                }
            }

            private void Setup()
            {
                using (ManagedContext.New())
                {
                    SetRequests(SpacetimeService.conn.Db.PermissionState.OrdainedEntityId.Filter(Player.LocalEntityId)
                        .Where(state => state.Rank == (int)Permission.PendingVisitor)
                        .Select(state => state.AllowedEntityId).ToArray());
                }
            }

            private void AddRequest(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    var result = new RishList<ulong>();
                    foreach (var other in State.requests)
                    {
                        if (other == entityId) return;
                        result.Add(other);
                    }

                    SetRequests(result);
                }
            }

            private void RemoveRequest(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    var result = new RishList<ulong>();
                    foreach (var other in State.requests)
                    {
                        if (other == entityId) continue;
                        result.Add(other);
                    }

                    if (result.Count >= State.requests.Count) return;

                    SetRequests(result);
                }
            }
        }

        [RishValueType]
        public struct VisitorRequestsListState
        {
            public RishList<ulong> requests;
        }
    }
}