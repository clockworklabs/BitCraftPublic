using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class Research
    {
        public partial class LargeNodeContent : RishElement<LargeNodeContentProps, LargeNodeContentState>, IMountingListener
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
                className: "research-large-node",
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
                            "research-large-node-glow",
                            "position-absolute"
                        },
                        initial: new Initial { opacity = 0 },
                        animate: new Target
                        {
                            opacity = Props.inputState == InputState.Selected ? 1 : 0,
                            transition = new Transition(FastTweenTransition)
                        },
                        children: Image.Create(className: "tint-sand", spriteAddress: "UI/research-large-glow")),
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
                        spriteAddress: "UI/research-large-type-outer",
                        children: Image.Create(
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
                                        "tint-azure",
                                        "dm-tint-gold"
                                    },
                                    _ => "tint-white--0"
                                }
                            },
                            spriteAddress: "UI/research-large-type-inner",
                            children: Image.Create(
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "justify-content-center",
                                    "align-items-center"
                                },
                                spriteAddress: Props.inputState switch
                                {
                                    InputState.Normal or InputState.Hovered => Props.researchState switch
                                    {
                                        NodeResearchState.Unlocked or NodeResearchState.Inaccessible => State.darkMode
                                            ? "UI/research-large-fill-unlocked-dark"
                                            : "UI/research-large-fill-unlocked-light",
                                        NodeResearchState.Locked => State.darkMode
                                            ? "UI/research-large-fill-locked-dark"
                                            : "UI/research-large-fill-locked-light",
                                        NodeResearchState.Researched => State.darkMode
                                            ? "UI/research-large-fill-researched-dark"
                                            : "UI/research-large-fill-researched-light"
                                    },
                                    InputState.Selected => "UI/research-large-fill-selected"
                                },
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
                                                    NodeResearchState.Unlocked => new ClassName
                                                    {
                                                        "tint-sand--20",
                                                        "dm-tint-royal--20"
                                                    },
                                                    NodeResearchState.Inaccessible => new ClassName
                                                    {
                                                        "tint-sand--20",
                                                        "dm-tint-royal--20"
                                                    },
                                                    NodeResearchState.Locked => new ClassName
                                                    {
                                                        "tint-gold--20",
                                                        "dm-tint-royal--20"
                                                    },
                                                    NodeResearchState.Researched => new ClassName
                                                    {
                                                        "tint-sea--20",
                                                        "dm-tint-sand--20"
                                                    },
                                                }
                                            },
                                            InputState.Selected => Props.researchState switch
                                            {
                                                NodeResearchState.Unlocked or NodeResearchState.Locked or NodeResearchState.Researched => "tint-paper--20",
                                                NodeResearchState.Inaccessible => new ClassName
                                                {
                                                    "themed",
                                                    "tint-sand--20",
                                                    "dm-tint-paper--20"
                                                }
                                            }
                                        },
                                        "justify-content-center",
                                        "align-items-center"
                                    },
                                    spriteAddress: "UI/research-large-rtl-bg",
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
                                                            "tint-sand",
                                                            "dm-tint-royal"
                                                        },
                                                        NodeResearchState.Locked => new ClassName
                                                        {
                                                            "tint-gold",
                                                            "dm-tint-royal"
                                                        },
                                                        NodeResearchState.Researched => new ClassName
                                                        {
                                                            "tint-sea",
                                                            "dm-tint-sand"
                                                        }
                                                    }
                                                },
                                                InputState.Selected => "tint-paper",
                                            },
                                            "justify-content-center",
                                            "align-items-center"
                                        },
                                        spriteAddress: "UI/research-large-stroke-outer-rtl",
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
                                                            NodeResearchState.Unlocked or NodeResearchState.Inaccessible => new ClassName
                                                            {
                                                                "tint-paper",
                                                                "dm-tint-raisin"
                                                            },
                                                            NodeResearchState.Locked => new ClassName
                                                            {
                                                                "tint-sand",
                                                                "dm-tint-lavender"
                                                            },
                                                            NodeResearchState.Researched => new ClassName
                                                            {
                                                                "tint-indigo",
                                                                "dm-tint-paper"
                                                            }
                                                        }
                                                    },
                                                    InputState.Hovered => new ClassName
                                                    {
                                                        "themed",
                                                        Props.researchState switch
                                                        {
                                                            NodeResearchState.Unlocked or NodeResearchState.Inaccessible or NodeResearchState.Locked => new ClassName
                                                            {
                                                                "tint-butter",
                                                                "dm-tint-white"
                                                            },
                                                            NodeResearchState.Researched => new ClassName
                                                            {
                                                                "tint-white",
                                                                "dm-tint-butter"
                                                            }
                                                        }
                                                    },
                                                    InputState.Selected => "tint-white",
                                                },
                                                "justify-content-center",
                                                "align-items-center"
                                            },
                                            spriteAddress: "UI/research-large-stroke-inner",
                                            children: Icon.Create(
                                                className: Props.inputState switch
                                                {
                                                    InputState.Normal => Props.researchState switch
                                                    {
                                                        NodeResearchState.Unlocked => "text-white",
                                                        NodeResearchState.Inaccessible => new ClassName
                                                        {
                                                            "themed",
                                                            "text-sand",
                                                            "dm-text-lavender"
                                                        },
                                                        NodeResearchState.Locked => new ClassName
                                                        {
                                                            "themed",
                                                            "text-paper",
                                                            "dm-text-white"
                                                        },
                                                        NodeResearchState.Researched => "text-white"
                                                    },
                                                    InputState.Hovered => "text-white",
                                                    InputState.Selected => "text-gold",
                                                },
                                                outlineClassName: Props.inputState switch
                                                {
                                                    InputState.Normal => Props.researchState switch
                                                    {
                                                        NodeResearchState.Unlocked => new ClassName
                                                        {
                                                            "themed",
                                                            "text-gold",
                                                            "dm-text-wine"
                                                        },
                                                        NodeResearchState.Inaccessible => "text-white--0",
                                                        NodeResearchState.Locked => new ClassName
                                                        {
                                                            "themed",
                                                            "text-gold",
                                                            "dm-text-royal"
                                                        },
                                                        NodeResearchState.Researched => new ClassName
                                                        {
                                                            "themed",
                                                            "text-azure",
                                                            "dm-text-gold"
                                                        }
                                                    },
                                                    InputState.Hovered => Props.researchState switch
                                                    {
                                                        NodeResearchState.Unlocked => new ClassName
                                                        {
                                                            "themed",
                                                            "text-gold",
                                                            "dm-text-wine"
                                                        },
                                                        NodeResearchState.Inaccessible => new ClassName
                                                        {
                                                            "themed",
                                                            "text-gold",
                                                            "dm-text-white--0"
                                                        },
                                                        NodeResearchState.Locked => new ClassName
                                                        {
                                                            "themed",
                                                            "text-gold",
                                                            "dm-text-royal"
                                                        },
                                                        NodeResearchState.Researched => new ClassName
                                                        {
                                                            "themed",
                                                            "text-azure",
                                                            "dm-text-gold"
                                                        }
                                                    },
                                                    InputState.Selected => "text-white"
                                                },
                                                size: 5,
                                                showOutline: true,
                                                // showOutline: Props.researchState != NodeResearchState.Inaccessible || (State.darkMode ? Props.inputState == InputState.Selected : Props.inputState != InputState.Normal),
                                                symbol: Props.icon)))))))
                });

            private void OnThemeChanged(UserPrefs.UIThemeOption value) => SetDarkMode(value == UserPrefs.UIThemeOption.Dark);
        }

        [RishValueType]
        public struct LargeNodeContentProps
        {
            public RishString icon;
            public InputState inputState;
            public NodeResearchState researchState;
            public float opacity;
        }

        [RishValueType]
        public struct LargeNodeContentState
        {
            public bool darkMode;
        }
    }
}