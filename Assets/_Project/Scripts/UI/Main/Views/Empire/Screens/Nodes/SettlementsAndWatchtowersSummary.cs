using System;
using System.Linq;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class SettlementsAndWatchtowersSummary : RishElement<SettlementsAndWatchtowersSummaryProps, SettlementsAndWatchtowersSummaryState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                NodesState.LoadingFinished += SetupRows;
                NodesState.SiegedEmpireNodesChanged += SetupRows;
                NodesState.EmpireNodesChanged += SetupRows;
            }

            void IMountingListener.ElementWillUnmount()
            {
                NodesState.LoadingFinished -= SetupRows;
                NodesState.SiegedEmpireNodesChanged -= SetupRows;
                NodesState.EmpireNodesChanged -= SetupRows;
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
                containerClassName: "flex-grow-1",
                icon: BasicIcons.Claim,
                title: "Settlements & Watchtowers",
                subtitle: $"{{0}} settlements & {{1}} watchtowers|~{State.settlementCount}|~{State.rows.Count - State.settlementCount}",
                tableContent: NodesTable.Create(State.rows),
                footerContent: SmallButton.Create(
                    type: SmallButton.Type.Secondary,
                    label: "See All Settlements & Watchtowers",
                    action: Props.seeAllAction));

            private void SetupRows()
            {
                using (ManagedContext.New())
                {
                    var maxRows = NodesState.SiegedEmpireNodes.Count > 0 ? 4 : 11;
                    var rows = new Children();
                    var settlementCount = NodesState.EmpireSettlements.Count;

                    foreach (var empireNode in NodesState.EmpireNodes)
                    {
                        if (rows.Count == maxRows)
                        {
                            break;
                        }

                        if (NodesState.SiegedEmpireNodes.Any(x => x.BuildingEntityId == empireNode.EntityId))
                        {
                            continue;
                        }

                        rows.Add(NodeTableRow.Create(
                                     key: empireNode.EntityId,
                                     empireEntityId: empireNode.EmpireEntityId,
                                     empireNodeEntityId: empireNode.EntityId,
                                     onOverlay: SappyProps.OnOverlay));
                    }

                    foreach (var settlement in NodesState.EmpireSettlements)
                    {
                        if (rows.Count == maxRows)
                        {
                            break;
                        }

                        rows.Add(NodeTableRow.Create(
                                     key: settlement.BuildingEntityId,
                                     empireEntityId: settlement.EmpireEntityId,
                                     empireNodeEntityId: settlement.BuildingEntityId,
                                     onOverlay: SappyProps.OnOverlay));
                    }

                    SetRows(rows);
                    SetSettlementCount(settlementCount);
                }
            }
        }

        [RishValueType]
        public struct SettlementsAndWatchtowersSummaryProps
        {
            public Action seeAllAction;
            public Action<ModalOverlay> onOverlay;
        }

        [RishValueType]
        public struct SettlementsAndWatchtowersSummaryState
        {
            public Children rows;
            public int settlementCount;
        }
    }
}