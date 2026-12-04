using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class SimpleProgressBar : RishElement<SimpleProgressBarProps>
    {
        public enum Size { Size1, Size2 }
        public enum Color { Default, Red }

        protected override Element Render()
        {
            var empty = Length.Percent((1 - Mathf.Clamp01(Props.value)) * 100);

            return Div.Create(
                name: Props.attributes.name,
                className: Props.attributes.className + new ClassName
                {
                    "simple-progress-bar",
                    Props.size switch
                    {
                        Size.Size1 => "size-1",
                        Size.Size2 => "size-2"
                    },
                    Props.context switch
                    {
                        UIContext.Modal => new ClassName { "themed", "bg-wine--20", "dm-bg-azure--20" },
                        UIContext.HUD => "bg-wine--20"
                    }
                },
                style: Props.attributes.style,
                children: MotionDiv.Create(
                    className: new ClassName
                    {
                        "position-absolute",
                        "top-0",
                        "bottom-0",
                        Props.invertedFill ? "right-0" : "left-0",
                    },
                    initial: new Initial
                    {
                        left = Props.invertedFill ? false : default(InitialLength),
                        right = Props.invertedFill ? default(InitialLength) : false
                    },
                    animate: new Target
                    {
                        left = Props.invertedFill ? empty : null,
                        right = Props.invertedFill ? null : empty
                    },
                    children: Div.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            Props.color switch
                            {
                                Color.Default => Props.context switch
                                {
                                    UIContext.Modal => new ClassName { "themed", "bg-azure", "dm-bg-paper" },
                                    UIContext.HUD => "bg-white"
                                },
                                Color.Red => "bg-red"
                            }
                        })));
        }
    }

    [RishValueType]
    public struct SimpleProgressBarProps
    {
        /// <summary>
        /// SimpleProgressBar is still a Game Element. We should only use the attributes for width (or height if vertical) when necessary.
        /// </summary>
        [Expand]
        public VisualAttributes attributes;

        public UIContext context;

        public SimpleProgressBar.Size size;
        public SimpleProgressBar.Color color;

        public float value;

        public bool invertedFill;
    }
}