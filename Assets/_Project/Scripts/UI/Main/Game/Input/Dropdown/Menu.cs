using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class AbstractDropdown
    {
        public partial class Menu : RishElement<MenuProps>
        {
            protected override Element Render() => Square.Create(
                name: Props.attributes.name,
                className: Props.attributes.className + new ClassName
                {
                    "dropdown-menu",
                    "position-absolute",
                    Props.side switch
                    {
                        MenuSide.Bottom => new ClassName
                        {
                            "top-100",
                            "my-2"
                        },
                        MenuSide.Top => new ClassName
                        {
                            "bottom-100",
                            "my-2"
                        },
                        MenuSide.Right => new ClassName
                        {
                            "left-100",
                            "mx-2"
                        },
                        MenuSide.Left => new ClassName
                        {
                            "right-100",
                            "mx-2"
                        }
                    },
                    "w-100",
                    "p-3",
                    "themed",
                    "tint-white--9",
                    "overflow-hidden",
                    "pointer-detection"
                },
                style: Props.attributes.style + new Style
                {
                    height = Props.children.Count * Props.optionHeight + Spacer.V3().GetSizeInPixels() * 2
                },
                radius: 2,
                children: new Children
                {
                    Square.Create(
                        radius: 2,
                        outline: true,
                        className: new ClassName
                        {
                            "absolute-fill",
                            "themed",
                            "tint-white"
                        }),
                    VScrollView.Create(
                        elementsSize: Props.optionHeight,
                        className: "flex-grow-1",
                        children: Props.children)
                });
        }


        [RishValueType]
        public struct MenuProps
        {
            public VisualAttributes attributes;

            public MenuSide side;
            [DefaultValue(80)]
            public float optionHeight;

            public Children children;
        }
    }
}