using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class MiniTabs
    {
        public partial class TabButtonContent : RishElement<TabButtonContentProps>
        {
            protected override Element Render() => Div.Create(
                className: new ClassName
                {
                    "pointer-detection",
                    Props.state switch
                    {
                        TabButton.State.Normal => Props.context == UIContext.Modal
                            ? new ClassName
                            {
                                "themed",
                                "text-azure"
                            }
                            : "text-white--50",
                        TabButton.State.Hovered => Props.context == UIContext.Modal
                            ? new ClassName
                            {
                                "themed",
                                "text-sea"
                            }
                            : "text-white--80",
                        TabButton.State.Pressed => Props.context == UIContext.Modal
                            ? new ClassName
                            {
                                "themed",
                                "text-indigo"
                            }
                            : "text-white",
                        TabButton.State.Selected => Props.context == UIContext.Modal
                            ? new ClassName
                            {
                                "themed",
                                "text-paper"
                            }
                            : "text-wine"
                    },
                    "flex-grow-1",
                    "h-100",
                    "text-middle-center"
                },
                children: HStack.Create(
                    className: new ClassName
                    {
                        "absolute-fill",
                        "align-items-center",
                        "px-2",
                        "justify-content-between"
                    },
                    children: new Children
                    {
                        H5.Create(className: "text-ellipsis", text: Props.title),
                        Props.state == TabButton.State.Selected
                            ? MiniButton.Create(icon: BasicIcons.Ellipsis, action: OnEllipsisAction)
                            : Element.Null
                    }));

            private void OnEllipsisAction() => Props.ellipsisAction?.Invoke();
        }
        [RishValueType]
        public struct TabButtonContentProps
        {
            public UIContext context;
            public TabButton.State state;
            public RishString title;

            [IgnoreComparison]
            public Action ellipsisAction;
        }
    }
}