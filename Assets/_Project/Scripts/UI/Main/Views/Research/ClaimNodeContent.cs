using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Research
    {
        public partial class ClaimNodeContent : RishElement<ClaimNodeContentProps, ClaimNodeContentState>, IMountingListener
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
                className: "research-claim-node",
                initial: new Initial { opacity = false },
                animate: new Target
                {
                    opacity = Props.opacity,
                    transition = new Transition(FastTweenTransition)
                },
                children: new Children
                {
                    MotionDiv.Create(
                        className: new ClassName { "research-claim-node-glow", "position-absolute" },
                        initial: new Initial { opacity = 0 },
                        animate: new Target
                        {
                            opacity = Props.inputState == InputState.Selected ? 1 : 0,
                            transition = new Transition(FastTweenTransition)
                        },
                        children: Image.Create(className: "tint-sand", spriteAddress: "UI/research-claim-glow")),
                    Image.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "justify-content-center",
                            Props.researchState switch
                            {
                                NodeResearchState.Unlocked => new ClassName
                                {
                                    "themed",
                                    "tint-white",
                                    "dm-tint-wine"
                                },
                                _ => "tint-white--0"
                            },
                            "align-items-center"
                        },
                        spriteAddress: "UI/research-claim-type-outer",
                        children: Image.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "justify-content-center",
                                Props.researchState switch
                                {
                                    NodeResearchState.Unlocked => new ClassName
                                    {
                                        "themed",
                                        "tint-azure",
                                        "dm-tint-gold"
                                    },
                                    _ => "tint-white--0"
                                },
                                "align-items-center"
                            },
                            spriteAddress: "UI/research-claim-type-inner",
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
                                        NodeResearchState.Unlocked => State.darkMode
                                            ? "UI/research-claim-fill-default-dark"
                                            : "UI/research-claim-fill-default-light",
                                        _ => null
                                    },
                                    InputState.Selected => "UI/research-claim-fill-selected"
                                },
                                children: Image.Create(
                                    className: new ClassName
                                    {
                                        "absolute-fill",
                                        Props.inputState switch
                                        {
                                            InputState.Normal => Props.researchState switch
                                            {
                                                NodeResearchState.Unlocked => new ClassName
                                                {
                                                    "themed",
                                                    "tint-sand--20",
                                                    "tint-royal--20"
                                                },
                                                NodeResearchState.Researched => new ClassName
                                                {
                                                    "themed",
                                                    "tint-gold--50",
                                                    "dm-tint-lavender--50"
                                                },
                                                _ => "tint-white--0"
                                            },
                                            InputState.Hovered => Props.researchState switch
                                            {
                                                NodeResearchState.Unlocked => new ClassName
                                                {
                                                    "themed",
                                                    "tint-sand--20",
                                                    "tint-royal--20"
                                                },
                                                _ => new ClassName
                                                {
                                                    "themed",
                                                    "tint-gold--20",
                                                    "dm-tint-lavender--20"
                                                }
                                            },
                                            InputState.Selected => "tint-paper--20"
                                        },
                                        "justify-content-center",
                                        "align-items-center"
                                    },
                                    spriteAddress: "UI/research-claim-rtl-bg",
                                    children: Image.Create(
                                        className: new ClassName
                                        {
                                            "absolute-fill",
                                            Props.inputState switch
                                            {
                                                InputState.Normal  => Props.researchState switch
                                                {
                                                    NodeResearchState.Unlocked => new ClassName
                                                    {
                                                        "themed",
                                                        "tint-sand",
                                                        "dm-tint-royal"
                                                    },
                                                    _ => "tint-white--0"
                                                },
                                                InputState.Hovered => Props.researchState switch
                                                {
                                                    NodeResearchState.Unlocked => new ClassName
                                                    {
                                                        "themed",
                                                        "tint-sand",
                                                        "dm-tint-royal"
                                                    },
                                                    _ => new ClassName
                                                    {
                                                        "themed",
                                                        "tint-gold",
                                                        "dm-tint-lavender"
                                                    }
                                                },
                                                InputState.Selected => "tint-paper"
                                            },
                                            "justify-content-center",
                                            "align-items-center"
                                        },
                                        spriteAddress: "UI/research-claim-stroke-outer-rtl",
                                        children: Image.Create(
                                            className: new ClassName
                                            {
                                                "absolute-fill",
                                                Props.inputState switch
                                                {
                                                    InputState.Normal => Props.researchState switch
                                                    {
                                                        NodeResearchState.Unlocked => new ClassName
                                                        {
                                                            "themed",
                                                            "tint-paper",
                                                            "dm-tint-raisin"
                                                        },
                                                        _ => "tint-white--0"
                                                    },
                                                    InputState.Hovered => Props.researchState switch
                                                    {
                                                        NodeResearchState.Unlocked => new ClassName
                                                        {
                                                            "themed",
                                                            "tint-butter",
                                                            "dm-tint-white"
                                                        },
                                                        _ => "tint-white--0"
                                                    },
                                                    InputState.Selected => "tint-white"
                                                },
                                                "justify-content-center",
                                                "align-items-center"
                                            },
                                            spriteAddress: "UI/research-claim-stroke-inner",
                                            children: Icon.Create(
                                                className: Props.inputState switch
                                                {
                                                    InputState.Normal or InputState.Hovered => Props.researchState switch
                                                    {
                                                        NodeResearchState.Unlocked => new ClassName
                                                        {
                                                            "themed",
                                                            "text-gold",
                                                            "dm-text-jasmine"
                                                        },
                                                        _ => new ClassName
                                                        {
                                                            "themed",
                                                            "text-gold",
                                                            "dm-text-lavender"
                                                        }
                                                    },
                                                    InputState.Selected => "text-gold"
                                                },
                                                size: 8,
                                                symbol: Props.tier.GetIcon())))))))
                });

            private void OnThemeChanged(UserPrefs.UIThemeOption value) => SetDarkMode(value == UserPrefs.UIThemeOption.Dark);
        }

        [RishValueType]
        public struct ClaimNodeContentProps
        {
            public InputState inputState;
            public NodeResearchState researchState;
            public Tier tier;
            public float opacity;
        }

        [RishValueType]
        public struct ClaimNodeContentState
        {
            public bool darkMode;
        }
    }
}