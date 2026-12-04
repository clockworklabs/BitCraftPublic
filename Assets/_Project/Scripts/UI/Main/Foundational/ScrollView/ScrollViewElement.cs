using RishUI;
using RishUI.Events;
using Roots;
using UnityEngine.UIElements;
using StyleLength = RishUI.StyleLength;

namespace BitCraft.UI.Randy
{
    public partial class ScrollViewElement : RishElement<ScrollViewElementProps, ScrollViewElementState>, IMountingListener
    {
        private ScrollView ScrollView { get; set; }

        public ScrollViewElement()
        {
            RegisterCallback<VisualChangeEvent>(OnVisualChange, EventPhase.AtTargetOnly);
        }

        void IMountingListener.ElementDidMount()
        {
            ScrollView = GetFirstAncestorOfType<ScrollView>();
        }

        void IMountingListener.ElementWillUnmount() { }

        protected override Element Render()
        {
            var isVertical = Props.direction == ScrollView.Direction.Vertical;

            var visibility = State.visible ? Visibility.Visible : Visibility.Hidden;

            return Div.Create(
                className: new ClassName
                {
                    "position-absolute",
                    isVertical
                        ? new ClassName
                        {
                            "w-100",
                            "align-items-stretch",
                            "flex-column"
                        } : new ClassName
                        {
                            "h-100",
                            "align-items-center",
                            "flex-row"
                        }
                },
                style: isVertical
                    ? new Style
                    {
                        visibility = visibility,
                        top = Props.inverted ? default(StyleLength) : Props.position,
                        bottom = Props.inverted ? Props.position : default(StyleLength),
                        height = Props.fixedSize ?? default(StyleLength)
                    }
                    : new Style
                    {
                        visibility = visibility,
                        left = Props.inverted ? default(StyleLength) : Props.position,
                        right = Props.inverted ? Props.position : default(StyleLength),
                        width = Props.fixedSize ?? default(StyleLength)
                    },
                children: Props.content);
        }

        private void OnVisualChange(VisualChangeEvent evt)
        {
            if (ScrollView == null)
            {
                return;
            }

            SetVisible(true);

            var isVertical = Props.direction == ScrollView.Direction.Vertical;

            ScrollView.SetSize(Props.index, isVertical ? ContentRect.height : ContentRect.width);
        }
    }

    [RishValueType]
    public struct ScrollViewElementProps
    {
        public int index;

        public ScrollView.Direction direction;
        public bool inverted;
        public float position;
        public Element content;

        public float? fixedSize;
    }

    [RishValueType]
    public struct ScrollViewElementState
    {
        public bool visible;
    }
}