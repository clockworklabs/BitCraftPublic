using System;
using System.Collections.Generic;
using RishUI;
using Roots;
using Unity.Collections;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class MiniTabs : RishElement<MiniTabsProps>, IMountingListener
    {
        private TabNavigator Navigator { get; set; }
        private List<TabButton> Buttons { get; } = new();

        public MiniTabs()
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
            if (Props.hidden)
            {
                return Div.Create(className: "small-tabs");
            }

            var children = new Children();
            for (int i = 0, n = Props.tabs.Count; i < n; i++)
            {
                children.Add(TabButton.Create(
                    key: (ulong)i,
                    context: Props.context,
                    index: i,
                    selected: i == Props.index,
                    title: Props.tabs[i]));
            }

            var btnIndex = Buttons.FindIndex(b => b.Props.index == Props.index);
            Element highlight;
            if (btnIndex < 0)
            {
                highlight = Element.Null;
            }
            else
            {
                var localRect = WorldToLocal(Buttons[btnIndex].WorldBoundingBox);
                var margins = new Margins
                {
                    top = localRect.yMin,
                    right = Layout.width - localRect.xMin - localRect.width,
                    bottom = Layout.height - localRect.yMin - localRect.height,
                    left = localRect.xMin,
                };
                highlight = Highlight.Create(context: Props.context, margins: margins);
            }

            return Square.Create(
                name: Props.attributes.name,
                className: Props.attributes.className + new ClassName {
                    "mini-tabs",
                    Props.context == UIContext.Modal
                        ? new ClassName { "themed", "tint-wine--2" }
                        : "tint-white--5"
                },
                style: Props.attributes.style,
                radius: 1,
                outline: true,
                children: new Children
                {
                    highlight,
                    HStack.Create(
                        className: "flex-grow-1",
                        separator: Div.Create(
                            className: new ClassName
                            {
                                "mini-tabs-separator",
                                "my-h1",
                                Props.context == UIContext.Modal
                                    ? new ClassName { "themed", "bg-wine--2" }
                                    : "bg-white--5"
                            }),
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
        private void OnEllipsis(int index) => Props.onEllipsis?.Invoke(index);
    }

    [RishValueType]
    public struct MiniTabsProps
    {
        [Expand]
        public VisualAttributes attributes;

        public UIContext context;

        public int index;
        public RishList<RishString> tabs;
        public bool hidden;

        [IgnoreComparison]
        public Action<int> onEllipsis;
    }
}