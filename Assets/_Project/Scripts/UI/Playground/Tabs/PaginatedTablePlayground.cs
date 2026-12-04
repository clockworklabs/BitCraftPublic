using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab PaginatedTablesTab => new Tab { title = "Paginated Tables", modalContent = PaginatedTablesPlayground.Create() };

        public partial class PaginatedTablesPlayground : RishElement
        {
            protected override Element Render() => PaginatedTable.Create(
                className: new ClassName
                {
                    "themed",
                    "text-azure"
                },
                tablesCount: 2,
                columns: new RishList<TableColumn>
                {
                    new("Column 1", 400),
                    new("Column 2", 230),
                    new("Column 3", (ClassName)"flex-grow-1"),
                    new("Column 4", 300)
                },
                rowsGap: 3,
                rows: new Children
                {
                    Row.Create(index: 1),
                    Row.Create(index: 2),
                    Row.Create(index: 3),
                    Row.Create(index: 4),
                    Row.Create(index: 5),
                    Row.Create(index: 6),
                    Row.Create(index: 7),
                    Row.Create(index: 8),
                    Row.Create(index: 9),
                    Row.Create(index: 10),
                    Row.Create(index: 11),
                    Row.Create(index: 12),
                    Row.Create(index: 13),
                    Row.Create(index: 14),
                    Row.Create(index: 15),
                    Row.Create(index: 16),
                    Row.Create(index: 17),
                    Row.Create(index: 18),
                    Row.Create(index: 19),
                    Row.Create(index: 20),
                    Row.Create(index: 21),
                    Row.Create(index: 22),
                    Row.Create(index: 23)
                },
                itemsPerPage: 4);

            private partial class Row : RishElement<RowProps>
            {
                protected override Element Render() => TableRow.Create(
                    children: new Children
                    {
                        H6.Create(text: $"{Props.index}"),
                        P.Create(text: "Data"),
                        P.Create(text: "Some other data"),
                        SmallButton.Create(label: "Button")
                    });
            }
            [RishValueType]
            public struct RowProps
            {
                public int index;
            }
        }
    }
}