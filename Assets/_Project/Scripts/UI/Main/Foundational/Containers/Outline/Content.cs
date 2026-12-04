using BitCraft.UI.Randy;
using RishUI;
using Roots;

namespace BitCraft.UI
{
    // TODO: Turn this element into a Visual Manipulator to set the content opacity to 50% when disabled
    public partial class InteractableOutlineContainer
    {
        public enum VisualState { Normal, Highlighted, Hovered, Pressed, Disabled }

        public partial class Content : RishElement<ContentProps>
        {
            protected override Element Render() => Square.Create(
                name: Props.attributes.name,
                className: Props.attributes.className + new ClassName
                {
                    Props.visualState is not VisualState.Highlighted ? "themed" : null,
                    Props.visualState switch
                    {
                        VisualState.Normal => "tint-azure--20",
                        VisualState.Highlighted => "tint-sand--50",
                        VisualState.Hovered => "tint-azure--50",
                        VisualState.Pressed => "tint-azure--100",
                        VisualState.Disabled => "tint-azure--10"
                    },
                    "overflow-hidden",
                    "justify-content-center",
                    "align-items-center"
                },
                style: Props.attributes.style,
                radius: 2,
                outline: true,
                children: new Children
                {
                    Props.visualState is VisualState.Highlighted or VisualState.Disabled
                        ? Square.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                Props.visualState switch
                                {
                                    VisualState.Highlighted => "dm-tint-sand--20",
                                    VisualState.Disabled => new ClassName
                                    {
                                        "themed",
                                        "tint-wine--05",
                                        "dm-tint-wine--30"
                                    }
                                }
                            })
                        : Element.Null,
                    Props.content
                });
        }

        [RishValueType]
        public struct ContentProps
        {
            public VisualAttributes attributes;
            public VisualState visualState;
            public Element content;
        }
    }
}