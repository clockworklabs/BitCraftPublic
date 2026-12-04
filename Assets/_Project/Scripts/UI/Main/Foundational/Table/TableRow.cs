using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class TableRow : RishElement<TableRowProps>, IMountingListener
    {
        private Table ParentTable { get; set; }

        void IMountingListener.ElementDidMount()
        {
            ParentTable = GetFirstAncestorOfType<Table>();
        }
        void IMountingListener.ElementWillUnmount() { }

        protected override Element Render()
        {
            var cells = new Children();
            foreach (var data in Props.children)
            {
                if (!data.IsValid) continue;

                var columnAttributes = ParentTable.GetColumnAttributes(cells.Count);

                cells.Add(Div.Create(attributes: columnAttributes, children: data));
            }

            if (cells.Count != ParentTable.GetColumnsCount()) return Element.Null;

            return HStack.Create(
                className: new ClassName { "align-self-stretch", "align-items-center" },
                gap: 2,
                children: cells);
        }
    }

    [RishValueType]
    public struct TableRowProps
    {
        public Children children;
    }
}