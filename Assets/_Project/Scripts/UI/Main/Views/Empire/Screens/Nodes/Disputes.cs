using System;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class Disputes : RishElement<DisputesProps, DisputesState>, IMountingListener, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                SetupRows();
            }
            void IPropsListener.PropsWillChange() { }

            void IMountingListener.ElementDidMount()
            {
                NodesState.SiegedEmpireNodesChanged += SetupRows;
            }
            void IMountingListener.ElementWillUnmount()
            {
                NodesState.SiegedEmpireNodesChanged -= SetupRows;
            }

            protected override Element Render() => EmpireStack.Create(
                title: "Disputes",
                icon: BasicIcons.CrossSwords,
                subtitle: $"{{0}} disputes|~{State.rows.Count}",
                searchFilter: State.searchText,
                content: NodesTable.Create(
                    State.rows,
                    isPaginated: true),
                backAction: Props.backAction,
                onSearchFilter: OnSearchFilterChanged);

            private void SetupRows()
            {
                using (ManagedContext.New())
                {
                    var rows = new Children();

                    foreach (var siegedEmpireNode in NodesState.SiegedEmpireNodes)
                    {
                        if (!State.searchText.IsEmpty && !NodesState.GetName(siegedEmpireNode.EntityId).ToLowerInvariant().Contains(State.searchText.ToLowerInvariant()))
                        {
                            continue;
                        }

                        rows.Add(SiegedNodeTableRow.Create(
                            key: siegedEmpireNode.EntityId,
                            empireEntityId: siegedEmpireNode.EmpireEntityId,
                            empireNodeEntityId: siegedEmpireNode.BuildingEntityId,
                            empireNodeSiegeStateEntityId: siegedEmpireNode.EntityId));
                    }

                    SetRows(rows);
                }
            }

            private void OnSearchFilterChanged(string value)
            {
                SetSearchText(value);
                SetupRows();
            }
        }

        [RishValueType]
        public struct DisputesProps
        {
            [IgnoreComparison]
            public Action backAction;
        }

        [RishValueType]
        public struct DisputesState
        {
            public Children rows;
            public RishString searchText;
        }
    }
}