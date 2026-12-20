using System;
using System.Linq;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class InteractionList : RishElement<InteractionListProps, InteractionListState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                InteractionIndex.Changed += OnIndexChanged;
                InteractionIndex.EnsurePrepared();
                OnIndexChanged();
            }

            void IMountingListener.ElementWillUnmount() => InteractionIndex.Changed -= OnIndexChanged;

            private void OnIndexChanged() => SetRevision(State.revision + 1);

            protected override Element Render()
            {
                var index = InteractionIndex.Current;
                if (index == null) return P.Create(className: "text-center", text: "Loading details…");
                var children = new Children();
                var rows = index.Get(Props.entityType, Props.entityId, Props.tab);
                if (Props.entityType == EntityType.Biome && Props.tab == EntityDetailTab.Use)
                    rows = rows.OrderBy(row => row.Title switch
                    {
                        FoundInPanelTitle => 0,
                        ProspectPanelTitle => 1,
                        PlacePanelTitle => 2,
                        _ => 3
                    });

                foreach (var grouping in rows.GroupBy(row => (row.Title, row.Order)))
                {
                    var groupRows = grouping.ToArray();
                    children.Add(InteractionPanel.Create(
                        // A rebuilt index can reuse IDs, so refresh groups even if their other props match.
                        key: ((ulong)(uint)State.revision << 32) | (uint)groupRows[0].Id,
                        title: grouping.Key.Title,
                        rowCount: groupRows.Length,
                        entityType: Props.entityType,
                        entityId: Props.entityId,
                        tab: Props.tab,
                        order: grouping.Key.Order,
                        initialInteractionId: Props.initialInteractionId,
                        navigate: Props.navigate));
                }

                return VStack.Create(className: "mt-2", children: children);
            }
        }

        [RishValueType]
        public struct InteractionListState
        {
            public int revision;
        }

        [RishValueType]
        public struct InteractionListProps
        {
            public EntityType entityType;
            public int entityId;
            public EntityDetailTab tab;
            public int initialInteractionId;
            [IgnoreComparison]
            public Action<EntityType, int, EntityDetailTab, int> navigate;
        }
    }
}