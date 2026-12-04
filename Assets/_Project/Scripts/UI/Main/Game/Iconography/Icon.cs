using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class Icon : RishElement<IconProps>, IMountingListener
    {
        private VisualElement Parent { get; set; }
        private float FlexSize { get; set; }

        public Icon()
        {
            RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }

        void IMountingListener.ElementDidMount()
        {
            Parent = GetFirstAncestorOfType<VisualElement>();
            Parent?.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }
        void IMountingListener.ElementWillUnmount()
        {
            Parent?.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }

        protected override Element Render()
        {
            if (Props.symbol.IsEmpty) return Element.Null;

            var iconClassName = new ClassName
            {
                "icon",
                Props.size.flex
                    ? null
                    : Props.size.v switch
                    {
                        1 => "icon-1",
                        2 => "icon-2",
                        3 => "icon-3",
                        4 => "icon-4",
                        5 => "icon-5",
                        6 => "icon-6",
                        7 => "icon-7",
                        8 => "icon-8"
                    },
                Props.symbol.IsWideIcon() ? "wide-icon" : null
            };
            var iconStyle = Props.size.flex
                ? new Style
                {
                    minWidth = FlexSize,
                    maxWidth = FlexSize,
                    width = FlexSize,
                    minHeight = FlexSize,
                    maxHeight = FlexSize,
                    height = FlexSize,
                    fontSize = FlexSize
                }
                : default;

            var style = Props.symbol.IsOnlyEmpireIcon() ? "empire-icon" : "icon";
            var iconText = $"<style={style}>{Props.symbol}</style>";
            var icon = Label.Create(
                name: Props.attributes.name,
                className: Props.attributes.className + iconClassName,
                style: Props.attributes.style + iconStyle,
                text: iconText);

            if (Props.showOutline || Props.showThickOutline)
            {
                return Div.Create(
                    children: new Children
                    {
                        Props.showThickOutline
                            ? Label.Create(
                                name: Props.thickOutlineAttributes.name,
                                className: Props.thickOutlineAttributes.className + new ClassName
                                {
                                    iconClassName,
                                    "absolute-fill"
                                },
                                style: Props.thickOutlineAttributes.style + iconStyle,
                                text: $"<b><i>{iconText}</i></b>")
                            : Element.Null,
                        Props.showOutline
                            ? Label.Create(
                                name: Props.outlineAttributes.name,
                                className: Props.outlineAttributes.className + new ClassName
                                {
                                    iconClassName,
                                    "absolute-fill"
                                },
                                style: Props.outlineAttributes.style + iconStyle,
                                text: $"<b>{iconText}</b>")
                            : Element.Null,
                        icon
                    });
            }

            return icon;
        }

        private void OnGeometryChanged(GeometryChangedEvent evt)
        {
            if (Parent == null) return;

            var rect = Parent.contentRect;
            FlexSize = Mathf.Min(rect.width, rect.height);

            if (Props.size.flex)
            {
                Dirty();
            }
        }

        public struct Size
        {
            private int _value;
            private bool _flex;

            // public int v => this;
            public int v => _value + 1;
            public bool flex => _flex;

            private Size(int value)
            {
                _value = Mathf.Clamp(value, 0, 7);
                _flex = false;
            }
            private Size(bool flex)
            {
                if (!flex) throw new UnityException("This constructor expects flex to be true");
                _value = 0;
                _flex = true;
            }

            public static implicit operator Size(int value) => new Size(value - 1);
            // public static implicit operator int(Size size) => size._value + 1;
            public static implicit operator Size(bool flex) => new Size(flex);

            public override string ToString() => _value.ToString();
        }
    }

    [RishValueType]
    public struct IconProps
    {
        /// <summary>
        /// Icon is still a Game Element. We should only use the attributes for color and when necessary.
        /// </summary>
        [Expand]
        public VisualAttributes attributes;
        [Expand]
        public VisualAttributes outlineAttributes;
        [Expand]
        public VisualAttributes thickOutlineAttributes;

        public Icon.Size size;
        public RishString symbol;

        public bool showOutline;
        public bool showThickOutline;
    }
}