using System;
using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class ProgressBar : RishElement<ProgressBarProps>
    {
        public enum BarStyle { Default, Small, SmallRight, SmallLeft }
        public enum Color { Green, Blue, Yellow, Red, Gray }
        public enum AnimationType { Default, /*Combat, Construction,*/ None }
        public enum BorderColor { White, Black }

        protected override Element Render()
        {
            var inHUD = Props.context == UIContext.HUD;
            var v = Mathf.Clamp01(Props.value);

            var fillV = (1 - v) * 100;
            var fillChildV = -fillV / (1 - fillV / 100);

            var shadow = inHUD
                ? Image.Create(
                    className: new ClassName
                    {
                        "absolute-fill",
                        "m-n1",
                        "tint-wine--5"
                    },
                    spriteAddress: Props.vertical
                        ? "UI/progressbar-vertical-shadow"
                        : Props.barStyle switch
                        {
                            BarStyle.Default => "UI/progressbar-horizontal-shadow",
                            BarStyle.Small => "UI/progressbar-small-horizontal-shadow",
                            BarStyle.SmallRight => "UI/progressbar-small-right-horizontal-shadow",
                            BarStyle.SmallLeft => "UI/progressbar-small-left-horizontal-shadow"
                        })
                : Element.Null;
            var background = Image.Create(
                className: new ClassName {
                    "absolute-fill",
                    "tint-wine--5"
                },
                spriteAddress: Props.vertical
                    ? "UI/progressbar-vertical-fill"
                    : Props.barStyle switch
                    {
                        BarStyle.Default => "UI/progressbar-horizontal-fill",
                        BarStyle.Small => "UI/progressbar-small-horizontal-fill",
                        BarStyle.SmallRight => "UI/progressbar-small-right-horizontal-fill",
                        BarStyle.SmallLeft => "UI/progressbar-small-left-horizontal-fill"
                    });
            // var deltaFill = Element.Null;
            var fillChild = Props.animationType == AnimationType.Default
                ? MotionDiv.Create(
                    className: "absolute-fill",
                    initial: Props.vertical
                        ? new Initial
                        {
                            bottom = false,
                            top = false
                        }
                        : new Initial
                        {
                            left = false,
                            right = false
                        },
                    animate: Props.vertical
                        ? new Target
                        {
                            bottom = Props.invertedFill ? Length.Percent(fillChildV) : 0,
                            top = !Props.invertedFill ? Length.Percent(fillChildV) : 0
                        }
                        : new Target
                        {
                            left = Props.invertedFill ? Length.Percent(fillChildV) : 0,
                            right = !Props.invertedFill ? Length.Percent(fillChildV) : 0
                        },
                    children: Image.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            Props.color switch
                            {
                                Color.Green => "tint-green",
                                Color.Blue => "tint-sea",
                                Color.Yellow => "tint-yellow",
                                Color.Red => "tint-red",
                                Color.Gray => "tint-fog"
                            }
                        },
                        spriteAddress: Props.vertical
                            ? "UI/progressbar-vertical-fill"
                            : Props.barStyle switch
                            {
                                BarStyle.Default => "UI/progressbar-horizontal-fill",
                                BarStyle.Small => "UI/progressbar-small-horizontal-fill",
                                BarStyle.SmallRight => "UI/progressbar-small-right-horizontal-fill",
                                BarStyle.SmallLeft => "UI/progressbar-small-left-horizontal-fill"
                            }))
                : Image.Create(
                    className: new ClassName
                    {
                        "absolute-fill",
                        Props.color switch
                        {
                            Color.Green => "tint-green",
                            Color.Blue => "tint-sea",
                            Color.Yellow => "tint-yellow",
                            Color.Red => "tint-red",
                            Color.Gray => "tint-fog"
                        }
                    },
                    style: Props.vertical
                        ? new Style
                        {
                            bottom = Props.invertedFill ? Length.Percent(-(100 / v) + 100) : 0,
                            top = !Props.invertedFill ? Length.Percent(-(100 / v) + 100) : 0
                        }
                        : new Style
                        {
                            left = Props.invertedFill ? Length.Percent(-(100 / v) + 100) : 0,
                            right = !Props.invertedFill ? Length.Percent(-(100 / v) + 100) : 0
                        },
                    spriteAddress: Props.vertical
                        ? "UI/progressbar-vertical-fill"
                        : Props.barStyle switch
                        {
                            BarStyle.Default => "UI/progressbar-horizontal-fill",
                            BarStyle.Small => "UI/progressbar-small-horizontal-fill",
                            BarStyle.SmallRight => "UI/progressbar-small-right-horizontal-fill",
                            BarStyle.SmallLeft => "UI/progressbar-small-left-horizontal-fill"
                        });
            var fill = Props.animationType == AnimationType.Default
                ? MotionDiv.Create(
                    className: new ClassName {
                        "absolute-fill",
                        "overflow-hidden"
                    },
                    initial: Props.vertical
                        ? new Initial
                        {
                            bottom = false,
                            top = false
                        }
                        : new Initial
                        {
                            left = false,
                            right = false
                        },
                    animate: Props.vertical
                        ? new Target
                        {
                            bottom = Props.invertedFill ? Length.Percent(fillV) : 0,
                            top = !Props.invertedFill ? Length.Percent(fillV) : 0
                        }
                        : new Target
                        {
                            left = Props.invertedFill ? Length.Percent(fillV) : 0,
                            right = !Props.invertedFill ? Length.Percent(fillV) : 0
                        },
                    children: fillChild)
                : Div.Create(
                    className: new ClassName {
                        "absolute-fill",
                        "overflow-hidden"
                    },
                    style: Props.vertical
                        ? new Style
                        {
                            bottom = Props.invertedFill ? Length.Percent(fillV) : 0,
                            top = !Props.invertedFill ? Length.Percent(fillV) : 0
                        }
                        : new Style
                        {
                            left = Props.invertedFill ? Length.Percent(fillV) : 0,
                            right = !Props.invertedFill ? Length.Percent(fillV) : 0
                        },
                    children: fillChild);
            var border = Image.Create(
                className: new ClassName {
                    "absolute-fill",
                    inHUD
                        ? Props.borderColor switch
                        {
                            BorderColor.White => "tint-white--5",
                            BorderColor.Black => "tint-black"
                        }
                        : new ClassName {
                            "themed",
                            "tint-wine--2"
                        }
                },
                spriteAddress: Props.vertical
                    ? "UI/progressbar-vertical-border"
                    : Props.barStyle switch
                    {
                        BarStyle.Default => "UI/progressbar-horizontal-border",
                        BarStyle.Small => "UI/progressbar-small-horizontal-border",
                        BarStyle.SmallRight => "UI/progressbar-small-right-horizontal-border",
                        BarStyle.SmallLeft => "UI/progressbar-small-left-horizontal-border"
                    });
            var label = Props is { vertical: false, barStyle: BarStyle.Default }
                ? H6.Create(text: Props.label)
                : Element.Null;

            return Div.Create(
                attributes: Props.attributes + new ClassName
                {
                    Props.vertical
                        ? "v-progress-bar"
                        : "h-progress-bar",
                    Props.barStyle != BarStyle.Default
                        ? "small-bar"
                        : null,
                    "text-center",
                    "text-white",
                    "text-drop-shadow",
                    "justify-content-center"
                },
                children: new Children
                {
                    shadow,
                    background,
                    // deltaFill,
                    fill,
                    Notches.Create(Props),
                    border,
                    label
                });
        }

        private partial class Notches : RishElement<ProgressBarProps>
        {
            protected override Element Render()
            {
                if (Props.steps <= 1)
                {
                    return Element.Null;
                }

                var children = new Children // TODO: Crash
                {
                    Div.Create()
                };

                for (int i = 0, n = Props.steps - 1; i < n; i++)
                {
                    children.Add(Div.Create(
                        className: new ClassName
                        {
                            "progress-bar-notch",
                            Props.context == UIContext.HUD
                                ? "bg-white--5"
                                : new ClassName {
                                    "themed",
                                    "bg-wine--2"
                                }
                        }));
                }

                children.Add(Div.Create());

                return Div.Create(
                    className: new ClassName
                    {
                        "absolute-fill",
                        Props.vertical
                            ? "mx-h1"
                            : new ClassName
                            {
                                "flex-row",
                                "my-h1"
                            },
                        "justify-content-between",
                        "align-items-stretch"
                    },
                    children: children);
            }
        }
    }

    [RishValueType]
    public struct ProgressBarProps
    {
        public UIContext context;

        /// <summary>
        /// ProgressBar is still a Game Element. We should only use the attributes for width (or height if vertical) when necessary.
        /// </summary>
        [Expand]
        public VisualAttributes attributes;

        public bool vertical;

        public float value;
        public RishString label;
        public ProgressBar.BarStyle barStyle;
        public ProgressBar.Color color;
        public ProgressBar.BorderColor borderColor;
        public ProgressBar.AnimationType animationType;

        public bool invertedFill;

        public int steps;
    }
}