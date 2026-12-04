using RishUI;
using RishUI.Events;
using Roots;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class LargeTooltip
    {
        public partial class SecondaryContent : RishElement<SecondaryContentProps, SecondaryContentState>, IMountingListener
        {
            private VisualElement AppRoot { get; set; }

            public SecondaryContent()
            {
                RegisterCallback<VisualChangeEvent>(OnVisualChange, EventPhase.AtTargetOnly);
            }

            void IMountingListener.ElementDidMount()
            {
                var appRoot = GetFirstAncestorOfType<VisualElement>();
                while (appRoot.parent != null)
                {
                    appRoot = appRoot.parent;
                }

                AppRoot = appRoot;
            }
            void IMountingListener.ElementWillUnmount() { }

            protected override Element Render()
            {
                if (!Props.tooltip.content.IsValid)
                {
                    return Element.Null;
                }

                var nativelyOnTheLeft = Props.anchor is TooltipAnchor.LeftTop or TooltipAnchor.LeftMiddle or TooltipAnchor.LeftBottom;
                var onTheLeft = nativelyOnTheLeft ^ State.flipped;

                return Div.Create(
                    className: new ClassName
                    {
                        "large-tooltip-content",
                        "position-absolute",
                        "top-0",
                        onTheLeft
                            ? "right-100"
                            : "left-100",
                        "mx-1"
                    },
                    children: ComplexContainer.Create(Props.tooltip));
            }

            private void OnVisualChange(VisualChangeEvent evt)
            {
                if (!Props.flippable)
                {
                    return;
                }

                var contextSize = AppRoot.contentRect.size;
                var worldRect = AppRoot.WorldToLocal(WorldLayout);

                if (worldRect.xMin < 0 || worldRect.xMax > contextSize.x)
                {
                    Flip();
                }
            }

            private void Flip() => SetFlipped(!State.flipped);
        }

        [RishValueType]
        public struct SecondaryContentProps
        {
            public TooltipAnchor anchor;
            public ComplexContainerProps tooltip;

            public bool flippable => anchor is TooltipAnchor.Top or TooltipAnchor.Bottom;
        }

        [RishValueType]
        public struct SecondaryContentState
        {
            public bool flipped;
        }
    }
}