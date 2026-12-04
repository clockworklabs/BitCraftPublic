using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        private partial class ProspectingList : RishElement, IMountingListener
        {
            private static readonly List<ulong> ProspectingEntityIds = new();

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ProspectingState.OnInsert += ProspectingState_OnInsert;
                SpacetimeService.conn.Db.ProspectingState.OnDelete += ProspectingState_OnDelete;

                Setup();
                Dirty();
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ProspectingState.OnInsert -= ProspectingState_OnInsert;
                SpacetimeService.conn.Db.ProspectingState.OnDelete -= ProspectingState_OnDelete;
            }

            protected override Element Render()
            {
                var children = new Children();
                foreach (var entityId in ProspectingEntityIds)
                {
                    children.Add(ProspectingItem.Create(key: entityId, entityId: entityId));
                }

                return VStack.Create(gap: 1, children: children);
            }

            private static void Setup()
            {
                ProspectingEntityIds.Clear();

                var localProspecting = SpacetimeService.conn.Db.ProspectingState.EntityId.Find(Player.LocalEntityId);
                if (localProspecting != null)
                {
                    ProspectingEntityIds.Add(localProspecting.EntityId);
                }
            }

            private void ProspectingState_OnInsert(EventContext context, ProspectingState row)
            {
                if (row.EntityId == Player.LocalEntityId)
                {
                    ProspectingEntityIds.Add(row.EntityId);
                    Dirty();
                }
            }

            private void ProspectingState_OnDelete(EventContext context, ProspectingState row)
            {
                if (row.EntityId == Player.LocalEntityId)
                {
                    ProspectingEntityIds.Remove(row.EntityId);
                    Dirty();
                }
            }
        }
    }
}