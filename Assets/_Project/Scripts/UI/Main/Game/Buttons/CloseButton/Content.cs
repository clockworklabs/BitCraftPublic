using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CloseButton
    {
        public enum State { Normal, Hovered, Pressed }

        public partial class Content : RishElement<ContentProps>
        {
            protected override Element Render() => Div.Create(
                name: Props.attributes.name,
                className: Props.attributes.className + new ClassName
                {
                    "close-btn",
                    "pointer-detection"
                },
                style: Props.attributes.style,
                children: new Children
                {
                    Image.Create(
                        spriteAddress: "UI/button-close-shadow",
                        className: new ClassName
                        {
                            "absolute-fill",
                            "m-n1",
                            "tint-wine--2"
                        }),
                    Image.Create(
                        spriteAddress: "UI/button-close-container",
                        className: new ClassName
                        {
                            "absolute-fill",
                            "justify-content-center",
                            "align-items-center",
                            Props.state switch
                            {
                                State.Normal => Props.color switch
                                {
                                    Color.Paper => new ClassName
                                    {
                                        "tint-paper",
                                        "text-raisin"
                                    },
                                    Color.Azure => new ClassName
                                    {
                                        "tint-azure",
                                        "text-paper"
                                    }
                                },
                                State.Hovered => Props.color switch
                                {
                                    Color.Paper => new ClassName
                                    {
                                        "white-paper",
                                        "text-raisin"
                                    },
                                    Color.Azure => new ClassName
                                    {
                                        "tint-sea",
                                        "text-paper"
                                    }
                                },
                                State.Pressed => Props.color switch
                                {
                                    Color.Paper => new ClassName
                                    {
                                        "tint-sand",
                                        "text-wine"
                                    },
                                    Color.Azure => new ClassName
                                    {
                                        "tint-indigo",
                                        "text-sand"
                                    }
                                }
                            }
                        },
                        children: new Children
                        {
                            Image.Create(
                                spriteAddress: "UI/button-close-stroke",
                                className: new ClassName
                                {
                                    "close-btn-stroke",
                                    "tint-wine--2"
                                }),
                            Icon.Create(size: 3, symbol: Props.iconOverride.IsEmpty ? BasicIcons.Cross : Props.iconOverride)
                        })
                });
        }

        [RishValueType]
        public struct ContentProps
        {
            public VisualAttributes attributes;
            public Color color;
            public RishString iconOverride;
            public State state;
        }
    }
}