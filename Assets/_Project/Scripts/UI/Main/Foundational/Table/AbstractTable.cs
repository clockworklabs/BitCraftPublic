using System.Collections;
using System.Collections.Generic;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class AbstractTable : RishElement<AbstractTableProps>
    {
        protected override Element Render()
        {
            var rows = Props.rows;
            if (!rows.IsValid || rows.Count <= 0)
            {
                return Element.Null;
            }

            var columnsCount = rows[0].count;

            var children = new Children();
            foreach (var row in rows)
            {
                if (row.count != columnsCount)
                {
                    continue;
                }

                var cells = new Children();
                for (var i = 0; i < columnsCount; i++)
                {
                    var columnAttributes = rows[0][i].attributes;
                    var rowAttributes = row[0].attributes;

                    var attributes = columnAttributes + rowAttributes;

                    cells.Add(Div.Create(
                        attributes: attributes,
                        children: row[i].content));
                }

                children.Add(Div.Create(
                    className: new ClassName
                    {
                        "align-self-stretch",
                        "flex-grow-1"
                    },
                    children: cells));
            }

            return Div.Create(attributes: Props.attributes, children: children);
        }
    }

    [RishValueType]
    [RequiresManagedContext]
    public struct AbstractTableRow /*: IEnumerable<AbstractTableCell>*/
    {
        public RishList<AbstractTableCell> cells;

        public int count => cells.Count;
        public AbstractTableCell this[int index]
        {
            get => cells[index];
            [RequiresManagedContext]
            set => cells[index] = value;
        }

        [RequiresManagedContext]
        public void Add(AbstractTableCell element) => cells.Add(element);
        [RequiresManagedContext]
        public void Add(Element element) => cells.Add(element);

        // IEnumerator<AbstractTableCell> IEnumerable<AbstractTableCell>.GetEnumerator()
        // {
        //     if (!cells.IsValid)
        //     {
        //         return null;
        //     }
        //
        //     var enumerable = (IEnumerable<AbstractTableCell>) Rish.GetManaged<ManagedRishList<AbstractTableCell>>(cells.ID);
        //     return enumerable.GetEnumerator();
        // }
        // IEnumerator IEnumerable.GetEnumerator() {
        //     if (!cells.IsValid)
        //     {
        //         return null;
        //     }
        //
        //     var enumerable = (IEnumerable<AbstractTableCell>) Rish.GetManaged<ManagedRishList<AbstractTableCell>>(cells.ID);
        //     return enumerable.GetEnumerator();
        // }

        [RequiresManagedContext]
        public static implicit operator AbstractTableRow(Element element) => new() { cells = (AbstractTableCell)element };
        [RequiresManagedContext]
        public static implicit operator AbstractTableRow(Children children)
        {
            var cells = new RishList<AbstractTableCell>();
            foreach (var child in children)
            {
                cells.Add(child);
            }

            return new AbstractTableRow { cells = cells };
        }
    }

    [RishValueType]
    public struct AbstractTableHeader
    {
        [Expand]
        public VisualAttributes attributes;
        public Element content;
    }

    [RishValueType]
    public struct AbstractTableCell
    {
        [Expand]
        public VisualAttributes attributes;
        public Element content;

        public static implicit operator AbstractTableCell(Element content) => new() { content = content };
        public static implicit operator AbstractTableCell(AbstractTableHeader header) => new()
        {
            attributes = header.attributes,
            content = header.content
        };
    }

    [RishValueType]
    public struct AbstractTableProps
    {
        [Expand]
        public VisualAttributes attributes;

        public RishList<AbstractTableRow> rows;
    }
}