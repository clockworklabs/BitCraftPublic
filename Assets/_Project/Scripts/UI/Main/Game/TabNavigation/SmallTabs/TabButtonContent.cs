using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CustomSmallTabs
    {
        public partial class TabButtonContent : RishElement<TabButtonContentProps>
        {
            protected override Element Render()
            {
                var inModal = Props.context == UIContext.Modal;

                return Div.Create(
                    className: new ClassName
                    {
                        "small-tab-button",
                        "pointer-detection",
                        inModal ? "themed" : string.Empty,
                        Props.state switch
                        {
                            TabButton.State.Normal => inModal ? "text-azure" : "text-white--2",
                            TabButton.State.Hovered => inModal ? "text-sea" : "text-white--5",
                            TabButton.State.Pressed => inModal ? "text-indigo" : "text-white",
                            TabButton.State.Selected => inModal ? "text-paper" : "text-wine"
                        },
                        "flex-grow-1",
                        "h-100",
                        "text-middle-center"
                    },
                    children: new Children
                    {
                        HStack.Create(
                            gap: 1,
                            className: new ClassName
                            {
                                "mx-4",
                                "absolute-fill",
                                "align-items-center",
                                "justify-content-center"
                            },
                            children: new Children
                            {
                                Props.icon.IsEmpty
                                    ? Element.Null
                                    : Icon.Create(size: 3, symbol: Props.icon),
                                Props.title.IsEmpty
                                ? Element.Null
                                : H5.Create(
                                    className: "text-ellipsis",
                                    text: Props.title) }),
                        Props.pip.HasValue
                            ? Pip.Create(
                                className: new ClassName
                                {
                                    "position-absolute",
                                    "left-50",
                                    "translate-middle"
                                },
                                counter: Props.pip.Value)
                            : Element.Null
                    });
            }
        }
        [RishValueType]
        public struct TabButtonContentProps
        {
            public UIContext context;
            public TabButton.State state;
            public RishString title;
            public int? pip;
            public RishString icon;
        }
    }
}