using System;
using System.Collections.Generic;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        public partial class ContributionsPlayersTable : RishElement<ContributionsPlayersTableProps, ContributionsPlayersTableState>, IMountingListener, IPropsListener
        {
            private Dictionary<ulong, RishString> UsernamesById { get; } = new();

            void IMountingListener.ElementDidMount()
            {
                ContributionsState.OnPlayersUpdate += SetupRows;
            }
            void IMountingListener.ElementWillUnmount()
            {
                ContributionsState.OnPlayersUpdate -= SetupRows;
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
                    new("Player", (ClassName)"empire-top-cont-first-col"),
                    new("Donations", (ClassName)"flex-grow-1"),
                    new("Nobility", (ClassName)"empire-top-cont-last-col")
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

                    var totalCount = ContributionsState.GetPlayersCount();
                    var count = Props.paginated ? totalCount : Mathf.Min(15, totalCount);
                    var rows = new Children();
                    for (var i = 0; i < count; i++)
                    {
                        var info = ContributionsState.GetPlayer(i);
                        var donations = info.donations;
                        if (donations <= 0 && !Props.paginated)
                        {
                            continue;
                        }

                        var entityId = info.playerEntityId;

                        if (isFiltered && !(UsernamesById.TryGetValue(entityId, out var username) && username.Contains(Props.filter, StringComparison.OrdinalIgnoreCase)))
                        {
                            continue;
                        }

                        rows.Add(ContributionsPlayersRow.Create(key: entityId, entityId: entityId, onUsername: OnUsername));
                    }

                    SetRows(rows);
                }
            }

            private void OnUsername(ulong entityId, string username) => UsernamesById[entityId] = username;
        }

        [RishValueType]
        public struct ContributionsPlayersTableProps
        {
            public bool paginated;
            public RishString filter;
        }

        [RishValueType]
        public struct ContributionsPlayersTableState
        {
            public Children rows;
        }
    }
}