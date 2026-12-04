using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class GridScrollView : RishElement<GridScrollViewProps>
    {
        protected override Element Render()
        {
            var rows = new Children();

            if (Props.elementsPerRow > 0)
            {
                for (int i = 0, n = Props.children.Count; i < n; i += Props.elementsPerRow)
                {
                    var children = new Children();
                    for (int j = i, m = Mathf.Min(j + Props.elementsPerRow, n); j < m; j++)
                    {
                        children.Add(Props.children[j]);
                    }

                    rows.Add(HStack.Create(gap: Props.gap, children: children));
                }
            }

            return VScrollView.Create(
                name: Props.attributes.name,
                className: Props.attributes.className,
                style: Props.attributes.style,
                gap: Props.gap,
                showOverflow: Props.showOverflow,
                scrollBarOverlapsContent: Props.scrollBarOverlapsContent,
                children: rows);
        }
    }

    [RishValueType]
    public struct GridScrollViewProps
    {
        [Expand]
        public VisualAttributes attributes;

        public Children children;
        public int elementsPerRow;

        public Spacer gap;
        public bool showOverflow;
        public bool scrollBarOverlapsContent;
    }
}