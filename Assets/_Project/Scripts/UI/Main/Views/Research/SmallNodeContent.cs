using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class Research
    {
        public partial class SmallNodeContent : RishElement<SmallNodeContentProps, SmallNodeContentState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                UserPrefs.UITheme.ValueChanged += OnThemeChanged;

                OnThemeChanged(UserPrefs.UITheme);
            }
            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.UITheme.ValueChanged -= OnThemeChanged;
            }

            protected override Element Render() => MotionDiv.Create(
                className: "research-small-node",
                initial: new Initial { opacity = false },
                animate: new Target
                {
                    opacity = Props.opacity,
                    transition = new Transition(FastTweenTransition)
                },
                children: new Children
                {
                    MotionDiv.Create(
                        className: new ClassName
                        {
                            "research-small-node-glow",
                            "position-absolute"
                        },
                        initial: new Initial { opacity = 0 },
                        animate: new Target
                        {
                            opacity = Props.inputState == InputState.Selected ? 1 : 0,
                            transition = new Transition(FastTweenTransition)
                        },
                        children: Image.Create(className: "tint-sand", spriteAddress: "UI/research-small-glow")),
                    Image.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "justify-content-center",
                            "align-items-center",
                            Props.researchState switch
                            {
                                NodeResearchState.Unlocked or NodeResearchState.Researched => new ClassName
                                {
                                    "themed",
                                    "tint-white",
                                    "dm-tint-wine"
                                },
                                _ => "tint-white--0"
                            }
                        },
                        spriteAddress: "UI/research-small-type-outer",
                        children: Image.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "justify-content-center",
                                "align-items-center",
                                Props.researchState switch
                                {
                                    NodeResearchState.Unlocked or NodeResearchState.Researched => Props.professionColor.IsEmpty
                                        ? new ClassName
                                        {
                                            "themed",
                                            "tint-azure",
                                            "dm-tint-gold"
                                        }
                                        : $"tint-{Props.professionColor}",
                                    _ => "tint-white--0"
                                }
                            },
                            spriteAddress: "UI/research-small-type-inner",
                            children: Image.Create(
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "justify-content-center",
                                    "align-items-center",
                                    Props.inputState switch
                                    {
                                        InputState.Normal or InputState.Hovered => new ClassName
                                        {
                                            "themed",
                                            Props.researchState switch
                                            {
                                                NodeResearchState.Unlocked or NodeResearchState.Inaccessible => new ClassName
                                                {
                                                    "tint-paper",
                                                    "dm-tint-raisin"
                                                },
                                                NodeResearchState.Locked => new ClassName
                                                {
                                                    "tint-sand",
                                                    "dm-tint-royal"
                                                },
                                                NodeResearchState.Researched => new ClassName
                                                {
                                                    "tint-azure",
                                                    "dm-tint-gold"
                                                }
                                            }
                                        },
                                        InputState.Selected => "tint-white"
                                    }
                                },
                                spriteAddress: "UI/research-small-fill",
                                children: Image.Create(
                                    className: new ClassName
                                    {
                                        "absolute-fill",
                                        Props.inputState switch
                                        {
                                            InputState.Normal or InputState.Hovered => new ClassName
                                            {
                                                "themed",
                                                Props.researchState switch
                                                {
                                                    NodeResearchState.Unlocked or NodeResearchState.Inaccessible => new ClassName
                                                    {
                                                        "tint-paper",
                                                        "dm-tint-raisin"
                                                    },
                                                    NodeResearchState.Locked => new ClassName
                                                    {
                                                        "tint-gold",
                                                        "dm-tint-royal"
                                                    },
                                                    NodeResearchState.Researched => new ClassName
                                                    {
                                                        "tint-azure",
                                                        "dm-tint-paper"
                                                    }
                                                }
                                            },
                                            InputState.Selected => "tint-paper",
                                        },
                                        "justify-content-center",
                                        "align-items-center"
                                    },
                                    spriteAddress: "UI/research-small-stroke-outer-rtl",
                                    children: Image.Create(
                                        className: new ClassName
                                        {
                                            "absolute-fill",
                                            "themed",
                                            Props.inputState switch
                                            {
                                                InputState.Normal => new ClassName
                                                {
                                                    "themed",
                                                    Props.researchState switch
                                                    {
                                                        NodeResearchState.Unlocked => new ClassName
                                                        {
                                                            "tint-sand",
                                                            "dm-tint-royal"
                                                        },
                                                        NodeResearchState.Inaccessible => new ClassName
                                                        {
                                                            "tint-sand",
                                                            "dm-tint-wine"
                                                        },
                                                        NodeResearchState.Locked => new ClassName
                                                        {
                                                            "tint-sand",
                                                            "dm-tint-jasmine"
                                                        },
                                                        NodeResearchState.Researched => new ClassName
                                                        {
                                                            "tint-sea",
                                                            "dm-tint-sand"
                                                        }
                                                    }
                                                },
                                                InputState.Hovered => new ClassName
                                                {
                                                    Props.researchState switch
                                                    {
                                                        NodeResearchState.Unlocked or NodeResearchState.Inaccessible or NodeResearchState.Locked => new ClassName
                                                        {
                                                            "themed",
                                                            "tint-butter",
                                                            "dm-tint-white"
                                                        },
                                                        NodeResearchState.Researched => "tint-white"
                                                    }
                                                },
                                                InputState.Selected => "tint-white",
                                            },
                                            "justify-content-center",
                                            "align-items-center"
                                        },
                                        spriteAddress: "UI/research-small-stroke-inner",
                                        children: Icon.Create(
                                            className: Props.inputState switch
                                            {
                                                InputState.Normal => new ClassName
                                                {
                                                    Props.researchState switch
                                                    {
                                                        NodeResearchState.Unlocked or NodeResearchState.Researched => "text-white",
                                                        NodeResearchState.Inaccessible => new ClassName
                                                        {
                                                            "themed",
                                                            "text-sand",
                                                            "dm-text-royal"
                                                        },
                                                        NodeResearchState.Locked => new ClassName
                                                        {
                                                            "themed",
                                                            "text-paper",
                                                            "dm-text-jasmine"
                                                        }
                                                    }
                                                },
                                                InputState.Hovered => "text-white",
                                                InputState.Selected => "text-gold"
                                            },
                                            outlineClassName: Props.inputState switch
                                            {
                                                InputState.Normal => new ClassName
                                                {
                                                    "themed",
                                                    Props.researchState switch
                                                    {
                                                        NodeResearchState.Unlocked => new ClassName
                                                        {
                                                            "text-butter",
                                                            "dm-text-wine"
                                                        },
                                                        NodeResearchState.Inaccessible => new ClassName
                                                        {
                                                            "text-white--0",
                                                            "dm-text-wine"
                                                        },
                                                        NodeResearchState.Locked => new ClassName
                                                        {
                                                            "text-gold",
                                                            "dm-text-royal"
                                                        },
                                                        NodeResearchState.Researched => new ClassName
                                                        {
                                                            "text-indigo",
                                                            "dm-text-gold"
                                                        }
                                                    }
                                                },
                                                InputState.Hovered => new ClassName
                                                {
                                                    "themed",
                                                    Props.researchState switch
                                                    {
                                                        NodeResearchState.Unlocked => new ClassName
                                                        {
                                                            "text-butter",
                                                            "dm-text-wine"
                                                        },
                                                        NodeResearchState.Inaccessible => new ClassName
                                                        {
                                                            "text-gold",
                                                            "dm-text-wine"
                                                        },
                                                        NodeResearchState.Locked => new ClassName
                                                        {
                                                            "text-butter",
                                                            "dm-text-royal"
                                                        },
                                                        NodeResearchState.Researched => new ClassName
                                                        {
                                                            "text-indigo",
                                                            "dm-text-gold"
                                                        }
                                                    }
                                                },
                                                InputState.Selected => "text-white"
                                            },
                                            size: 4,
                                            showOutline: true,
                                            // showOutline: Props.researchState != NodeResearchState.Inaccessible || Props.inputState != InputState.Normal,
                                            symbol: Props.icon))))))
                });

            private void OnThemeChanged(UserPrefs.UIThemeOption value) => SetDarkMode(value == UserPrefs.UIThemeOption.Dark);
        }

        [RishValueType]
        public struct SmallNodeContentProps
        {
            public RishString icon;
            public RishString professionColor;
            public InputState inputState;
            public NodeResearchState researchState;
            public float opacity;
        }

        [RishValueType]
        public struct SmallNodeContentState
        {
            public bool darkMode;
        }
    }
}