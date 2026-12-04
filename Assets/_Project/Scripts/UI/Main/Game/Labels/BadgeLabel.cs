using System;
using RishUI;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class BadgeLabel : RishElement<BadgeLabelProps>
    {
        protected override Element Render()
        {
            var className = new ClassName
            {
                Props.backgroundFill ? "text-white" : string.Empty,
                Props.ellipsis
                    ? new ClassName {
                        "text-nowrap",
                        Props.ellipsisPosition switch
                        {
                            TextOverflowPosition.End => "text-ellipsis-end",
                            TextOverflowPosition.Start => "text-ellipsis-start",
                            TextOverflowPosition.Middle => "text-ellipsis-middle"
                        }
                    }
                    : "flex-shrink-0"
            };

            var contentClassName = new ClassName { "align-items-center", "flex-shrink-0" };

            var content = HStack.Create(
                attributes: Props.backgroundFill ? contentClassName : Props.attributes + contentClassName,
                gap: 1,
                children: new Children
                {
                    !Props.badge.icon.IsEmpty
                        ? SmallBadge.Create(props: Props.badge)
                        : Element.Null,
                    Props.bold
                        ? H6.Create(
                            className: className,
                            text: Props.label,
                            skipI18N: Props.skipI18N,
                            enableRichText: true)
                        : P.Create(
                            className: className,
                            text: Props.label,
                            skipI18N: Props.skipI18N,
                            enableRichText: true)
                }
            );

            return Props.backgroundFill
                ? Square.Create(
                    attributes: Props.attributes + new ClassName
                    {
                        "pr-1",
                        Props.color switch
                        {
                            SmallBadge.Color.Green => "tint-green",
                            SmallBadge.Color.Yellow => "tint-yellow",
                            SmallBadge.Color.Red => "tint-red",
                            SmallBadge.Color.Azure => "tint-azure",
                            SmallBadge.Color.Transparent => "tint-green--0"
                        },
                    },
                    children: content)
                : content;
        }
    }

    [RishValueType]
    public struct BadgeLabelProps
    {
        [Expand]
        public VisualAttributes attributes;

        public SmallBadgeProps badge;
        public RishString label;
        public bool backgroundFill;
        public bool bold;
        public bool ellipsis;
        public bool skipI18N;
        public TextOverflowPosition ellipsisPosition;

        public SmallBadge.Color color => badge.color;
    }
}