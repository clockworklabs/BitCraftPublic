using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class NodesTable : RishElement<NodesTableProps>
        {
            protected override Element Render()
            {
                var columns = new RishList<TableColumn>
                {
                    new("Name", 380),
                    new("Empire", 256),
                    new("Coord", 220),
                    new("Status", (ClassName)"flex-grow-1"),
                    new("Energy", 200),
                    new("Upkeep", 230),
                    new("Time left", 250),
                    new(null, 180)
                };

                return Props.isPaginated
                    ? PaginatedTable.Create(
                        className: new ClassName
                        {
                            "themed",
                            "text-azure",
                            "flex-grow-1"
                        },
                        columns: columns,
                        rows: Props.rows,
                        rowsGap: 2,
                        itemsPerPage: 20)
                    : Table.Create(
                        className: new ClassName
                        {
                            "themed",
                            "text-azure",
                            "flex-grow-1"
                        },
                        columns: columns,
                        rows: Props.rows,
                        rowsGap: 2);
            }
        }

        [RishValueType]
        public struct NodesTableProps
        {
            public Children rows;
            public bool isPaginated;
        }
    }
}