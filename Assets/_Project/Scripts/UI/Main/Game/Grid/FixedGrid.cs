using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class FixedGrid : RishElement<FixedGridProps>
    {
        protected override Element Render()
        {
            if (Props is { maxColumns: <= 0, maxRows: <= 0 })
            {
                return Grid.Create(gap: Props.gapVertical, children: Props.children);
            }

            var childCount = Props.children.Count;
            var childrenNotAddedCount = childCount;

            var rows = new Children();

            //place all children in grid
            while (childrenNotAddedCount > 0)
            {
                if (Props.maxRows > 0)
                {
                    for (int i = 0; i < Props.maxRows; i++)
                    {
                        var rowItems = new Children();

                        //add max column number of children to row
                        if (Props.maxColumns > 0)
                        {
                            for (int j = 0; j < Props.maxColumns; j++)
                            {
                                rowItems.Add(Props.children[childCount - childrenNotAddedCount]);

                                childrenNotAddedCount--;
                                if (childrenNotAddedCount <= 0) break;
                            }
                        }
                        //add all to row
                        else
                        {
                            for (int j = 0; j < childrenNotAddedCount; j++)
                            {
                                rowItems.Add(Props.children[j]);
                                childrenNotAddedCount--;
                            }
                        }

                        //add row of items to the children
                        var rowHStack = HStack.Create(
                            className: Props.classNameHorizontal,
                            gap: Props.gapHorizontal,
                            children: rowItems);
                        rows.Add(rowHStack);

                        if (childrenNotAddedCount <= 0) break;
                    }
                }
                else
                {
                    var rowItems = new Children();
                    //add max column number of children to row
                    if (Props.maxColumns > 0)
                    {
                        for (int j = 0; j < Props.maxColumns; j++)
                        {
                            rowItems.Add(Props.children[childCount - childrenNotAddedCount]);

                            childrenNotAddedCount--;
                            if (childrenNotAddedCount <= 0) break;
                        }

                        //add row of items to the children
                        var rowHStack = HStack.Create(
                            className: Props.classNameHorizontal,
                            gap: Props.gapHorizontal,
                            children: rowItems);
                        rows.Add(rowHStack);

                        if (childrenNotAddedCount <= 0) break;
                    }
                    else
                    {
                        //treat items like rows to create just one row
                        for (int j = 0; j < childrenNotAddedCount; j++)
                        {
                            rows.Add(Props.children[j]);
                            childrenNotAddedCount--;
                        }

                        //already know childCount is zero
                        break;
                    }
                }
            }

            //stack rows
            var vStack = VStack.Create(
                className: Props.className,
                gap: Props.gapVertical,
                children: rows);

            return vStack;
        }
    }

    [RishValueType]
    public struct FixedGridProps
    {
        public ClassName className;
        public Spacer gapVertical;
        public Spacer gapHorizontal;
        public Children children;
        public int maxColumns;
        public int maxRows;
        public ClassName classNameHorizontal;
    }
}