using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class Table : RishElement<TableProps, TableState>, IPropsListener
    {
        void IPropsListener.PropsDidChange()
        {
            SetupColumns();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var columns = new Children();
            foreach (var column in State.columns)
            {
                columns.Add(H5.Create(
                    name: column.attributes.name,
                    className: column.attributes.className + new ClassName
                    {
                        "themed",
                        "text-sand"
                    },
                    style: column.attributes.style,
                    text: column.title,
                    forceIfEmpty: true));
            }

            return VStack.Create(
                name: Props.attributes.name,
                className: Props.attributes.className,
                style: Props.attributes.style,
                gap: 4,
                children: new Children
                {
                    State.visibleHeader
                        ? HStack.Create(className: "align-self-stretch", gap: 2, children: columns)
                        : Element.Null,
                    VStack.Create(
                        className: new ClassName
                        {
                            "align-self-stretch",
                            "flex-grow-1",
                            "themed",
                            "text-azure"
                        },
                        gap: Props.rowsGap,
                        children: Props.rows)
                });
        }

        private void SetupColumns()
        {
            using (ManagedContext.New())
            {
                var columns = new RishList<TableColumn>();
                foreach (var column in Props.columns)
                {
                    var attributes = column.attributes;
                    if (string.IsNullOrEmpty(attributes.name) &&
                        (!attributes.className.IsValid || attributes.className.Count <= 0) &&
                        RishUtils.SmartCompare(attributes.style, default))
                    {
                        continue;
                    }

                    columns.Add(column);
                }

                SetColumns(columns);
            }
        }

        internal int GetColumnsCount() => State.columns.Count;
        internal VisualAttributes GetColumnAttributes(int index) => State.columns[index].attributes;
    }

    [RishValueType]
    public struct TableColumn
    {
        [Expand]
        public VisualAttributes attributes;
        public RishString title;

        public TableColumn(string title, VisualAttributes attributes)
        {
            this.attributes = attributes;
            this.title = title;
        }
        public TableColumn(string title, RishString name)
        {
            this.attributes = name;
            this.title = title;
        }
        public TableColumn(string title, ClassName className)
        {
            this.attributes = className;
            this.title = title;
        }
        public TableColumn(string title, Style style)
        {
            this.attributes = style;
            this.title = title;
        }
        public TableColumn(string title, int width)
        {
            this.attributes = new Style
            {
                width = width,
                minWidth = width,
                maxWidth = width
            };
            this.title = title;
        }
    }

    [RishValueType]
    public struct TableProps
    {
        [Expand]
        public VisualAttributes attributes;

        public RishList<TableColumn> columns;
        public Children rows;

        public Spacer rowsGap;
    }

    [RishValueType]
    public struct TableState
    {
        public RishList<TableColumn> columns;

        public bool visibleHeader
        {
            get
            {
                foreach (var column in columns)
                {
                    if (!column.title.IsEmpty)
                    {
                        return true;
                    }
                }

                return false;
            }
        }
    }
}