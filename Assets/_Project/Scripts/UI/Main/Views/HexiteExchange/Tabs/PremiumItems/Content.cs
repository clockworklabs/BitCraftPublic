using System;
using RishUI;
using RishUI.Events;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public partial class PremiumItemsContent : RishElement<PremiumItemsContentProps, PremiumItemsContentState>
        {
            public PremiumItemsContent()
            {
                RegisterCallback<VisualChangeEvent>(OnVisualChange);
            }

            protected override Element Render()
            {
                var spacer = Spacer.V3();
                var gutter = spacer.GetSizeInPixels();

                var children = new Children();
                foreach (var group in Props.groups)
                {
                    if (Props.filter.HasValue && Props.filter.Value != group.section) continue;

                    var countPerRow = group.listingsSize.unit is LengthUnit.Percent
                        ? Mathf.FloorToInt(100 / group.listingsSize.value)
                        : Mathf.FloorToInt(State.contentWidth / group.listingsSize.value) - 1;
                    
                    var listings = new RishList<ColData>();
                    foreach (var info in group.listings)
                    {
                        listings.Add(ListingTile.Create(
                            key: (ulong)info.id,
#if !BITCRAFT_PRODUCTION
                            // isDisabled: true,
#endif
                            info: info,
                            action: SappyProps.SelectionAction));
                    }
                    
                    children.Add(VStack.Create(
                        key: (ulong)children.Count,
                        gap: 4,
                        children: new Children
                        {
                            H4.Create(
                                className: new ClassName
                                {
                                    "themed",
                                    "text-gold"
                                },
                                text: group.section.GetTitle()),
                            Roots.Grid.Create(
                                xs: countPerRow,
                                xsGutter: gutter,
                                cols: listings)
                        }));
                }
                
                return VScrollView.Create(
                    className: new ClassName
                    {
                        "flex-grow-1",
                        "pt-3",
                    },
                    gap: 6,
                    children: children);
            }

            private void OnVisualChange(VisualChangeEvent evt)
            {
                var value = Mathf.FloorToInt(ContentRect.width);
                SetContentWidth(value);
            }
        }

        [RishValueType]
        public struct PremiumItemsContentProps
        {
            public RishList<ListingsGroup> groups;
            public PremiumItemsSection? filter;
            public Action<ListingInfo> selectionAction;
        }

        [RishValueType]
        public struct PremiumItemsContentState
        {
            public int contentWidth;
        }
    }
}
