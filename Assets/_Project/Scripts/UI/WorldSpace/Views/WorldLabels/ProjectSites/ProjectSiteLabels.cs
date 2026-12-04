using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ProjectSiteLabels : RishElement<ProjectSiteWorldLabelsProps>, IMountingListener
    {
        private HashSet<ulong> ProjectSites { get; } = new();

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.ProjectSiteState.OnInsert += Sappy.ProjectSiteState_OnInsert;
            SpacetimeService.conn.Db.ProjectSiteState.OnDelete += Sappy.ProjectSiteState_OnDelete;

            Setup();
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.ProjectSiteState.OnInsert -= Sappy.ProjectSiteState_OnInsert;
            SpacetimeService.conn.Db.ProjectSiteState.OnDelete -= Sappy.ProjectSiteState_OnDelete;

            ProjectSites.Clear();
        }

        protected override Element Render()
        {
            var children = new Children();
            foreach (var entityId in ProjectSites)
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
            foreach (var state in SpacetimeService.conn.Db.ProjectSiteState.Iter())
            {
                Add(state.EntityId);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, ProjectSiteState>.RowEventHandler))]
        private void ProjectSiteState_OnInsert(EventContext context, ProjectSiteState row) => Add(row.EntityId);
        [SapTarget(typeof(RemoteTableHandle<EventContext, ProjectSiteState>.RowEventHandler))]
        private void ProjectSiteState_OnDelete(EventContext context, ProjectSiteState row) => Remove(row.EntityId);

        private void Add(ulong entityId)
        {
            if (ProjectSites.Add(entityId))
            {
                Dirty();
            }
        }

        private void Remove(ulong entityId)
        {
            if (ProjectSites.Remove(entityId))
            {
                Dirty();
            }
        }
    }

    [RishValueType]
    public struct ProjectSiteWorldLabelsProps
    {
        public bool showTooltips;
    }
}