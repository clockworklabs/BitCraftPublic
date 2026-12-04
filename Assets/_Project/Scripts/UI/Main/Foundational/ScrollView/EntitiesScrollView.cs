using System;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class EntitiesScrollView : RishElement<EntitiesScrollViewProps>
    {
        public enum Sort { SmallLargeMedium, SmallMediumLarge, LargeSmallMedium, LargeMediumSmall, MediumSmallLarge, MediumLargeSmall }

        protected override Element Render()
        {
            var smallRows = CreateRows(Props.small, Props.gap, Props.smallPerRow, Props.centered, Props.smallTitle);
            var mediumRows = CreateRows(Props.medium, Props.gap, Props.mediumPerRow, Props.centered, Props.mediumTitle);
            var largeRows = CreateRows(Props.large, Props.gap, Props.largePerRow, Props.centered, Props.largeTitle);

            var rows = Props.sort switch
            {
                Sort.SmallLargeMedium => new Children { smallRows, largeRows, mediumRows },
                Sort.SmallMediumLarge => new Children { smallRows, mediumRows, largeRows },
                Sort.LargeSmallMedium => new Children { largeRows, smallRows, mediumRows },
                Sort.LargeMediumSmall => new Children { largeRows, mediumRows, smallRows },
                Sort.MediumSmallLarge => new Children { mediumRows, smallRows, largeRows },
                Sort.MediumLargeSmall => new Children { mediumRows, largeRows, smallRows }
            };

            return VScrollView.Create(
                name: Props.attributes.name,
                className: Props.attributes.className,
                style: Props.attributes.style,
                showOverflow: Props.showOverflow,
                children: rows);
        }

        [RequiresManagedContext]
        private static Children CreateRows(Children elements, Spacer gap, int elementsPerRow, bool centered, string title)
        {
            if (!elements.IsValid || elements.Count <= 0 || elementsPerRow <= 0)
            {
                return Children.Null;
            }

            var rows = new Children();

            if (!string.IsNullOrWhiteSpace(title))
            {
                rows.Add(HStack.Create(
                    gap: 3,
                    className: new ClassName {
                        "align-items-center",
                        "mt-3",
                        "mb-3"
                    },
                    children: new Children
                    {
                        FlexibleRTL.Create(className: "flex-grow-1"),
                        H5.Create(text: title),
                        FlexibleRTL.Create(className: "flex-grow-1")
                    }));
            }

            for (int i = 0, n = elements.Count; i < n; i += elementsPerRow)
            {
                var children = new Children();
                for (int j = i, m = Mathf.Min(j + elementsPerRow, n); j < m; j++)
                {
                    children.Add(elements[j]);
                }

                rows.Add(HStack.Create(
                    className: new ClassName
                    {
                        centered ? "justify-content-center" : null,
                        i + elementsPerRow < n ? $"mb-{gap}" : null
                    },
                    gap: gap,
                    children: children));
            }

            return rows;
        }
    }

    [RishValueType]
    public struct EntitiesScrollViewProps
    {
        [Expand]
        public VisualAttributes attributes;

        public EntitiesScrollView.Sort sort;

        public Children small;
        public int smallPerRow;
        public RishString smallTitle;
        public Children medium;
        public int mediumPerRow;
        public RishString mediumTitle;
        public Children large;
        public int largePerRow;
        public RishString largeTitle;

        public Spacer gap;
        public bool showOverflow;
        public bool centered;
    }
}