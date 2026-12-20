using System;
using System.Linq;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class SettlementsAndWatchtowers : RishElement<SettlementsAndWatchtowersProps, SettlementsAndWatchtowersState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                NodesState.SiegedEmpireNodesChanged += SetupRows;
                NodesState.EmpireNodesChanged += SetupRows;
            }
            void IMountingListener.ElementWillUnmount()
            {
                NodesState.SiegedEmpireNodesChanged -= SetupRows;
                NodesState.EmpireNodesChanged -= SetupRows;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupRows();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => EmpireStack.Create(
                title: "Settlements & Watchtowers",
                icon: BasicIcons.Claim,
                subtitle: $"{{0}} settlements & {{1}} watchtowers|~{State.settlementCount}|~{Math.Max(0, State.rows.Count - State.settlementCount)}",
                searchFilter: State.searchText,
                content: NodesTable.Create(rows: State.rows, isPaginated: true),
                backAction: Props.backAction,
                onSearchFilter: Sappy.OnSearchFilterChanged);

            private void SetupRows()
            {
                using (ManagedContext.New())
                {
                    var rows = new Children();

                    foreach (var empireNode in NodesState.EmpireNodes)
                    {
                        if (!State.searchText.IsEmpty && !NodesState.GetName(empireNode.EntityId).ToLowerInvariant().Contains(State.searchText.ToLowerInvariant()))
                        {
                            continue;
                        }

                        var siegedEmpireNode = NodesState.SiegedEmpireNodes.FirstOrDefault(x => x.BuildingEntityId == empireNode.EntityId);
                        if (siegedEmpireNode != null)
                        {
                            rows.Add(SiegedNodeTableRow.Create(
                                key: siegedEmpireNode.EntityId,
                                empireEntityId: siegedEmpireNode.EmpireEntityId,
                                empireNodeEntityId: siegedEmpireNode.BuildingEntityId,
                                empireNodeSiegeStateEntityId: siegedEmpireNode.EntityId));
                            continue;
                        }

                        rows.Add(NodeTableRow.Create(
                            key: empireNode.EntityId,
                            empireEntityId: empireNode.EmpireEntityId,
                            empireNodeEntityId: empireNode.EntityId));
                    }

                    foreach (var settlement in NodesState.EmpireSettlements)
                    {
                        rows.Add(NodeTableRow.Create(
                            key: settlement.BuildingEntityId,
                            empireEntityId: settlement.EmpireEntityId,
                            empireNodeEntityId: settlement.BuildingEntityId));
                    }

                    SetRows(rows);
                }

                SetSettlementCount(NodesState.EmpireSettlements.Count);
            }

            [SapTarget]
            private void OnSearchFilterChanged(string value)
            {
                SetSearchText(value);
                SetupRows();
            }
        }

        [RishValueType]
        public struct SettlementsAndWatchtowersProps
        {
            public Action<ModalOverlay> onOverlay;
            public Action backAction;
        }

        [RishValueType]
        public struct SettlementsAndWatchtowersState
        {
            public Children rows;
            public RishString searchText;
            public int settlementCount;
        }
    }
}