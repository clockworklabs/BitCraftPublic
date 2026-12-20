using System;
using BitCraft.Global;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        public partial class ContributionsLogTable : RishElement<ContributionsLogTableProps, ContributionsLogTableState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                ContributionsState.OnContributionsUpdate += SetupRows;
            }
            void IMountingListener.ElementWillUnmount()
            {
                ContributionsState.OnContributionsUpdate -= SetupRows;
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
                    new("Time", (ClassName)"empire-cont-log-first-col"),
                    new("Donator", (ClassName)"empire-cont-log-second-col"),
                    new(Spacetime.ItemDesc.EmpireCurrencyName, (ClassName)"flex-grow-1"),
                    new("Action", (ClassName)"empire-cont-log-last-col"),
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

                    var totalCount = ContributionsState.GetContributionsCount();
                    var count = Props.paginated ? totalCount : Mathf.Min(15, totalCount);
                    var rows = new Children();
                    for (var i = 0; i < count; i++)
                    {
                        var info = ContributionsState.GetContribution(i);
                        var donations = info.donations;
                        if (donations <= 0 && !Props.paginated)
                        {
                            continue;
                        }

                        var username = info.username;
                        var payerUsername = info.payer;
                        var isGift = info.isGift;

                        if (isFiltered && !username.Contains(Props.filter, StringComparison.OrdinalIgnoreCase) && (!isGift || !payerUsername.Contains(Props.filter, StringComparison.OrdinalIgnoreCase)))
                        {
                            continue;
                        }

                        var time = (ServerTime.CurrentTime - info.timestamp) * 0.001f;

                        rows.Add(TableRow.Create(
                            children: new Children
                            {
                                P.Create(text: time < 60 ? "Now" : $"{{0}} ago|~{TimeFormat.Short(time)}"),
                                BadgeLabel.Create(badge: BasicIcons.User, label: username),
                                P.Create(text: $"{donations}"),
                                BadgeLabel.Create(badge: isGift ? BasicIcons.Wave : BasicIcons.Gem, label: isGift ? $"{{0}}'s gift|~{payerUsername}" : "Donated")
                            }));
                    }

                    SetRows(rows);
                }
            }
        }

        [RishValueType]
        public struct ContributionsLogTableProps
        {
            public bool paginated;
            public RishString filter;
        }

        [RishValueType]
        public struct ContributionsLogTableState
        {
            public Children rows;
        }
    }
}