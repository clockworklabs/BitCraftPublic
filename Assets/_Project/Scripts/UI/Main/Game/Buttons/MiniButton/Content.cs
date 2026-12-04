using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class MiniButton
    {
        public enum ContentState { Normal, Hovered, Pressed, Disabled }

        public partial class Content : RishElement<ContentProps>
        {
            protected override Element Render() => Icon.Create(
                name: Props.attributes.name,
                className: Props.attributes.className + new ClassName
                {
                    "btn-mini",
                    Props.state switch
                        {
                            ContentState.Normal =>
                                Props.context == UIContext.Modal
                                    ? new ClassName
                                    {
                                        "themed",
                                        "text-paper--50"
                                    }
                                    : "text-wine--50",
                            ContentState.Hovered =>
                                Props.context == UIContext.Modal
                                    ? new ClassName
                                    {
                                        "themed",
                                        "text-paper--80"
                                    }
                                    : "text-wine--80",
                            ContentState.Pressed =>
                                Props.context == UIContext.Modal
                                    ? new ClassName
                                    {
                                        "themed",
                                        "text-paper"
                                    }
                                    : "text-wine",
                            ContentState.Disabled =>
                                Props.context == UIContext.Modal
                                    ? new ClassName
                                    {
                                        "themed",
                                        "text-paper--20"
                                    }
                                    : "text-wine--20"
                        }
                },
                style: Props.attributes.style,
                size: 3,
                symbol: Props.icon);
        }

        [RishValueType]
        public struct ContentProps
        {
            public VisualAttributes attributes;

            public UIContext context;
            public ContentState state;

            public RishString icon;
        }
    }
}