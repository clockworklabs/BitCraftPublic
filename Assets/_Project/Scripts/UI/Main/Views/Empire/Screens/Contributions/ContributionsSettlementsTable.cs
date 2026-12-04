using System;
using System.Collections.Generic;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        public partial class ContributionsSettlementsTable : RishElement<ContributionsSettlementsTableProps, ContributionsSettlementsTableState>, IMountingListener, IPropsListener
        {
            private Dictionary<ulong, RishString> NamesById { get; } = new();
            private Dictionary<ulong, RishString> OwnerUsernamesById { get; } = new();

            void IMountingListener.ElementDidMount()
            {
                ContributionsState.OnSettlementsUpdate += SetupRows;

                NamesById.Clear();
                OwnerUsernamesById.Clear();
            }
            void IMountingListener.ElementWillUnmount()
            {
                ContributionsState.OnSettlementsUpdate -= SetupRows;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupRows();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var columns = new RishList<TableColumn>
                {
                    new("Settlement", (ClassName)"empire-top-cont-first-col"),
                    new("Owner", (ClassName)"empire-top-cont-second-col"),
                    new("Donations", (ClassName)"flex-grow-1"),
                    new("Recruits", (ClassName)"empire-top-cont-last-col")
                };

                if (Props.paginated)
                {
                    return PaginatedTable.Create(
                        className: "flex-grow-1",
                        columns: columns,
                        rows: State.rows,
                        rowsGap: 3,
                        tablesCount: 2,
                        itemsPerPage: 32);
                }

                return Table.Create(
                    className: "flex-grow-1",
                    columns: columns,
                    rows: State.rows,
                    rowsGap: 3);
            }

            private void SetupRows()
            {
                using (ManagedContext.New())
                {
                    var isFiltered = !Props.filter.IsEmpty;

                    var totalCount = ContributionsState.GetSettlementsCount();
                    var count = Props.paginated ? totalCount : Mathf.Min(5, totalCount);
                    var rows = new Children();
                    for (var i = 0; i < count; i++)
                    {
                        var info = ContributionsState.GetSettlement(i);
                        var donations = info.donations;
                        if (donations <= 0 && !Props.paginated)
                        {
                            continue;
                        }

                        var entityId = info.settlementEntityId;

                        if (isFiltered &&
                            !(NamesById.TryGetValue(entityId, out var name) && name.Contains(Props.filter, StringComparison.OrdinalIgnoreCase)) &&
                            !(OwnerUsernamesById.TryGetValue(entityId, out var ownerUsername) && ownerUsername.Contains(Props.filter, StringComparison.OrdinalIgnoreCase))) // TODO: Filter by settlement name
                        {
                            continue;
                        }

                        rows.Add(ContributionsSettlementsRow.Create(
                            key: entityId,
                            entityId: entityId,
                            onName: OnSettlementName,
                            onOwnerUsername: OnSettlementOwnerUsername));
                    }

                    SetRows(rows);
                }
            }

            private void OnSettlementName(ulong entityId, string name) => NamesById[entityId] = name;
            private void OnSettlementOwnerUsername(ulong entityId, string username) => OwnerUsernamesById[entityId] = username;
        }

        [RishValueType]
        public struct ContributionsSettlementsTableProps
        {
            public bool paginated;
            public RishString filter;
        }

        [RishValueType]
        public struct ContributionsSettlementsTableState
        {
            public Children rows;
        }
    }
}