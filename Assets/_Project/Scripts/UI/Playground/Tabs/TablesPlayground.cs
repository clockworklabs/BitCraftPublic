using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab TablesTab => new Tab { title = "Tables", modalContent = TablesPlayground.Create() };

        public partial class TablesPlayground : RishElement
        {
            protected override Element Render() => Table.Create(
                className: new ClassName
                {
                    "themed",
                    "text-azure"
                },
                columns: new RishList<TableColumn>
                {
                    new("Column 1", 400),
                    new(null, 230),
                    new("Column 3", (ClassName)"flex-grow-1"),
                    new("Column 4", 300)
                },
                rowsGap: 3,
                rows: new Children
                {
                    TableRow.Create(
                        children: new Children
                        {
                            H6.Create(text: "Identifier"),
                            P.Create(text: "Data"),
                            P.Create(text: "Some other data"),
                            SmallButton.Create(label: "Button")
                        }),
                    TableRow.Create(
                        children: new Children
                        {
                            H6.Create(text: "Identifier"),
                            P.Create(text: "Data"),
                            P.Create(text: "Some other data"),
                            SmallButton.Create(label: "Button")
                        }),
                    TableRow.Create(
                        children: new Children
                        {
                            H6.Create(text: "Identifier"),
                            P.Create(text: "Data"),
                            P.Create(text: "Some other data"),
                            SmallButton.Create(label: "Button")
                        }),
                    TableRow.Create(
                        children: new Children
                        {
                            H6.Create(text: "Identifier"),
                            P.Create(text: "Data"),
                            P.Create(text: "Some other data"),
                            SmallButton.Create(label: "Button")
                        }),
                    TableRow.Create(
                        children: new Children
                        {
                            H6.Create(text: "Identifier"),
                            P.Create(text: "Data"),
                            P.Create(text: "Some other data"),
                            SmallButton.Create(label: "Button")
                        }),
                    TableRow.Create(
                        children: new Children
                        {
                            H6.Create(text: "Identifier"),
                            P.Create(text: "Data"),
                            P.Create(text: "Some other data"),
                            SmallButton.Create(label: "Button")
                        })
                });
        }
    }
}