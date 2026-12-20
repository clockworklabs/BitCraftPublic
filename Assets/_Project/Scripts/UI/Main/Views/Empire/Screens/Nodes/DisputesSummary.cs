using System;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class DisputesSummary : RishElement<DisputesSummaryProps, DisputesSummaryState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                NodesState.LoadingFinished += SetupRows;
                NodesState.SiegedEmpireNodesChanged += SetupRows;
            }
            void IMountingListener.ElementWillUnmount()
            {
                NodesState.LoadingFinished -= SetupRows;
                NodesState.SiegedEmpireNodesChanged -= SetupRows;
            }

            void IPropsListener.PropsDidChange()
            {
                if (NodesState.IsLoaded)
                {
                    SetupRows();
                }
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => NodesSummary.Create(
                containerClassName: State.totalCount > 0 ? "flex-grow-1" : "empire-disputes-empty",
                icon: BasicIcons.CrossSwords,
                title: "Disputes",
                subtitle: $"{{0}} disputes|~{State.totalCount}",
                tableContent: State.totalCount > 0 ? NodesTable.Create(State.rows) : Element.Null,
                footerContent: State.totalCount > 0
                    ? SmallButton.Create(
                        type: SmallButton.Type.Secondary,
                        label: "See All Disputes",
                        action: Props.seeAllAction)
                    : Element.Null
            );

            private void SetupRows()
            {
                const int maxRows = 4;

                using (ManagedContext.New())
                {
                    var rows = new Children();

                    foreach (var siegedEmpireNode in NodesState.SiegedEmpireNodes)
                    {
                        rows.Add(SiegedNodeTableRow.Create(
                            key: siegedEmpireNode.EntityId,
                            empireEntityId: siegedEmpireNode.EmpireEntityId,
                            empireNodeEntityId: siegedEmpireNode.BuildingEntityId,
                            empireNodeSiegeStateEntityId: siegedEmpireNode.EntityId
                        ));

                        if (rows.Count == maxRows)
                        {
                            break;
                        }
                    }

                    SetRows(rows);
                }
                SetTotalCount(NodesState.SiegedEmpireNodes.Count);
            }
        }

        [RishValueType]
        public struct DisputesSummaryProps
        {
            [IgnoreComparison]
            public Action seeAllAction;
        }

        [RishValueType]
        public struct DisputesSummaryState
        {
            public Children rows;
            public int totalCount;
        }
    }
}