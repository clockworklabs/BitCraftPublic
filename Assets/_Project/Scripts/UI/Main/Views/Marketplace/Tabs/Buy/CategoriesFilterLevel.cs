using System;
using System.Runtime.CompilerServices;
using FMOD;
using RishUI;
using Sappy;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceBuyTab
    {
        public partial class CategoriesFilterLevel : RishElement<CategoriesFilterLevelProps>
        {
            protected override Element Render()
            {
                var tag = Props.tag.IsEmpty ? Tag.TopLevel : Tag.TopLevel.Get(Props.tag);

                if (tag == null) return Element.Null;

                var children = new Children();
                if (tag.AllChildren?.Count > 0)
                {
                    foreach (var childTag in tag.AllChildren)
                    {
                        children.Add(AbstractDropdown.Option.Create(
                            option: new DropdownOption
                            {
                                index = children.Count,
                                label = childTag.Name,
                                subnavigation = childTag.AllChildren?.Count > 0
                            },
                            action: Sappy.GoTo));
                    }
                }

                var scrollView = VScrollView.Create(
                    className: "flex-grow-1",
                    elementsSize: 80,
                    scrollBarOverlapsContent: true,
                    children: children);

                if (tag.Parent == null)
                {
                    return scrollView;
                }

                return VStack.Create(
                    className: "flex-grow-1",
                    children: new Children
                    {
                        AbstractDropdown.Option.Create(
                            option: new DropdownOption
                            {
                                index = 0,
                                icon = BasicIcons.ChevronLeft,
                                label = $"{tag.WholeTag}"
                            },
                            ellipsisPosition: TextOverflowPosition.Start,
                            action: Sappy.GoUp),
                        scrollView
                    });
            }

            [SapTarget]
            private void GoUp(int _)
            {
                var tagValue = Props.tag.value;
                var lastSlashIndex = tagValue.LastIndexOf('/');
                OnNavigation(lastSlashIndex < 0 ? string.Empty : tagValue[..lastSlashIndex]);
            }

            [SapTarget]
            private void GoTo(int index)
            {
                if (index < 0) return;
                var tag = Props.tag.IsEmpty ? Tag.TopLevel : Tag.TopLevel.Get(Props.tag);
                if (tag == null || tag.AllChildren.Count <= index) return;

                OnNavigation(tag.AllChildren[index].WholeTag);
            }
        }

        [RishValueType]
        public struct CategoriesFilterLevelProps
        {
            // public bool showUnavailable; // TODO
            public RishString tag;

            public Action<RishString> onNavigation;
        }
    }
}