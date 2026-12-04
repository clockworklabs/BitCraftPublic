using BitCraft.UI.Randy;
using RishUI;
using Roots;

namespace BitCraft.UI
{
    public partial class InteractableSimpleContainer
    {
        public enum InputState { Normal, Highlighted, Hovered, Pressed, Disabled }

        public partial class Content : RishElement<ContentProps>
        {
            protected override Element Render() => Square.Create(
                radius: 2,
                name: Props.attributes.name,
                className: Props.attributes.className + new ClassName
                {
                    "themed",
                    Props.type switch
                    {
                        Type.Outline => Props.inputState switch
                        {
                            InputState.Normal => new ClassName { "tint-wine--00", "dm-tint-wine--00" },
                            InputState.Highlighted => new ClassName { "tint-sand--05", "dm-tint-sand--05" },
                            InputState.Hovered => new ClassName { "tint-wine--00", "dm-tint-wine--00" },
                            InputState.Pressed => new ClassName { "tint-wine--00", "dm-tint-wine--00" },
                            InputState.Disabled => new ClassName { "tint-wine--05", "dm-tint-wine--30" }
                        },
                        Type.Fill => Props.inputState switch
                        {
                            InputState.Normal => "tint-azure--00",
                            InputState.Highlighted => new ClassName { "tint-sand--05", "dm-tint-sand--05" },
                            InputState.Hovered => "tint-azure--20",
                            InputState.Pressed => "tint-azure--50",
                            InputState.Disabled => "tint-azure--00"
                        }
                    },
                    "overflow-hidden"
                },
                style: Props.attributes.style,
                children: Props.type switch
                {
                    Type.Outline => new Children
                    {
                        Square.Create(
                            radius: 2,
                            outline: true,
                            className: new ClassName
                            {
                                "absolute-fill",
                                "themed",
                                Props.inputState switch
                                {
                                    InputState.Normal => "tint-azure--20",
                                    InputState.Highlighted => new ClassName { "tint-sand--50", "dm-tint-sand--50" },
                                    InputState.Hovered => "tint-azure--50",
                                    InputState.Pressed => "tint-azure--100",
                                    InputState.Disabled => "tint-azure--10"
                                }
                            }),
                        Props.content
                    },
                    Type.Fill => Div.Create(className: Props.inputState == InputState.Disabled ? "alpha-50" : null, children: Props.content)
                });
        }

        [RishValueType]
        public struct ContentProps
        {
            public InputState inputState;
            public VisualAttributes attributes;
            public Type type;
            public Element content;
        }
    }
}