using RishUI;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class IconLabel : RishElement<IconLabelProps>
    {
        protected override Element Render()
        {
            var textClassName = new ClassName
            {
                Props.ellipsis
                    ? new ClassName
                    {
                        "text-nowrap",
                        Props.ellipsisPosition switch
                        {
                            TextOverflowPosition.End => "text-ellipsis-end",
                            TextOverflowPosition.Start => "text-ellipsis-start",
                            TextOverflowPosition.Middle => "text-ellipsis-middle"
                        }
                    }
                    : default,
                "flex-shrink-0"
            };
            
            return HStack.Create(
                name: Props.attributes.name,
                className: Props.attributes.className + new ClassName { "align-items-center", "flex-shrink-0" },
                style: Props.attributes.style,
                gap: 1,
                children: new Children
                {
                    Icon.Create(symbol: Props.icon, size: Props.iconSize),
                    Props.bolded
                        ? H6.Create(className: textClassName, text: Props.label, enableRichText: true)
                        : P.Create(className: textClassName, text: Props.label, enableRichText: true)
                });
        }
    }

    [RishValueType]
    public struct IconLabelProps
    {
        [Expand]
        public VisualAttributes attributes;

        public RishString icon;
        public Icon.Size iconSize;
        public RishString label;
        public bool bolded;
        public bool ellipsis;
        public TextOverflowPosition ellipsisPosition;
    }
}