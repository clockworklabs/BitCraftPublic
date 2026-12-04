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
        public partial class TabButtonContent : RishElement<TabButtonContentProps, TabButtonContentState>, IMountingListener
        {
            private TabButton Parent { get; set; }

            void IMountingListener.ElementDidMount()
            {
                Parent = GetFirstAncestorOfType<TabButton>();
            }
            void IMountingListener.ElementWillUnmount()
            {
                Parent = null;
            }

            protected override Element Render()
            {
                var className = new ClassName
                {
                    "position-absolute",
                    "top-0",
                    "bottom-0",
                    "overflow-hidden",
                    "mt-n1",
                    "mb-n1",
                    "mr-n1",
                    "pt-1",
                    "pb-1",
                    "pr-1"
                };

                var content = Div.Create(
                    className: "flex-grow-1",
                    children: new Children
                    {
                        TabButtonBackground.Create(state: Props.state, selected: Props.selected, expanded: Props.expanded),
                        TabButtonHStack.Create(
                            state: Props.state,
                            selected: Props.selected,
                            expanded: Props.expanded,
                            minWidth: Props.minWidth,
                            maxWidth: Props.maxWidth,
                            title: Props.title)
                    });

                if (Props.expanded)
                {
                    return Div.Create(
                        className: className,
                        style: new Style { width = State.width, minWidth = State.width, maxWidth = State.width, },
                        children: content);
                }

                var width = Props.state is TabButton.VisualState.Hovered or TabButton.VisualState.Pressed ? State.width : CollapsedWidth;
                return MotionDiv.Create(
                    className: className,
                    initial: new Initial { width = false, maxWidth = false, minWidth = false },
                    animate: new Target { width = width, maxWidth = width, minWidth = width },
                    children: content);
            }

            public void SetWidth(float value)
            {
                RishSetWidth(value);
                Parent?.SetWidth(value);
            }
        }

        [RishValueType]
        public struct TabButtonContentProps
        {
            public TabButton.VisualState state;
            public bool selected;
            public bool expanded;
            public float? minWidth;
            public float? maxWidth;
            public LargeTabTitle title;
        }

        [RishValueType]
        public struct TabButtonContentState
        {
            public float width;
        }
    }
}