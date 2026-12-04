using System.Collections.Generic;
using RishUI;
using Roots;
using Unity.Collections;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class CustomSmallTabs : RishElement<CustomSmallTabsProps>, IMountingListener
    {
        private TabNavigator Navigator { get; set; }
        private List<TabButton> Buttons { get; } = new();

        public CustomSmallTabs()
        {
            RegisterCallback<GeometryChangedEvent>(OnGeometry);
        }

        void IMountingListener.ElementDidMount()
        {
            Navigator = GetFirstAncestorOfType<TabNavigator>();
        }
        void IMountingListener.ElementWillUnmount()
        {
            Navigator = null;
            Buttons.Clear();
        }

        protected override Element Render()
        {
            if (Props.hidden) return Div.Create(className: "small-tabs");

            var children = new Children();
            for (int i = 0, n = Props.tabs.Count; i < n; i++)
            {
                var tab = Props.tabs[i];
                children.Add(TabButton.Create(
                    key: (ulong)i,
                    context: Props.context,
                    index: tab.index,
                    selected: tab.index == Props.index,
                    title: tab.label,
                    pip: tab.pip,
                    icon: tab.icon));
            }

            var btnIndex = Buttons.FindIndex(b => b.Props.index == Props.index);
            Element highlight;
            if (btnIndex < 0)
            {
                highlight = Element.Null;
            }
            else
            {
                var localRect = WorldToLocal(Buttons[btnIndex].WorldLayout);
                var margins = new Margins
                {
                    top = localRect.yMin,
                    right = Layout.width - localRect.xMin - localRect.width,
                    bottom = Layout.height - localRect.yMin - localRect.height,
                    left = localRect.xMin,
                };
                highlight = Highlight.Create(context: Props.context, margins: margins);
            }

            // return Div.Create(
            //     className: "small-tabs",
            //     children: new Children
            //     {
            //         Image.Create(
            //             className: new ClassName {
            //                 "absolute-fill",
            //                 Props.context == UIContext.Modal
            //                     ? new ClassName {
            //                         "themed",
            //                         "tint-wine--2"
            //                     }
            //                     : "tint-white--5"
            //             },
            //             spriteAddress: "UI/tab-small-container"),
            //         highlight,
            //         HStack.Create(
            //             className: "flex-grow-1",
            //             children: children)
            //     });

            return Image.Create(
                className: new ClassName {
                    Props.context == UIContext.Modal
                        ? new ClassName {
                            "themed",
                            "tint-wine--2"
                        }
                        : "tint-white--5"
                },
                spriteAddress: "UI/tab-small-container",
                children: new Children
                {
                    highlight,
                    HStack.Create(
                        className: "small-tabs",
                        children: children)
                });
        }

        private void OnGeometry(GeometryChangedEvent evt) => Dirty();

        private void RegisterButton(TabButton button)
        {
            Buttons.Add(button);
            Dirty();
        }
        private void UnregisterButton(TabButton button)
        {
            Buttons.RemoveSwapBack(button);
            Dirty();
        }

        private void Navigate(int index) => Navigator?.Navigate(index);
    }

    public struct CustomSmallTabTitle
    {
        public int index;
        public RishString label;
        public RishString icon;
        public int? pip;
    }

    [RishValueType]
    public struct CustomSmallTabsProps
    {
        public UIContext context;

        public int index;
        public RishList<CustomSmallTabTitle> tabs;
        public bool hidden;
    }
}