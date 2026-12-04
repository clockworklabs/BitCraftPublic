using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class DeployableLabels : RishElement<DeployableWorldLabelsProps>, IMountingListener
    {
        private HashSet<ulong> Deployables { get; } = new();

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.DeployableStateV2.OnInsert += Sappy.DeployableState_OnInsert;
            SpacetimeService.conn.Db.DeployableStateV2.OnDelete += Sappy.DeployableState_OnDelete;
            SpacetimeService.conn.Db.DeployableStateV2.OnUpdate += Sappy.DeployableState_OnUpdate;

            Setup();
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.DeployableStateV2.OnInsert -= Sappy.DeployableState_OnInsert;
            SpacetimeService.conn.Db.DeployableStateV2.OnDelete -= Sappy.DeployableState_OnDelete;
            SpacetimeService.conn.Db.DeployableStateV2.OnUpdate -= Sappy.DeployableState_OnUpdate;

            Deployables.Clear();
        }

        protected override Element Render()
        {
            var children = new Children();
            foreach (var entityId in Deployables)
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
            foreach (var state in SpacetimeService.conn.Db.DeployableStateV2.Iter())
            {
                Add(state);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, DeployableStateV2>.RowEventHandler))]
        private void DeployableState_OnInsert(EventContext context, DeployableStateV2 row) => Add(row);
        [SapTarget(typeof(RemoteTableHandle<EventContext, DeployableStateV2>.RowEventHandler))]
        private void DeployableState_OnDelete(EventContext context, DeployableStateV2 row) => Remove(row.EntityId);
        [SapTarget(typeof(RemoteTableHandle<EventContext, DeployableStateV2>.UpdateEventHandler))]
        private void DeployableState_OnUpdate(EventContext context, DeployableStateV2 oldRow, DeployableStateV2 newRow)
        {
            if (oldRow.Hidden && !newRow.Hidden)
            {
                Add(newRow);
            }
            else if (!oldRow.Hidden && newRow.Hidden)
            {
                Remove(newRow.EntityId);
            }
        }

        private void Add(DeployableStateV2 deployable)
        {
            if (deployable == null || deployable.Hidden || !DeployableDesc.TryGet(deployable.DeployableDescriptionId, out var desc) || (deployable.OwnerId != Player.LocalEntityId && desc.Barter <= 0))
            {
                return;
            }

            if (Deployables.Add(deployable.EntityId))
            {
                Dirty();
            }
        }

        private void Remove(ulong entityId)
        {
            if (Deployables.Remove(entityId))
            {
                Dirty();
            }
        }
    }

    [RishValueType]
    public struct DeployableWorldLabelsProps
    {
        public bool showTooltips;
    }
}