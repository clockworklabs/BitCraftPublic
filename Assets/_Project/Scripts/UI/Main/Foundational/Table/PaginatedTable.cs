using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class PaginatedTable : RishElement<PaginatedTableProps, PaginatedTableState>
    {
        protected override Element Render()
        {
            var totalItemsCount = Props.rows.Count;
            var totalPages = Mathf.CeilToInt(totalItemsCount / (float)Props.itemsPerPage);
            var currentRange = new Vector2Int(State.pageIndex * Props.itemsPerPage, Mathf.Min(Props.rows.Count, totalPages * Props.itemsPerPage));
            
            var tablesCount = Mathf.Max(Props.tablesCount, 1);
            var itemsPerTable = Props.itemsPerPage / tablesCount;
            var tables = new Children();
            for(var i = 0; i < tablesCount; i++)
            {
                var rows = new Children();
                for (var j = 0; j < itemsPerTable; j++)
                {
                    var index = currentRange.x + i * itemsPerTable + j;
                    if (index >= totalItemsCount)
                    {
                        break;
                    }
                    
                    rows.Add(Props.rows[index]);
                }
                    
                tables.Add(SimpleContainer.Create(
                    className: new ClassName
                    {
                        "p-4",
                        "flex-grow-1"
                    },
                    content: Table.Create(
                        className: "flex-grow-1",
                        columns: Props.columns,
                        rows: rows,
                        rowsGap: Props.rowsGap)));
            }
            
            return VStack.Create(
                name: Props.attributes.name,
                className: Props.attributes.className + "align-items-center",
                style: Props.attributes.style,
                gap: 4,
                children: new Children
                {
                    HStack.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "align-items-stretch",
                            "align-self-stretch"
                        },
                        gap: 3,
                        children: tables),
                    Pagination.Create(
                        pageIndex: State.pageIndex,
                        itemsPerPage: Props.itemsPerPage,
                        totalItemsCount: totalItemsCount,
                        pageChangeAction: SetPageIndex)
                });
        }
    }

    [RishValueType]
    public struct PaginatedTableProps
    {
        [Expand]
        public VisualAttributes attributes;

        public RishList<TableColumn> columns;
        public Children rows;

        public Spacer rowsGap;

        [DefaultValue(1)]
        public int tablesCount;
        
        public int itemsPerPage;
    }

    [RishValueType]
    public struct PaginatedTableState
    {
        public int pageIndex;
    }
}