using BitCraft.UI.Randy;
using RishUI;
using Roots;
using UnityEngine;
using Sprite = BitCraft.UI.Randy.Sprite;

namespace BitCraft.UI
{
    public partial class InteractableComplexContainer
    {
        public enum InputState { Normal, /*Highlighted,*/ Hovered, Pressed, Disabled }

        public partial class Content : RishElement<ContentProps>
        {
            protected override Element Render() => Square.Create(
                radius: 3,
                name: Props.attributes.name,
                className: Props.attributes.className + new ClassName
                {
                    "themed",
                    "tint-paper"
                },
                style: Props.attributes.style,
                unaffectedByLighting: true,
                children: new Children {
                    Props.contentBehindBorder,
                    RTLSquare.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "m-2",
                            "themed",
                            Props.inputState switch
                            {
                                InputState.Normal => new ClassName 
                                {
                                    "tint-sand--30",
                                    "dm-tint-lavender--50"
                                },
                                InputState.Hovered => new ClassName 
                                {
                                    "tint-gold",
                                    "dm-tint-sand"
                                },
                                InputState.Pressed => new ClassName 
                                {
                                    "tint-butter",
                                    "dm-tint-gold"
                                },
                                InputState.Disabled => new ClassName 
                                {
                                    "tint-sand--0",
                                    "dm-tint-lavender--50"
                                }
                            },
                            "pointer-none"
                        },
                        details: Props.borderDetails),
                    Sprite.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "themed",
                            Props.inputState switch
                            {
                                InputState.Disabled => new ClassName
                                {
                                    "tint-white--0",
                                    "dm-tint-wine--0"
                                },
                                _ => new ClassName
                                {
                                    "tint-white",
                                    "dm-tint-wine"
                                }
                            },
                            "pointer-none"
                        },
                        address: "UI/container-complex-interactive-outline-edge",
                        children: Sprite.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "themed",
                                Props.inputState switch
                                {
                                    InputState.Normal => new ClassName 
                                    {
                                        "tint-sand",
                                        "dm-tint-lavender"
                                    },
                                    InputState.Hovered => new ClassName 
                                    {
                                        "tint-gold",
                                        "dm-tint-sand"
                                    },
                                    InputState.Pressed => new ClassName 
                                    {
                                        "tint-butter",
                                        "dm-tint-butter"
                                    },
                                    InputState.Disabled => new ClassName 
                                    {
                                        "tint-sand",
                                        "dm-tint-lavender"
                                    }
                                }
                            },
                            address: "UI/container-complex-interactive-outline-fill")),
                    Props.content
            });
        }

        [RishValueType]
        public struct ContentProps
        {
            public InputState inputState;
            public VisualAttributes attributes;
            public RTLDetails borderDetails;
            public Element contentBehindBorder;
            public Element content;
        }
    }
}