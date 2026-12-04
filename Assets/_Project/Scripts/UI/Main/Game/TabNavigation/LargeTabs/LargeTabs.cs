using System.Collections.Generic;
using Motion;
using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class LargeTabs : RishElement<LargeTabsProps, LargeTabsState>, IMountingListener
    {
        private const float CollapsedWidth = 220;

        private TabNavigator Navigator { get; set; }

        private List<float> Widths { get; } = new();

        void IMountingListener.ElementDidMount()
        {
            Navigator = GetFirstAncestorOfType<TabNavigator>();
        }
        void IMountingListener.ElementWillUnmount()
        {
            Navigator = null;
            Widths.Clear();
        }

        protected override Element Render()
        {
            var children = new Children();
            for (int i = 0, n = Props.tabs.Count; i < n; i++)
            {
                children.Add(Div.Create(
                    key: (ulong)i,
                    className: "large-tab",
                    children: TabButton.Create(
                        index: i,
                        selected: i == Props.index,
                        expanded: Props.expanded,
                        minWidth: Props.minWidth,
                        maxWidth: Props.maxWidth,
                        title: Props.tabs[i])));
            }

            Length? width = Props.expanded ?
                State.maxWidth > 0
                    ? State.maxWidth
                    : null
                : CollapsedWidth;

            var minWidth = Props.expanded && Props.minWidth.HasValue
                ? width.HasValue
                    ? Mathf.Max(Props.minWidth.Value, width.Value.value)
                    : Props.minWidth.Value
                : width;
            var maxWidth = Props.expanded && Props.maxWidth.HasValue
                ? width.HasValue
                    ? Mathf.Min(Props.maxWidth.Value, width.Value.value)
                    : Props.maxWidth.Value
                : width;

            return MotionDiv.Create(
                initial: new Initial
                {
                    width = false,
                    maxWidth = false,
                    minWidth = false
                },
                animate: new Target
                {
                    width = width,
                    maxWidth = maxWidth,
                    minWidth = minWidth,
                    transition = new Transition(Spring.Fast)
                },
                children: VStack.Create(
                    className: new ClassName {
                        "flex-grow-1",
                        Props.centered
                            ? "justify-content-center"
                            : "justify-content-start"
                    },
                    gap: 1,
                    children: children));
        }

        private void Navigate(int index) => Navigator?.Navigate(index);

        private void OnWidth(int index, float width)
        {
            var maxWidth = 0f;
            for (int i = 0, n = Mathf.Max(index, Widths.Count); i <= n; i++)
            {
                if (i >= Widths.Count)
                {
                    Widths.Add(0);
                }
                if (i == index)
                {
                    Widths[i] = width;
                }
                maxWidth = Mathf.Max(maxWidth, Widths[i]);
            }
            SetMaxWidth(maxWidth);
        }
    }

    public struct LargeTabTitle
    {
        public RishString icon;
        public RishString label;
        public int? pip; // TODO

        public static implicit operator LargeTabTitle(RishString label) => new() { label = label };
        public static implicit operator LargeTabTitle(string label) => new() { label = label };
    }

    [RishValueType]
    public struct LargeTabsProps
    {
        public int index;
        public bool expanded;
        public float? minWidth;
        public float? maxWidth;
        public bool centered;
        public RishList<LargeTabTitle> tabs;
    }

    [RishValueType]
    public struct LargeTabsState
    {
        public float maxWidth;
    }
}