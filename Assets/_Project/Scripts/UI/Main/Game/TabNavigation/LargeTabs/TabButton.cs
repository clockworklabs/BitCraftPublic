using RishUI;
using RishUI.Events;
using Roots;
using Sappy;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class LargeTabs
    {
        public partial class TabButton : RishElement<TabButtonProps, TabButtonState>, IMountingListener
        {
            public enum VisualState { Normal, Hovered, Pressed }

            private LargeTabs Tabs { get; set; }

            public TabButton()
            {
                RegisterCallback<HoverStartEvent>(OnHoverStart);
                RegisterCallback<HoverEndEvent>(OnHoverEnd);
                RegisterCallback<PointerDownEvent>(OnPointerDown);
                RegisterCallback<PointerUpEvent>(OnPointerUp);
                RegisterCallback<PointerCancelEvent>(OnPointerCancel);
            }

            void IMountingListener.ElementDidMount()
            {
                Tabs = GetFirstAncestorOfType<LargeTabs>();
            }
            void IMountingListener.ElementWillUnmount()
            {
                Tabs = null;
            }

            protected override Element Render() => AbstractButton.Create(
                action: Sappy.OnAction,
                normal: TabButtonContent.Create(
                    state: VisualState.Normal,
                    selected: Props.selected,
                    expanded: Props.expanded,
                    minWidth: Props.minWidth,
                    maxWidth: Props.maxWidth,
                    title: Props.title),
                hovered: TabButtonContent.Create(
                    state: VisualState.Hovered,
                    selected: Props.selected,
                    expanded: Props.expanded,
                    minWidth: Props.minWidth,
                    maxWidth: Props.maxWidth,
                    title: Props.title),
                pressed: TabButtonContent.Create(
                    state: VisualState.Pressed,
                    selected: Props.selected,
                    expanded: Props.expanded,
                    minWidth: Props.minWidth,
                    maxWidth: Props.maxWidth,
                    title: Props.title));

            [SapTarget]
            private void OnAction() => Tabs?.Navigate(Props.index);

            public void SetWidth(float value)
            {
                RishSetWidth(value);
                Tabs?.OnWidth(Props.index, value);
            }

            private void OnHoverStart(HoverStartEvent evt) => SetHovered(true);
            private void OnHoverEnd(HoverEndEvent evt) => SetHovered(false);

            private void OnPointerDown(PointerDownEvent evt) => SetPressed(true);
            private void OnPointerUp(PointerUpEvent evt) => SetPressed(false);
            private void OnPointerCancel(PointerCancelEvent evt)
            {
                SetHovered(false);
                SetPressed(false);
            }
        }

        [RishValueType]
        public struct TabButtonProps
        {
            public int index;
            public bool selected;
            public bool expanded;
            public float? minWidth;
            public float? maxWidth;
            public LargeTabTitle title;
        }

        [RishValueType]
        public struct TabButtonState
        {
            public bool hovered;
            public bool pressed;
            public float width;
        }
    }
}